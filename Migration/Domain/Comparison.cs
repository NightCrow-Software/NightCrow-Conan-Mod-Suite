namespace NightCrow.Domain;

public sealed record Difference(string Change, string Before, string After, string Pak, string Source, string State);

public static class Comparison
{
    public static Difference[] Between(Profile before, Profile after, IEnumerable<Installed> library, bool complete)
    {
        new Store(1, [before]).Validate();
        new Store(1, [after]).Validate();
        var match = StringComparer.OrdinalIgnoreCase;
        var found = library.ToLookup(x => x.Mod.Key, match);
        static Dictionary<string, int> Positions(Profile profile) =>
            profile.Mods.Select((m, i) => (m.Key, Position: i + 1)).ToDictionary(x => x.Key, x => x.Position, StringComparer.OrdinalIgnoreCase);
        var left = Positions(before);
        var right = Positions(after);
        return after.Mods.Concat(before.Mods.Where(m => !right.ContainsKey(m.Key))).Select(m =>
        {
            int a = left.GetValueOrDefault(m.Key), b = right.GetValueOrDefault(m.Key);
            var state = found[m.Key].Count() switch { 0 => complete ? "Fehlt" : "Ungeprüft", 1 => "Gefunden", _ => "Mehrdeutig" };
            return new Difference(a == 0 ? "Hinzugefügt" : b == 0 ? "Entfernt" : a != b ? "Verschoben" : "Gleich",
                a == 0 ? "–" : a.ToString(), b == 0 ? "–" : b.ToString(), m.Pak, m.Local ? "Lokal" : m.WorkshopId, state);
        }).ToArray();
    }

    public static Difference[] Collection(string text, IEnumerable<Installed> library, bool complete)
    {
        var ids = text.Split(new[] { ' ', ',', ';', '\t', '\n', '\r' }, StringSplitOptions.RemoveEmptyEntries);
        if (ids.Length is 0 or > 2000 || !ids.All(Mod.IsId) || ids.Distinct().Count() != ids.Length)
            throw new InvalidDataException("1 bis 2000 eindeutige numerische Workshop-IDs eingeben.");
        var catalog = library.ToLookup(m => m.Mod.WorkshopId);
        return ids.SelectMany((id, i) =>
        {
            var files = catalog[id].ToArray();
            return files.Select(x => new Difference("Sammlung", "–", (i + 1).ToString(), x.Mod.Pak, id, "Gefunden"))
                .DefaultIfEmpty(new Difference("Sammlung", "–", (i + 1).ToString(), "–", id, complete ? "Fehlt" : "Ungeprüft"));
        }).ToArray();
    }
}
