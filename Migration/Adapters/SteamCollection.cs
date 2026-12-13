using System.Text.Json;
using NightCrow.Domain;

namespace NightCrow.Adapters;

public static class SteamCollection
{
    public static string ParseId(string value)
    {
        value = value.Trim();
        if (Mod.IsId(value)) return value;
        if (Uri.TryCreate(value, UriKind.Absolute, out var uri) && uri.Scheme == "https" &&
            uri.IdnHost == "steamcommunity.com" && uri.IsDefaultPort && uri.UserInfo.Length == 0 &&
            uri.AbsolutePath.TrimEnd('/') is "/sharedfiles/filedetails" or "/workshop/filedetails")
        {
            var ids = uri.Query.TrimStart('?').Split('&').Where(x => x.StartsWith("id=", StringComparison.Ordinal)).ToArray();
            if (ids.Length == 1 && Mod.IsId(ids[0][3..])) return ids[0][3..];
        }
        throw new InvalidDataException("Steam-Kollektionslink oder numerische ID erforderlich.");
    }

    public static async Task<string[]> Load(HttpClient http, string value, CancellationToken cancel)
    {
        var id = ParseId(value);
        using var limit = CancellationTokenSource.CreateLinkedTokenSource(cancel);
        limit.CancelAfter(TimeSpan.FromSeconds(15));
        using var request = new HttpRequestMessage(HttpMethod.Post, "https://api.steampowered.com/ISteamRemoteStorage/GetCollectionDetails/v1/");
        request.Content = new FormUrlEncodedContent(new Dictionary<string, string> { { "collectioncount", "1" }, { "publishedfileids[0]", id } });
        using var response = await http.SendAsync(request, HttpCompletionOption.ResponseHeadersRead, limit.Token);
        if ((int)response.StatusCode != 200) throw new InvalidDataException($"Steam HTTP {(int)response.StatusCode}. Später erneut versuchen.");
        using var json = JsonDocument.Parse(await Feed.Limited(response, 2 * 1024 * 1024, limit.Token));
        return Parse(json.RootElement, id);
    }

    private static string[] Parse(JsonElement root, string expected)
    {
        static JsonElement Field(JsonElement obj, string key) =>
            obj.ValueKind == JsonValueKind.Object && obj.TryGetProperty(key, out var result) ? result : default;
        static int Number(JsonElement obj, string key) =>
            Field(obj, key) is { ValueKind: JsonValueKind.Number } n && n.TryGetInt32(out int v) ? v : -1;
        static string Id(JsonElement obj) =>
            Field(obj, "publishedfileid") is { ValueKind: JsonValueKind.String } s ? s.GetString()! : "";
        var list = Field(Field(root, "response"), "collectiondetails");
        if (list.ValueKind != JsonValueKind.Array || list.GetArrayLength() != 1 || Id(list[0]) != expected || Number(list[0], "result") != 1)
            throw new InvalidDataException("Kollektion nicht verfügbar oder nicht öffentlich.");
        var children = Field(list[0], "children");
        if (children.ValueKind != JsonValueKind.Array || children.GetArrayLength() is 0 or > 2000)
            throw new InvalidDataException("Leere oder zu große Kollektion.");
        var order = new SortedDictionary<int, string>();
        var seen = new HashSet<string>();
        foreach (var item in children.EnumerateArray())
        {
            var id = Id(item);
            int position = Number(item, "sortorder");
            if (Number(item, "filetype") != 0 || !Mod.IsId(id) || position < 0 || !seen.Add(id) || !order.TryAdd(position, id))
                throw new InvalidDataException("Verschachtelte, doppelte oder unklare Sammlung. Keine Teilübernahme.");
        }
        return order.Values.ToArray();
    }
}
