using System.IO;
using Microsoft.Win32;
using NightCrow.Adapters;
using NightCrow.Domain;
using System.Text.RegularExpressions;

namespace NightCrow.Launcher;

internal sealed record ScanResult(Installed[] Items, int Roots, int Errors)
{
    internal string[] Games { get; init; } = [];
    internal string[] Workshops { get; init; } = [];
}
internal static class Discovery
{
    internal static string GameFolder(string root)
    {
        string folder = "Conan Exiles";
        var manifest = Path.Combine(root, "steamapps", "appmanifest_440900.acf");
        if (File.Exists(manifest))
        {
            var text = System.Text.Encoding.UTF8.GetString(PortableFiles.Read(manifest, 2 * 1024 * 1024));
            var name = Regex.Match(text, @"""installdir""\s*""([^""]+)""", RegexOptions.IgnoreCase, TimeSpan.FromSeconds(1)).Groups[1].Value;
            if (name.Length > 0 && name == name.Trim() && !name.EndsWith('.') && name.IndexOfAny(Path.GetInvalidFileNameChars()) < 0)
                folder = name;
        }
        return Path.GetFullPath(Path.Combine(root, "steamapps", "common", folder));
    }

    internal static ScanResult Scan(string? manual)
    {
        var roots = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
        int errors = 0, scanned = 0;
        var found = new List<Installed>();
        var games = new List<string>();
        var workshops = new List<string>();
        void Add(string? path)
        {
            if (string.IsNullOrEmpty(path) || !Path.IsPathFullyQualified(path) || path.StartsWith(@"\\") ||
                path.Contains("..") || !char.IsAsciiLetter(path[0]) || path[1] != ':') return;
            var drive = new DriveInfo(path[..1]);
            if (drive.DriveType is DriveType.Fixed or DriveType.Removable) roots.Add(Path.TrimEndingDirectorySeparator(Path.GetFullPath(path)));
        }
        if (manual != null) Add(manual);
        else
        {
            var steam = new List<string?>{
                Registry.GetValue(@"HKEY_CURRENT_USER\Software\Valve\Steam","SteamPath",null) as string,
                Registry.GetValue(@"HKEY_LOCAL_MACHINE\SOFTWARE\WOW6432Node\Valve\Steam","InstallPath",null) as string,
                Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.ProgramFilesX86),"Steam")};
            foreach (var dir in steam) Add(dir);
            foreach (var dir in roots.ToArray())
            {
                var file = Path.Combine(dir, "steamapps", "libraryfolders.vdf");
                if (!File.Exists(file)) continue;
                try
                {
                    var config = System.Text.Encoding.UTF8.GetString(PortableFiles.Read(file, 2 * 1024 * 1024));
                    foreach (Match match in Regex.Matches(config, "\"path\"\\s*\"([^\"]+)\"", RegexOptions.IgnoreCase, TimeSpan.FromSeconds(1)))
                        Add(match.Groups[1].Value.Replace(@"\\", @"\"));
                }
                catch (Exception e) when (Feed.IsFileError(e) || e is ArgumentException or RegexMatchTimeoutException) { errors++; }
            }
        }
        void Read(string path, bool local)
        {
            if (!Directory.Exists(path)) return;
            if (!local) workshops.Add(path);
            try { var mods = Library.Scan(path, local).ToArray(); found.AddRange(mods); scanned++; }
            catch (Exception e) when (Feed.IsFileError(e) || e is ArgumentException) { errors++; }
        }
        foreach (var root in roots)
        {
            if (manual != null) Read(root, Path.GetFileName(root).Equals("Mods", StringComparison.OrdinalIgnoreCase));
            else
            {
                Read(Path.Combine(root, "steamapps/workshop/content/440900"), false);
                string game;
                try { game = GameFolder(root); }
                catch (Exception e) when (Feed.IsFileError(e) || e is ArgumentException or RegexMatchTimeoutException) { errors++; continue; }
                if (Directory.Exists(Path.Combine(game, "ConanSandbox"))) games.Add(game);
                Read(Path.Combine(game, "ConanSandbox", "Mods"), true);
            }
        }
        return new(found.DistinctBy(x => x.FullPath, StringComparer.OrdinalIgnoreCase).ToArray(), scanned, errors) { Games = games.ToArray(), Workshops = workshops.ToArray() };
    }
}
