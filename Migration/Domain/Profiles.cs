using System.Globalization;

namespace NightCrow.Domain;

public sealed record Mod(string Pak, string WorkshopId = "", bool Local = false)
{
    internal string Key => WorkshopId + "|" + Pak.Replace('\\', '/');
    public static bool IsId(string? id) =>
        ulong.TryParse(id, NumberStyles.None, CultureInfo.InvariantCulture, out var value)
        && value > 0 && value.ToString(CultureInfo.InvariantCulture) == id;

    public void Validate()
    {
        if (WorkshopId == null || (Local ? WorkshopId.Length != 0 : !IsId(WorkshopId)))
            throw new InvalidDataException("Ungültige Mod-Herkunft.");
        if (string.IsNullOrEmpty(Pak) || !Pak.EndsWith(".pak", StringComparison.OrdinalIgnoreCase))
            throw new InvalidDataException("PAK-Dateiname fehlt.");
        foreach (var part in Pak.Split('/', '\\'))
        {
            var device = part.Split('.')[0].TrimEnd().ToUpperInvariant();
            if (part.Length == 0 || part.EndsWith('.') || part.EndsWith(' ') ||
                part.IndexOfAny(Path.GetInvalidFileNameChars()) >= 0 ||
                device is "CON" or "NUL" or "AUX" or "PRN" or "CONIN$" or "CONOUT$" ||
                (device.Length == 4 && (device.StartsWith("COM", StringComparison.Ordinal) ||
                device.StartsWith("LPT", StringComparison.Ordinal)) && "123456789¹²³".Contains(device[3])))
                throw new InvalidDataException("Unsicherer relativer PAK-Pfad.");
        }
    }
}

public sealed record Profile(string Name, Mod[] Mods)
{
    public Profile Move(int from, int to)
    {
        var copy = Mods.ToList();
        var mod = copy[from];
        copy.RemoveAt(from);
        copy.Insert(to, mod);
        return new(Name, copy.ToArray());
    }
}

public sealed record Store(int Version, Profile[] Profiles)
{
    public void Validate()
    {
        if (Version != 1 || Profiles == null) throw new InvalidDataException("Profilformat v1 erforderlich.");
        var names = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
        foreach (var profile in Profiles)
        {
            if (profile == null || string.IsNullOrWhiteSpace(profile.Name) || profile.Name.Contains('\0') ||
                !names.Add(profile.Name.Trim()) || profile.Mods == null)
                throw new InvalidDataException("Ungültiges oder doppeltes Profil.");
            var keys = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
            foreach (var mod in profile.Mods)
            {
                if (mod == null) throw new InvalidDataException("Leerer Eintrag.");
                mod.Validate();
                if (!keys.Add(mod.Key)) throw new InvalidDataException("Doppelter Mod-Eintrag.");
            }
        }
    }
}

public sealed record Installed(Mod Mod, string FullPath);

public static class LoadOrder
{
    // Die Planung hat keine Schreibrechte. Nur der Adapter prüft physische Dateien.
    public static string Plan(Profile profile, IEnumerable<Installed> library)
    {
        new Store(1, [profile]).Validate();
        var index = library.ToLookup(x => x.Mod.Key, StringComparer.OrdinalIgnoreCase);
        var lines = new List<string>();
        var paths = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
        foreach (var mod in profile.Mods)
        {
            var matches = index[mod.Key].Select(x => x.FullPath).Distinct(StringComparer.OrdinalIgnoreCase).ToArray();
            if (matches.Length != 1 || !Path.IsPathFullyQualified(matches[0]) ||
                matches[0].IndexOfAny(['\r', '\n','\0']) >= 0 || !paths.Add(Path.GetFullPath(matches[0])))
                throw new InvalidDataException("PAK fehlt, ist doppelt oder mehrdeutig.");
            lines.Add("*" + matches[0] + "\r\n");
        }
        return string.Concat(lines);
    }
}
