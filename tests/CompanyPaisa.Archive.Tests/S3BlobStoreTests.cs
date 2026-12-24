using System.Collections.Concurrent;
using System.Net;
using System.Net.Sockets;
using System.Security.Cryptography;
using System.Xml.Linq;
using Amazon.S3;
using CompanyPaisa.Archive.S3;

namespace CompanyPaisa.Archive.Tests;

/// <summary>
/// The contract over the S3 protocol. Normally against <see cref="FakeBucket"/>; against a real bucket when CP_TEST_S3_URL,
/// CP_TEST_S3_BUCKET, CP_TEST_S3_KEY and CP_TEST_S3_SECRET are set (each test then leaves a few bytes under "contract-tests/").
/// </summary>
public sealed class S3BlobStoreTests : BlobStoreContractTests, IDisposable
{
    private readonly FakeBucket _bucket = new();
    private readonly S3BlobStore _store;

    public S3BlobStoreTests() => _store = new S3BlobStore(Environment.GetEnvironmentVariable("CP_TEST_S3_URL") is { Length: > 0 } url
        ? new S3BlobStoreOptions
        {
            ServiceUrl = url, Bucket = Setting("BUCKET"), AccessKeyId = Setting("KEY"), SecretAccessKey = Setting("SECRET"),
            Prefix = $"contract-tests/{Guid.NewGuid():N}"
        }
        : Fake("one"));

    protected override IBlobStore Store => _store;

    [Fact]
    public async Task Two_stores_in_one_bucket_dont_see_each_other()
    {
        using var one = new S3BlobStore(Fake("one"));
        using var two = new S3BlobStore(Fake("two"));
        await one.TryAddAsync("a.txt", new byte[] { 1 });
        Assert.False(two.Exists("a.txt"));
        Assert.Empty(two.List());
        Assert.True(await two.TryAddAsync("a.txt", new byte[] { 2 }));
        Assert.Equal(["one/a.txt", "two/a.txt"], _bucket.Objects.Keys.Order());
    }

    [Fact]
    public async Task Removes_what_is_stored_and_nothing_there_is_fine()
    {
        using var store = new S3BlobStore(Fake("old"));
        await store.TryAddAsync("a.txt", new byte[] { 1 });
        await store.TryAddAsync("b.txt", new byte[] { 1 });
        await store.DeleteAsync("a.txt");
        await store.DeleteAsync("a.txt");
        Assert.Equal(["b.txt"], store.List());
    }

    [Fact]
    public async Task Lists_more_than_one_page()
    {
        using var store = new S3BlobStore(Fake("many"));
        foreach (var i in Enumerable.Range(0, FakeBucket.PageSize * 2 + 1)) await store.TryAddAsync($"f/{i}.txt", new byte[] { 1 });
        Assert.Equal(FakeBucket.PageSize * 2 + 1, store.List("f/").Distinct().Count());
    }

    [Fact]
    public async Task A_write_that_met_another_is_tried_again()
    {
        _bucket.ConflictsLeft = 2;
        using var store = new S3BlobStore(Fake("busy"));
        Assert.True(await store.TryAddAsync("a.txt", new byte[] { 1 }));
        Assert.Equal(0, _bucket.ConflictsLeft);
    }

    [Fact]
    public async Task A_wrong_bucket_is_an_error_not_a_missing_file()
    {
        var options = Fake("one");
        options.Bucket = "another";
        using var store = new S3BlobStore(options);
        await Assert.ThrowsAnyAsync<AmazonS3Exception>(() => store.ReadAsync("a.txt"));
    }

    public void Dispose()
    {
        _store.Dispose();
        _bucket.Dispose();
    }

    private S3BlobStoreOptions Fake(string prefix) =>
        new() { ServiceUrl = _bucket.Url, Bucket = FakeBucket.Name, Prefix = prefix, AccessKeyId = "test", SecretAccessKey = "test" };

    private static string Setting(string name) =>
        Environment.GetEnvironmentVariable("CP_TEST_S3_" + name) ?? throw new InvalidOperationException($"CP_TEST_S3_{name} is not set.");
}

/// <summary>
/// The few S3 calls the adapter makes, answered as Cloudflare documents them for R2: If-None-Match decided as part of the
/// write (412), and no bodies signed in pieces or with extra checksums (501). It doesn't check signatures.
/// </summary>
internal sealed class FakeBucket : IDisposable
{
    public const string Name = "bucket";
    public const int PageSize = 3;
    private static readonly XNamespace S3 = "http://s3.amazonaws.com/doc/2006-03-01/";
    private readonly HttpListener _listener = new();
    private int _conflicts;

    public FakeBucket()
    {
        using (var probe = new TcpListener(IPAddress.Loopback, 0))
        {
            probe.Start();
            Url = $"http://localhost:{((IPEndPoint)probe.LocalEndpoint).Port}/";
        }
        _listener.Prefixes.Add(Url);
        _listener.Start();
        _ = Task.Run(async () =>
        {
            while (_listener.IsListening)
            {
                try { var context = await _listener.GetContextAsync(); _ = Task.Run(() => Answer(context)); }
                catch (Exception ex) when (ex is HttpListenerException or ObjectDisposedException) { return; }
            }
        });
    }

    public string Url { get; }
    public ConcurrentDictionary<string, byte[]> Objects { get; } = new(StringComparer.Ordinal);
    public int ConflictsLeft { get => _conflicts; set => _conflicts = value; }

    private void Answer(HttpListenerContext context)
    {
        var request = context.Request;
        using var response = context.Response;
        var parts = request.Url!.AbsolutePath.TrimStart('/').Split('/', 2);
        var key = parts.Length > 1 ? Uri.UnescapeDataString(parts[1]) : "";
        if (parts[0] != Name) Error(response, 404, "NoSuchBucket");
        else if (request.HttpMethod == "PUT") Put(request, response, key);
        else if (key.Length == 0) List(request, response);
        else if (request.HttpMethod == "DELETE")
        {
            Objects.TryRemove(key, out _);
            response.StatusCode = 204;
        }
        else if (!Objects.TryGetValue(key, out var bytes)) Error(response, 404, "NoSuchKey");
        else
        {
            response.ContentLength64 = bytes.Length;
            if (request.HttpMethod == "GET") response.OutputStream.Write(bytes);
        }
    }

    private void Put(HttpListenerRequest request, HttpListenerResponse response, string key)
    {
        using var body = new MemoryStream();
        request.InputStream.CopyTo(body);
        var hash = request.Headers["x-amz-content-sha256"] ?? "";
        if (hash.StartsWith("STREAMING", StringComparison.Ordinal) || request.Headers.AllKeys.Any(h => h!.StartsWith("x-amz-checksum", StringComparison.OrdinalIgnoreCase)))
            Error(response, 501, "NotImplemented");
        else if (hash != Convert.ToHexStringLower(SHA256.HashData(body.ToArray()))) Error(response, 400, "XAmzContentSHA256Mismatch");
        else if (request.Headers["If-None-Match"] != "*") Error(response, 400, "WouldOverwrite");
        else if (Interlocked.Decrement(ref _conflicts) >= 0) Error(response, 409, "ConditionalRequestConflict");
        else
        {
            Interlocked.Exchange(ref _conflicts, 0);
            if (!Objects.TryAdd(key, body.ToArray())) Error(response, 412, "PreconditionFailed");
            else response.AddHeader("ETag", "\"1\"");
        }
    }

    private void List(HttpListenerRequest request, HttpListenerResponse response)
    {
        var (prefix, after) = (request.QueryString["prefix"] ?? "", request.QueryString["continuation-token"] ?? "");
        var keys = Objects.Keys.Where(k => k.StartsWith(prefix, StringComparison.Ordinal) && string.CompareOrdinal(k, after) > 0).Order(StringComparer.Ordinal).ToList();
        var page = keys.Take(PageSize).ToList();
        Write(response, new XElement(S3 + "ListBucketResult", new XElement(S3 + "Name", Name), new XElement(S3 + "KeyCount", page.Count),
            new XElement(S3 + "IsTruncated", keys.Count > page.Count ? "true" : "false"),
            keys.Count > page.Count ? new XElement(S3 + "NextContinuationToken", page[^1]) : null,
            page.Select(k => new XElement(S3 + "Contents", new XElement(S3 + "Key", k), new XElement(S3 + "Size", Objects[k].Length)))));
    }

    private static void Error(HttpListenerResponse response, int status, string code)
    {
        response.StatusCode = status;
        Write(response, new XElement("Error", new XElement("Code", code), new XElement("Message", code)));
    }

    private static void Write(HttpListenerResponse response, XElement xml)
    {
        response.ContentType = "application/xml";
        try { using var writer = new StreamWriter(response.OutputStream); writer.Write(xml); }
        catch (Exception ex) when (ex is HttpListenerException or ProtocolViolationException or InvalidOperationException) { }   // a HEAD takes no body
    }

    public void Dispose() => _listener.Close();
}
