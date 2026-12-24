using System.IO.Compression;
using System.Text;
using System.Text.Json;

namespace CompanyPaisa.Ingestion;

/// <summary>
/// A batch as bytes: gzip-compressed JSON lines. The header, then one array per change, then a line with the number of
/// changes, so a batch cut short is never taken for a whole one.
/// <code>
/// {"format":1,"schemaVersion":6,"baseRevision":"12-ab34cd56","job":"daily-sec-feed",…}
/// ["put","people",["tim-cook-1214156","sec","Tim Cook","1214156"]]
/// ["delete","worker_pay",["sec","AAPL",2015]]
/// ["set","job_salaries",["h1b","AAPL"],[["AAPL","Engineer",…],…]]
/// {"changes":3}
/// </code>
/// </summary>
public static class BatchFormat
{
    public const int Version = 1;
    public const string ContentType = "application/x-ndjson+gzip";

    private static readonly JsonSerializerOptions Json = new(JsonSerializerDefaults.Web);

    /// <summary>Writes the batch and returns how many changes it holds.</summary>
    public static int Write(Stream output, BatchHeader header, IEnumerable<Change> changes)
    {
        using var zip = new GZipStream(output, CompressionLevel.Optimal, leaveOpen: true);
        zip.Write(JsonSerializer.SerializeToUtf8Bytes(header, Json));
        zip.WriteByte((byte)'\n');
        var count = 0;
        foreach (var change in changes)
        {
            object line = change switch
            {
                PutRow p => new object[] { "put", p.Table, p.Values },
                DeleteRow d => new object[] { "delete", d.Table, d.Key },
                ReplaceSet s => new object[] { "set", s.Table, s.Key, s.Rows },
                _ => throw new InvalidOperationException($"Unknown change {change.GetType().Name}.")
            };
            zip.Write(JsonSerializer.SerializeToUtf8Bytes(line, Json));
            zip.WriteByte((byte)'\n');
            count++;
        }
        zip.Write(Encoding.UTF8.GetBytes($"{{\"changes\":{count}}}\n"));
        return count;
    }

    /// <summary>
    /// Reads the header now and the changes as they are asked for. Everything unexpected is refused as
    /// <see cref="RefusalCode.Malformed"/>; a missing last line only shows once every change has been read.
    /// </summary>
    /// <param name="maxBytes">The most the batch may unpack to; a small file can unpack to an enormous one.</param>
    public static (BatchHeader Header, IEnumerable<Change> Changes) Read(Stream input, long maxBytes)
    {
        var reader = new StreamReader(new LimitedStream(new GZipStream(input, CompressionMode.Decompress), maxBytes),
            new UTF8Encoding(false, throwOnInvalidBytes: true));
        var header = Guard(() => JsonSerializer.Deserialize<BatchHeader>(reader.ReadLine() ?? "", Json));
        if (header is null || header.Format != Version)
            throw new BatchRefusedException(RefusalCode.Malformed, $"Batch format {header?.Format}; this version reads format {Version}.");
        if (string.IsNullOrWhiteSpace(header.BaseRevision) || string.IsNullOrWhiteSpace(header.Job) || header.Columns is null)
            throw new BatchRefusedException(RefusalCode.Malformed, "The header needs baseRevision, job and columns.");
        return (header, Changes(reader));
    }

    private static IEnumerable<Change> Changes(StreamReader reader)
    {
        var count = 0;
        while (true)
        {
            var line = Guard(reader.ReadLine) ?? throw new BatchRefusedException(RefusalCode.Malformed, "The batch is cut short: its last line is missing.");
            var (change, declared) = Guard(() => Parse(line));
            if (change is null)
            {
                if (declared != count) throw new BatchRefusedException(RefusalCode.Malformed, $"The batch says {declared} changes but holds {count}.");
                if (Guard(reader.ReadLine) is not null) throw new BatchRefusedException(RefusalCode.Malformed, "The batch goes on after its last line.");
                yield break;
            }
            count++;
            yield return change;
        }
    }

    private static (Change? Change, int Declared) Parse(string line)
    {
        using var doc = JsonDocument.Parse(line);
        var root = doc.RootElement;
        if (root.ValueKind == JsonValueKind.Object) return (null, root.GetProperty("changes").GetInt32());
        var kind = root[0].GetString();
        var table = root[1].GetString() ?? "";
        var expected = kind == "set" ? 4 : 3;
        if (root.GetArrayLength() != expected) throw new FormatException($"A {kind} line has {expected} parts.");
        return (kind switch
        {
            "put" => new PutRow(table, Values(root[2])),
            "delete" => new DeleteRow(table, Values(root[2])),
            "set" => new ReplaceSet(table, Values(root[2]), root[3].EnumerateArray().Select(Values).ToList()),
            _ => throw new FormatException($"Unknown change '{kind}'.")
        }, 0);
    }

    private static object?[] Values(JsonElement array) => array.EnumerateArray().Select(v => v.ValueKind switch
    {
        JsonValueKind.Null => null,
        JsonValueKind.String => v.GetString(),
        JsonValueKind.Number => v.TryGetInt64(out var whole) ? whole : (object)v.GetDouble(),
        _ => throw new FormatException($"A value can't be {v.ValueKind}.")
    }).ToArray();

    /// <summary>Broken compression, text or JSON is the sender's mistake, not a fault here.</summary>
    private static T Guard<T>(Func<T> read)
    {
        try { return read(); }
        catch (Exception ex) when (ex is JsonException or FormatException or InvalidDataException or InvalidOperationException
                                       or KeyNotFoundException or IndexOutOfRangeException or DecoderFallbackException)
        {
            throw new BatchRefusedException(RefusalCode.Malformed, $"The batch can't be read: {ex.Message}", ex);
        }
    }

    /// <summary>Stops reading once more than the allowed bytes have come through.</summary>
    private sealed class LimitedStream(Stream inner, long max) : Stream
    {
        private long _read;

        public override int Read(byte[] buffer, int offset, int count) => Count(inner.Read(buffer, offset, count));
        public override int Read(Span<byte> buffer) => Count(inner.Read(buffer));

        private int Count(int n) => (_read += n) <= max ? n
            : throw new BatchRefusedException(RefusalCode.TooLarge, $"The batch unpacks to more than {max / (1024 * 1024)} MB.");

        public override bool CanRead => true;
        public override bool CanSeek => false;
        public override bool CanWrite => false;
        public override long Length => throw new NotSupportedException();
        public override long Position { get => _read; set => throw new NotSupportedException(); }
        public override void Flush() { }
        public override long Seek(long offset, SeekOrigin origin) => throw new NotSupportedException();
        public override void SetLength(long value) => throw new NotSupportedException();
        public override void Write(byte[] buffer, int offset, int count) => throw new NotSupportedException();
        protected override void Dispose(bool disposing) { if (disposing) inner.Dispose(); base.Dispose(disposing); }
    }
}
