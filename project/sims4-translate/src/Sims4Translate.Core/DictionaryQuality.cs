using System.Collections.Concurrent;
using System.Text.Json;

namespace Sims4Translate.Core;
public sealed record DictionaryReview(string Source, string German, string Reason);
public static class DictionaryQuality
{
    sealed record Correction(string Previous, string Replacement);
    sealed record StructuralResult(string? Reason);
    static readonly JsonDocument Data = JsonDocument.Parse(typeof(DictionaryQuality).Assembly.GetManifestResourceStream("DictionaryQuality")!);
    static readonly Dictionary<string, string> Roles = Data.RootElement.GetProperty("roleTerms").EnumerateObject().GroupBy(e => LanguageRules.Normalize(e.Name)).ToDictionary(g => g.Key, g => g.First().Value.GetString()!);
    static readonly Dictionary<string, string> Held = Data.RootElement.GetProperty("review").EnumerateArray().Concat(Data.RootElement.GetProperty("removed").EnumerateArray()).ToDictionary(e => LanguageRules.Normalize(e.GetProperty("source").GetString()!), e => e.GetProperty("reason").GetString()!);
    static readonly HashSet<string> Removed = Data.RootElement.GetProperty("removed").EnumerateArray().Select(e => LanguageRules.Normalize(e.GetProperty("source").GetString()!)).ToHashSet();
    static readonly HashSet<string> InternalReview = Data.RootElement.GetProperty("review").EnumerateArray().Select(e => LanguageRules.Normalize(e.GetProperty("source").GetString()!)).Concat(Data.RootElement.GetProperty("internalModReview").EnumerateArray().Select(e=>LanguageRules.Normalize(e.GetString()!))).ToHashSet();
    static readonly Dictionary<string, Correction> Corrections = Data.RootElement.GetProperty("corrections").EnumerateArray().ToDictionary(e => LanguageRules.Normalize(e.GetProperty("source").GetString()!), e => new Correction(e.GetProperty("previous").GetString()!, e.GetProperty("replacement").GetString()!));
    static readonly ConcurrentDictionary<(string Source, string German), StructuralResult> StructuralCache = [];
    public static string? RoleTerm(string source) => Roles.GetValueOrDefault(LanguageRules.Normalize(source));
    public static bool IsRemoved(string source) => Removed.Contains(LanguageRules.Normalize(source));
    public static bool IsInternalReview(string source) => InternalReview.Contains(LanguageRules.Normalize(source));
    public static bool IsReviewedCorrection(string source, string german) => Corrections.TryGetValue(LanguageRules.Normalize(source), out var correction) && german == correction.Replacement;
    public static bool UnderReview(string source) => Held.ContainsKey(LanguageRules.Normalize(source));
    public static List<DictionaryReview> Review(IEnumerable<DictionaryEntry> entries) => entries.Select(e => new DictionaryReview(e.Source, e.German, BlockReason(e.Source, e.German) ?? "")).Where(e => e.Reason.Length > 0).ToList();
    public static string? BlockReason(string source, string german)
    {
        string key = LanguageRules.Normalize(source);
        if (Held.TryGetValue(key, out var reason))
            return reason;
        if (Corrections.TryGetValue(key, out var correction) && german == correction.Previous)
            return "Bekannte Fehlübersetzung; korrigierte Fassung verwenden.";
        return StructuralProblem(source, german);
    }

    public static string? StructuralProblem(string source, string german)
    {
        if (source.IndexOfAny(new[] { '{', '}', '<', '>', '%', '.' }) < 0 && german.IndexOfAny(new[] { '{', '}', '<', '>', '%', '.' }) < 0)
            return null;
        if (StructuralCache.Count > 20000)
            StructuralCache.Clear();
        return StructuralCache.GetOrAdd((source, german), key => new StructuralResult(InspectTokens(key.Source, key.German))).Reason;
    }

    static string? InspectTokens(string source, string german)
    {
        if (german.Count(c => c == '{') != german.Count(c => c == '}'))
            return "Beschädigte Platzhalterklammern.";
        // M/F und S/P enthalten übersetzbaren Text für Geschlecht bzw. Numerus.
        // Kategorie, Argumentindex und Anzahl bleiben dabei unverändert.
        static Dictionary<string, int> Tokens(string value) => LanguageRules.Rx(@"\{[^{}]*\}|<[^<>]*>|%[0-9.]*[A-Za-z]|\b[A-Za-z0-9][A-Za-z0-9_.-]*\.(?:html?|package|cfg|ts4script|log|txt|ini|json|dct|csv)\b").Matches(value).Select(m => LanguageRules.Rx(@"^\{([MFSP]\d+)\.[^{}]+\}$").Replace(m.Value, "{$1.VariantText}")).GroupBy(s => s).ToDictionary(g => g.Key, g => g.Count());
        var a = Tokens(LanguageRules.Pronouns(source, source));
        var original = Tokens(source);
        var b = Tokens(german);
        bool Equal(Dictionary<string, int> x) => x.Count == b.Count && x.All(p => b.TryGetValue(p.Key, out int count) && count == p.Value);
        return !Equal(a) && !Equal(original) ? "Platzhalter oder Format-Tags fehlen, sind verändert oder wurden erfunden." : null;
    }

    public static List<DictionaryEntry> CorrectKnown(IEnumerable<DictionaryEntry> entries, out int changed)
    {
        changed = 0;
        var result = new List<DictionaryEntry>();
        foreach (var entry in entries)
        {
            string key = LanguageRules.Normalize(entry.Source);
            if (Removed.Contains(key) || InternalReview.Contains(key))
            {
                changed++;
                continue;
            }

            if (Corrections.TryGetValue(key, out var correction) && entry.German == correction.Previous)
            {
                result.Add(entry with { German = correction.Replacement });
                changed++;
            }
            else
                result.Add(entry);
        }

        var existing = result.Select(e => LanguageRules.Normalize(e.Source)).ToHashSet();
        foreach (var entry in Data.RootElement.GetProperty("additions").EnumerateArray())
        {
            string source = entry.GetProperty("source").GetString()!;
            if (existing.Add(LanguageRules.Normalize(source)))
            {
                result.Add(new("curated-role", source, entry.GetProperty("german").GetString()!));
                changed++;
            }
        }

        return result;
    }

    public static bool CanLearn(string source, string german) => !IsInternalReview(source) && LanguageRules.GoodEntry(source, german) && BlockReason(source, german) == null;
}
