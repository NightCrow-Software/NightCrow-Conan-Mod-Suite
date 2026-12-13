using System.Text.Json;
using NightCrow.Domain;

namespace NightCrow.Adapters;

public static class Exchange
{
    private const int Limit = 16 * 1024 * 1024;
    public static Store Import(byte[] data)
    {
        if (data.Length > Limit) throw new InvalidDataException("Maximal 16 MiB.");
        ReadOnlyMemory<byte> body = data;
        if (body.Span.StartsWith(System.Text.Encoding.UTF8.Preamble)) body = body[3..];
        using var doc = JsonDocument.Parse(body, new JsonDocumentOptions { MaxDepth = 16 });
        if (doc.RootElement.ValueKind == JsonValueKind.Object &&
           doc.RootElement.EnumerateObject().Any(x => x.Name.Equals("mods", StringComparison.OrdinalIgnoreCase)))
        {
            // Struktur aus dem Parser übernehmen, damit kein zweites JSON-Dokument eingeschleust werden kann.
            data = JsonSerializer.SerializeToUtf8Bytes(new { version = 1, profiles = new[] { doc.RootElement } });
        }
        return Portable.Read(data).Data;
    }

    public static void Export(string path, Store store) => WriteNew(path, Portable.Encode(store));

    public static void Backup(string path, ReadOnlyMemory<byte> source)
    {
        if (source.Length > Limit) throw new InvalidDataException();
        var copy = source.ToArray();
        Portable.Read(copy);
        WriteNew(path, copy);
    }

    private static void WriteNew(string path, byte[] bytes)
    {
        if (!Path.IsPathFullyQualified(path) || !Path.GetExtension(path).Equals(".json", StringComparison.OrdinalIgnoreCase)
            || Path.GetFileName(path).IndexOfAny(Path.GetInvalidFileNameChars()) >= 0)
            throw new InvalidDataException("Neue JSON-Datei wählen.");
        if (bytes.Length > Limit) throw new InvalidDataException("Export größer als 16 MiB.");
        var directory = Path.GetDirectoryName(path)!;
        var temp = Path.Combine(directory, ".nc-" + Guid.NewGuid().ToString("N") + ".tmp");
        using (var stream = new FileStream(temp, FileMode.CreateNew, FileAccess.Write, FileShare.None))
        {
            try { stream.Write(bytes); stream.Flush(true); }
            catch { stream.Dispose(); File.Delete(temp); throw; }
        }
        try
        {
            var check = PortableFiles.Read(temp, Limit);
            if (!check.SequenceEqual(bytes))
                throw new InvalidDataException("Rückleseprüfung fehlgeschlagen.");
            Portable.Read(check);
            File.Move(temp, path, false);
        }
        finally { File.Delete(temp); }
    }
}
