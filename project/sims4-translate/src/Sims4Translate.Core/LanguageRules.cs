using System.Text;
using System.Text.Json;
using System.Text.RegularExpressions;

namespace Sims4Translate.Core;
public static class LanguageRules
{
    static readonly JsonDocument Data = JsonDocument.Parse(typeof(LanguageRules).Assembly.GetManifestResourceStream("LanguageRules")!);
    static readonly JsonElement Root = Data.RootElement;
    static readonly Dictionary<string, string> Casefold = Map("casefold"), Parts = Map("COMPOUND_PARTS"), Compounds = Map("COMPOUND_TRANSLATIONS"), Phrases = Map("MOD_PHRASE_TRANSLATIONS");
    static readonly HashSet<string> Technical = Set("TECHNICAL_ENGLISH_WORDS"), ProtectedWords = Set("PROTECTED_CAMEL_WORDS"), Dative = Set("DATIVE_PREPOSITIONS"), Feminine = Set("FEMININE_NOUNS"), Masculine = Set("MASCULINE_NOUNS"), Neuter = Set("NEUTER_NOUNS"), Plural = Set("PLURAL_DATIVE_NOUNS");
    internal static readonly string Protected = Root.GetProperty("PROTECTED_PATTERN").GetString()!, Camel = Root.GetProperty("CAMEL_CASE_PATTERN").GetString()!, SplitCamel = Root.GetProperty("CAMEL_SPLIT_PATTERN").GetString()!;
    static Dictionary<string, string> Map(string key) => Root.GetProperty(key).EnumerateObject().ToDictionary(x => x.Name, x => x.Value.GetString()!);
    static HashSet<string> Set(string key) => Root.GetProperty(key).EnumerateArray().Select(x => x.GetString()!).ToHashSet();
    static IEnumerable<string> Words(string key) => Root.GetProperty(key).EnumerateArray().Select(x => x.GetString()!);
    public static Regex Rx(string pattern, bool ignore = false) => new(pattern, RegexOptions.CultureInvariant | (ignore ? RegexOptions.IgnoreCase : RegexOptions.None), TimeSpan.FromSeconds(2));
    static string Sub(string text, string pattern, string replacement, bool ignore = false) => Rx(pattern, ignore).Replace(text, replacement);
    static string Sub(string text, string pattern, MatchEvaluator eval, bool ignore = false) => Rx(pattern, ignore).Replace(text, eval);
    public static string Fold(string text)
    {
        var s = new StringBuilder();
        foreach (var rune in text.EnumerateRunes())
        {
            string c = rune.ToString();
            s.Append(Casefold.GetValueOrDefault(c, c.ToLowerInvariant()));
        }

        return s.ToString();
    }

    public static string Normalize(string text) => Sub(Sub(Fold(text.Trim()).Replace('’', '\'').Replace('`', '\'').Replace('“', '"').Replace('”', '"'), @"(?:\\n|/n|\r?\n)", " ", true), @"\s+", " ");
    public static bool HasLetters(string text) => Rx("[A-Za-zÄÖÜäöüß]").IsMatch(text);
    public static bool LooksGerman(string text)
    {
        string low = " " + Fold(text) + " ";
        return Words("looks_german_markers").Any(low.Contains);
    }

    public static bool PartlyEnglish(string text)
    {
        string visible = string.Join(' ', Rx(Protected).Split(text).Where((_, n) => n % 2 == 0));
        string low = " " + Fold(visible) + " ";
        return Words("_has_leftover_english_english_markers").Any(low.Contains) && Words("_has_leftover_english_german_markers").Any(low.Contains);
    }

    public static bool LooksPolishable(string text)
    {
        string low = " " + Fold(text) + " ";
        return Words("looks_polishable_german_markers").Any(low.Contains) || PartlyEnglish(text);
    }

    public static bool IsTechnical(string text)
    {
        text = text.Trim();
        if (text.Length < 4 || Rx(@"^[\W\d_]+$").IsMatch(text))
            return false;
        if (text.Contains('_') || Rx(Camel).IsMatch(text))
            return Rx(@"[^A-Za-z0-9]+").Split(text).Where(x => x.Length > 0).SelectMany(x => Rx(SplitCamel).Matches(x).Count > 0 ? Rx(SplitCamel).Matches(x).Select(m => m.Value) : new[] { x }).Any(x => Technical.Contains(Fold(x)));
        return text.Split((char[]? )null, StringSplitOptions.RemoveEmptyEntries).Select(w => Fold(w.Trim(".,!?;:()[]\"'".ToCharArray()))).Any(Technical.Contains) && !LooksGerman(text);
    }

    public static string CompoundTerms(string text)
    {
        foreach (var pair in Phrases.OrderByDescending(x => x.Key.Length))
            text = Rx(@"\b" + Regex.Escape(pair.Key) + @"\b", true).Replace(text, _ => pair.Value);
        return Sub(text, Camel, m =>
        {
            string word = m.Value;
            if (ProtectedWords.Contains(word))
                return word;
            if (Compounds.TryGetValue(word, out var direct))
                return direct;
            var parts = Rx(SplitCamel).Matches(word).Select(x => x.Value).ToArray();
            return parts.Length >= 2 && parts.All(Parts.ContainsKey) ? JoinParts(parts.Select(p => Parts[p]).ToArray()) : word;
        });
    }

    static string JoinParts(string[] parts) => parts.Length == 2 ? string.Join(parts[0].ToLowerInvariant()is "oberer" or "unterer" ? " " : "-", parts) : string.Join(' ', parts);
    internal static string Identifier(string text, IReadOnlyDictionary<string, string> exact, IReadOnlyDictionary<string, string> normalized)
    {
        if (!IsTechnical(text))
            return text;
        bool changed = false;
        string Chunk(string chunk)
        {
            if (exact.TryGetValue(Fold(chunk), out var direct) || normalized.TryGetValue(Normalize(chunk), out direct))
                return direct;
            if (Compounds.TryGetValue(chunk, out direct) || Parts.TryGetValue(chunk, out direct))
                return direct;
            var tokens = Rx(SplitCamel).Matches(chunk).Select(m => m.Value).ToArray();
            if (tokens.Length < 2)
                return chunk;
            var result = new List<string>();
            bool hit = false;
            for (int i = 0; i < tokens.Length; i++)
            {
                if (i + 1 < tokens.Length && Parts.TryGetValue(tokens[i] + tokens[i + 1], out var pair))
                {
                    result.Add(pair);
                    hit = true;
                    i++;
                }
                else if (Parts.TryGetValue(tokens[i], out var part))
                {
                    result.Add(part);
                    hit = true;
                }
                else
                    result.Add(tokens[i]);
            }

            return hit ? JoinParts(result.ToArray()) : chunk;
        }

        string result = string.Join(' ', Rx(@"[_\s]+").Split(text.Trim()).Where(s => s.Length > 0).Select(c =>
        {
            string translated = Chunk(c);
            changed |= translated != c;
            return translated;
        }));
        if (!changed)
            return text;
        result = Rx(@"\bversteckt\b").Replace(result, "Versteckt:", 1);
        result = Rx(@"\btemporär\b").Replace(result, "Temporär:", 1);
        return result.Length > 0 ? char.ToUpperInvariant(result[0]) + result[1..] : result;
    }

    public static string RepairBrand(string source, string target)
    {
        if (!Fold(source).Contains("wicked"))
            return target;
        if (Rx(@"wicked[ _-]*whims", true).IsMatch(source))
        {
            target = Sub(target, @"\b[Bb]öse(?:n|r|s|m)?\s+(?:Launen|Macken|Marotten|Wünsche|Wunsch|Whims)\b", "WickedWhims");
            target = Sub(target, @"\bWicked\s+(?:Launen|Wünsche|Whims)\b", "WickedWhims", true);
        }

        return Sub(target, @"\b[Bb]öse(?:n|r|s|m)?\b", "Wicked");
    }

    static string Prev(string text, int pos) => Fold(Rx(@"([A-Za-zÄÖÜäöüß]+)\W*$").Match(text[..pos]).Groups[1].Value);
    static string Next(string text, int pos, int n = 1) => Fold(Rx(n == 1 ? @"\W*([A-Za-zÄÖÜäöüß]+)" : @"\W*[A-Za-zÄÖÜäöüß]+\W+([A-Za-zÄÖÜäöüß]+)").Match(text[pos..]).Groups[1].Value);
    static string Objective(string text, Match m, string index) => Dative.Contains(Prev(text, m.Index)) ? $"{{M{index}.ihm}}{{F{index}.ihr}}" : $"{{M{index}.ihn}}{{F{index}.sie}}";
    static string Possessive(string text, Match m)
    {
        string ending = "e", article = m.Groups[3].Value.ToLowerInvariant();
        if (article.Length > 0)
            ending = article switch
            {
                "der" or "einer" => "er",
                "das" or "ein" => "",
                "den" or "einen" => "en",
                "dem" or "einem" => "em",
                "des" or "eines" => "es",
                _ => "e"
            };
        else
        {
            string previous = Prev(text, m.Index), next = Next(text, m.Index + m.Length), after = Next(text, m.Index + m.Length, 2);
            if (Dative.Contains(previous))
                ending = Feminine.Contains(next) ? "er" : Plural.Contains(next) ? "en" : "em";
            else if ((next.EndsWith("er") && Masculine.Contains(after)) || (next.EndsWith("es") && Neuter.Contains(after)))
                ending = "";
            else if (Feminine.Contains(next))
                ending = "e";
            else if (Masculine.Contains(next) || Neuter.Contains(next))
                ending = "";
            else if ((next.EndsWith("en") || next.EndsWith('n')) && new[]
            {
                "zwischen",
                "mit",
                "von",
                "bei"
            }.Contains(previous))
                ending = "en";
        }

        string index = m.Groups[1].Value;
        return $"{{M{index}.sein{ending}}}{{F{index}.ihr{ending}}}";
    }

    public static string Pronouns(string source, string text)
    {
        foreach (var pair in new[]
        {
            ("he", "she", "er", "sie"),
            ("He", "She", "Er", "Sie"),
            ("himself", "herself", "sich", "sich"),
            ("Himself", "Herself", "Sich", "Sich"),
            ("men", "women", "Männer", "Frauen"),
            ("man", "woman", "Mann", "Frau")
        }

        )
            text = Sub(text, @"\{M(\d+)\." + pair.Item1 + @"\}\{F\1\." + pair.Item2 + @"\}", m => $"{{M{m.Groups[1].Value}.{pair.Item3}}}{{F{m.Groups[1].Value}.{pair.Item4}}}");
        string snapshot = text;
        text = Sub(text, @"\{M(\d+)\.him\}\{F\1\.her\}", m => Objective(snapshot, m, m.Groups[1].Value), true);
        text = Sub(text, @"\{(\d+)\.SimPronounSubjective\}", m => $"{{M{m.Groups[1].Value}.er}}{{F{m.Groups[1].Value}.sie}}");
        snapshot = text;
        text = Sub(text, @"\{(\d+)\.SimPronounObjective\}", m => Objective(snapshot, m, m.Groups[1].Value));
        string article = Root.GetProperty("GERMAN_ARTICLE_PATTERN").GetString()!;
        snapshot = text;
        text = Sub(text, @"\{(\d+)\.SimPronounPossessiveDependent\}(\s+(" + article + @"))?", m => Possessive(snapshot, m), true);
        text = Sub(text, @"\{(\d+)\.SimPronounPossessiveIndependent\}", m => $"{{M{m.Groups[1].Value}.seiner}}{{F{m.Groups[1].Value}.ihrer}}");
        snapshot = text;
        text = Sub(text, @"\{M(\d+)\.his\}\{F\1\.her\}(\s+(" + article + @"))?", m => Possessive(snapshot, m), true);
        foreach (var pair in Map("_cleanup_english_pronoun_tokens_replacements"))
            text = Sub(text, @"\{([MF]\d+)\." + pair.Key + @"\}", m => $"{{{m.Groups[1].Value}.{pair.Value}}}");
        return RepairBrand(source, CompoundTerms(text));
    }

    static string Rules(string text, string key, bool ignore = false)
    {
        foreach (var pair in Root.GetProperty(key).EnumerateArray())
            text = Rx(pair[0].GetString()!, ignore).Replace(text, _ => pair[1].GetString()!);
        return text;
    }

    static string Whitespace(string text)
    {
        text = Rx(@"(?<!\\)/n").Replace(text, _ => "\\n");
        text = Rx(@"\\n(?=\S)").Replace(text, _ => "\\n ");
        text = Rx(@"(?<=\S)\\n").Replace(text, _ => " \\n");
        text = Sub(text, "[ \t]+", " ");
        text = Sub(text, @" +([,.!?;:])", "$1");
        text = Sub(text, @"([({\[]) +", "$1");
        text = Sub(text, @" +([)}\]])", "$1");
        text = Sub(text, @"\n{3,}", "\n\n");
        return string.Join('\n', text.Replace("\r\n", "\n").Replace('\r', '\n').Split('\n').Select(s => s.Trim())).Trim();
    }

    static bool Informal(string source)
    {
        string cleaned = Sub(source.Trim(), @"\s+", " ");
        string low = Fold(cleaned);
        if (cleaned.Length > 130 || Rx("[.!?]").Matches(cleaned).Count > 1)
            return false;
        return Words("_should_use_informal_ui_style_command_prefixes").Any(low.StartsWith) || (Rx(@"^[A-Za-z0-9_{}|.' -]{3,60}$").IsMatch(cleaned) && new[]
        {
            "ask",
            "listen",
            "select",
            "click",
            "enable",
            "disable",
            "set"
        }.Any(low.Contains));
    }

    public static string Polish(string source, string translated)
    {
        string text = CompoundTerms(Whitespace(Pronouns(source, translated)));
        var parts = Rx(Protected).Split(text);
        for (int i = 0; i < parts.Length; i += 2)
        {
            string part = Rules(parts[i], "_translate_common_leftover_english_replacements", true);
            part = Sub(part, @"(auf\s+)([^{}<>\[]+?)'s\s+Haut", "auf der Haut von $2");
            part = Sub(part, @"\blässt\s+(\{M\d+\.[^{}]+\}\{F\d+\.[^{}]+\})\s+kribbeln\s+vor Erregung\b", "lässt $1 vor Erregung kribbeln");
            parts[i] = part;
        }

        text = string.Concat(parts);
        text = Sub(text, @"\bauf\s+der\s+Haut\s+von\s+(\{\d+\.SimFirstName\})'s\s+Haut", "auf der Haut von $1");
        text = Sub(text, @"\bauf\s+(\{\d+\.SimFirstName\})'s\s+Haut", "auf der Haut von $1");
        text = Sub(text, @"\b([Dd]as Gefühl von Sperma) auf\s+(\{\d+\.SimFirstName\})'s\s+Haut", "$1 auf der Haut von $2");
        text = Sub(text, @"\blässt\s+(\{M\d+\.[^{}]+\}\{F\d+\.[^{}]+\})\s+kribbeln\s+vor Erregung\b", "lässt $1 vor Erregung kribbeln");
        if (Informal(source))
        {
            text = Rules(text, "_polish_google_formal_german_replacements");
            text = Sub(text, @"^Bitten Sie um (.+)$", "Um $1 bitten");
            text = Sub(text, @"^Fragen Sie nach (.+)$", "Nach $1 fragen");
            text = Sub(text, @"\bzu (aktivieren|deaktivieren|ändern)\b", "$1");
            text = Sub(text, @"\bdu dies\b", "du das");
            text = Sub(text, @"\bdu (.+?) möchten\b", "du $1 möchtest");
            text = Sub(text, @"\bDeine\b", "deine");
            text = Sub(text, @"\bDein\b", "dein");
            text = Sub(text, @"(^|[.!?]\s+)(dein|deine)\b", m => m.Groups[1].Value + char.ToUpperInvariant(m.Groups[2].Value[0]) + m.Groups[2].Value[1..]);
            if (Fold(source.Trim()).StartsWith("ask for ") && text.StartsWith("Bitte um "))
                text = "Um " + text[9..] + " bitten";
        }

        return Whitespace(RepairBrand(source, text));
    }

    public static bool GoodEntry(string source, string german)
    {
        source = source.Trim();
        german = german.Trim();
        if (source.Length == 0 || german.Length == 0 || Normalize(source) == Normalize(german) || source.Contains('\n') || german.Contains('\n'))
            return false;
        bool identifier = Rx(@"^[A-Za-z0-9_\-:. ]+$").IsMatch(source) && (source.Contains('_') || Rx(Camel).IsMatch(source) || Rx(@"\b[A-Z]{2,}\b").IsMatch(source));
        if (identifier)
            return source.Length <= 140 && german.Length <= 180;
        return source.Length <= 90 && german.Length <= 130 && Rx("[A-Za-zÄÖÜäöüß]+").Matches(source).Count <= 10 && Rx("[A-Za-zÄÖÜäöüß]+").Matches(german).Count <= 14 && Rx("[.!?]").Matches(source).Count <= 1 && !Rx(@"[.!?]\s+\w").IsMatch(source);
    }
}

public sealed class DictionaryTranslator
{
    static readonly Regex ProtectedVocabulary=LanguageRules.Rx(LanguageRules.Protected+@"|https?://[^\s<>""']+|(?:\*|[A-Za-z0-9][A-Za-z0-9_.-]*)\.(?:html?|package|cfg|ts4script|log|txt|ini|json|dct|csv)\b|\.(?:package|ts4script|cfg|ini|json|html?|txt|csv|dct)\b|\b[A-Za-z]:\\[^\r\n<>""|?*]+|\bMC\s+(?:Command\s+Center|CAS|Career|Cleaner|Clubs|Dresser|Population|Pregnancy|Tuner|Woohoo)\b|\b(?:UI\s+Cheats\s+Extension|Lot\s+51\s+Core\s+Library|WickedWhims|Lovense\s+Remote|Kaya\s+Period\s+Tracker|SimHub)\b",true);
    readonly Dictionary<string, string> exact = [], normalized = [], phrase = [];
    readonly Regex? phrases;
    public DictionaryTranslator(IEnumerable<DictionaryEntry> entries)
    {
        foreach (var e in entries)
        {
            string s = e.Source.Trim(), g = e.German.Trim();
            if (s.Length == 0 || g.Length == 0 || s == g || !WordLexicon.IsWord(s) || DictionaryQuality.BlockReason(s, g) != null)
                continue;
            exact[LanguageRules.Fold(s)] = g;
            normalized[LanguageRules.Normalize(s)] = g;
            if (s.Length >= 3 && LanguageRules.Rx("[A-Za-z]").IsMatch(s))
                phrase[LanguageRules.Normalize(s)] = g;
        }

        if (phrase.Count > 0)
            phrases = LanguageRules.Rx(@"(?<![\w{])(?:" + string.Join('|', phrase.Keys.OrderByDescending(s => s.Length).Select(s => Regex.Escape(s).Replace(@"\ ", @"(?:\s|\\n|/n)+"))) + @")(?![\w}])", true);
    }

    public (string Text, string Status)? Translate(string source)
    {
        if (DictionaryQuality.RoleTerm(source)is { } role)
            return (role, "Wörterbuch (sexuelle Rolle)");
        if (DictionaryQuality.UnderReview(source) || DictionaryQuality.IsInternalReview(source))
            return null;
        string trimmed = source.Trim();
        if (exact.TryGetValue(LanguageRules.Fold(trimmed), out var direct) || normalized.TryGetValue(LanguageRules.Normalize(trimmed), out direct))
            return (LanguageRules.Pronouns(source, direct), "Wörterbuch");
        string ReplaceWords(string value)=>phrases==null?value:phrases.Replace(value,m=>phrase[LanguageRules.Normalize(m.Value)]);
        var result=new StringBuilder();int cursor=0;
        foreach(Match match in ProtectedVocabulary.Matches(source))
        {
            result.Append(ReplaceWords(source[cursor..match.Index]));result.Append(match.Value);cursor=match.Index+match.Length;
        }
        result.Append(ReplaceWords(source[cursor..]));
        string text = result.ToString().Trim();
        if (text.Length > 0 && text != trimmed)
            return (LanguageRules.Pronouns(source, text), "Wörterbuch (Teil)");
        return null;
    }

    public int Apply(IEnumerable<TextRow> rows, bool overwrite = false)
    {
        int count = 0;
        foreach (var row in rows)
        {
            if (row.IsTranslated && !overwrite)
                continue;
            var hit = Translate(row.Source);
            if (hit.HasValue && hit.Value.Text != row.German)
            {
                row.German = hit.Value.Text;
                row.Status = hit.Value.Status;
                count++;
            }
        }

        return count;
    }
}
