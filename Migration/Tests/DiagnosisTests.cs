using NightCrow.Domain;
using NightCrow.Adapters;
using System.Security.Cryptography;

internal static class DiagnosisTests
{
    internal static async Task Run(string root)
    {
        static void Check(bool success) { if (!success) throw new Exception("F06-Test fehlgeschlagen"); }
        var path = Path.Combine(root, "fixture.log");
        var data = "PrivateMarker\nFailed to mount PrivateMarker\nFailed to load PrivateMarker\nversion mismatch PrivateMarker"u8.ToArray();
        File.WriteAllBytes(path, data);
        var findings = Inspection.Log(path, default);
        Check(findings.Length == 2 && findings[0].Summary.Contains("2 Treffer") && findings[0].Evidence.Contains("Zeile 2"));
        Check(findings.All(x => !x.ToString().Contains("PrivateMarker")) && data.SequenceEqual(File.ReadAllBytes(path)));
        try { Inspection.Log(path, new CancellationToken(true)); Check(false); } catch (OperationCanceledException) { }
        File.WriteAllBytes(path, [0xff, 0xff]);
        try { Inspection.Log(path, default); Check(false); } catch (ArgumentException) { }
        using (var large = File.Create(path)) large.SetLength(16 * 1024 * 1024 + 1);
        try { Inspection.Log(path, default); Check(false); } catch (InvalidDataException) { }
        var profile = new Profile("Test", [new("A.pak", "10"), new("B.pak", "11")]);
        var ruleFile = Path.Combine(root, "rules.txt");
        File.WriteAllText(ruleFile, "braucht|10|12|Test\nkonflikt|10|11|Test\nbraucht|10|11|Test\nkonflikt|11|12|Test");
        var rules = Inspection.Rules(ruleFile, profile);
        Check(rules.Length == 2 && rules[0].Kind == "Abhängigkeit" && rules[1].Kind == "Konflikt");
        foreach (var invalid in new[] { "", "braucht|10|10|Test", "konflikt|10|11|", "braucht|10|11|../A", "aktion|10|11|Test" })
        {
            try { Diagnostics.Rules(profile, invalid); Check(false); } catch (InvalidDataException) { }
        }
        var pak = Path.Combine(root, "fixture.pak");
        File.WriteAllBytes(pak, data);
        var digest = Convert.ToHexString(SHA256.HashData(data));
        Check((await Inspection.Verify(pak, digest.ToLowerInvariant(), default)).Summary.Contains("stimmt überein"));
        Check((await Inspection.Verify(pak, new string('0', 64), default)).Summary.Contains("Abweichende"));
        Check(File.ReadAllBytes(pak).SequenceEqual(data));
        var old = DateTimeOffset.UtcNow.AddDays(-10);
        File.SetLastWriteTimeUtc(pak, old.UtcDateTime);
        Installed[] files = [new(profile.Mods[0], pak)];
        Listing Find(string id) => new(id, "Test", null, old.AddDays(1).ToUnixTimeSeconds());
        Check(Inspection.Updates(profile, files, Find, default).Length == 2);
        Check(Inspection.Updates(profile, [.. files, .. files], Find, default).Length == 1);
        Check(Inspection.Updates(profile, files, _ => null, default).Length == 1);
        Check(!Diagnostics.Newer(old.ToUnixTimeSeconds(), old, DateTimeOffset.UtcNow));
        Check(!Diagnostics.Newer(long.MaxValue, old, DateTimeOffset.UtcNow));
        Console.WriteLine("F06 Logschutz, Regeln, Zeitvergleich und SHA-256 bestanden.");
    }
}
