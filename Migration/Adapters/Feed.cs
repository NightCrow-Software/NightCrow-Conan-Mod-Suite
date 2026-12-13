using NightCrow.Domain;
using System.Net;
using System.Text.Json;
using System.Security.Cryptography;
using System.Text;

namespace NightCrow.Adapters;

public sealed record Listing(string Id, string Title, string? Preview, long Updated);
public sealed record SyncReport(int Fresh, int Cached, int Missing, string[] Warnings);
public sealed record Picture(byte[]? Bytes, string? Warning);

public sealed class PortableFiles(string root)
{
    public string Location(string leaf)
    {
        if (string.IsNullOrEmpty(leaf) || Path.GetFileName(leaf) != leaf || leaf is "." or ".." || leaf.Contains(':'))
            throw new InvalidDataException();
        var full = Path.Combine(root, leaf);
        foreach (var p in new[] { root, full })
            if (new FileInfo(p).LinkTarget != null || new DirectoryInfo(p).LinkTarget != null)
                throw new IOException("Verknüpftes Ziel");
        return full;
    }
    public static byte[] Read(string path, int limit)
    {
        using var f = File.OpenRead(path);
        if (f.Length > limit) throw new InvalidDataException("Datei zu groß");
        var b = new byte[(int)f.Length];
        f.ReadExactly(b);
        return b;
    }
    public void Save(string leaf, byte[] data)
    {
        var path = Location(leaf);
        Directory.CreateDirectory(root);
        var tmp = Location(".nightcrow-" + Guid.NewGuid().ToString("N"));
        using (var stream = new FileStream(tmp, FileMode.CreateNew, FileAccess.Write, FileShare.None))
        {
            stream.Write(data);
            stream.Flush(true);
        }
        try { File.Move(tmp, path, true); }
        finally { File.Delete(tmp); }
    }
}

public sealed class Feed(PortableFiles files, HttpClient http)
{
    public const int ImageLimit = 12 * 1024 * 1024;
    private const string Endpoint = "https://api.steampowered.com/ISteamRemoteStorage/GetPublishedFileDetails/v1/";
    private readonly Dictionary<string, Listing> catalog = new();
    private readonly object gate = new();
    private readonly SemaphoreSlim downloads = new(4);
    private int busy;
    public Listing? Find(string id) { lock (gate) return catalog.GetValueOrDefault(id); }
    public static HttpClient NewClient() => new(new HttpClientHandler
    {
        AllowAutoRedirect = false,
        UseCookies = false,
        AutomaticDecompression = DecompressionMethods.None
    })
    { Timeout = Timeout.InfiniteTimeSpan };

    public static bool Allowed(string? url)
    {
        if (url == null || url.Length > 4096 || !Uri.TryCreate(url, UriKind.Absolute, out var u) ||
            u.Scheme != "https" || !u.IsDefaultPort || u.UserInfo.Length != 0 || !string.IsNullOrEmpty(u.Fragment)) return false;
        var host = u.IdnHost.ToLowerInvariant();
        return host is "steamuserimages-a.akamaihd.net" or "steamusercontent-a.akamaihd.net"
            || host.EndsWith(".steamusercontent.com", StringComparison.Ordinal)
            || host.EndsWith(".steamstatic.com", StringComparison.Ordinal);
    }

    private static string Clean(string title) => string.Join(" ", title.Split((char[]?)null, StringSplitOptions.RemoveEmptyEntries))
        .Replace("\0", "").Trim();
    public int ReadCache(IEnumerable<string> ids)
    {
        int errors = 0;
        foreach (var id in ids.Where(Mod.IsId).Distinct())
        {
            if (Find(id) != null) continue;
            try
            {
                var file = files.Location("item-" + id + ".json");
                if (!File.Exists(file)) continue;
                var entry = JsonSerializer.Deserialize<Listing>(PortableFiles.Read(file, 65536));
                if (entry?.Id != id || string.IsNullOrWhiteSpace(entry.Title) || entry.Title.Length > 512)
                    throw new InvalidDataException();
                lock (gate) catalog.TryAdd(id, entry with { Title = Clean(entry.Title) });
            }
            catch (Exception e) when (IsFileError(e)) { errors++; }
        }
        return errors;
    }

    public static bool IsFileError(Exception e) => e is IOException or InvalidDataException or UnauthorizedAccessException or JsonException;
    private static string HttpError(HttpStatusCode code) => code switch
    {
        HttpStatusCode.Forbidden => "403 · Zugriff verweigert",
        HttpStatusCode.TooManyRequests => "429 · später erneut versuchen",
        HttpStatusCode.ServiceUnavailable => "503 · Steam nicht verfügbar",
        _ => "HTTP " + (int)code
    };
    internal static async Task<byte[]> Limited(HttpResponseMessage response, int max, CancellationToken cancel)
    {
        if (response.Content.Headers.ContentLength > max) throw new InvalidDataException("Größenlimit überschritten");
        using var input = await response.Content.ReadAsStreamAsync(cancel);
        using var output = new MemoryStream();
        var chunk = new byte[65536];
        int n;
        while ((n = await input.ReadAsync(chunk, cancel)) > 0)
        {
            if (output.Length + n > max) throw new InvalidDataException("Größenlimit überschritten");
            output.Write(chunk, 0, n);
        }
        return output.ToArray();
    }
    private static bool Int(JsonElement item, string key, out long number)
    {
        number = 0;
        return item.TryGetProperty(key, out var f) && f.ValueKind == JsonValueKind.Number && f.TryGetInt64(out number);
    }
    private static string? Text(JsonElement item, string key) =>
        item.TryGetProperty(key, out var f) && f.ValueKind == JsonValueKind.String ? f.GetString() : null;

    public async Task<SyncReport?> SyncAsync(IEnumerable<string> input, CancellationToken cancel)
    {
        if (Interlocked.Exchange(ref busy, 1) != 0) return null;
        try
        {
            var ids = input.Where(Mod.IsId).Distinct().ToArray();
            var warnings = new HashSet<string>();
            var fresh = new HashSet<string>();
            foreach (var batch in ids.Chunk(50))
            {
                cancel.ThrowIfCancellationRequested();
                using var timeout = CancellationTokenSource.CreateLinkedTokenSource(cancel);
                timeout.CancelAfter(TimeSpan.FromSeconds(15));
                try
                {
                    var fields = new Dictionary<string, string> { { "itemcount", batch.Length.ToString() } };
                    for (int i = 0; i < batch.Length; i++) fields[$"publishedfileids[{i}]"] = batch[i];
                    using var request = new HttpRequestMessage(HttpMethod.Post, Endpoint) { Content = new FormUrlEncodedContent(fields) };
                    using var response = await http.SendAsync(request, HttpCompletionOption.ResponseHeadersRead, timeout.Token);
                    if (response.StatusCode != HttpStatusCode.OK) { warnings.Add(HttpError(response.StatusCode)); break; }
                    using var doc = JsonDocument.Parse(await Limited(response, 16 * 1024 * 1024, timeout.Token));
                    if (doc.RootElement.ValueKind != JsonValueKind.Object || !doc.RootElement.TryGetProperty("response", out var wrapper)
                        || wrapper.ValueKind != JsonValueKind.Object || !wrapper.TryGetProperty("publishedfiledetails", out var items)
                        || items.ValueKind != JsonValueKind.Array) throw new JsonException();
                    foreach (var item in items.EnumerateArray())
                    {
                        if (item.ValueKind != JsonValueKind.Object || Text(item, "publishedfileid") is not string id
                            || !batch.Contains(id) || !Int(item, "result", out var result) || result != 1
                            || !Int(item, "consumer_app_id", out var app) || app != 440900
                            || Text(item, "title") is not string raw || raw.Length > 512 || Clean(raw).Length == 0 || !fresh.Add(id)) continue;
                        Int(item, "time_updated", out var time);
                        var url = Text(item, "preview_url");
                        if (!string.IsNullOrEmpty(url) && !Allowed(url)) { warnings.Add("Bildadresse blockiert"); url = null; }
                        var info = new Listing(id, Clean(raw), url, time);
                        lock (gate) catalog[id] = info;
                        try { files.Save("item-" + id + ".json", JsonSerializer.SerializeToUtf8Bytes(info)); }
                        catch (Exception e) when (IsFileError(e)) { warnings.Add("Cache nicht speicherbar"); }
                    }
                }
                catch (OperationCanceledException) when (!cancel.IsCancellationRequested) { warnings.Add("Zeitüberschreitung"); break; }
                catch (HttpRequestException) { warnings.Add("Steam nicht erreichbar"); break; }
                catch (Exception e) when (e is IOException or InvalidDataException or JsonException) { warnings.Add("Ungültige Steam-Antwort"); break; }
            }
            int cached = ids.Count(id => !fresh.Contains(id) && Find(id) != null);
            return new(fresh.Count, cached, ids.Length - fresh.Count - cached, warnings.ToArray());
        }
        finally { Volatile.Write(ref busy, 0); }
    }

    public async Task<Picture> PreviewAsync(Listing listing, bool offline, Func<byte[], bool> valid, CancellationToken cancel)
    {
        if (!Mod.IsId(listing.Id)) return new(null, "Ungültige ID");
        var url = listing.Preview;
        var name = "preview-" + listing.Id + ".img";
        var key = SHA256.HashData(Encoding.UTF8.GetBytes($"{listing.Updated}|{url}"));
        await downloads.WaitAsync(cancel);
        byte[]? prior = null;
        try
        {
            string? warning = null;
            try
            {
                var file = files.Location(name);
                if (File.Exists(file))
                {
                    var stored = PortableFiles.Read(file, ImageLimit + 32);
                    if (stored.Length > 32 && valid(stored[32..]))
                    {
                        prior = stored[32..];
                        if (stored.AsSpan(0, 32).SequenceEqual(key)) return new(prior, null);
                    }
                    else warning = "Bildcache beschädigt";
                }
            }
            catch (Exception e) when (IsFileError(e)) { warning = "Bildcache nicht lesbar"; }
            if (offline || string.IsNullOrEmpty(url)) return new(prior, warning);
            using var timeout = CancellationTokenSource.CreateLinkedTokenSource(cancel);
            timeout.CancelAfter(TimeSpan.FromSeconds(12));
            for (int hop = 0; hop <= 4; hop++)
            {
                if (!Allowed(url)) return new(prior, "Bildadresse blockiert");
                using var response = await http.GetAsync(url, HttpCompletionOption.ResponseHeadersRead, timeout.Token);
                if ((int)response.StatusCode is 301 or 302 or 303 or 307 or 308)
                {
                    if (response.Headers.Location is not Uri next || !next.IsAbsoluteUri) return new(prior, "Bildumleitung blockiert");
                    url = next.AbsoluteUri; continue;
                }
                if (response.StatusCode != HttpStatusCode.OK) return new(prior, "Bild: " + HttpError(response.StatusCode));
                var bytes = await Limited(response, ImageLimit, timeout.Token);
                if (!valid(bytes)) return new(prior, "Ungültiges Bild oder Auflösung zu groß");
                try { files.Save(name, [.. key, .. bytes]); }
                catch (Exception e) when (IsFileError(e)) { return new(bytes, "Bildcache nicht speicherbar"); }
                return new(bytes, null);
            }
            return new(prior, "Zu viele Bildumleitungen");
        }
        catch (OperationCanceledException) when (!cancel.IsCancellationRequested) { return new(prior, "Bild: Zeitüberschreitung"); }
        catch (InvalidDataException) { return new(prior, "Bild größer als 12 MiB"); }
        catch (Exception e) when (e is HttpRequestException or IOException) { return new(prior, "Bild nicht erreichbar"); }
        finally { downloads.Release(); }
    }
}
