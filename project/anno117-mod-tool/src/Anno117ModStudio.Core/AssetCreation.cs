using System.Text;
using System.Xml;
using System.Xml.Linq;

namespace Anno117ModStudio.Core;

public static class AssetCreation
{
    public const string GermanTextsPath = "data/base/config/gui/texts_german.xml";
    public const string EnglishTextsPath = "data/base/config/gui/texts_english.xml";

    public static long Save(string project, string baseGuid, string germanName, string englishName, GuidRange range, IEnumerable<string> scanFolders, IEnumerable<long> gameGuids)
    {
        if (!long.TryParse(baseGuid, out long baseNumber) || baseNumber <= 0 || baseNumber > int.MaxValue)
            throw new InvalidDataException("Bitte zuerst ein vorhandenes Asset als Vorlage wählen.");
        if (string.IsNullOrWhiteSpace(germanName)) throw new InvalidDataException("Bitte einen deutschen Namen angeben.");
        XmlConvert.VerifyXmlChars(germanName); XmlConvert.VerifyXmlChars(englishName);
        range.Validate();
        using var gate = new Mutex(false, "Local\\de.solvex.anno117modstudio.guidallocation");
        bool acquired;
        try { acquired = gate.WaitOne(TimeSpan.FromSeconds(15)); }
        catch (AbandonedMutexException) { acquired = true; }
        if (!acquired) throw new IOException("Eine andere Instanz speichert gerade ein Asset. Bitte erneut speichern.");
        try
        {
            // Vorschauen reservieren nichts. Unter der Sperre unmittelbar vor dem Schreiben neu prüfen.
            long guid = GuidAllocation.Scan(range, scanFolders.Append(project), gameGuids.Append(baseNumber)).NextGuid;
            var asset = new XElement("Asset", new XElement("BaseAssetGUID", baseGuid), new XElement("Values",
                new XElement("Standard", new XElement("GUID", guid), new XElement("Name", germanName.Trim())),
                new XElement("Text", new XElement("OasisId", guid))));
            var additions = new Dictionary<string, XElement>
            {
                [ModService.AssetsPath] = new("ModOp", new XAttribute("Type", "addNextSibling"), new XAttribute("GUID", baseGuid), asset),
                [GermanTextsPath] = TextOperation(guid, germanName.Trim()),
                [EnglishTextsPath] = TextOperation(guid, string.IsNullOrWhiteSpace(englishName) ? germanName.Trim() : englishName.Trim())
            };
            WriteTogether(project, additions);
            return guid;
        }
        finally { gate.ReleaseMutex(); }
    }

    private static XElement TextOperation(long guid, string name) => new("ModOp", new XAttribute("Type", "add"), new XAttribute("Path", "/TextExport/Texts[1]"),
        new XElement("Text", new XElement("Text", name), new XElement("LineId", guid)));

    private static void WriteTogether(string project, IReadOnlyDictionary<string, XElement> additions)
    {
        var staged = new List<(string Target, string Temp, byte[]? Before, byte[] After)>();
        var written = new List<(string Target, byte[]? Before, byte[] After)>();
        try
        {
            // Alle Dokumente erst lesen und vorbereiten. Ein Fehler verbraucht keine GUID.
            foreach (var pair in additions)
            {
                string target = ModService.ResolveChild(project, pair.Key);
                byte[]? before = File.Exists(target) ? File.ReadAllBytes(target) : null;
                XDocument doc;
                if (before == null) doc = new(new XElement("ModOps"));
                else
                {
                    using var stream = new MemoryStream(before);
                    using var reader = XmlReader.Create(stream, new XmlReaderSettings { DtdProcessing = DtdProcessing.Prohibit, XmlResolver = null });
                    doc = XDocument.Load(reader);
                }
                if (doc.Root?.Name != "ModOps") throw new InvalidDataException($"{pair.Key}: Als Wurzelelement wird ModOps benötigt.");
                doc.Root.Add(pair.Value);
                byte[] after = new UTF8Encoding(false).GetBytes(doc + "\n");
                Directory.CreateDirectory(Path.GetDirectoryName(target)!);
                string temporary = target + "." + Guid.NewGuid().ToString("N") + ".tmp";
                staged.Add((target, temporary, before, after));
                File.WriteAllBytes(temporary, after);
            }
            foreach (var file in staged)
            {
                byte[]? now = File.Exists(file.Target) ? File.ReadAllBytes(file.Target) : null;
                if (file.Before == null ? now != null : now == null || !file.Before.AsSpan().SequenceEqual(now))
                    throw new IOException($"Die Datei wurde zwischenzeitlich geändert: {file.Target}. Bitte erneut speichern.");
                File.Move(file.Temp, file.Target, true);
                written.Add((file.Target, file.Before, file.After));
            }
        }
        catch (Exception original)
        {
            var failures = new List<string>();
            foreach (var file in written.AsEnumerable().Reverse())
            {
                try
                {
                    if (!File.Exists(file.Target) || !File.ReadAllBytes(file.Target).AsSpan().SequenceEqual(file.After))
                        throw new IOException("Datei wurde extern geändert.");
                    if (file.Before == null) File.Delete(file.Target);
                    else File.WriteAllBytes(file.Target, file.Before);
                }
                catch (Exception e) when (e is IOException or UnauthorizedAccessException) { failures.Add(file.Target + ": " + e.Message); }
            }
            if (failures.Count > 0) throw new IOException("Speichern fehlgeschlagen; bitte diese Projektdateien prüfen:\n" + string.Join("\n", failures), original);
            throw;
        }
        finally { foreach (var file in staged) if (File.Exists(file.Temp)) File.Delete(file.Temp); }
    }
}
