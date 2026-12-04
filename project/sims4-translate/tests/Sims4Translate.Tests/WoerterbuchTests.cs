using Sims4Translate.Core;

namespace Sims4Translate.Tests;

/// <summary>Master-Wörterbuch, DCT und CSV, Dubletten, Lernen und Wörterbuchqualität.</summary>
[Trait(Kategorie.Name, Kategorie.Woerterbuch)]
public sealed class WoerterbuchTests : Testbasis
{
    [Fact(DisplayName = "DCT Master vollständig lesbar")]
    public void DCTMasterVollstaendigLesbar() => Check(Dictionaries.Master().Count > 700);

    [Fact(DisplayName = "Kuratierter Master ohne Dubletten und technische Reste")]
    public void KuratierterMasterOhneDublettenUndTechnischeReste()
    {
        var master = Dictionaries.Master();
        Check(master.Count > 5000);
        Eq(master.Count, master.Select(e => LanguageRules.Normalize(e.Source)).Distinct().Count());
        Check(!master.Any(e => e.Source.StartsWith("BACKED_") || e.Source.StartsWith("careergoal_") || e.Source.StartsWith("Social_") || e.Source.StartsWith("BuffCumGlasses")));
        Eq(0, DictionaryQuality.Review(master).Count);
        Check(master.All(e => !DictionaryQuality.IsInternalReview(e.Source)));
    }

    [Fact(DisplayName = "Freigegebene Wörterbuchkorrekturen und sexuelle Begriffe")]
    public void FreigegebeneWoerterbuchkorrekturenUndSexuelleBegriffe()
    {
        var master = Dictionaries.Master().Concat(ModTextStore.Seed().Select(e => new DictionaryEntry(e.Id, e.Source, e.German))).ToDictionary(e => e.Source);
        foreach (var pair in new Dictionary<string, string>
        {
            {
                "Alien",
                "Außerirdischer"
            },
            {
                "Custom",
                "Benutzerdefiniert"
            },
            {
                "Makeup",
                "Make-up"
            },
            {
                "12AM (00:00)",
                "00:00 Uhr"
            },
            {
                "Thighjob",
                "Schenkelverkehr"
            },
            {
                "Thighjob Context",
                "Kontext für Schenkelverkehr"
            },
            {
                "Counter",
                "Zähler"
            },
            {
                "Water",
                "Wasser"
            },
            {
                "Glasses",
                "Gläser"
            },
            {
                "This one is going straight to my fap folder.",
                "Das kommt direkt in meinen Wichsordner."
            }
        }

        )
            Eq(pair.Value, master[pair.Key].German);
    }

    [Fact(DisplayName = "Technische Reste werden auch nach Import nicht übernommen")]
    public void TechnischeResteWerdenAuchNachImportNichtUebernommen()
    {
        var translator = new DictionaryTranslator(new[] { new DictionaryEntry("1", "BACKED_A_Sex_In_Bed_P2_BED", "Rückwärtig A-Sex-im-Bett-P2-Bett"), new DictionaryEntry("2", "Gross", "Brutto") });
        Check(translator.Translate("BACKED_A_Sex_In_Bed_P2_BED") == null);
        Check(translator.Translate("Gross") == null);
        Check(!DictionaryQuality.CanLearn("BACKED_A_Sex_In_Bed_P2_BED", "Rückwärtig A-Sex-im-Bett-P2-Bett"));
    }

    [Fact(DisplayName = "Beschädigte und erfundene Platzhalter werden nicht gelernt")]
    public void BeschaedigteUndErfundenePlatzhalterWerdenNichtGelernt()
    {
        Check(!DictionaryQuality.CanLearn("<b>{0.String}</b>", "<b>{0.String</b>"));
        Check(!DictionaryQuality.CanLearn("Hello {0.Name}", "Hallo"));
        Check(!DictionaryQuality.CanLearn("Hello", "Hallo {0.Name}"));
        Check(DictionaryQuality.CanLearn("Hello {0.Name}", "Hallo {0.Name}"));
    }

    [Fact(DisplayName = "Korrekturmigration ist wiederholbar und erhält eigene Änderungen")]
    public void KorrekturmigrationIstWiederholbarUndErhaeltEigeneAenderungen()
    {
        var entries = new[]
        {
            new DictionaryEntry("a", "Alien", "Eigene bewusst gewählte Übersetzung", 17),
            new DictionaryEntry("b", "Custom", "Brauch", 18),
            new DictionaryEntry("c", "BACKED_A_Sex_In_Bed_P2_BED", "Rückwärtig", 19)
        };
        var fixedEntries = DictionaryQuality.CorrectKnown(entries, out int first);
        Check(first > 0);
        Eq("Eigene bewusst gewählte Übersetzung", fixedEntries.Single(e => e.Source == "Alien").German);
        Eq(18, fixedEntries.Single(e => e.Source == "Custom").Flags);
        var again = DictionaryQuality.CorrectKnown(fixedEntries, out int second);
        Eq(0, second);
        Check(fixedEntries.SequenceEqual(again));
    }

    [Fact(DisplayName = "DCT Unicode/Flags und Roh-Zlib")]
    public void DCTUnicodeFlagsUndRohZlib()
    {
        var entries = new[]
        {
            new DictionaryEntry("17", "Hello", "Grüße", 7)
        };
        var b = Dictionaries.Write(entries);
        Check(entries.SequenceEqual(Dictionaries.Read(b)));
        Check(entries.SequenceEqual(Dictionaries.Read(b[9..])));
        b[4] ^= 1;
        Throws<InvalidDataException>(() => Dictionaries.Read(b));
    }

    [Fact(DisplayName = "CSV Zeilenumbrüche/Trennzeichen/Zitate")]
    public void CSVZeilenumbruecheTrennzeichenZitate()
    {
        var p = FilePath("text.csv");
        var a = new[]
        {
            new TextRow
            {
                Id = "1",
                Source = "Hello;\n\"World\"",
                German = "Grüße;\nWelt",
                Status = "Validiert"
            }
        };
        Csv.SaveRows(p, a);
        var r = Csv.ReadRows(p)[0];
        Eq(a[0].Source, r.Source);
        Eq(a[0].German, r.German);
        Eq("Validiert", r.Status);
    }

    [Fact(DisplayName = "CSV englische Alias-Spalten und Tab")]
    public void CSVEnglischeAliasSpaltenUndTab()
    {
        var p = FilePath("alias.csv");
        File.WriteAllText(p, "key\toriginal\ttranslation\n42\tHello\tHallo\n");
        Eq("Hallo", Csv.ReadRows(p)[0].German);
    }

    [Fact(DisplayName = "CSV ungültige Anführungszeichen")]
    public void CSVUngueltigeAnfuehrungszeichen() => Throws<InvalidDataException>(() => Csv.Read("source;german\n\"kaputt;Text"));

    [Fact(DisplayName = "Wörterbuch-CSV erhält IDs und Flags bei anderer Spaltenreihenfolge")]
    public void WoerterbuchCSVErhaeltIDsUndFlagsBeiAndererSpaltenreihenfolge()
    {
        string p = FilePath("dict-order.csv");
        File.WriteAllText(p, "german;flags;original;id\nHallo;17;Hello;key42\n");
        var e = Dictionaries.Load(p).Single();
        Eq("key42", e.Id);
        Eq(17, e.Flags);
        Eq("Hallo", e.German);
    }

    [Fact(DisplayName = "Wörterbuch Dubletten zusammenführen")]
    public void WoerterbuchDublettenZusammenfuehren()
    {
        var entries = new[]
        {
            new DictionaryEntry("1", " Hello  World ", "Hallo Welt"),
            new DictionaryEntry("2", "hello world", "hello world"),
            new DictionaryEntry("3", "HELLO\nWORLD", "Hallo, die Welt")
        };
        var merged = Dictionaries.Merge(entries);
        Eq(1, merged.Count);
        Eq("Hallo, die Welt", merged[0].German);
    }

    [Fact(DisplayName = "Wörterbuch typografische Varianten/ß/Layout")]
    public void WoerterbuchTypografischeVariantenSsLayout()
    {
        var merged = Dictionaries.Merge(new[] { new DictionaryEntry("1", "Straße “Hallo” /n Welt", "Die Welt"), new DictionaryEntry("2", "STRASSE \"HALLO\"\\nWelt", "Die schöne Welt") });
        Eq(1, merged.Count);
    }

    [Fact(DisplayName = "Wiederholtes Lernen bläht Wörterbuch nicht auf")]
    public void WiederholtesLernenBlaehtWoerterbuchNichtAuf()
    {
        var store = new UserStore(FilePath("learn"));
        var before = store.LoadMaster();
        var existing = before.First(e => LanguageRules.GoodEntry(e.Source, e.German));
        var rows = new[]
        {
            new TextRow
            {
                Id = "NEUE-ID",
                Source = existing.Source.ToUpperInvariant(),
                German = existing.German,
                Status = "Validiert"
            },
            new TextRow
            {
                Id = "new",
                Source = "Uniquewordqzx",
                German = "Der eindeutige Begriff",
                Status = "Validiert"
            }
        };
        int count = Dictionaries.Merge(before).Count;
        for (int i = 0; i < 5; i++)
            store.Learn(rows);
        var after = store.LoadMaster();
        Eq(count + 1, after.Count);
        Eq(after.Count, after.Select(e => LanguageRules.Normalize(e.Source)).Distinct().Count());
    }

    [Fact(DisplayName = "Wörterbuch bestehende Übersetzung nicht mit Original ersetzen")]
    public void WoerterbuchBestehendeUebersetzungNichtMitOriginalErsetzen()
    {
        var m = Dictionaries.Merge(new[] { new DictionaryEntry("1", "Hello", "Hallo, die Welt"), new DictionaryEntry("2", "HELLO", "hello") });
        Eq("Hallo, die Welt", m.Single().German);
    }

    [Fact(DisplayName = "Geänderte Dateinamen verhindern Freigabe")]
    public void GeaenderteDateinamenVerhindernFreigabe() => Check(DictionaryQuality.StructuralProblem("Written to mc_systeminfo.html", "Geschrieben nach system_info.html") != null);

    [Fact(DisplayName = "Neu ergänzte Wörter bleiben Wörter und werden nicht doppelt gelernt")]
    public void NeuErgaenzteWoerterBleibenWoerterUndWerdenNichtDoppeltGelernt()
    {
        var tr = new DictionaryTranslator(Dictionaries.Master());
        Eq("Abonnenten", tr.Translate("Subscribers")!.Value.Text);
        Eq("Domina", tr.Translate("Dominatrix")!.Value.Text);
        var words = Dictionaries.Master();
        Eq(words.Count, Dictionaries.Merge(words.Concat(words)).Count);
    }

    [Fact(DisplayName = "Lokalisierte Singular- und Pluralzweige erhalten Kategorie und Argumentindex")]
    public void LokalisierteSingularUndPluralzweigeErhaltenKategorieUndArgumentindex()
    {
        Check(DictionaryQuality.StructuralProblem("{0.Number} {S0.relationship}{P0.relationships}","{0.Number} {S0.Beziehung}{P0.Beziehungen}")==null);
        Check(DictionaryQuality.StructuralProblem("{1.Number} hour{P1.s}","{1.Number} Stunde{P1.n}")==null);
        Check(DictionaryQuality.StructuralProblem("{0.Number} {S0.relationship}{P0.relationships}","{0.Number} {S0.Beziehung}")!=null);
        Check(DictionaryQuality.StructuralProblem("{0.Number} {S0.relationship}{P0.relationships}","{0.Number} {S1.Beziehung}{P1.Beziehungen}")!=null);
        Check(DictionaryQuality.StructuralProblem("{0.SimName}","{S0.SimName}")!=null);
    }

    [Fact(DisplayName = "Feste Begriffe bleiben auch mit Layoutumbrüchen im Wörterbuch und wachsen beim Lernen nicht")]
    public void FesteBegriffeBleibenAuchMitLayoutumbruechenImWoerterbuchUndWachsenBeim()
    {
        var store = new UserStore(FilePath("fixed-term-learning"));
        int before = store.LoadMaster().Count;
        var rows = new[] { new TextRow { Id = "first", Source = "PUBIC  HAIR", German = "Schamhaare", Status = "Validiert" }, new TextRow { Id = "second", Source = "pubic\\nhair", German = "Schamhaare", Status = "Validiert" } };
        foreach (var row in rows)
            Check(WordLexicon.IsWord(row.Source));
        for (int repeat = 0; repeat < 3; repeat++)
            store.Learn(rows);
        Eq(before, store.LoadMaster().Count);
        Eq(1, store.LoadMaster().Count(e => LanguageRules.Normalize(e.Source) == "pubic hair"));
        Check(!store.LoadModTexts().Any(e => LanguageRules.Normalize(e.Source) == "pubic hair"));
        var tr = new DictionaryTranslator(store.LoadMaster());
        Check(tr.Translate("A note about pubic   hair.")!.Value.Text.Contains("Schamhaare"));
    }
}
