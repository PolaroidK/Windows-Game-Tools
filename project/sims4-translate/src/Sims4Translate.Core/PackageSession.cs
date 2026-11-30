namespace Sims4Translate.Core;
public sealed class PackageSession
{
    public string Path { get; private set; }
    public Package Package { get; private set; }
    public List<TextRow> Rows { get; }
    public int SkippedTables { get; }

    PackageSession(string path, Package package, List<TextRow> rows, int skipped)
    {
        Path = path;
        Package = package;
        Rows = rows;
        SkippedTables = skipped;
    }

    public static PackageSession Open(string path, Package? original = null)
    {
        var package = Package.Load(path);
        var tables = new List<(int Index, Resource Resource, List<StblString> Strings)>();
        int skipped = 0;
        foreach (var item in package.Entries.Select((r, i) => (r, i)).Where(x => x.r.IsStbl))
            try
            {
                tables.Add((item.i, item.r, Stbl.Read(item.r.Data())));
            }
            catch (Exception e)when (e is InvalidDataException or System.Text.DecoderFallbackException)
            {
                skipped++;
            }

        var english = new Dictionary<(ulong, uint), string>();
        void Sources(Package p)
        {
            foreach (var resource in p.Entries.Where(r => r.IsStbl && r.High >> 24 == 0))
                try
                {
                    foreach (var s in Stbl.Read(resource.Data()))
                        english[(resource.Instance & 0x00FFFFFFFFFFFFFF, s.Key)] = s.Text;
                }
                catch (InvalidDataException)
                { /* Beschädigte Quelltabelle wird nicht als Ersatzquelle verwendet. */
                }
        }

        Sources(package);
        if (original != null)
            Sources(original);
        var de = tables.Where(t => t.Resource.High >> 24 == 8).ToList();
        var visible = de.Count > 0 ? de : tables;
        var rows = new List<TextRow>();
        foreach (var t in visible)
            for (int n = 0; n < t.Strings.Count; n++)
            {
                var s = t.Strings[n];
                rows.Add(new() { Id = $"{t.Index}:{s.Key:X8}", Source = english.GetValueOrDefault((t.Resource.Instance & 0x00FFFFFFFFFFFFFF, s.Key), s.Text), German = s.Text, Status = $"STBL {t.Resource.Instance:X16}", ResourceIndex = t.Index, StringIndex = n, StringKey = s.Key, FileName = System.IO.Path.GetFileName(path), Instance = t.Resource.Instance.ToString("X16") });
            }

        if (rows.Count == 0)
            throw new InvalidDataException(skipped > 0 ? "Keine lesbaren STBL-Tabellen. Beschädigte Tabellen wurden erkannt." : "Das Package enthält keine übersetzbaren STBL-Texte.");
        return new(System.IO.Path.GetFullPath(path), package, rows, skipped);
    }

    public void Save(string path, bool stringsOnly = false, bool backup = true)
    {
        var updated = new Package(Package.Header, Package.Entries);
        foreach (var group in Rows.Where(r => r.ResourceIndex.HasValue).GroupBy(r => r.ResourceIndex!.Value))
        {
            if (group.Key < 0 || group.Key >= updated.Entries.Count)
                throw new InvalidDataException("Ressourcenindex stimmt nicht mehr.");
            var resource = updated.Entries[group.Key];
            var strings = Stbl.Read(resource.Data());
            bool changed = false;
            foreach (var row in group)
            {
                int i = row.StringIndex ?? -1;
                if (i < 0 || i >= strings.Count || strings[i].Key != row.StringKey)
                    throw new InvalidDataException("STBL-Zuordnung stimmt nicht mehr. Es wurde nichts gespeichert.");
                if (strings[i].Text != row.German)
                {
                    strings[i] = strings[i] with
                    {
                        Text = row.German
                    };
                    changed = true;
                }
            }

            if (changed)
                updated.Entries[group.Key] = resource.Replace(Stbl.Write(strings));
        }

        if (stringsOnly)
            updated = updated.StringsOnly();
        updated.Save(path, backup);
        Package = updated;
        Path = System.IO.Path.GetFullPath(path);
        // Nach STBL-Export ändern sich Ressourcenpositionen; aus der bestätigten Datei neu zuordnen.
        if (stringsOnly)
        {
            var fresh = Open(path);
            var byId = fresh.Rows.GroupBy(r => (r.Instance, r.StringKey)).ToDictionary(g => g.Key, g => g.First());
            foreach (var row in Rows)
                if (byId.TryGetValue((row.Instance, row.StringKey), out var match))
                {
                    row.ResourceIndex = match.ResourceIndex;
                    row.StringIndex = match.StringIndex;
                }
        }
    }

    public static PackageSession CreateWorkCopy(string originalPath, string target)
    {
        if (System.IO.Path.GetFullPath(originalPath).Equals(System.IO.Path.GetFullPath(target), StringComparison.OrdinalIgnoreCase))
            throw new InvalidDataException("Arbeitskopie und Original brauchen unterschiedliche Pfade.");
        if (File.Exists(target))
            return Open(target, Package.Load(originalPath));
        var original = Package.Load(originalPath);
        original.GermanCopy().Save(target, false);
        return Open(target, original);
    }
}
