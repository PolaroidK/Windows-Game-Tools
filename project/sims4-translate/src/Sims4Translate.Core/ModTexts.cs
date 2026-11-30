using System.ComponentModel;
using System.Runtime.CompilerServices;
using System.Text.Json;

namespace Sims4Translate.Core;
public static class WordLexicon
{
    static readonly HashSet<string> FixedTerms = new(new[] { "body hair", "body count", "birth control", "sex drive", "sex appeal", "hot tub", "make up", "woo hoo", "non binary", "one night stand" }.Concat(ReadFixedTerms()), StringComparer.OrdinalIgnoreCase);
    static IEnumerable<string> ReadFixedTerms()
    {
        using var stream=typeof(WordLexicon).Assembly.GetManifestResourceStream("LexicalTerms")!;
        return JsonSerializer.Deserialize<string[]>(stream)??[];
    }
    static readonly HashSet<string> SexualTerms = new(new[] { "DomTop", "PowerBottom", "SubBottom", "GayBear" }, StringComparer.Ordinal);
    public static bool IsWord(string source)
    {
        string text = source.Trim();
        if (FixedTerms.Contains(LanguageRules.Normalize(text)) || SexualTerms.Contains(text))
            return true;
        if (LanguageRules.Rx("[a-z][A-Z]").IsMatch(text))
            return false;
        return LanguageRules.Rx(@"^[\p{L}\p{M}]+(?:['’\-][\p{L}\p{M}]+)*[!?]?$").IsMatch(text);
    }

    public static bool IsModText(string source)
    {
        if (IsWord(source) || DictionaryQuality.IsRemoved(source) || DictionaryQuality.IsInternalReview(source))
            return false;
        // Lesbare Menü- und Debugtexte sind eigenständige Modtexte. Reine
        // Trennlinien und technische Kennungen sind keine Übersetzungseinheit.
        string branches = LanguageRules.Rx(@"\{[MFSP]\d+\.([^{}]+)\}").Replace(source, " $1 ");
        string visible = LanguageRules.Rx(@"\{[^{}]*\}|<[^<>]*>|%[0-9.]*[A-Za-z]").Replace(branches, "");
        if (!visible.Any(char.IsLetter))
            return false;
        int words = LanguageRules.Rx(@"[\p{L}\p{M}]+").Matches(visible).Count;
        if (source.Contains('_') && words < 9)
            return false;
        if (LanguageRules.Rx(@"(?:Placeholder Name|^Trait_|^Hidden[_A-Z]|^Hidden Cum\b|^TempCum|^Cum[A-Z]|^ExtraCum|^Buff_|^WWOutcome|^SeenWith|^SexAlluring|\bL18N\b)").IsMatch(source))
            return false;
        if (words <= 1 && LanguageRules.Rx("[a-z][A-Z]").IsMatch(visible) && !LanguageRules.Rx(@"^#[\p{L}\p{M}]+$|^ElectroStimulation [12]$").IsMatch(visible))
            return false;
        return true;
    }
}

public sealed class ModTextEntry : INotifyPropertyChanged
{
    public string Id { get; set; } = "";
    public string Source { get; set; } = "";

    string german = "";
    bool approved;
    public string German
    {
        get => german;
        set
        {
            if (value == german)
                return;
            german = value;
            approved = false;
            Notify();
            Notify(nameof(Approved));
            Notify(nameof(State));
        }
    }

    public bool Approved
    {
        get => approved;
        set
        {
            if (value == approved)
                return;
            approved = value;
            Notify();
            Notify(nameof(State));
        }
    }

    public string Reason { get; set; } = "Aus Altbestand – sprachlich noch nicht geprüft.";

    [System.Text.Json.Serialization.JsonIgnore]
    public string State => Approved ? "Geprüft" : "Prüfen";

    public event PropertyChangedEventHandler? PropertyChanged;
    void Notify([CallerMemberName] string? property = null) => PropertyChanged?.Invoke(this, new(property));
    public ModTextEntry Clone() => new()
    {
        Id = Id,
        Source = Source,
        German = German,
        Approved = Approved,
        Reason = Reason
    };
}

public sealed class ModTextDocument
{
    public int Version { get; set; } = 1;
    public List<ModTextEntry> Entries { get; set; } = [];
}

public sealed record VocabularySplit(List<DictionaryEntry> Words, List<ModTextEntry> ModTexts, List<DictionaryEntry> Rejected);
public static class ModTextStore
{
    static readonly JsonSerializerOptions Json = new()
    {
        WriteIndented = true
    };
    public static string? ApprovalProblem(ModTextEntry entry)
    {
        if (!WordLexicon.IsModText(entry.Source))
            return "Keine geeignete vollständige Modtext-Einheit.";
        if (string.IsNullOrWhiteSpace(entry.German))
            return "Die deutsche Übersetzung fehlt.";
        return DictionaryQuality.BlockReason(entry.Source, entry.German);
    }

    public static List<ModTextEntry> Seed()
    {
        using var stream = typeof(ModTextStore).Assembly.GetManifestResourceStream("ModTexts")!;
        return (JsonSerializer.Deserialize<ModTextDocument>(stream, Json) ?? new()).Entries;
    }

    public static List<ModTextEntry> Read(string path)
    {
        if (!File.Exists(path))
            return Seed();
        try
        {
            var document = JsonSerializer.Deserialize<ModTextDocument>(File.ReadAllBytes(path), Json) ?? throw new InvalidDataException("Modtext-Speicher ist leer.");
            if (document.Version != 1 || document.Entries == null || document.Entries.Any(e => e == null || e.Source == null || e.German == null))
                throw new InvalidDataException("Modtext-Speicher hat ein unbekanntes Format.");
            return Merge([], document.Entries);
        }
        catch (JsonException)
        {
            throw new InvalidDataException("Modtext-Speicher ist beschädigt und wurde nicht überschrieben.");
        }
    }

    public static void Save(string path, IEnumerable<ModTextEntry> entries)
    {
        var bytes = JsonSerializer.SerializeToUtf8Bytes(new ModTextDocument { Entries = Merge([], entries) }, Json);
        if (File.Exists(path) && File.ReadAllBytes(path).SequenceEqual(bytes))
            return;
        AtomicFile.Write(path, bytes, File.Exists(path));
    }

    public static List<ModTextEntry> Merge(IEnumerable<ModTextEntry> existing, IEnumerable<ModTextEntry> incoming, bool preferIncomingApproved = true)
    {
        var merged = new Dictionary<string, ModTextEntry>();
        foreach (var entry in existing.Concat(incoming))
        {
            if (!WordLexicon.IsModText(entry.Source))
                continue;
            var candidate = entry.Clone();
            string? problem = ApprovalProblem(candidate);
            if (candidate.Approved && problem != null)
            {
                candidate.Approved = false;
                candidate.Reason = problem;
            }

            string key = LanguageRules.Normalize(candidate.Source);
            if (!merged.TryGetValue(key, out var old) || candidate.Approved && (!old.Approved || preferIncomingApproved))
                merged[key] = candidate;
        }

        return merged.Values.OrderBy(e => LanguageRules.Fold(e.Source), StringComparer.Ordinal).ToList();
    }

    public static VocabularySplit Split(IEnumerable<DictionaryEntry> entries)
    {
        var words = new List<DictionaryEntry>();
        var texts = new List<ModTextEntry>();
        var rejected = new List<DictionaryEntry>();
        foreach (var entry in entries)
        {
            if (DictionaryQuality.IsInternalReview(entry.Source) || DictionaryQuality.IsRemoved(entry.Source))
            {
                rejected.Add(entry);
                continue;
            }
            if (WordLexicon.IsWord(entry.Source))
                words.Add(entry);
            else if (WordLexicon.IsModText(entry.Source))
            {
                bool approved = DictionaryQuality.IsReviewedCorrection(entry.Source, entry.German) && DictionaryQuality.StructuralProblem(entry.Source, entry.German) == null;
                texts.Add(new() { Id = entry.Id, Source = entry.Source, German = entry.German, Approved = approved, Reason = approved ? "Inhaltlich geprüfte Korrektur." : DictionaryQuality.StructuralProblem(entry.Source, entry.German) ?? "Aus Altbestand – sprachlich noch nicht geprüft." });
            }
            else
                rejected.Add(entry);
        }

        return new(Dictionaries.Merge(words), Merge([], texts), rejected);
    }
}
