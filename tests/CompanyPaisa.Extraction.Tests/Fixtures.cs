using System.IO.Compression;
using System.Text;

namespace CompanyPaisa.Extraction.Tests;

/// <summary>Real files from the archive, kept in Fixtures (large ones gzipped, as the archive keeps them).</summary>
public static class Fixtures
{
    public static byte[] Bytes(string name)
    {
        var path = Path.Combine(AppContext.BaseDirectory, "Fixtures", name);
        if (File.Exists(path)) return File.ReadAllBytes(path);
        using var gz = new GZipStream(File.OpenRead(path + ".gz"), CompressionMode.Decompress);
        using var output = new MemoryStream();
        gz.CopyTo(output);
        return output.ToArray();
    }

    public static string Text(string name) => Encoding.UTF8.GetString(Bytes(name));
}
