using System.Security.Cryptography;
using System.Text;
using System.Text.Json;
using System.Text.Json.Serialization;

namespace Sims4Translate.Core;
public static class AtomicFile
{
    public static void Write(string path, byte[] bytes, bool backup = false)
    {
        path = Path.GetFullPath(path);
        Directory.CreateDirectory(Path.GetDirectoryName(path)!);
        string tmp = Path.Combine(Path.GetDirectoryName(path)!, "." + Path.GetFileName(path) + "." + Guid.NewGuid().ToString("N") + ".tmp");
        try
        {
            using (var s = new FileStream(tmp, FileMode.CreateNew, FileAccess.Write, FileShare.None))
            {
                s.Write(bytes);
                s.Flush(true);
            }

            if (backup && File.Exists(path))
                File.Copy(path, path + ".bak", true);
            File.Move(tmp, path, true);
        }
        finally
        {
            if (File.Exists(tmp))
                File.Delete(tmp);
        }
    }

    public static void Text(string path, string value, bool backup = false) => Write(path, new UTF8Encoding(false).GetBytes(value), backup);
}

public sealed record Settings(string Provider = "Google", int BatchSize = 100, string Model = "llama-3.1-8b-instant", string ApiKey = "")
{
    public static string NormalizeProvider(string provider) => provider.Trim().ToLowerInvariant() switch
    {
        "groq" or "groq ki" or "groqki" or "ki" or "ai" => "Groq KI",
        _ => "Google"
    };
    public static Settings Load(string path)
    {
        if (!File.Exists(path))
            return new();
        string section = "";
        var values = new Dictionary<string, string>();
        foreach (string raw in File.ReadLines(path))
        {
            string line = raw.Trim();
            if (line.Length == 0 || line.StartsWith(';') || line.StartsWith('#'))
                continue;
            if (line.StartsWith('[') && line.EndsWith(']'))
                section = line[1..^1].ToLowerInvariant();
            else if (line.IndexOf('=')is int p && p > 0)
                values[section + "." + line[..p].Trim().ToLowerInvariant()] = line[(p + 1)..].Trim();
        }

        string Get(string k, string fallback) => values.GetValueOrDefault(k, fallback);
        return new(NormalizeProvider(Get("online.provider", Get("translation.provider", "Google"))), int.TryParse(Get("online.batch_size", Get("translation.batch_size", "100")), out int n) ? Math.Clamp(n, 1, 1_000_000) : 100, Get("ai.model", "llama-3.1-8b-instant"), Get("ai.api_key", ""));
    }

    public void Save(string path)
    {
        static string Single(string s) => s.Replace("\r", "").Replace("\n", "");
        AtomicFile.Text(path, $"[online]\nprovider = {NormalizeProvider(Provider)}\nbatch_size = {Math.Clamp(BatchSize, 1, 1_000_000)}\n\n[ai]\nmodel = {Single(Model.Trim())}\napi_key = {Single(ApiKey.Trim())}\n");
    }
}

public sealed record SavedRow(string source, string german, string status);
public sealed record RecentItem(string path, string name, long last_seen, int total, int translated, int validated, int open, int review);
public sealed class UserStore
{
    public string Root { get; }
    public string DictionaryPath => Path.Combine(Root, "dictionary", "Deutsch_Master.dct");
    public string SettingsPath => Path.Combine(Root, "settings.ini");

    static readonly JsonSerializerOptions Json = new()
    {
        WriteIndented = true
    };
    public UserStore(string root)
    {
        Root = Path.GetFullPath(root);
    }

    // Kennung der Solvex-Identität; bis Version 1.0 hieß das Profil Sims4Uebersetzer.
    public const string Identifier = "de.solvex.sims4translate";
    public static string DefaultRoot => Path.Combine(LocalAppData, Identifier);
    public static string PreviousRoot => Path.Combine(LocalAppData, "Sims4Uebersetzer");
    static string LocalAppData => Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData);

    /// <summary>Verschiebt das bisherige Profil beim ersten Start an den neuen Ort, solange dort noch nichts liegt.</summary>
    public static bool TakeOverPreviousRoot(string previous, string current)
    {
        if (Directory.Exists(current) || !Directory.Exists(previous))
            return false;
        Directory.CreateDirectory(Path.GetDirectoryName(Path.GetFullPath(current))!);
        Directory.Move(previous, current);
        return true;
    }

    public List<DictionaryEntry> LoadMaster()
    {
        bool exists = File.Exists(DictionaryPath);
        var master = exists ? Dictionaries.Load(DictionaryPath) : Dictionaries.Master();
        var corrected = DictionaryQuality.CorrectKnown(master, out int changed);
        var split = ModTextStore.Split(corrected);
        if (!File.Exists(ModTextsPath))
            SaveModTexts(LoadModTexts());
        if (split.ModTexts.Count > 0)
            SaveModTexts(ModTextStore.Merge(LoadModTexts(), split.ModTexts, false));
        if (!exists || changed > 0 || split.Words.Count != master.Count)
            AtomicFile.Write(DictionaryPath, Dictionaries.Write(split.Words), exists);
        return split.Words;
    }

    public string ModTextsPath => Path.Combine(Root, "mod_texts.json");

    public List<ModTextEntry> LoadModTexts() => ModTextStore.Read(ModTextsPath);
    public void SaveModTexts(IEnumerable<ModTextEntry> entries) => ModTextStore.Save(ModTextsPath, entries);
    public void Learn(IEnumerable<TextRow> rows, bool validatedOnly = true)
    {
        var selected = rows.Where(r => (!validatedOnly || r.Status == "Validiert") && r.Source.Trim().Length > 0 && r.German.Trim().Length > 0 && DictionaryQuality.BlockReason(r.Source, r.German) == null).ToList();
        var entries = selected.Where(r => WordLexicon.IsWord(r.Source) && DictionaryQuality.CanLearn(r.Source, r.German)).Select(r => new DictionaryEntry(r.Id, r.Source, r.German));
        Dictionaries.Save(DictionaryPath, LoadMaster().Concat(entries));
        var modTexts = selected.Where(r => WordLexicon.IsModText(r.Source)).Select(r => new ModTextEntry { Id = r.Id, Source = r.Source, German = r.German, Approved = true, Reason = "Vom Nutzer als vollständig geprüft validiert." });
        SaveModTexts(ModTextStore.Merge(LoadModTexts(), modTexts));
    }

    static string Hash(string s) => Convert.ToHexStringLower(SHA1.HashData(Encoding.UTF8.GetBytes(s)));
    static string Key(TextRow r) => Hash(r.Id + "\0" + r.Source + "\0" + r.German);
    static string ValidKey(TextRow r) => Hash(LanguageRules.Normalize(r.Source) + "\0" + LanguageRules.Normalize(r.German));
    public void SaveState(IEnumerable<TextRow> rows)
    {
        var current = ReadObject<StateDocument>("package_state.json") ?? new();
        foreach (var r in rows)
        {
            if (r.Status.Length == 0)
                continue;
            current.rows[Key(r)] = new(r.Source, r.German, r.Status);
            if (r.Status == "Validiert" && r.Source.Length > 0 && r.German.Length > 0)
                current.validated_texts[ValidKey(r)] = new(r.Source, r.German, r.Status);
        }

        WriteObject("package_state.json", current);
    }

    public int RestoreState(IEnumerable<TextRow> rows)
    {
        var doc = ReadObject<StateDocument>("package_state.json");
        if (doc == null)
            return 0;
        int count = 0;
        foreach (var r in rows)
        {
            if (doc.rows.TryGetValue(Key(r), out var saved) && saved.source == r.Source && saved.german == r.German)
            {
                r.Status = saved.status;
                count++;
            }
            else if (doc.validated_texts.TryGetValue(ValidKey(r), out saved) && LanguageRules.Normalize(saved.source) == LanguageRules.Normalize(r.Source) && LanguageRules.Normalize(saved.german) == LanguageRules.Normalize(r.German))
            {
                r.Status = "Validiert";
                count++;
            }
        }

        return count;
    }

    public List<RecentItem> Recent() => ReadObject<RecentDocument>("recent_work.json")?.items ?? [];
    public void Remember(string path, IReadOnlyList<TextRow> rows)
    {
        path = Path.GetFullPath(path);
        var all = Recent().Where(r => !r.path.Equals(path, StringComparison.OrdinalIgnoreCase)).ToList();
        all.Insert(0, new(path, Path.GetFileName(path), DateTimeOffset.UtcNow.ToUnixTimeSeconds(), rows.Count, rows.Count(r => r.IsTranslated), rows.Count(r => r.Status == "Validiert"), rows.Count(r => !r.IsTranslated), rows.Count(r => r.State is "Prüfen" or "Teilweise")));
        WriteObject("recent_work.json", new RecentDocument { items = all.Take(20).ToList() });
    }

    public List<RecentItem> UnfinishedRecent()
    {
        var result = new List<RecentItem>();
        foreach (var item in Recent())
        {
            if (!File.Exists(item.path))
                continue;
            try
            {
                var rows = Path.GetExtension(item.path).Equals(".csv", StringComparison.OrdinalIgnoreCase) ? Csv.ReadRows(item.path) : PackageSession.Open(item.path).Rows;
                RestoreState(rows);
                if (rows.Any(r => !r.IsTranslated || r.State is "Prüfen" or "Teilweise"))
                    result.Add(item with { total = rows.Count, open = rows.Count(r => !r.IsTranslated), review = rows.Count(r => r.State is "Prüfen" or "Teilweise") });
            }
            catch (Exception e)when (e is IOException or InvalidDataException or UnauthorizedAccessException)
            {
                result.Add(item);
            }
        }

        return result;
    }

    T? ReadObject<T>(string name)
    {
        string path = Path.Combine(Root, name);
        if (!File.Exists(path))
            return default;
        try
        {
            return JsonSerializer.Deserialize<T>(File.ReadAllBytes(path), Json);
        }
        catch (JsonException)
        {
            throw new InvalidDataException($"Die Datei {name} ist beschädigt. Sie wurde nicht überschrieben.");
        }
    }

    void WriteObject<T>(string name, T value) => AtomicFile.Write(Path.Combine(Root, name), JsonSerializer.SerializeToUtf8Bytes(value, Json));
    public sealed class StateDocument
    {
        public int version { get; set; } = 1;
        public Dictionary<string, SavedRow> rows { get; set; } = [];
        public Dictionary<string, SavedRow> validated_texts { get; set; } = [];
    }

    public sealed class RecentDocument
    {
        public int version { get; set; } = 1;
        public List<RecentItem> items { get; set; } = [];
    }
}
