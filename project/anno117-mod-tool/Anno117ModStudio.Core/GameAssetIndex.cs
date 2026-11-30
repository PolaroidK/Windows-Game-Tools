using System.Globalization;
using System.Net;
using System.Security.Cryptography;
using System.Text;
using System.Text.Json;
using System.Text.RegularExpressions;
using System.Xml;
using System.Xml.Linq;

namespace Anno117ModStudio.Core;

public record AssetRecord(string Guid, string Name, string InternalName, string Template, string BaseGuid, string NameSource)
{
    public string TemplateLabel => AssetLanguage.TechnicalName(Template);
    public string Category { get; init; } = "Weitere Spielinhalte";
    public string ClassificationReason { get; init; } = "";
    public bool IsTechnicalHelper { get; init; }
    public bool IsAttachedEffect { get; init; }
    public int RelatedEffectCount { get; init; }
    public int EditableValueCount { get; init; }
    public int SuggestedValueCount { get; init; }
    public bool IsVisibleByDefault => !IsTechnicalHelper && !IsAttachedEffect;
}
public record AssetProperty(string Path, string Element, string Value)
{
    public string Label => AssetLanguage.PropertyLabel(Path);
    public bool IsRecommended => AssetRelevance.IsRecommended(Path, Value);
    public string SourceGuid { get; init; } = "";
    public string Role { get; init; } = "Eigenschaften";
    public string? DisplayLabel { get; init; }
    public string Unit { get; init; } = "";
    public string DisplayValue => Value + (Unit.Length > 0 ? " " + Unit : "");
    public int OtherOwnerCount { get; init; }
    public string EditingLabel => DisplayLabel ?? Label;
}
public record AssetSelection(AssetRecord Asset, AssetProperty? Property)
{
    public string TargetGuid => Property is { SourceGuid.Length: > 0 } ? Property.SourceGuid : Asset.Guid;
    public XElement CreatePatch(string value)
    {
        if (Property == null) throw new InvalidDataException("Bitte eine Einstellung auswählen.");
        if (Property.Path == "/Values/Standard/GUID") throw new InvalidDataException("Die Asset-Identität ist keine Spieleinstellung.");
        return ModService.CreateModOp("replace", TargetGuid, Property.Path, Property.Element, value);
    }
}
public record RelatedEffect(string Guid, string Role);
public record GameDataManifest(string GameFolder, string Fingerprint, DateTimeOffset IndexedAt, Dictionary<string, string> Sources, int ArchiveCount);

public sealed class GameAssetIndex
{
    private readonly Dictionary<string, XElement> elements;
    private readonly Dictionary<string, string> searchText;
    private readonly Dictionary<string, AssetRecord> records;
    private readonly Dictionary<string, IReadOnlyList<AssetProperty>> directProperties;
    private readonly Dictionary<string, IReadOnlyList<RelatedEffect>> relatedEffects;
    private readonly Dictionary<string, HashSet<string>> effectOwners = [];
    public IReadOnlyList<AssetRecord> Assets { get; }
    public GameDataManifest Manifest { get; }
    public bool IsCurrent
    {
        get { try { return Fingerprint(Manifest.GameFolder) == Manifest.Fingerprint; } catch (IOException) { return false; } }
    }
    private static readonly string[] DataFiles = [ModService.AssetsPath, "data/base/config/gui/texts_german.xml", "data/base/config/export/templates.xml"];

    private GameAssetIndex(string folder, GameDataManifest manifest)
    {
        Manifest = manifest;
        var textsDoc = ReadXml(Path.Combine(folder, "texts_german.xml"));
        var texts = textsDoc.Descendants("Text").Where(t => t.Element("LineId") != null)
            .GroupBy(t => t.Element("LineId")!.Value).ToDictionary(g => g.Key, g => g.Last().Element("Text")?.Value ?? "");
        var document = ReadXml(Path.Combine(folder, "assets.xml"));
        elements = document.Descendants("Assets").Elements("Asset").Where(a => a.Element("Values")?.Element("Standard")?.Element("GUID") != null)
            .GroupBy(a => a.Element("Values")!.Element("Standard")!.Element("GUID")!.Value)
            .ToDictionary(g => g.Key, g => g.Last());
        string templateFile = Path.Combine(folder, "templates.xml");
        var templates = File.Exists(templateFile) ? ReadXml(templateFile).Descendants("Template")
            .Where(t => t.Element("Name") != null && t.Element("Properties") != null)
            .GroupBy(t => t.Element("Name")!.Value).ToDictionary(g => g.Key, g => g.Last().Element("Properties")!.Elements().Select(e => e.Name.LocalName).ToArray())
            : new Dictionary<string, string[]>();
        IEnumerable<XElement> Inheritance(string guid)
        {
            var seen = new HashSet<string>();
            while (elements.TryGetValue(guid, out var asset) && seen.Add(guid))
            {
                yield return asset;
                guid = asset.Element("BaseAssetGUID")?.Value ?? "";
            }
        }
        string FindInherited(string guid, Func<XElement, string?> get)
        {
            return Inheritance(guid).Select(get).FirstOrDefault(v => !string.IsNullOrEmpty(v)) ?? "";
        }
        directProperties = elements.ToDictionary(p => p.Key, p => (IReadOnlyList<AssetProperty>)PropertiesFor(p.Value).Select(v => v with { SourceGuid = p.Key }).ToList());
        var recordsList = elements.Select(pair =>
        {
            string id = pair.Key;
            string internalName = FindInherited(id, a => a.Element("Values")?.Element("Standard")?.Element("Name")?.Value);
            string template = FindInherited(id, a => a.Element("Template")?.Value);
            var components = Inheritance(id).SelectMany(a => a.Element("Values")?.Elements() ?? []).Select(e => e.Name.LocalName)
                .Concat(templates.GetValueOrDefault(template, [])).Distinct().ToArray();
            var classification = AssetRelevance.Classify(template, components);
            string textId = FindInherited(id, a => a.Element("Values")?.Element("Text")?.Element("OasisId")?.Value);
            string displayName = texts.GetValueOrDefault(textId, "");
            if (displayName.Length > 0) displayName = WebUtility.HtmlDecode(Regex.Replace(displayName, "<[^>]*>", ""));
            bool unnamed = string.IsNullOrWhiteSpace(internalName);
            string technical = unnamed ? $"{AssetLanguage.TechnicalName(template.Length == 0 ? "Asset" : template)} · GUID {id}" : AssetLanguage.TechnicalName(internalName);
            return new AssetRecord(id, displayName.Length == 0 ? technical : displayName, unnamed ? "Kein interner Name hinterlegt" : internalName,
                template, pair.Value.Element("BaseAssetGUID")?.Value ?? "",
                displayName.Length == 0 ? unnamed ? "Kein Spielname hinterlegt; Bezeichnung aus Vorlage und GUID" : "Technische Bezeichnung aus deutschem Glossar, gegebenenfalls aus dem Basis-Asset; unbekannte Begriffe bleiben Originalbezeichner" : "Deutscher Spieltext")
            {
                Category = classification.Category, IsTechnicalHelper = classification.IsTechnicalHelper,
                ClassificationReason = classification.Reason + (pair.Value.Element("BaseAssetGUID") != null ? " Basis-Asset berücksichtigt." : "") +
                    (templates.ContainsKey(template) ? " Komponenten aus der Spielvorlage berücksichtigt." : ""),
                EditableValueCount = directProperties[id].Count(p => p.IsRecommended)
            };
        }).OrderBy(a => a.Name, StringComparer.CurrentCultureIgnoreCase).ToList();
        records = recordsList.ToDictionary(a => a.Guid);
        var links = records.Keys.ToDictionary(id => id, id => directProperties[id]
            .Where(p => AssetEffects.LinkRole(p.Path) != null && records.TryGetValue(p.Value, out var target) && target.Category == "Boni und Effekte")
            .Select(p => new RelatedEffect(p.Value, AssetEffects.LinkRole(p.Path)!)).ToArray());
        relatedEffects = records.Keys.ToDictionary(id => id, id => AssetEffects.Traverse(id, links));
        foreach (var root in recordsList.Where(a => !a.IsTechnicalHelper && a.Category != "Boni und Effekte"))
            foreach (var effect in relatedEffects[root.Guid])
            {
                if (!effectOwners.TryGetValue(effect.Guid, out var owners)) effectOwners[effect.Guid] = owners = [];
                owners.Add(root.Guid);
            }
        Assets = recordsList.Select(a => a with
        {
            IsAttachedEffect = effectOwners.ContainsKey(a.Guid), RelatedEffectCount = relatedEffects[a.Guid].Count,
            SuggestedValueCount = a.EditableValueCount + relatedEffects[a.Guid].Sum(r => records[r.Guid].EditableValueCount)
        }).ToList();
        records = Assets.ToDictionary(a => a.Guid);
        searchText = Assets.ToDictionary(a => a.Guid, a => string.Join(" ", new[] { a }.Concat(relatedEffects[a.Guid].Select(r => records[r.Guid]))
            .Select(r => $"{r.Guid} {r.Name} {r.InternalName} {r.Template} {r.TemplateLabel} {r.Category}")));
    }

    private static XDocument ReadXml(string file)
    {
        using var reader = XmlReader.Create(file, new XmlReaderSettings { DtdProcessing = DtdProcessing.Prohibit, XmlResolver = null });
        return XDocument.Load(reader);
    }

    private static string[] Archives(string gameFolder)
    {
        string main = Path.Combine(gameFolder, "maindata");
        if (!Directory.Exists(main)) throw new DirectoryNotFoundException("Im Spielordner fehlt maindata. Wähle den Ordner mit Bin, maindata und mods.");
        return Directory.GetFiles(main, "*.rda").Where(p => Path.GetFileName(p).Equals("config.rda", StringComparison.OrdinalIgnoreCase) || Path.GetFileName(p).StartsWith("zz_patchfiles_", StringComparison.OrdinalIgnoreCase))
            .OrderByDescending(p => long.TryParse(Regex.Match(Path.GetFileName(p), @"\d+").Value, out long version) ? version : -1).ToArray();
    }

    public static string Fingerprint(string gameFolder)
    {
        string data = string.Join("\n", Archives(gameFolder).Select(p => new FileInfo(p)).Select(f => $"{f.Name}|{f.Length}|{f.LastWriteTimeUtc.Ticks}"));
        return Convert.ToHexString(SHA256.HashData(Encoding.UTF8.GetBytes(data)));
    }

    public static GameAssetIndex? LoadCache(string cacheRoot)
    {
        string manifestFile = Path.Combine(cacheRoot, "index.json");
        if (!File.Exists(manifestFile)) return null;
        var manifest = JsonSerializer.Deserialize<GameDataManifest>(File.ReadAllText(manifestFile)) ?? throw new InvalidDataException("Ungültiger Spieldatenindex.");
        return new GameAssetIndex(Path.Combine(cacheRoot, manifest.Fingerprint), manifest);
    }

    public static GameAssetIndex LoadCurrent(string gameFolder, string cacheRoot, IProgress<string>? progress = null)
    {
        string manifestFile = Path.Combine(cacheRoot, "index.json");
        if (File.Exists(manifestFile))
        {
            try
            {
                var manifest = JsonSerializer.Deserialize<GameDataManifest>(File.ReadAllText(manifestFile));
                if (manifest != null && Path.GetFullPath(manifest.GameFolder).Equals(Path.GetFullPath(gameFolder), StringComparison.OrdinalIgnoreCase) && manifest.Fingerprint == Fingerprint(gameFolder) &&
                    DataFiles.All(file => manifest.Sources.ContainsKey(file) && File.Exists(Path.Combine(cacheRoot, manifest.Fingerprint, Path.GetFileName(file)))))
                { progress?.Report("Lade aktuellen GUID-Index …"); return new GameAssetIndex(Path.Combine(cacheRoot, manifest.Fingerprint), manifest); }
            }
            catch (Exception e) when (e is JsonException or IOException or XmlException) { /* Ein unvollständiger Cache wird aus den Archiven neu aufgebaut. */ }
        }
        return Build(gameFolder, cacheRoot, progress);
    }

    public static GameAssetIndex Build(string gameFolder, string cacheRoot, IProgress<string>? progress = null)
    {
        string fingerprint = Fingerprint(gameFolder);
        string folder = Path.Combine(cacheRoot, fingerprint);
        Directory.CreateDirectory(folder);
        string[] archives = Archives(gameFolder);
        var sources = new Dictionary<string, string>();
        var needed = DataFiles.ToHashSet(StringComparer.OrdinalIgnoreCase);
        foreach (string archivePath in archives)
        {
            if (needed.Count == 0) break;
            progress?.Report("Lese " + Path.GetFileName(archivePath) + " …");
            using var archive = new RdaArchive(archivePath);
            foreach (string path in needed.ToArray())
            {
                byte[]? content = archive.ReadFile(path);
                if (content == null) continue;
                File.WriteAllBytes(Path.Combine(folder, Path.GetFileName(path)), content);
                sources[path] = Path.GetFileName(archivePath);
                needed.Remove(path);
            }
        }
        if (needed.Count > 0) throw new InvalidDataException("Diese Spieldateien wurden nicht gefunden: " + string.Join(", ", needed));
        if (fingerprint != Fingerprint(gameFolder)) throw new IOException("Die Spielarchive haben sich während des Einlesens geändert. Bitte nach Abschluss des Spielupdates erneut einlesen.");
        var manifest = new GameDataManifest(Path.GetFullPath(gameFolder), fingerprint, DateTimeOffset.Now, sources, archives.Length);
        progress?.Report("Erstelle GUID- und Namensindex …");
        var index = new GameAssetIndex(folder, manifest);
        File.WriteAllText(Path.Combine(cacheRoot, "index.json"), JsonSerializer.Serialize(manifest, new JsonSerializerOptions { WriteIndented = true }));
        return index;
    }

    public IReadOnlyList<AssetRecord> Search(string query)
    {
        query = query.Trim();
        string[] terms = query.Split(' ', StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries);
        var comparison = CultureInfo.GetCultureInfo("de-DE").CompareInfo;
        const CompareOptions options = CompareOptions.IgnoreCase | CompareOptions.IgnoreNonSpace;
        int Rank(AssetRecord asset) => query.Length == 0 ? 0 : asset.Guid == query ? 0 :
            comparison.Compare(asset.Name, query, options) == 0 ? 1 : comparison.Compare(asset.InternalName, query, options) == 0 ? 2 :
            comparison.IsPrefix(asset.Name, query, options) ? 3 : 4;
        return Assets.Where(asset => terms.All(term => comparison.IndexOf(searchText[asset.Guid], term, options) >= 0)).OrderBy(Rank).ToList();
    }

    public string AssetXml(string guid) => elements.TryGetValue(guid, out var asset) ? asset.ToString() : "";

    public IReadOnlyList<AssetProperty> Properties(string guid)
    {
        return directProperties.GetValueOrDefault(guid, []);
    }

    public IReadOnlyList<RelatedEffect> RelatedEffects(string guid) => relatedEffects.GetValueOrDefault(guid, []);

    public IReadOnlyList<AssetProperty> EditingProperties(string guid)
    {
        var sources = new[] { new RelatedEffect(guid, "Eigenschaften") }.Concat(RelatedEffects(guid));
        return sources.SelectMany(source => Properties(source.Guid).Select(p => p with
        {
            Role = source.Role,
            Unit = p.Path.EndsWith("/AmountOrPercent/Value", StringComparison.Ordinal) &&
                Properties(source.Guid).Any(flag => flag.Path == p.Path[..^"Value".Length] + "Percental" && flag.Value == "1") ? "%" : "",
            OtherOwnerCount = effectOwners.TryGetValue(source.Guid, out var owners) ? owners.Count(id => id != guid) : 0,
            DisplayLabel = DescribeProperty(p)
        })).ToList();
    }

    private string DescribeProperty(AssetProperty property)
    {
        if (property.Path.Contains("/AdditionalOutput/"))
        {
            string prefix = property.Path[..property.Path.LastIndexOf('/')];
            string product = Properties(property.SourceGuid).FirstOrDefault(p => p.Path == prefix + "/Product")?.Value ?? "";
            string label = property.Element == "Amount" ? "Menge" : property.Element == "AdditionalOutputCycle" ? "Abstand in Produktionszyklen" : property.Label;
            return "Zusatzproduktion" + (records.TryGetValue(product, out var record) ? ": " + record.Name : "") + " · " + label;
        }
        if (property.Path.EndsWith("/AmountOrPercent/Value", StringComparison.Ordinal))
        {
            string field = property.Path.Split('/')[^3];
            return AssetLanguage.TechnicalName(field) + (property.Path.Contains("/AdditionalNeedAttributes/") ? " · zusätzlicher Bedürfnisbonus" : "");
        }
        return property.Label;
    }

    private static IReadOnlyList<AssetProperty> PropertiesFor(XElement asset)
    {
        var result = new List<AssetProperty>();
        if (asset.Element("Values") is not XElement values) return result;
        void Visit(XElement element, string path)
        {
            if (!element.HasElements) { result.Add(new(path, element.Name.LocalName, element.Value)); return; }
            foreach (XElement child in element.Elements())
            {
                var siblings = element.Elements(child.Name).ToList();
                string part = child.Name.LocalName + (siblings.Count > 1 ? $"[{siblings.IndexOf(child) + 1}]" : "");
                Visit(child, path + "/" + part);
            }
        }
        Visit(values, "/Values");
        return result;
    }
}
