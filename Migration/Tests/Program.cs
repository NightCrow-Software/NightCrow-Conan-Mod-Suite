using NightCrow.Domain;
using NightCrow.Adapters;
using System.Text;
using System.Text.Json;

static void Require(bool value, string what)
{
    if (!value) throw new Exception(what);
}
var root = Directory.CreateTempSubdirectory("nc-fixture-");
try
{
    foreach (var (json, hint) in new[] {
        ("{\"runtimeOptions\":{}}", "Programmdatei"),
        ("{\"runtimeTarget\":{},\"targets\":{}}", "Programmdatei"),
        ("{\"last_profile\":\"Test\"}", "Einstellungen"),
        ("{\"version\":2,\"profiles\":[]}", "Version"),
        ("{\"name\":\"Test\",\"mods\":[]}", "Einzelprofil"),
        ("[]", "Profiles.json")
    })
    {
        try { Portable.Read(Encoding.UTF8.GetBytes(json)); throw new Exception("Falsche Datei akzeptiert"); }
        catch (Exception ex) when (ex is JsonException or InvalidDataException)
        { Require(ex.Message.Contains(hint), "Hinweis fehlt: "+hint); }
    }
    var bom = Encoding.UTF8.GetPreamble().Concat(Encoding.UTF8.GetBytes("{\"version\":1,\"profiles\":[]}")).ToArray();
    Require(Portable.Read(bom).Original.Span.SequenceEqual(bom),"BOM muss erhalten bleiben");
    var wk = Path.Combine(root.FullName, "steamapps/workshop/content/440900");
    var local = Path.Combine(root.FullName, "steamapps/common/Conan Exiles/ConanSandbox/Mods");
    Directory.CreateDirectory(local);
    foreach (var pak in new[]{"123456/First.pak","123456/Zwei.pak","987654/Second.pak"})
    {
        var p = Path.Combine(wk,pak);
        Directory.CreateDirectory(Path.GetDirectoryName(p)!);
        File.WriteAllText(p,"test");
    }
    File.WriteAllText(Path.Combine(local,"Ö.pak"),"test");
    var library = Library.Scan(wk,false).Concat(Library.Scan(local,true)).ToArray();
    Require(library.Length == 4,"Scan");
    var doc = File.ReadAllBytes(Path.Combine(args[0],"cases.json"));
    var results = new List<string>();
    var roundtrips = new List<JsonElement>();
    foreach (var entry in JsonDocument.Parse(doc).RootElement.EnumerateArray())
    {
        Imported imported;
        var bytes = Encoding.UTF8.GetBytes(entry.GetRawText());
        try { imported = Portable.Read(bytes); }
        catch (Exception e) when (e is InvalidDataException or JsonException)
        { results.Add("invalid"); roundtrips.Add(JsonSerializer.SerializeToElement<object?>(null)); continue; }
        Require(imported.Original.Span.SequenceEqual(bytes),"Originalbytes");
        var encoded = Portable.Encode(imported.Data);
        roundtrips.Add(JsonSerializer.Deserialize<JsonElement>(encoded));
        var round = Portable.Read(encoded).Data;
        Require(Portable.Encode(round).SequenceEqual(encoded),"Profil-Roundtrip");
        if (round.Profiles.Length == 0) { results.Add("empty"); continue; }
        var first = round.Profiles[0];
        var moved = first.Mods.Length > 1 ? first.Move(0,first.Mods.Length-1) : first;
        try
        {
            var text = LoadOrder.Plan(moved,library);
            results.Add(text.Replace(root.FullName,"$ROOT").Replace('\\','/'));
        }
        catch (InvalidDataException) { results.Add("blocked"); }
    }
    var expected = JsonSerializer.Deserialize<string[]>(File.ReadAllBytes(Path.Combine(args[0],"go.json")))!;
    Require(expected.Length == results.Count,"Fallzahl");
    for (int i=0;i<results.Count;i++) Require(expected[i]==results[i], $"Abweichung Fall {i}: Go {expected[i]} / .NET {results[i]}");
    Require(results.Count(x=>x=="invalid")>=5 && results.Any(x=>x=="blocked") && results.Any(x=>x.Contains("Ö.pak")), "Abdeckung");
    var dup = library[0] with {FullPath=Path.Combine(root.FullName,"other.pak")};
    try { LoadOrder.Plan(new("Test",[dup.Mod]),library.Append(dup)); throw new Exception("Doppelte Quelle"); }
    catch (InvalidDataException) {}
    var workshop = Workshop.Titles("""{"response":{"publishedfiledetails":[{"publishedfileid":"7","consumer_app_id":440900,"title":"Test","result":1},{"publishedfileid":"8","title":"Falsch","result":1}]}}"""u8.ToArray(),["7","8"]);
    Require(workshop.Count==1 && workshop["7"]=="Test","Workshop");
    var target = Path.Combine(local,"modlist.txt");
    var original = new byte[] { 0xff, 0xfe, 13, 0, 10, 0 };
    File.WriteAllBytes(target,original);
    foreach (var state in new[] {GameState.Running,GameState.Unknown})
    {
        foreach (var late in new[] {true,false})
        {
            var service = new Replacement(new Probe(late ? GameState.Stopped : state,state));
            try { service.ReplaceList(local,wk,[],()=>{}); throw new Exception("Prozessschutz"); }
            catch (InvalidOperationException) {}
            Require(File.ReadAllBytes(target).SequenceEqual(original),"Abbruch");
        }
    }
    var writer = new Replacement(new Probe(GameState.Stopped,GameState.Stopped));
    var backup = writer.ReplaceList(local,wk,[],()=>{});
    Require(File.ReadAllBytes(backup!).SequenceEqual(original) && File.ReadAllBytes(target).Length==0,"Vanilla");
    writer.ReplaceList(local,wk,File.ReadAllBytes(backup!),()=>{});
    Require(File.ReadAllBytes(target).SequenceEqual(original),"Restore");
    GameTests.Run(root.FullName);
    await DiagnosisTests.Run(root.FullName);
    ExchangeTests.Run(args[0]);
    await FeedTests.Run(root.FullName);
    using (var output = new FileStream(Path.Combine(args[0],"roundtrip.json"),FileMode.CreateNew,FileAccess.Write))
        JsonSerializer.Serialize(output,roundtrips);
    Console.WriteLine("Prozessschutz, Abbruch, Backup und Restore bestanden.");
    Console.WriteLine($"{results.Count} Go/.NET-Vergleiche bestanden. Scan, Roundtrip, Mehrdeutigkeit und Workshop bestanden.");
}
finally {root.Delete(true);}

sealed class Probe(GameState first,GameState then) : IGameProbe
{
    private int count;
    public GameState Check() => count++==0 ? first : then;
}
