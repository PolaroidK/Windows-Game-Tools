using System.Text.Json.Nodes;

namespace Anno117ModStudio.Core;

public static class ModCatalog
{
    public static IReadOnlyList<ModRecord> Scan(string modsRoot)
    {
        if (!Directory.Exists(modsRoot)) throw new DirectoryNotFoundException("Der Modordner wurde nicht gefunden.");
        string? profile = GetProfile(modsRoot);
        var enabled = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
        var disabled = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
        bool enableNew = true;
        if (profile != null)
        {
            foreach (string line in File.ReadAllLines(profile))
            {
                string clean = line.Trim();
                if (clean.Length == 0 || clean.StartsWith("##")) continue;
                bool isDisabled = clean.StartsWith('#');
                string id = clean.TrimStart('#').Trim();
                if (id == "EnableNewMods") enableNew = !isDisabled;
                else (isDisabled ? disabled : enabled).Add(id);
            }
        }
        var records = new List<ModRecord>();
        void Visit(string folder, int depth)
        {
            if (depth > 4 || File.GetAttributes(folder).HasFlag(FileAttributes.ReparsePoint)) return;
            string? metadata = ModService.FindMetadata(folder);
            if (metadata != null)
            {
                try
                {
                    JsonObject m = ModService.ReadMetadata(metadata);
                    string id = m["ModID"]?.ToString() ?? "";
                    string state = Path.GetFileName(folder).StartsWith('-') ? "Per Ordner deaktiviert" : profile == null ? "Profil unbekannt" : disabled.Contains(id) ? "Deaktiviert" : enabled.Contains(id) ? "Aktiv laut Profil" : enableNew ? "Neue Mods erlaubt" : "Nicht im Profil";
                    string notes = m["GameSetup"]?["RequiresNewGame"]?.ToString() == "true" ? "Erfordert laut Modinfo ein neues Spiel. " : "";
                    notes += "Update-Kompatibilität ist durch Metadaten allein nicht bestätigt.";
                    records.Add(new(ModService.Localized(m["ModName"], Path.GetFileName(folder)), id, m["Version"]?.ToString() ?? "?", m["CreatorName"]?.ToString() ?? "Unbekannt", folder, state, m["Anno"]?.ToString() == "8" ? "Anno 117" : "Anno-Kennung prüfen", notes));
                }
                catch (Exception e) when (e is System.Text.Json.JsonException or InvalidDataException or IOException or InvalidOperationException)
                { records.Add(new(Path.GetFileName(folder), "", "?", "", folder, "Unbekannt", "Modinfo fehlerhaft", e.Message)); }
                return;
            }
            foreach (string child in Directory.GetDirectories(folder))
                if (!Path.GetFileName(child).StartsWith('.')) Visit(child, depth + 1);
        }
        foreach (string child in Directory.GetDirectories(modsRoot))
            if (!Path.GetFileName(child).StartsWith('.')) Visit(child, 0);
        var duplicates = records.Where(r => r.Id.Length > 0).GroupBy(r => r.Id, StringComparer.OrdinalIgnoreCase).Where(g => g.Count() > 1).Select(g => g.Key).ToHashSet(StringComparer.OrdinalIgnoreCase);
        return records.Select(r => duplicates.Contains(r.Id) ? r with { Health = "Doppelte ModID" } : r).OrderBy(r => r.Name).ToList();
    }

    private static string? GetProfile(string root)
    {
        string pointer = Path.Combine(root, "profile.txt");
        if (File.Exists(pointer))
        {
            string selected = File.ReadAllText(pointer).Trim().Trim('"');
            if (selected.Length > 0)
            {
                foreach (string relative in new[] { selected, Path.Combine("profiles", selected) })
                {
                    try
                    {
                        string path = ModService.ResolveChild(root, relative);
                        if (File.Exists(path) && !path.Equals(pointer, StringComparison.OrdinalIgnoreCase)) return path;
                    }
                    catch (InvalidDataException) { }
                }
            }
        }
        string legacy = Path.Combine(root, "active-profile.txt");
        return File.Exists(legacy) ? legacy : null;
    }
}
