using System.IO.Compression;
using System.Text;
using System.Text.Json;
using System.Text.Json.Nodes;
using System.Text.RegularExpressions;
using System.Xml;
using System.Xml.Linq;

namespace Anno117ModStudio.Core;

public static partial class ModService
{
    public const string AssetsPath = "data/base/config/export/assets.xml";
    private static readonly JsonDocumentOptions JsonOptions = new()
    {
        CommentHandling = JsonCommentHandling.Skip, AllowTrailingCommas = true
    };
    private static readonly HashSet<string> Excluded = new(StringComparer.OrdinalIgnoreCase)
        { ".git", ".vs", ".studio-backups", "bin", "obj" };

    [GeneratedRegex(@"^[A-Za-z0-9][A-Za-z0-9_-]*$")]
    private static partial Regex IdPattern();
    [GeneratedRegex(@"^\d+\.\d+(?:\.\d+)?$")]
    private static partial Regex VersionPattern();

    public static JsonObject ReadMetadata(string path) =>
        JsonNode.Parse(File.ReadAllText(path, Encoding.UTF8), documentOptions: JsonOptions) as JsonObject
        ?? throw new InvalidDataException("Die Modinfo muss ein JSON-Objekt enthalten.");

    public static string? FindMetadata(string folder) =>
        new[] { "modinfo.json", "modinfo.jsonc" }.Select(p => Path.Combine(folder, p)).FirstOrDefault(File.Exists);

    public static string Localized(JsonNode? value, string fallback = "") => value is JsonObject o
        ? o["German"]?.ToString() is { Length: > 0 } de ? de : o["English"]?.ToString() ?? fallback
        : value?.ToString() ?? fallback;

    public static string ResolveChild(string root, string relative)
    {
        if (string.IsNullOrWhiteSpace(relative) || Path.IsPathRooted(relative) || relative.Contains(':'))
            throw new InvalidDataException("Bitte einen relativen Pfad innerhalb des Projekts angeben.");
        string fullRoot = Path.GetFullPath(root).TrimEnd(Path.DirectorySeparatorChar) + Path.DirectorySeparatorChar;
        string target = Path.GetFullPath(Path.Combine(fullRoot, relative));
        if (!target.StartsWith(fullRoot, StringComparison.OrdinalIgnoreCase))
            throw new InvalidDataException("Der Pfad liegt außerhalb des Projektordners.");
        for (var current = new DirectoryInfo(Path.GetDirectoryName(target)!); current != null; current = current.Parent)
        {
            if (current.Exists && current.Attributes.HasFlag(FileAttributes.ReparsePoint))
                throw new InvalidDataException("Verknüpfte Projektordner werden nicht bearbeitet.");
            if (string.Equals(current.FullName.TrimEnd(Path.DirectorySeparatorChar), fullRoot.TrimEnd(Path.DirectorySeparatorChar), StringComparison.OrdinalIgnoreCase)) break;
        }
        if (File.Exists(target) && File.GetAttributes(target).HasFlag(FileAttributes.ReparsePoint))
            throw new InvalidDataException("Verknüpfte Dateien werden nicht bearbeitet.");
        return target;
    }

    public static string CreateProject(string parent, NewModOptions options)
    {
        if (!IdPattern().IsMatch(options.Id)) throw new InvalidDataException("Die ModID muss aus ASCII-Buchstaben, Zahlen, Bindestrichen oder Unterstrichen bestehen.");
        if (!VersionPattern().IsMatch(options.Version)) throw new InvalidDataException("Die Version muss zum Beispiel 1.0 lauten.");
        if (string.IsNullOrWhiteSpace(options.Name) || string.IsNullOrWhiteSpace(options.Creator))
            throw new InvalidDataException("Name und Ersteller sind erforderlich.");
        if (!new[] { "unchanged", "easier", "harder", "cheat" }.Contains(options.Difficulty))
            throw new InvalidDataException("Ungültiger Schwierigkeitsgrad.");
        string root = ResolveChild(parent, options.Id);
        if (Directory.Exists(root) || File.Exists(root)) throw new IOException("Dieses Mod-Projekt existiert bereits.");
        var metadata = new JsonObject
        {
            ["Anno"] = 8, ["ModID"] = options.Id, ["Version"] = options.Version,
            ["Difficulty"] = options.Difficulty,
            ["ModName"] = new JsonObject { ["English"] = options.Name, ["German"] = options.Name },
            ["Category"] = new JsonObject { ["English"] = options.Category, ["German"] = AssetLanguage.CategoryLabel(options.Category) },
            ["Description"] = new JsonObject { ["English"] = options.Description, ["German"] = options.Description },
            ["CreatorName"] = options.Creator,
            ["GameSetup"] = new JsonObject
            {
                ["RequiresNewGame"] = options.RequiresNewGame, ["SafeToRemove"] = options.SafeToRemove,
                ["Multiplayer"] = options.Multiplayer, ["Campaign"] = options.Campaign
            },
            ["Dependencies"] = new JsonObject
            {
                ["Require"] = new JsonArray(), ["Optional"] = new JsonArray(), ["LoadAfter"] = new JsonArray(),
                ["Deprecate"] = new JsonArray(), ["Incompatible"] = new JsonArray()
            }
        };
        Directory.CreateDirectory(root);
        WriteText(root, "modinfo.json", metadata.ToJsonString(new JsonSerializerOptions { WriteIndented = true, Encoder = System.Text.Encodings.Web.JavaScriptEncoder.UnsafeRelaxedJsonEscaping }) + "\n");
        WriteText(root, AssetsPath, "<ModOps>\n  <!-- Änderungen mit dem ModOp-Assistenten ergänzen. -->\n</ModOps>\n");
        return root;
    }

    public static void WriteText(string root, string relative, string content)
    {
        string target = ResolveChild(root, relative);
        Directory.CreateDirectory(Path.GetDirectoryName(target)!);
        string temporary = target + "." + Guid.NewGuid().ToString("N") + ".tmp";
        try
        {
            File.WriteAllText(temporary, content, new UTF8Encoding(false));
            File.Move(temporary, target, true);
        }
        finally { if (File.Exists(temporary)) File.Delete(temporary); }
    }

    public static IReadOnlyList<string> ProjectFiles(string root)
    {
        var files = new List<string>();
        void Walk(string folder)
        {
            foreach (string path in Directory.EnumerateFileSystemEntries(folder).Order(StringComparer.OrdinalIgnoreCase))
            {
                if (File.GetAttributes(path).HasFlag(FileAttributes.ReparsePoint))
                    throw new InvalidDataException($"Verknüpfte Datei oder Ordner im Projekt: {path}");
                if (Directory.Exists(path))
                {
                    if (!Excluded.Contains(Path.GetFileName(path))) Walk(path);
                }
                else if (!path.EndsWith(".tmp", StringComparison.OrdinalIgnoreCase)) files.Add(Path.GetRelativePath(root, path));
            }
        }
        Walk(root);
        return files;
    }

    public static IReadOnlyList<ValidationIssue> Validate(string root)
    {
        var issues = new List<ValidationIssue>();
        string? metadataPath = FindMetadata(root);
        if (metadataPath == null) issues.Add(new("modinfo.json", "Modinfo fehlt im Hauptordner."));
        else
        {
            try
            {
                var m = ReadMetadata(metadataPath);
                string file = Path.GetFileName(metadataPath);
                if (m["Anno"]?.ToString() != "8") issues.Add(new(file, "Anno muss für Anno 117 den Wert 8 haben."));
                string id = m["ModID"]?.ToString() ?? "";
                if (string.IsNullOrWhiteSpace(id) || id.IndexOfAny(Path.GetInvalidFileNameChars()) >= 0)
                    issues.Add(new(file, "ModID fehlt oder enthält ungültige Zeichen."));
                if (!VersionPattern().IsMatch(m["Version"]?.ToString() ?? ""))
                    issues.Add(new(file, "Version sollte dem Schema X.X entsprechen, zum Beispiel 1.0. Vorhandene dreiteilige Mod-Versionen werden ebenfalls unterstützt.", false));
                if (!new[] { "unchanged", "easier", "harder", "cheat" }.Contains(m["Difficulty"]?.ToString()))
                    issues.Add(new(file, "Difficulty muss unchanged, easier, harder oder cheat sein."));
                foreach (string key in new[] { "ModName", "Category" })
                    if (m[key] is not JsonObject localized || string.IsNullOrWhiteSpace(localized["English"]?.ToString()))
                        issues.Add(new(file, $"{key}.English fehlt."));
            }
            catch (Exception e) when (e is JsonException or IOException or InvalidDataException)
            { issues.Add(new(Path.GetFileName(metadataPath), e.Message)); }
        }
        foreach (string relative in ProjectFiles(root).Where(p => p.EndsWith(".xml", StringComparison.OrdinalIgnoreCase)))
        {
            try
            {
                var document = ReadXml(ResolveChild(root, relative));
                if (Path.GetFileName(relative).Equals("assets.xml", StringComparison.OrdinalIgnoreCase) && document.Root?.Name.LocalName != "ModOps")
                    issues.Add(new(relative, "Eine assets.xml mit Patches muss ModOps als Wurzelelement verwenden."));
                foreach (var asset in document.Descendants("Asset"))
                {
                    string? ownGuid = asset.Element("Values")?.Element("Standard")?.Element("GUID")?.Value;
                    if (ownGuid != null && (!long.TryParse(ownGuid, out long number) || !GuidPolicy.IsModdingGuid(number)))
                        issues.Add(new(relative, $"Neues Asset {ownGuid}: Die neue GUID liegt außerhalb des sicheren Modding-Bereichs 1.337.471.142–2.147.483.647. Bestehende Mod-GUIDs nicht ohne Prüfung ändern.", false));
                }
            }
            catch (Exception e) when (e is XmlException or IOException or InvalidDataException)
            { issues.Add(new(relative, e.Message)); }
        }
        if (!File.Exists(Path.Combine(root, AssetsPath)))
            issues.Add(new("", "Keine assets.xml gefunden. Für reine Script-, Textur- oder Textmods kann das beabsichtigt sein.", false));
        issues.Add(new("", "GUID-Ziele, XPath-Treffer und Verhalten im Spiel werden durch diese Strukturprüfung nicht bestätigt.", false));
        return issues;
    }

    private static XDocument ReadXml(string path)
    {
        using var reader = XmlReader.Create(path, new XmlReaderSettings { DtdProcessing = DtdProcessing.Prohibit, XmlResolver = null });
        return XDocument.Load(reader, LoadOptions.SetLineInfo);
    }

    public static XElement CreateModOp(string type, string guid, string path, string tag, string value)
    {
        if (!new[] { "merge", "replace", "remove", "add" }.Contains(type)) throw new InvalidDataException("Ungültige ModOp-Aktion.");
        if (!long.TryParse(guid, out long numericGuid) || numericGuid <= 0 || numericGuid > int.MaxValue) throw new InvalidDataException("Bitte eine positive Asset-GUID bis 2.147.483.647 angeben.");
        if (string.IsNullOrWhiteSpace(path) || !path.StartsWith('/')) throw new InvalidDataException("Der Zielpfad muss mit / beginnen und bei Legacy-ModOps /Values/ enthalten.");
        var op = new XElement("ModOp", new XAttribute("Type", type), new XAttribute("GUID", guid), new XAttribute("Path", path));
        if (type != "remove")
        {
            XmlConvert.VerifyNCName(tag);
            op.Add(new XElement(tag, value));
        }
        return op;
    }

    public static void AppendModOp(string root, XElement operation)
    {
        string target = ResolveChild(root, AssetsPath);
        var doc = File.Exists(target) ? ReadXml(target) : new XDocument(new XElement("ModOps"));
        if (doc.Root?.Name.LocalName != "ModOps") throw new InvalidDataException("Das XML-Wurzelelement muss ModOps heißen.");
        doc.Root.Add(operation);
        WriteText(root, AssetsPath, doc.ToString() + "\n");
    }

    public static void Package(string root, string output)
    {
        string source = Path.GetFullPath(root).TrimEnd(Path.DirectorySeparatorChar) + Path.DirectorySeparatorChar;
        string target = Path.GetFullPath(output);
        if (target.StartsWith(source, StringComparison.OrdinalIgnoreCase))
            throw new InvalidDataException("Das ZIP muss außerhalb des Mod-Projekts gespeichert werden.");
        var files = ProjectFiles(root);
        string temporary = target + "." + Guid.NewGuid().ToString("N") + ".tmp";
        try
        {
            using (var zip = ZipFile.Open(temporary, ZipArchiveMode.Create))
                foreach (string relative in files)
                    zip.CreateEntryFromFile(ResolveChild(root, relative), (Path.GetFileName(root) + "/" + relative.Replace('\\', '/')), CompressionLevel.Optimal);
            File.Move(temporary, target, true);
        }
        finally { if (File.Exists(temporary)) File.Delete(temporary); }
    }

    public static string CloneProject(string source, string parent, string name)
    {
        string target = ResolveChild(parent, name);
        if (Directory.Exists(target) || File.Exists(target)) throw new IOException("Der Zielordner existiert bereits.");
        CopyProject(source, target);
        return target;
    }

    private static void CopyProject(string source, string target)
    {
        var files = ProjectFiles(source);
        Directory.CreateDirectory(target);
        foreach (string relative in files)
        {
            string output = ResolveChild(target, relative);
            Directory.CreateDirectory(Path.GetDirectoryName(output)!);
            File.Copy(ResolveChild(source, relative), output, false);
        }
    }

    public static DeploymentResult Deploy(string root, string modsRoot, bool overwrite)
    {
        if (!Path.GetFileName(Path.GetFullPath(modsRoot).TrimEnd(Path.DirectorySeparatorChar)).Equals("mods", StringComparison.OrdinalIgnoreCase))
            throw new InvalidDataException("Bitte den Mods-Unterordner mit dem Namen mods wählen. Andere Spielordner werden nicht als Installationsziel akzeptiert.");
        if (FindMetadata(root) == null) throw new InvalidDataException("Das Projekt enthält keine Modinfo.");
        if (Validate(root).Any(i => i.IsError)) throw new InvalidDataException("Vor der Installation müssen die Strukturfehler behoben werden.");
        string target = ResolveChild(modsRoot, Path.GetFileName(Path.GetFullPath(root).TrimEnd(Path.DirectorySeparatorChar)));
        string source = Path.GetFullPath(root).TrimEnd(Path.DirectorySeparatorChar);
        string targetFull = Path.GetFullPath(target).TrimEnd(Path.DirectorySeparatorChar);
        if (source.Equals(targetFull, StringComparison.OrdinalIgnoreCase) || source.StartsWith(targetFull + Path.DirectorySeparatorChar, StringComparison.OrdinalIgnoreCase) || targetFull.StartsWith(source + Path.DirectorySeparatorChar, StringComparison.OrdinalIgnoreCase))
            throw new InvalidDataException("Quellprojekt und Installationsziel müssen getrennte Ordner sein.");
        if (Directory.Exists(target) && !overwrite) throw new IOException("Die Mod ist schon installiert.");
        string parent = Path.GetDirectoryName(Path.GetFullPath(modsRoot))!;
        string job = Path.Combine(parent, ".anno-mod-studio", Guid.NewGuid().ToString("N"));
        string stage = Path.Combine(job, "stage");
        string? backup = null;
        CopyProject(root, stage);
        Directory.CreateDirectory(modsRoot);
        if (Directory.Exists(target))
        {
            backup = Path.Combine(parent, ".anno-mod-studio", "Backups", Path.GetFileName(target) + "-" + DateTime.Now.ToString("yyyyMMdd-HHmmss") + "-" + Guid.NewGuid().ToString("N")[..6]);
            Directory.CreateDirectory(Path.GetDirectoryName(backup)!);
            Directory.Move(target, backup);
        }
        try { Directory.Move(stage, target); }
        catch
        {
            if (backup != null && !Directory.Exists(target)) Directory.Move(backup, target);
            throw;
        }
        if (Directory.Exists(job) && !Directory.EnumerateFileSystemEntries(job).Any()) Directory.Delete(job);
        return new(target, backup);
    }
}
