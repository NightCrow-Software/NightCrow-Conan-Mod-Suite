namespace NightCrow.Domain;

public sealed record ServerRow(int Position, string Id, string Pak, string Status, Mod? Match);

public static class ServerList
{
    public static ServerRow[] Resolve(string input, IEnumerable<Installed> library)
    {
        if (input.Length > 262144) throw new InvalidDataException("Liste zu groß.");
        var lines = input.Split(input.Contains('|') ? new[] { '\r', '\n' } : new[] { '\r', '\n', ',', ';' }, StringSplitOptions.TrimEntries | StringSplitOptions.RemoveEmptyEntries);
        if (lines.Length is 0 or > 2000) throw new InvalidDataException("1 bis 2000 Einträge erforderlich.");
        var lookup = library.ToLookup(x => x.Mod.WorkshopId);
        var used = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
        var rows = new List<ServerRow>();
        foreach (var line in lines)
        {
            var fields = line.Split('|', StringSplitOptions.TrimEntries);
            var id = fields[0];
            bool local = id.Equals("lokal", StringComparison.OrdinalIgnoreCase);
            if (fields.Length > 2 || (!local && !Mod.IsId(id)) || (local && fields.Length != 2))
                throw new InvalidDataException($"Eintrag {rows.Count + 1} benötigt ID oder ID|PAK.");
            var matches = lookup[local ? "" : id].AsEnumerable();
            if (fields.Length == 2)
            {
                var wanted = new Mod(fields[1], local ? "" : id, local);
                wanted.Validate();
                matches = matches.Where(x => StringComparer.OrdinalIgnoreCase.Equals(x.Mod.Key, wanted.Key));
            }
            var options = matches.Select(x => x.Mod).ToArray();
            var mod = options.Length == 1 ? options[0] : null;
            var status = options.Length switch { 0 => "Nicht gefunden", 1 => "Eindeutig", _ => "Mehrdeutig" };
            if (mod != null && !used.Add(mod.Key)) { status = "Doppelt"; mod = null; }
            rows.Add(new(rows.Count + 1, id, mod?.Pak ?? (options.Length > 1 ? string.Join(" • ", options.Select(x => x.Pak).Distinct().Take(8)) : fields.ElementAtOrDefault(1) ?? "–"), status, mod));
        }
        return rows.ToArray();
    }

    public static Profile Create(string name, ServerRow[] rows)
    {
        if (rows.Length == 0 || rows.Any(r => r.Match == null))
            throw new InvalidDataException("Nur vollständig eindeutige Listen übernehmen.");
        var profile = new Profile(name, rows.Select(r => r.Match!).ToArray());
        new Store(1, [profile]).Validate();
        return profile;
    }
}
