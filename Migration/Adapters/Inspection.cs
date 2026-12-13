using NightCrow.Domain;
using System.Security.Cryptography;
using System.Text;

namespace NightCrow.Adapters;

public static class Inspection
{
    private static FileStream Open(string path, params string[] extensions)
    {
        if (!Path.IsPathFullyQualified(path) || !char.IsAsciiLetter(path[0]) || path[1] != ':' ||
           !extensions.Contains(Path.GetExtension(path), StringComparer.OrdinalIgnoreCase) ||
           path.AsSpan(2).Contains(':') || new DriveInfo(path[..1]).DriveType is not (DriveType.Fixed or DriveType.Removable))
            throw new InvalidDataException();
        for (FileSystemInfo? item = new FileInfo(path); item != null; item = item is FileInfo f ? f.Directory : ((DirectoryInfo)item).Parent)
            if ((item.Attributes & FileAttributes.ReparsePoint) != 0) throw new InvalidDataException();
        return new FileStream(path, FileMode.Open, FileAccess.Read, FileShare.ReadWrite | FileShare.Delete);
    }

    private static string Text(string path, int limit, params string[] extensions)
    {
        using var file = Open(path, extensions);
        if (file.Length > limit || file.Length == 0) throw new InvalidDataException();
        var data = new byte[(int)file.Length];
        file.ReadExactly(data);
        var value = new UTF8Encoding(false, true).GetString(data).TrimStart('\ufeff');
        if (value.Contains('\0')) throw new InvalidDataException();
        return value;
    }

    public static Finding[] Log(string path, CancellationToken cancel)
    {
        using var input = new StringReader(Text(path, 16 * 1024 * 1024, ".log", ".txt"));
        return Diagnostics.Log(input, cancel);
    }

    public static Finding[] Rules(string path, Profile profile) =>
        Diagnostics.Rules(profile, Text(path, 65536, ".txt"));

    public static Finding[] Updates(Profile profile, Installed[] library, Func<string, Listing?> find, CancellationToken cancel)
    {
        static string Key(Mod m) => m.WorkshopId + "|" + m.Pak.Replace('\\', '/');
        var lookup = library.ToLookup(x => Key(x.Mod), StringComparer.OrdinalIgnoreCase);
        var result = new List<Finding>();
        int checkedCount = 0, unknown = 0;
        foreach (var mod in profile.Mods.Where(x => !x.Local))
        {
            cancel.ThrowIfCancellationRequested();
            var matches = lookup[Key(mod)].Take(2).ToArray();
            if (matches.Length != 1 || find(mod.WorkshopId) is not { Updated: > 0 } item) { unknown++; continue; }
            try
            {
                using var file = Open(matches[0].FullPath, ".pak");
                var local = new DateTimeOffset(File.GetLastWriteTimeUtc(file.SafeFileHandle));
                var now = DateTimeOffset.UtcNow;
                if (file.Length == 0 || local.Year < 2017 || local > now || item.Updated < 1483228800 || item.Updated > now.ToUnixTimeSeconds()) { unknown++; continue; }
                checkedCount++;
                if (Diagnostics.Newer(item.Updated, local, now))
                    result.Add(new("Zeitvergleich", $"Workshop {mod.WorkshopId} · {mod.Pak}",
                        $"Workshop-Cache {DateTimeOffset.FromUnixTimeSeconds(item.Updated):dd.MM.yyyy HH:mm:ss} · PAK {local:dd.MM.yyyy HH:mm:ss} UTC",
                        "Workshop-Zeit neuer. Kopieren kann Dateizeiten ändern. Kein Versionsnachweis."));
            }
            catch (Exception e) when (Feed.IsFileError(e) || e is ArgumentException) { unknown++; }
        }
        result.Insert(0, new("Bestand", $"{checkedCount} Zeitvergleiche · {unknown} ungeprüft",
            "Ausgewähltes Profil · lokaler Scan und Steam-Metadaten",
            "Ohne verlässliche Referenz bleibt die installierte Version offen."));
        return result.ToArray();
    }

    public static async Task<Finding> Verify(string path, string expected, CancellationToken cancel)
    {
        if (expected.Length != 64 || !expected.All(char.IsAsciiHexDigit)) throw new InvalidDataException();
        using var file = Open(path, ".pak");
        if (file.Length == 0) throw new InvalidDataException();
        var stamp = File.GetLastWriteTimeUtc(file.SafeFileHandle);
        var length = file.Length;
        var hash = Convert.ToHexString(await SHA256.HashDataAsync(file, cancel));
        if (file.Length != length || File.GetLastWriteTimeUtc(file.SafeFileHandle) != stamp) throw new IOException();
        bool same = hash.Equals(expected, StringComparison.OrdinalIgnoreCase);
        return new("SHA-256", same ? "Prüfsumme stimmt überein" : "Abweichende Prüfsumme",
            "Lokale PAK · manuell eingegebene Referenz",
            same ? "Übereinstimmung mit der Referenz. Deren Herkunft separat prüfen." : "Die Abweichung gibt keine Versionsrichtung an.");
    }
}
