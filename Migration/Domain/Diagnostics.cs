namespace NightCrow.Domain;

public sealed record Finding(string Kind, string Summary, string Evidence, string Advice);

public static class Diagnostics
{
    // Only fixed labels and numeric line references may leave the log parser.
    public static Finding[] Log(TextReader input, CancellationToken cancel)
    {
        var groups = new Dictionary<string, (int count, int first, int last)>();
        int line = 0;
        while (input.ReadLine() is string text)
        {
            cancel.ThrowIfCancellationRequested();
            line++;
            bool Has(string token) => text.Contains(token, StringComparison.OrdinalIgnoreCase);
            string? category =
                Has("Fatal error") || Has("Unhandled Exception") ? "Abbruch" :
                Has("out of memory") || Has("out of video memory") ? "Speicherproblem" :
                Has("version mismatch") || Has("incompatible version") ? "Versionshinweis" :
                Has("failed to mount") || Has("failed to load") || Has("couldn't find file") ? "Ladeproblem" :
                Has("connection timeout") || Has("connection timed out") ? "Zeitüberschreitung" :
                Has(": Error:") ? "Fehlermeldung" : null;
            if (category == null) continue;
            var old = groups.GetValueOrDefault(category);
            groups[category] = (old.count + 1, old.count == 0 ? line : old.first, line);
        }
        return groups.Select(x => new Finding("Log", x.Key + " · " + x.Value.count + " Treffer",
            $"Textmuster · Erste Zeile {x.Value.first} · Letzte Zeile {x.Value.last}",
            "Indiz. Kontext im Original prüfen. Keine Zuordnung zu einer bestimmten Mod.")).ToArray();
    }

    public static Finding[] Rules(Profile profile, string text)
    {
        if (text.Length > 65536) throw new InvalidDataException("Regeldatei zu groß.");
        var ids = profile.Mods.Select(x => x.WorkshopId).Where(Mod.IsId).ToHashSet();
        var result = new List<Finding>();
        int n = 0, lines = 0;
        using var reader = new StringReader(text);
        while (reader.ReadLine() is string line)
        {
            n++;
            if (string.IsNullOrWhiteSpace(line) || line.TrimStart().StartsWith('#')) continue;
            var parts = line.Split('|', StringSplitOptions.TrimEntries);
            if (++lines > 500 || parts.Length != 4 || parts[0] is not ("braucht" or "konflikt") ||
                !Mod.IsId(parts[1]) || !Mod.IsId(parts[2]) || parts[1] == parts[2] ||
                parts[3].Length is 0 or > 64 || parts[3].Any(c => !char.IsLetterOrDigit(c) && !" ._-".Contains(c)))
                throw new InvalidDataException($"Regel in Zeile {n} prüfen. Maximal 500 Regeln.");
            bool conflict = parts[0] == "konflikt";
            if (!ids.Contains(parts[1]) || ids.Contains(parts[2]) != conflict) continue;
            result.Add(new(conflict ? "Konflikt" : "Abhängigkeit",
                conflict ? $"{parts[1]} und {parts[2]} im Profil" : $"{parts[1]} benötigt laut Regel {parts[2]}",
                $"Lokale Regel · Zeile {n} · Quelle laut Datei: {parts[3]}",
                "Unbestätigt. Gültigkeit für die verwendeten Versionen manuell prüfen."));
        }
        if (lines == 0) throw new InvalidDataException("Keine Regeln enthalten.");
        return result.ToArray();
    }

    public static bool Newer(long workshop, DateTimeOffset local, DateTimeOffset now)
    {
        var start = new DateTimeOffset(2017, 1, 1, 0, 0, 0, TimeSpan.Zero);
        return local >= start && local <= now && workshop > local.ToUnixTimeSeconds() && workshop <= now.ToUnixTimeSeconds();
    }
}
