using NightCrow.Domain;
using NightCrow.Adapters;
internal static class ExchangeTests
{
    internal static void Run(string root)
    {
        static void Check(bool success) { if (!success) throw new Exception("F04-Test fehlgeschlagen"); }
        var a = new Mod("Set/A.pak", "10");
        var b = new Mod("B.pak", "10");
        var c = new Mod("C.pak", "", true);
        var d = new Mod("D.pak", "11");
        var before = new Profile("Alt", [a, b, c]);
        var after = new Profile("Neu", [b, a with { Pak = @"set\a.PAK" }, d]);
        Installed[] files = [new(a, "a"), new(b, "b")];
        var diff = Comparison.Between(before, after, files, true);
        Check(diff.Select(x => x.Change).SequenceEqual(new[] { "Verschoben", "Verschoben", "Hinzugefügt", "Entfernt" }));
        Check(diff[2].State == "Fehlt" && diff[0].Before == "2" && diff[0].After == "1");
        Check(Comparison.Between(before, after, [], false).All(x => x.State == "Ungeprüft"));
        var collection = Comparison.Collection("10, 11", files, true);
        Check(collection.Length == 3 && collection[2].State == "Fehlt");
        try { Comparison.Collection("10, 10", files, true); Check(false); } catch (InvalidDataException) { }
        Check(Exchange.Import("""{"name":"Test","mods":[{"pak":"A.pak","local":true}]}"""u8.ToArray()).Profiles[0].Mods[0].Local);
        try { Exchange.Import("""{"name":"Test","mods":[{"pak":"../A.pak","local":true}]}"""u8.ToArray()); Check(false); } catch (InvalidDataException) { }
        var data = Exchange.Import(File.ReadAllBytes(Path.Combine(root, "go-v1.json")));
        var target = Path.Combine(root, "f04.json");
        Exchange.Export(target, data);
        var bytes = File.ReadAllBytes(target);
        try { Exchange.Export(target, new Store(1, [after])); Check(false); } catch (IOException) { }
        Check(File.ReadAllBytes(target).SequenceEqual(bytes));
        var snapshot = File.ReadAllBytes(Path.Combine(root, "go-v1.json"));
        var backup = Path.Combine(root, "backup.json");
        Exchange.Backup(backup, snapshot);
        Check(snapshot.SequenceEqual(File.ReadAllBytes(backup)));
        Console.WriteLine("F04 Vergleich, Sammlung, Import und Überschreibschutz bestanden.");
    }
}
