using System.Text.Json;
using Sims4Translate.Core;

namespace Sims4Translate.Tests;

/// <summary>Übernommene Sprachregeln und die Wörterbuchhilfe für Teilübersetzungen.</summary>
[Trait(Kategorie.Name, Kategorie.Sprachregeln)]
public sealed class SprachregelnTests : Testbasis
{
    [Fact(DisplayName = "Sexuelle Rollen ohne doppelte TOP-/Top-Einträge")]
    public void SexuelleRollenOhneDoppelteTOPTopEintraege()
    {
        var tr = new DictionaryTranslator(Dictionaries.Master());
        Eq("Top", tr.Translate("TOP")!.Value.Text);
        Eq("Bottom", tr.Translate("BTTM")!.Value.Text);
        Eq("Bottom", tr.Translate("Bottom")!.Value.Text);
        Eq("Top", tr.Translate("top")!.Value.Text);
        Eq("Bottom", tr.Translate("bottom")!.Value.Text);
        Check(new TextRow { Source = "Top", German = "Top", Status = "Wörterbuch (sexuelle Rolle)" }.IsTranslated);
    }

    [Fact(DisplayName = "Dictionary schützt Tags und Platzhalter")]
    public void DictionarySchuetztTagsUndPlatzhalter()
    {
        var tr = new DictionaryTranslator(new[] { new DictionaryEntry("1", "Hello", "Hallo"), new DictionaryEntry("2", "World", "Welt") });
        Eq("Hallo {0.SimFirstName} <World> Welt", tr.Translate("Hello {0.SimFirstName} <World> World")!.Value.Text);
    }

    [Fact(DisplayName = "Wörterbuchhilfe ersetzt auch kurze Wörter und bleibt eine Teilübersetzung")]
    public void WoerterbuchhilfeErsetztAuchKurzeWoerterUndBleibtEineTeiluebersetzung()
    {
        var tr=new DictionaryTranslator(new[]{new DictionaryEntry("1","cum","Sperma"),new DictionaryEntry("2","bed","Bett")});
        var result=tr.Translate("There is cum beside the bed.")!.Value;
        Eq("There is Sperma beside the Bett.",result.Text);
        Eq("Wörterbuch (Teil)",result.Status);
        Check(tr.Translate("bedroom")==null);
    }

    [Fact(DisplayName = "Wörterbuchhilfe erhält Dateinamen, URLs und Modnamen")]
    public void WoerterbuchhilfeErhaeltDateinamenURLsUndModnamen()
    {
        var tr=new DictionaryTranslator(new[]{new DictionaryEntry("1","bed","Bett"),new DictionaryEntry("2","settings","Einstellungen"),new DictionaryEntry("3","center","Zentrum"),new DictionaryEntry("4","package","Paket")});
        Eq("Use Bett, settings.ini, *.package and MC Command Center at https://example.com/bed/package",tr.Translate("Use bed, settings.ini, *.package and MC Command Center at https://example.com/bed/package")!.Value.Text);
        Check(tr.Translate("settings.ini")==null);
    }

    [Fact(DisplayName = "Reine Ressourcenkennungen werden durch Wörterbuchhilfe nicht zerlegt")]
    public void ReineRessourcenkennungenWerdenDurchWoerterbuchhilfeNichtZerlegt()
    {
        var tr=new DictionaryTranslator(new[]{new DictionaryEntry("1","clean","sauber"),new DictionaryEntry("2","bed","Bett")});
        Check(tr.Translate("HiddenCleanBed")==null);
        Check(tr.Translate("Hidden_Clean_Bed")==null);
    }

    [Fact(DisplayName = "Feste Begriffe haben Vorrang vor ihren mehrdeutigen Einzelwörtern")]
    public void FesteBegriffeHabenVorrangVorIhrenMehrdeutigenEinzelwoertern()
    {
        var tr = new DictionaryTranslator(Dictionaries.Master());
        foreach (var pair in new Dictionary<string, string> { ["wood"] = "Holz", ["morning wood"] = "Morgenerektion", ["baking soda"] = "Natron", ["family jewels"] = "Kronjuwelen", ["surrogate sex partner"] = "Sexualbegleiter", ["pubic hair"] = "Schamhaare" })
            Eq(pair.Value, tr.Translate(pair.Key)!.Value.Text);
        var result = tr.Translate("Some morning wood beside a wooden bed.")!.Value;
        Check(result.Text.Contains("Morgenerektion"));
        Check(result.Text.Contains("wooden"));
        Eq("Wörterbuch (Teil)", result.Status);
        var row = new TextRow { Source = "Some morning wood beside a wooden bed.", German = result.Text, Status = result.Status };
        Check(row.Status != "Validiert");
        Eq("Teilweise", row.State);
        Eq("Teilweise", new TextRow { Source = "word", German = "Wort", Status = "Wörterbuch (Teil)" }.State);
    }

    /// <summary>Vergleichsfälle der übernommenen Sprachregeln (language-golden.json).</summary>
    public static IEnumerable<object[]> Vergleichsfaelle()
    {
        using var gold = JsonDocument.Parse(typeof(Testbasis).Assembly.GetManifestResourceStream("Golden")!);
        foreach (var c in gold.RootElement.EnumerateArray())
        {
            var expected = c.GetProperty("expected");
            yield return [c.GetProperty("function").GetString()!, c.GetProperty("source").GetString()!, c.GetProperty("target").GetString()!,
                expected.ValueKind == JsonValueKind.String ? expected.GetString()! : expected.GetBoolean().ToString()];
        }
    }

    [Theory(DisplayName = "Sprachregel-Vergleichsfall")]
    [MemberData(nameof(Vergleichsfaelle))]
    public void Vergleichsfall(string f, string s, string t, string expected)
    {
        object value = f switch
        {
            "normalize_lookup_key" => LanguageRules.Normalize(s),
            "is_technical_translation_candidate" => LanguageRules.IsTechnical(s),
            "looks_german" => LanguageRules.LooksGerman(s),
            "translate_compound_terms" => LanguageRules.CompoundTerms(s),
            "looks_polishable_german" => LanguageRules.LooksPolishable(s),
            "postprocess_pronoun_placeholders" => LanguageRules.Pronouns(s, t),
            "polish_german_translation" => LanguageRules.Polish(s, t),
            "repair_wicked_brand_terms" => LanguageRules.RepairBrand(s, t),
            "is_good_dictionary_entry" => LanguageRules.GoodEntry(s, t),
            _ => throw new InvalidOperationException(f)
        };
        Eq(expected, value.ToString());
    }
}
