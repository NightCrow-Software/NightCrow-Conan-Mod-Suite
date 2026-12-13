using NightCrow.Domain;
using System.Diagnostics;
using System.Text;

namespace NightCrow.Adapters;

public sealed class WindowsGameProbe : IGameProbe
{
    internal static bool IsGame(string name) =>
        name.Contains("ConanSandbox", StringComparison.OrdinalIgnoreCase) ||
        name.Replace(" ", "").StartsWith("ConanExiles", StringComparison.OrdinalIgnoreCase);
    public GameState Check()
    {
        if (!OperatingSystem.IsWindows()) return GameState.Unknown;
        try
        {
            var processes = Process.GetProcesses();
            try
            {
                if (processes.Length == 0) return GameState.Unknown;
                return processes.Any(p => IsGame(p.ProcessName)) ? GameState.Running : GameState.Stopped;
            }
            finally { foreach (var p in processes) p.Dispose(); }
        }
        catch (Exception) { return GameState.Unknown; }
    }

    public static void StartSteam()
    {
        using var steam = Process.Start(new ProcessStartInfo("steam://run/440900") { UseShellExecute = true });
    }
}

public sealed record GamePlan(Profile Profile, byte[]? Previous, byte[] Next, string[] Paths, bool Restore);
public sealed record Applied(string? Backup, bool Requested, bool LaunchFailed);

public sealed class Game(string gameFolder, string[] workshops, string backups, IGameProbe probe, Action launch)
{
    private static readonly UTF8Encoding Utf8 = new(false, true);
    private readonly string sandbox = Path.Combine(gameFolder, "ConanSandbox");
    private string Mods => Path.Combine(sandbox, "Mods");
    public string Target => Path.Combine(Mods, "modlist.txt");
    private const int Limit = 4 * 1024 * 1024;

    private static void Local(string path)
    {
        if (!Path.IsPathFullyQualified(path) || !char.IsAsciiLetter(path[0]) || path[1] != ':' ||
            new DriveInfo(path[..1]).DriveType is not (DriveType.Fixed or DriveType.Removable))
            throw new InvalidDataException("Lokaler Ordner erforderlich.");
        for (var dir = new DirectoryInfo(path); dir != null; dir = dir.Parent)
            if (dir.LinkTarget != null || (dir.Exists && (dir.Attributes & FileAttributes.ReparsePoint) != 0))
                throw new InvalidDataException("Verknüpfte Ordner sind gesperrt.");
    }

    private Installed[] Scan()
    {
        Local(sandbox);
        var binaries = Path.Combine(sandbox, "Binaries", "Win64");
        var content = Path.Combine(sandbox, "Content");
        if (!Directory.Exists(binaries) && !Directory.Exists(content))
            throw new InvalidDataException("Spielordner mit ConanSandbox erforderlich.");
        Local(Mods);
        var list = new List<Installed>();
        if (Directory.Exists(Mods)) list.AddRange(Library.Scan(Mods, true));
        foreach (var folder in workshops.Distinct(StringComparer.OrdinalIgnoreCase))
        {
            Local(folder);
            if (Path.GetFileName(Path.TrimEndingDirectorySeparator(folder)) != "440900")
                throw new InvalidDataException("Workshop-Ordner 440900 erforderlich.");
            list.AddRange(Library.Scan(folder, false));
        }
        return list.DistinctBy(x => x.FullPath, StringComparer.OrdinalIgnoreCase).ToArray();
    }

    private static byte[] Read(string file)
    {
        Local(Path.GetDirectoryName(file)!);
        if (new FileInfo(file).LinkTarget != null || (File.GetAttributes(file) & FileAttributes.ReparsePoint) != 0)
            throw new InvalidDataException("Verknüpfte Liste gesperrt.");
        return PortableFiles.Read(file, Limit);
    }

    private byte[]? Current()
    {
        if (!Directory.Exists(Mods)) return null;
        try { return Read(Target); }
        catch (FileNotFoundException) { return null; }
    }

    public static Profile Decode(byte[] data, Installed[] library, bool exact)
    {
        var text = Utf8.GetString(data).TrimStart('\ufeff');
        var mods = new List<Mod>();
        foreach (var line in text.Split(new[] { '\r', '\n' }, StringSplitOptions.RemoveEmptyEntries))
        {
            var name = line.Trim();
            if (name.Length == 0) continue;
            if (name.StartsWith('*')) name = name[1..];
            name = name.Replace('\\', '/');
            bool Eq(string a, string b) => a.Equals(b, StringComparison.OrdinalIgnoreCase);
            var results = library.Where(x => Eq(x.FullPath.Replace('\\', '/'), name)).ToArray();
            if (results.Length == 0 && !exact)
            {
                var parts = name.Split('/');
                if (parts.Any(p => p is "" or "." or "..")) throw new InvalidDataException("Ungültiger PAK-Pfad.");
                int marker = Array.LastIndexOf(parts, "440900");
                if (marker >= 0 && marker + 2 < parts.Length) name = string.Join("/", parts.Skip(marker + 1));
                else if (name.Contains("/ConanSandbox/Mods/", StringComparison.OrdinalIgnoreCase))
                    name = name[(name.LastIndexOf("/ConanSandbox/Mods/", StringComparison.OrdinalIgnoreCase) + "/ConanSandbox/Mods/".Length)..];
                results = library.Where(x => Eq(x.Mod.Local ? x.Mod.Pak : x.Mod.WorkshopId + "/" + x.Mod.Pak.Replace('\\', '/'), name) ||
                    (!name.Contains('/') && Eq(Path.GetFileName(x.Mod.Pak), name))).ToArray();
            }
            if (results.Length != 1) throw new InvalidDataException($"Eintrag {mods.Count + 1} fehlt oder ist mehrdeutig.");
            mods.Add(results[0].Mod);
        }
        if (data.Length > 0 && mods.Count == 0) throw new InvalidDataException("Leere oder ungültige Textliste.");
        var profile = new Profile("Import", mods.ToArray());
        new Store(1, [profile]).Validate();
        return profile;
    }

    public Profile Import(string? file)
    {
        if (file != null && !Path.GetExtension(file).Equals(".txt", StringComparison.OrdinalIgnoreCase))
            throw new InvalidDataException("Bitte TXT-Datei wählen.");
        return Decode(Read(file ?? Target), Scan(), false);
    }

    private byte[] Plan(Profile profile) => Utf8.GetBytes(LoadOrder.Plan(profile, Scan()));

    public GamePlan Preview(Profile profile, string? restore = null)
    {
        byte[] bytes;
        if (restore != null)
        {
            if (!string.Equals(Path.GetFullPath(backups), Path.GetDirectoryName(Path.GetFullPath(restore)), StringComparison.OrdinalIgnoreCase)
                || !Path.GetFileName(restore).StartsWith("modlist-", StringComparison.OrdinalIgnoreCase))
                throw new InvalidDataException("Nur eine eigene Sicherung wählen.");
            bytes = Read(restore);
            profile = Decode(bytes, Scan(), true) with { Name = "Sicherung" };
            if (!Normalized(bytes).SequenceEqual(Plan(profile))) throw new InvalidDataException("Sicherung weicht vom aktuellen Pfadformat ab. Als TXT importieren und prüfen.");
        }
        else bytes = Plan(profile);
        if (bytes.Length > Limit) throw new InvalidDataException("Modliste zu groß.");
        return new(profile, Current(), bytes, Utf8.GetString(Normalized(bytes)).Split("\r\n", StringSplitOptions.RemoveEmptyEntries), restore != null);
    }

    private static byte[] Normalized(byte[] bytes)
    {
        if (bytes.Length == 0) return [];
        var text = Utf8.GetString(bytes).TrimStart('\ufeff').ReplaceLineEndings("\r\n");
        return Utf8.GetBytes(text.EndsWith("\r\n", StringComparison.Ordinal) ? text : text + "\r\n");
    }

    private void Recheck(GamePlan plan)
    {
        if (!Plan(plan.Profile).SequenceEqual(Normalized(plan.Next))) throw new InvalidDataException("Bibliothek seit Vorschau geändert.");
        var current = Current();
        if ((current == null) != (plan.Previous == null) || current != null && !current.SequenceEqual(plan.Previous!))
            throw new IOException("Liste seit Vorschau geändert.");
    }

    public Applied Apply(GamePlan plan, bool play, bool vanillaConfirmed)
    {
        if (plan.Profile.Mods.Length == 0 && !vanillaConfirmed) throw new InvalidOperationException("Vanilla bestätigen.");
        if (probe.Check() != GameState.Stopped) throw new InvalidOperationException("Spiel läuft oder Status unklar.");
        Recheck(plan);
        if (probe.Check() != GameState.Stopped) throw new InvalidOperationException("Spielstatus geändert.");
        Local(backups);
        Directory.CreateDirectory(backups);
        Local(backups);
        using var gate = new FileStream(Path.Combine(sandbox, ".nightcrow-apply.lock"), FileMode.CreateNew,
            FileAccess.Write, FileShare.None, 1, FileOptions.DeleteOnClose);
        Directory.CreateDirectory(Mods);
        var backup = new Replacement(probe).ReplaceList(Mods, backups, plan.Next, () => Recheck(plan));
        try
        {
            if (!Read(Target).SequenceEqual(plan.Next)) throw new IOException();
        }
        catch (Exception ex) when (Feed.IsFileError(ex))
        {
            throw new InvalidDataException("Liste wurde geschrieben. Nachprüfung fehlgeschlagen. Vor Spielstart Liste und Sicherung prüfen.", ex);
        }
        if (!play) return new(backup, false, false);
        try
        {
            if (!Plan(plan.Profile).SequenceEqual(Normalized(plan.Next)) || !Read(Target).SequenceEqual(plan.Next) || probe.Check() != GameState.Stopped)
                return new(backup, true, true);
            launch();
            return new(backup, true, false);
        }
        catch (Exception) { return new(backup, true, true); }
    }
}
