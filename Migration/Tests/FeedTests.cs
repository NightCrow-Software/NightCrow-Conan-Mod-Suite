using NightCrow.Adapters;
using NightCrow.Domain;
using System.Net;
using System.Text.Json;

internal static class FeedTests
{
    private sealed class Stub : HttpMessageHandler
    {
        public int Calls;
        public Func<HttpRequestMessage, Task<HttpResponseMessage>> Reply = null!;
        protected override Task<HttpResponseMessage> SendAsync(HttpRequestMessage request, CancellationToken cancel)
        {
            Calls++;
            return Reply(request);
        }
    }

    public static async Task Run(string root)
    {
        static void Check(bool ok) { if (!ok) throw new Exception("F03 Workshop-Test fehlgeschlagen"); }
        var files = new PortableFiles(Path.Combine(root, "feed"));
        var stub = new Stub();
        using var client = new HttpClient(stub);
        var feed = new Feed(files, client);
        var ids = Enumerable.Range(100000000, 74).Select(i => i.ToString()).ToArray();
        const string url = "https://images.steamusercontent.com/test";
        var batches = new List<int>();
        stub.Reply = async request =>
        {
            Check(request.Method == HttpMethod.Post && request.RequestUri!.Host == "api.steampowered.com");
            var fields = Uri.UnescapeDataString(await request.Content!.ReadAsStringAsync()).Split('&');
            Check(fields[0] == "itemcount=" + (fields.Length - 1));
            batches.Add(fields.Length - 1);
            var items = fields.Skip(1).Select((pair, i) =>
            {
                Check(pair.StartsWith($"publishedfileids[{i}]="));
                return new { publishedfileid = pair.Split('=')[1], result = 1, consumer_app_id = 440900, title = "Test", preview_url = url };
            }).ToArray();
            return new HttpResponseMessage(HttpStatusCode.OK) { Content = new StringContent(JsonSerializer.Serialize(new { response = new { publishedfiledetails = items } })) };
        };
        Check(await feed.SyncAsync(ids.Take(51), default) is { Fresh: 51 });
        Check(await feed.SyncAsync(ids.Append(ids[0]).Append("bad"), default) is { Fresh: 74 });
        Check(batches.SequenceEqual(new[] { 50, 1, 50, 24 }));
        feed = new Feed(files, client);
        Check(feed.ReadCache(ids) == 0 && ids.All(id => feed.Find(id)?.Title == "Test") && stub.Calls == 4);
        var slow = new TaskCompletionSource<HttpResponseMessage>(TaskCreationOptions.RunContinuationsAsynchronously);
        stub.Reply = _ => slow.Task;
        var pending = feed.SyncAsync(ids.Take(2), default);
        Check(!pending.IsCompleted && await feed.SyncAsync(ids, default) == null && stub.Calls == 5);
        slow.SetResult(new(HttpStatusCode.OK) { Content = new StringContent("""
        {"response":{"publishedfiledetails":[
        {"publishedfileid":"100000000","result":1,"consumer_app_id":440900,"title":"Neu"},
        {"publishedfileid":"100000001","result":1,"consumer_app_id":42,"title":"Fremd"},
        {"publishedfileid":"999999999","result":1,"consumer_app_id":440900,"title":"Unbekannt"}]}}
        """) });
        Check(await pending is { Fresh: 1, Cached: 1 } && feed.Find(ids[1])!.Title == "Test" && feed.Find("999999999") == null);
        foreach (var code in new[] { 403, 429, 503 })
        {
            stub.Reply = _ => Task.FromResult(new HttpResponseMessage((HttpStatusCode)code));
            var report = await feed.SyncAsync(ids, default);
            Check(report!.Cached == 74 && report.Warnings.Single().Contains(code.ToString()));
        }
        var entry = feed.Find(ids[1])!;
        Task<Picture> Fetch(bool offline = false) => feed.PreviewAsync(entry, offline, b => b.SequenceEqual(new byte[] { 1 }), default);
        stub.Reply = _ => Task.FromResult(new HttpResponseMessage(HttpStatusCode.OK) { Content = new ByteArrayContent([1]) });
        Check((await Fetch()).Bytes![0] == 1);
        entry = entry with { Updated = 2 };
        int calls = stub.Calls;
        Check((await Fetch(true)).Bytes![0] == 1 && stub.Calls == calls);
        stub.Reply = _ => throw new TaskCanceledException();
        Check((await feed.SyncAsync(ids, default))!.Warnings.Contains("Zeitüberschreitung"));
        Check(await Fetch() is { Bytes: [1], Warning: not null });
        stub.Reply = _ => Task.FromResult(new HttpResponseMessage(HttpStatusCode.Redirect) { Headers = { Location = new Uri("https://example.org/a") } });
        Check((await Fetch()).Warning == "Bildadresse blockiert");
        foreach (int size in new[] { 3, Feed.ImageLimit + 1 })
        {
            stub.Reply = _ => Task.FromResult(new HttpResponseMessage(HttpStatusCode.OK) { Content = new ByteArrayContent(new byte[size]) });
            Check(await Fetch() is { Bytes: [1], Warning: not null });
        }
        files.Save("item-" + ids[0] + ".json", [0]);
        Check(new Feed(files, client).ReadCache(ids) == 1);
        Console.WriteLine("F03 Workshop und Bildcache bestanden.");
        await ServerTests();
    }

    private static async Task ServerTests()
    {
        static void Check(bool success) { if (!success) throw new Exception("F05-Test fehlgeschlagen"); }
        var stub = new Stub();
        using var client = new HttpClient(stub);
        const string sample = """
        {"response":{"collectiondetails":[{"publishedfileid":"789","result":1,"children":[
          {"publishedfileid":"123","sortorder":2,"filetype":0},
          {"publishedfileid":"456","sortorder":1,"filetype":0}]}]}}
        """;
        var body = sample;
        stub.Reply = async request =>
        {
            Check(request.Method == HttpMethod.Post && request.RequestUri!.Host == "api.steampowered.com");
            Check(Uri.UnescapeDataString(await request.Content!.ReadAsStringAsync()) == "collectioncount=1&publishedfileids[0]=789");
            return new HttpResponseMessage(HttpStatusCode.OK) { Content = new StringContent(body) };
        };
        var ids = await SteamCollection.Load(client, "https://steamcommunity.com/sharedfiles/filedetails/?id=789", default);
        Check(ids.SequenceEqual(new[] { "456", "123" }));
        try { await SteamCollection.Load(client, "https://example.org/?id=789", default); Check(false); } catch (InvalidDataException) { }
        Check(stub.Calls == 1);
        foreach (var bad in new[] { sample.Replace("123", "456"), sample.Replace("789", "999"), sample.Replace(":0", ":2"), sample.Replace(":2", ":1"), "{}" })
        {
            body = bad;
            try { await SteamCollection.Load(client, "789", default); Check(false); } catch (InvalidDataException) { }
        }
        Installed[] library = [new(new("A.pak", "123"), "a"), new(new("B.pak", "123"), "b"), new(new("C.pak", "456"), "c"), new(new("D.pak", Local: true), "d")];
        var rows = ServerList.Resolve("456\n123|B.pak\nlokal|D.pak\n123|A.pak", library);
        Check(ServerList.Create("Test", rows).Mods.Select(m => m.Pak).SequenceEqual(new[] { "C.pak", "B.pak", "D.pak", "A.pak" }));
        foreach (var bad in new[] { "", "123", "456,456", "123|../A.pak", "999", "456|A.pak" })
        {
            try { ServerList.Create("Test", ServerList.Resolve(bad, library)); Check(false); } catch (InvalidDataException) { }
        }
        Console.WriteLine("F05 Sammlung, Serverliste, Reihenfolge und Sperren bestanden.");
        if (Environment.GetEnvironmentVariable("NC_COLLECTION_TEST_ID") is string id && Mod.IsId(id))
        {
            using var live = Feed.NewClient();
            var items = await SteamCollection.Load(live, id, default);
            Console.WriteLine($"F05 Live-Abruf: {items.Length} Einträge.");
        }
    }
}
