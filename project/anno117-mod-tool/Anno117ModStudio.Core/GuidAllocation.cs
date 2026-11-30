using System.Globalization;
using System.Net.Http;
using System.Text.RegularExpressions;
using System.Xml;
using System.Xml.Linq;

namespace Anno117ModStudio.Core;

public sealed record GuidRange(long Start, long End, string Owner)
{
    public static GuidRange Personal { get; } = new(GuidPolicy.PersonalStart, GuidPolicy.PersonalEnd, "Privat");
    public bool IsPersonal => Start == GuidPolicy.PersonalStart && End == GuidPolicy.PersonalEnd;
    public string Label => $"{Owner}: {Start:N0}–{End:N0}";
    public override string ToString() => Label;
    public void Validate()
    {
        if (!GuidPolicy.IsModdingGuid(Start) || !GuidPolicy.IsModdingGuid(End) || Start > End ||
            (!IsPersonal && Start <= GuidPolicy.PersonalEnd && End >= GuidPolicy.PersonalStart))
            throw new InvalidDataException("Der GUID-Bereich ist ungültig oder überschneidet sich mit dem Privatbereich.");
    }
}

public static partial class GuidRangeCatalog
{
    public const string DownloadUrl = "https://raw.githubusercontent.com/anno-mods/GuidRanges/main/117/guids.md";
    private static readonly HttpClient Client = new() { Timeout = TimeSpan.FromSeconds(15) };
    [GeneratedRegex(@"^\|\s*(?<owner>[^|]+)\|\s*(?<start>[\d.]+)\s*\|\s*(?<end>[\d.]+)\s*\|", RegexOptions.Multiline)]
    private static partial Regex RowPattern();
    public static IReadOnlyList<GuidRange> Parse(string markdown) => RowPattern().Matches(markdown)
        .Select(m => new GuidRange(long.Parse(m.Groups["start"].Value.Replace(".", ""), CultureInfo.InvariantCulture), long.Parse(m.Groups["end"].Value.Replace(".", ""), CultureInfo.InvariantCulture), m.Groups["owner"].Value.Trim().Trim('*', '_')))
        .Where(r => GuidPolicy.IsModdingGuid(r.Start) && GuidPolicy.IsModdingGuid(r.End) && r.Start <= r.End).ToArray();
    public static async Task<IReadOnlyList<GuidRange>> LoadAsync(CancellationToken cancellationToken = default)
    {
        var ranges = Parse(await Client.GetStringAsync(DownloadUrl, cancellationToken));
        if (ranges.Count == 0) throw new InvalidDataException("Die Community-GUID-Liste enthält keine lesbaren Bereiche.");
        return ranges;
    }
    public static IReadOnlyList<GuidRange> ForOwner(IEnumerable<GuidRange> ranges, string owner) => ranges
        .Where(r => !r.IsPersonal && !r.Owner.Contains("reserved", StringComparison.OrdinalIgnoreCase) && !r.Owner.Contains("Map Editor", StringComparison.OrdinalIgnoreCase) &&
            r.Owner.Split('/', StringSplitOptions.TrimEntries).Any(name => name.Equals(owner.Trim(), StringComparison.OrdinalIgnoreCase))).ToArray();
}

public sealed record GuidAvailability(long NextGuid, int OccupiedCount, int FileCount, IReadOnlyList<string> Folders, int TextFallbackCount = 0);

public static partial class GuidAllocation
{
    private static readonly HashSet<string> Excluded = new(StringComparer.OrdinalIgnoreCase)
        { ".git", ".vs", ".studio-backups", ".anno-mod-studio", ".cache", "bin", "obj", "build", "dist" };
    [GeneratedRegex(@"(?<![0-9])([0-9]{10})(?:\s*-\s*([0-9]{10}))?(?![0-9])")]
    private static partial Regex NumberPattern();

    public static GuidAvailability Scan(GuidRange range, IEnumerable<string> folders, IEnumerable<long>? gameGuids = null)
    {
        range.Validate();
        var occupied = new HashSet<long>((gameGuids ?? []).Where(n => n >= range.Start && n <= range.End));
        var intervals = new List<(long Start, long End)>();
        var visited = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
        var files = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
        int fallbacks = 0;
        void ReadNumbers(string text)
        {
            foreach (Match match in NumberPattern().Matches(text))
            {
                long start = long.Parse(match.Groups[1].Value, CultureInfo.InvariantCulture);
                if (match.Groups[2].Success)
                {
                    long end = long.Parse(match.Groups[2].Value, CultureInfo.InvariantCulture);
                    if (start <= end && start <= range.End && end >= range.Start) intervals.Add((Math.Max(start, range.Start), Math.Min(end, range.End)));
                }
                else if (start >= range.Start && start <= range.End) occupied.Add(start);
            }
        }
        void Visit(string folder)
        {
            folder = Path.GetFullPath(folder);
            if (!visited.Add(folder) || !Directory.Exists(folder)) return;
            if (File.GetAttributes(folder).HasFlag(FileAttributes.ReparsePoint)) throw new InvalidDataException($"GUID-Prüfung: Verknüpften Ordner separat als echtes Verzeichnis wählen: {folder}");
            foreach (string entry in Directory.EnumerateFileSystemEntries(folder))
            {
                if (Directory.Exists(entry)) { if (!Excluded.Contains(Path.GetFileName(entry))) Visit(entry); continue; }
                string extension = Path.GetExtension(entry).ToLowerInvariant();
                if (extension is not (".xml" or ".include" or ".lua" or ".json" or ".jsonc") || !files.Add(entry)) continue;
                if (File.GetAttributes(entry).HasFlag(FileAttributes.ReparsePoint)) throw new InvalidDataException($"GUID-Prüfung: Verknüpfte Datei kann nicht sicher geprüft werden: {entry}");
                try
                {
                    if (extension is ".xml" or ".include")
                    {
                        string content = File.ReadAllText(entry);
                        try
                        {
                            using var text = new StringReader(content);
                            using var reader = XmlReader.Create(text, new XmlReaderSettings { DtdProcessing = DtdProcessing.Prohibit, XmlResolver = null });
                            var document = XDocument.Load(reader);
                            foreach (var element in document.Descendants())
                            {
                                foreach (var attribute in element.Attributes()) ReadNumbers(attribute.Value);
                                if (!element.HasElements) ReadNumbers(element.Value);
                            }
                        }
                        catch (XmlException) { ReadNumbers(content); fallbacks++; }
                    }
                    else ReadNumbers(File.ReadAllText(entry));
                }
                catch (Exception e) when (e is IOException or UnauthorizedAccessException or XmlException)
                { throw new InvalidDataException($"GUID-Prüfung unvollständig: {entry}\n{e.Message}", e); }
            }
        }
        var roots = folders.Where(p => !string.IsNullOrWhiteSpace(p)).Select(Path.GetFullPath).Distinct(StringComparer.OrdinalIgnoreCase).ToArray();
        foreach (string folder in roots) Visit(folder);
        long candidate = range.Start;
        foreach (var interval in intervals.Concat(occupied.Select(n => (Start: n, End: n))).OrderBy(i => i.Start))
        {
            if (interval.Start > candidate) break;
            candidate = Math.Max(candidate, interval.End + 1);
        }
        if (candidate > range.End) throw new InvalidDataException("Der GUID-Bereich ist vollständig belegt. Bitte einen weiteren eigenen Bereich reservieren.");
        return new(candidate, occupied.Count, files.Count, roots, fallbacks);
    }
}
