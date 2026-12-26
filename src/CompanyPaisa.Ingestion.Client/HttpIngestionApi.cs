using System.IO.Compression;
using System.Net;
using System.Net.Http.Headers;
using System.Net.Http.Json;
using System.Security.Cryptography;
using System.Text.Json;
using CompanyPaisa.Ingestion;

namespace CompanyPaisa.Ingestion.Client;

/// <summary>The ingestion API over HTTPS. The client's base address is the console's; every request is signed.</summary>
/// <remarks>Throws <see cref="HttpRequestException"/> when the server can't be reached or answers with something other than a refusal.</remarks>
public sealed class HttpIngestionApi(HttpClient http, WorkerCredentials credentials) : IIngestionApi, IServerFiles, IServerLeases
{
    private static readonly JsonSerializerOptions Json = new(JsonSerializerDefaults.Web);
    private static readonly string NoBody = Convert.ToHexStringLower(SHA256.HashData([]));

    public async Task<string> CurrentRevisionAsync(CancellationToken ct = default)
    {
        using var response = await SendAsync(HttpMethod.Get, "/status", null, NoBody, ct);
        await EnsureAsync(response, ct);
        return (await ReadAsync<IngestionStatus>(response, ct)).Revision;
    }

    public async Task<string> DownloadSnapshotAsync(string path, CancellationToken ct = default)
    {
        using var response = await SendAsync(HttpMethod.Get, "/snapshot", null, NoBody, ct);
        await EnsureAsync(response, ct);
        var revision = response.Headers.TryGetValues(IngestionProtocol.RevisionHeader, out var values) ? values.First()
            : throw new HttpRequestException("The snapshot came without its revision.");
        await using var file = File.Create(path);
        await using var zip = new GZipStream(await response.Content.ReadAsStreamAsync(ct), CompressionMode.Decompress);
        await zip.CopyToAsync(file, ct);
        return revision;
    }

    public async Task<BatchResult> SendAsync(Guid batchId, string path, CancellationToken ct = default)
    {
        await using var file = File.OpenRead(path);
        var hash = Convert.ToHexStringLower(await SHA256.HashDataAsync(file, ct));
        file.Position = 0;
        using var body = new StreamContent(file);
        body.Headers.ContentType = new MediaTypeHeaderValue(BatchFormat.ContentType);
        using var response = await SendAsync(HttpMethod.Put, $"/batches/{batchId:D}", body, hash, ct);
        await EnsureAsync(response, ct);
        return await ReadAsync<BatchResult>(response, ct);
    }

    public async Task<BatchResult?> FindAsync(Guid batchId, CancellationToken ct = default)
    {
        using var response = await SendAsync(HttpMethod.Get, $"/batches/{batchId:D}", null, NoBody, ct);
        if (response.StatusCode == HttpStatusCode.NotFound) return null;
        await EnsureAsync(response, ct);
        return await ReadAsync<BatchResult>(response, ct);
    }

    public async Task<IReadOnlyList<StoredFile>> ListFilesAsync(CancellationToken ct = default)
    {
        using var response = await SendAsync(HttpMethod.Get, "/files", null, NoBody, ct);
        await EnsureAsync(response, ct);
        return await ReadAsync<List<StoredFile>>(response, ct);
    }

    public async Task<string> DownloadFileAsync(string name, string path, CancellationToken ct = default)
    {
        using var response = await SendAsync(HttpMethod.Get, "/files/" + name, null, NoBody, ct);
        await EnsureAsync(response, ct);
        var version = response.Headers.TryGetValues(IngestionProtocol.FileVersionHeader, out var values) ? values.First()
            : throw new HttpRequestException($"{name} came without its version.");
        await using var file = File.Create(path);
        await response.Content.CopyToAsync(file, ct);
        file.Position = 0;
        if (Convert.ToHexStringLower(await SHA256.HashDataAsync(file, ct)) != version) throw new IOException($"{name} didn't arrive whole.");
        return version;
    }

    public async Task<StoredFile> SendFileAsync(string name, string path, string? replaces, CancellationToken ct = default)
    {
        await using var file = File.OpenRead(path);
        var hash = Convert.ToHexStringLower(await SHA256.HashDataAsync(file, ct));
        file.Position = 0;
        using var body = new StreamContent(file);
        body.Headers.ContentType = new MediaTypeHeaderValue("application/octet-stream");
        using var response = await SendAsync(HttpMethod.Put, "/files/" + name, body, hash, ct, replaces);
        await EnsureAsync(response, ct);
        return await ReadAsync<StoredFile>(response, ct);
    }

    public async Task<Lease> TakeLeaseAsync(string group, LeaseRequest request, CancellationToken ct = default)
    {
        using var response = await PostAsync("/leases/" + group, request, ct);
        return await ReadAsync<Lease>(response, ct);
    }

    public async Task ReleaseLeaseAsync(string group, LeaseRelease release, CancellationToken ct = default) =>
        (await PostAsync($"/leases/{group}/release", release, ct)).Dispose();

    private async Task<HttpResponseMessage> PostAsync<T>(string call, T value, CancellationToken ct)
    {
        var bytes = JsonSerializer.SerializeToUtf8Bytes(value, Json);
        using var body = new ByteArrayContent(bytes);
        body.Headers.ContentType = new MediaTypeHeaderValue("application/json");
        var response = await SendAsync(HttpMethod.Post, call, body, Convert.ToHexStringLower(SHA256.HashData(bytes)), ct);
        try { await EnsureAsync(response, ct); }
        catch { response.Dispose(); throw; }
        return response;
    }

    private async Task<HttpResponseMessage> SendAsync(HttpMethod method, string call, HttpContent? body, string bodyHash, CancellationToken ct, string? replaces = null)
    {
        var path = IngestionProtocol.Root + call;
        using var request = new HttpRequestMessage(method, path) { Content = body };
        if (body is not null) request.Headers.Add(IngestionProtocol.BodyHashHeader, bodyHash);
        if (replaces is not null) request.Headers.Add(IngestionProtocol.ReplacesHeader, replaces);
        credentials.Sign(request, path, bodyHash);
        return await http.SendAsync(request, HttpCompletionOption.ResponseHeadersRead, ct);
    }

    /// <summary>A refusal with its code becomes a <see cref="BatchRefusedException"/>; anything else that isn't a success, an HTTP error.</summary>
    private static async Task EnsureAsync(HttpResponseMessage response, CancellationToken ct)
    {
        if (response.IsSuccessStatusCode) return;
        string? code = null, detail = null;
        try
        {
            var problem = JsonSerializer.Deserialize<JsonElement>(await response.Content.ReadAsStringAsync(ct), Json);
            code = problem.TryGetProperty("code", out var c) ? c.GetString() : null;
            detail = problem.TryGetProperty("detail", out var d) ? d.GetString() : null;
        }
        catch (Exception ex) when (ex is JsonException or InvalidOperationException) { }   // Cloudflare's own error pages are HTML
        if (Enum.TryParse<RefusalCode>(code, out var refusal)) throw new BatchRefusedException(refusal, detail ?? "The batch was refused.");
        throw new HttpRequestException(response.StatusCode switch
        {
            HttpStatusCode.NotFound => "The ingestion API isn't there: it is switched off, or the address is wrong.",
            HttpStatusCode.Redirect => "Cloudflare Access asked for a sign-in: check this PC's Cloudflare service token.",
            var status => $"The server answered {(int)status}{(detail is null ? "" : $": {detail}")}."
        }, null, response.StatusCode);
    }

    private static async Task<T> ReadAsync<T>(HttpResponseMessage response, CancellationToken ct)
    {
        try { return await response.Content.ReadFromJsonAsync<T>(Json, ct) ?? throw new HttpRequestException("The server's answer was empty."); }
        catch (JsonException ex) { throw new HttpRequestException("The server's answer can't be read.", ex); }
    }
}
