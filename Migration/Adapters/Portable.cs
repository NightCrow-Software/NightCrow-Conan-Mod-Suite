using System.Text.Json;
using System.Text.Json.Serialization;
using NightCrow.Domain;

namespace NightCrow.Adapters;

public sealed record Imported(Store Data, ReadOnlyMemory<byte> Original);

public static class Portable
{
    private static readonly JsonSerializerOptions Options = new()
    {
        PropertyNamingPolicy = JsonNamingPolicy.SnakeCaseLower,
        PropertyNameCaseInsensitive = true,
        UnmappedMemberHandling = JsonUnmappedMemberHandling.Disallow,
        AllowDuplicateProperties = false,
        MaxDepth = 16
    };

    private static void Check(JsonElement node)
    {
        if (node.ValueKind == JsonValueKind.Null) throw new InvalidDataException("Unerwartetes null.");
        if (node.ValueKind == JsonValueKind.Array)
            foreach (var item in node.EnumerateArray()) Check(item);
        if (node.ValueKind != JsonValueKind.Object) return;
        var seen = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
        foreach (var field in node.EnumerateObject())
        {
            if (!seen.Add(field.Name)) throw new InvalidDataException("Doppeltes Feld.");
            Check(field.Value);
        }
    }

    public static Imported Read(byte[] data)
    {
        ReadOnlyMemory<byte> json = data;
        if (json.Span.StartsWith(System.Text.Encoding.UTF8.Preamble)) json = json[3..];
        using var doc = JsonDocument.Parse(json, new JsonDocumentOptions { MaxDepth = 16 });
        var root = doc.RootElement;
        if (root.ValueKind != JsonValueKind.Object)
            throw new InvalidDataException("Bitte die vollständige Profiles.json aus dem Go-Manager wählen.");
        bool Has(string key) => root.EnumerateObject().Any(p => p.Name.Equals(key, StringComparison.OrdinalIgnoreCase));
        if (Has("runtimeOptions") || (Has("runtimeTarget") && Has("targets")))
            throw new InvalidDataException("Das ist eine .NET-Programmdatei. Bitte Profiles.json neben der Go-EXE wählen.");
        if (Has("last_profile"))
            throw new InvalidDataException("Diese Datei enthält Einstellungen. Die Modlisten stehen in Profiles.json.");
        if (!Has("profiles") && Has("name") && Has("mods"))
            throw new InvalidDataException("Einzelprofil erkannt. Bitte die vollständige Profiles.json aus dem Go-Manager wählen.");
        if (!Has("version") || !Has("profiles"))
            throw new InvalidDataException("Die Felder version und profiles fehlen oder sind unvollständig. Bitte Profiles.json wählen.");
        var version = root.EnumerateObject().First(p => p.Name.Equals("version", StringComparison.OrdinalIgnoreCase)).Value;
        if (version.ValueKind != JsonValueKind.Number || !version.TryGetInt32(out int v) || v != 1)
            throw new InvalidDataException("Unterstützt wird nur Version 1 der Profiles.json.");
        Check(doc.RootElement);
        var store = doc.RootElement.Deserialize<Store>(Options) ?? throw new InvalidDataException();
        store.Validate();
        return new(store, data.ToArray());
    }

    public static byte[] Encode(Store store)
    {
        store.Validate();
        return JsonSerializer.SerializeToUtf8Bytes(store, Options);
    }

    public static async Task<Imported> OpenAsync(string path)
    {
        await using var input = new FileStream(path, FileMode.Open, FileAccess.Read, FileShare.Read,
            8192, FileOptions.Asynchronous | FileOptions.SequentialScan);
        if (input.Length > 16 * 1024 * 1024) throw new InvalidDataException("Profil größer als 16 MiB.");
        var buffer = new byte[(int)input.Length];
        await input.ReadExactlyAsync(buffer);
        return Read(buffer);
    }
}

public static class Library
{
    public static IEnumerable<Installed> Scan(string root, bool local)
    {
        root = Path.GetFullPath(root);
        for (var dir = new DirectoryInfo(root); dir != null; dir = dir.Parent)
            if ((dir.Attributes & FileAttributes.ReparsePoint) != 0)
                throw new InvalidDataException("Verknüpfte Bibliothek nicht zulässig.");
        var options = new EnumerationOptions
        {
            RecurseSubdirectories = true, IgnoreInaccessible = false,
            AttributesToSkip = FileAttributes.ReparsePoint
        };
        foreach (var file in Directory.EnumerateFiles(root, "*.pak", options))
        {
            var rel = Path.GetRelativePath(root, file).Replace('\\', '/');
            var slash = rel.IndexOf('/');
            if (!local && (slash <= 0 || !Mod.IsId(rel[..slash]))) continue;
            var mod = local ? new Mod(rel, Local:true) : new Mod(rel[(slash+1)..],rel[..slash]);
            mod.Validate();
            using (var stream = File.OpenRead(file))
                if (stream.Length == 0) throw new InvalidDataException("Leere PAK.");
            yield return new Installed(mod, file);
        }
    }
}

public static class Workshop
{
    public static IReadOnlyDictionary<string,string> Titles(byte[] response, IEnumerable<string> requested)
    {
        var allowed = requested.Where(Mod.IsId).ToHashSet();
        using var json = JsonDocument.Parse(response);
        var titles = new Dictionary<string,string>();
        foreach (var item in json.RootElement.GetProperty("response").GetProperty("publishedfiledetails").EnumerateArray())
        {
            if (!item.TryGetProperty("publishedfileid",out var field) || field.GetString() is not string id ||
                !allowed.Contains(id) || !item.TryGetProperty("result",out var result) || result.GetInt32()!=1 ||
                !item.TryGetProperty("consumer_app_id",out var app) || app.GetInt32()!=440900 ||
                !item.TryGetProperty("title",out var title) || string.IsNullOrWhiteSpace(title.GetString())) continue;
            titles[id] = title.GetString()!;
        }
        return titles;
    }
}
