using Sims4Translate.Core;

namespace Sims4Translate.Tests;

/// <summary>Vollständige Modtexte als eigener, geprüfter Bestand getrennt vom Wörterbuch.</summary>
[Trait(Kategorie.Name, Kategorie.Modtexte)]
public sealed class ModtexteTests : Testbasis
{
    [Fact(DisplayName = "Wörter und Modtexte sind zwei disjunkte Bestände")]
    public void WoerterUndModtexteSindZweiDisjunkteBestaende()
    {
        var words = Dictionaries.Master();
        var texts = ModTextStore.Seed();
        Check(words.All(e => WordLexicon.IsWord(e.Source)));
        Check(texts.All(e => !WordLexicon.IsWord(e.Source)));
        Check(!words.Select(e => LanguageRules.Normalize(e.Source)).Intersect(texts.Select(e => LanguageRules.Normalize(e.Source))).Any());
        Check(texts.Count(e => e.Approved) > 6000);
        Eq(0, texts.Count(e => !e.Approved));
        Check(texts.All(e => !DictionaryQuality.IsInternalReview(e.Source)));
    }

    [Fact(DisplayName = "Technische Kennungen und reine Formatvorlagen werden ausgesondert")]
    public void TechnischeKennungenUndReineFormatvorlagenWerdenAusgesondert()
    {
        foreach (string text in new[]
        {
            "Hidden_Consumable_MinTime",
            "Trait_IsTop",
            "foodFingersRound_EP21GENfufu Placeholder Name",
            "<b>{0.String}</b>"
        }

        )
        {
            Check(!WordLexicon.IsWord(text));
            Check(!WordLexicon.IsModText(text));
        }

        Check(WordLexicon.IsWord("Wörterbuch"));
        Check(WordLexicon.IsWord("नमस्ते!"));
    }

    [Fact(DisplayName = "Lernen trennt Wort und Modtext ohne Wachstum durch Dubletten")]
    public void LernenTrenntWortUndModtextOhneWachstumDurchDubletten()
    {
        var store = new UserStore(FilePath("separate-learning"));
        int before = store.LoadMaster().Count;
        var rows = new[]
        {
            new TextRow
            {
                Id = "1",
                Source = "Uniquewordzyx",
                German = "Der Testbegriff",
                Status = "Validiert"
            },
            new TextRow
            {
                Id = "2",
                Source = "A synthetic complete mod sentence.",
                German = "Ein vollständig übersetzter Modsatz.",
                Status = "Validiert"
            }
        };
        for (int n = 0; n < 4; n++)
            store.Learn(rows);
        Eq(before + 1, store.LoadMaster().Count);
        var match = store.LoadModTexts().Where(e => e.Source == rows[1].Source).ToList();
        Eq(1, match.Count);
        Check(match[0].Approved);
        Check(store.LoadMaster().All(e => e.Source != rows[1].Source));
    }

    [Fact(DisplayName = "Modtexte werden ausschließlich geprüft und als ganze Zeile übernommen")]
    public void ModtexteWerdenAusschliesslichGeprueftUndAlsGanzeZeileUebernommen()
    {
        var store = new UserStore(FilePath("mod-application"));
        store.SaveModTexts(new[] { new ModTextEntry { Source = "Hello all people", German = "Hallo zusammen", Approved = true }, new ModTextEntry { Source = "English fragment example", German = "English Fragment Beispiel", Approved = false } });
        string path = FilePath("mod-application.csv");
        Csv.SaveRows(path, new[] { new TextRow { Source = "Hello all people" }, new TextRow { Source = "Prefix Hello all people" }, new TextRow { Source = "English fragment example" } });
        var editor = new Editor(store);
        editor.Load(path);
        editor.ApplyModTexts();
        Eq("Hallo zusammen", editor.Rows[0].German);
        Eq("", editor.Rows[1].German);
        Eq("", editor.Rows[2].German);
    }

    [Fact(DisplayName = "Import vermischt Wörterbuch und ungeprüfte Modtexte nicht")]
    public void ImportVermischtWoerterbuchUndUngepruefteModtexteNicht()
    {
        var store = new UserStore(FilePath("mixed-import"));
        string input = FilePath("mixed-import.dct");
        AtomicFile.Write(input, Dictionaries.Write(new[] { new DictionaryEntry("1", "Uniquewordabc", "Der eindeutige Begriff"), new DictionaryEntry("2", "A full imported mod text", "Ein vollständig importierter Modtext") }));
        var editor = new Editor(store);
        editor.AddDictionaries(new[] { input });
        Check(editor.Dictionary.Any(e => e.Source == "Uniquewordabc"));
        Check(editor.Dictionary.All(e => e.Source != "A full imported mod text"));
        Check(!store.LoadModTexts().Single(e => e.Source == "A full imported mod text").Approved);
    }

    [Fact(DisplayName = "Modtext-Änderung hebt Freigabe auf und bleibt beim Speichern gesperrt")]
    public void ModtextAenderungHebtFreigabeAufUndBleibtBeimSpeichernGesperrt()
    {
        var entry = new ModTextEntry
        {
            Source = "A complete test text",
            German = "Ein ganzer Testtext",
            Approved = true
        };
        entry.German = "Geänderter Testtext";
        Check(!entry.Approved);
        string path = FilePath("mod-edit.json");
        ModTextStore.Save(path, new[] { entry });
        Check(!ModTextStore.Read(path).Single().Approved);
    }

    [Fact(DisplayName = "Bestehender geprüfter Modtext bleibt bei Migration erhalten")]
    public void BestehenderGepruefterModtextBleibtBeiMigrationErhalten()
    {
        var old = new ModTextEntry
        {
            Source = "A full sentence",
            German = "Eigene geprüfte Fassung",
            Approved = true
        };
        var incoming = new ModTextEntry
        {
            Source = "A full sentence",
            German = "Andere Fassung",
            Approved = true
        };
        Eq(old.German, ModTextStore.Merge(new[] { old }, new[] { incoming }, false).Single().German);
        Eq(incoming.German, ModTextStore.Merge(new[] { old }, new[] { incoming }).Single().German);
    }

    [Fact(DisplayName = "Defekter Modtext-Speicher wird nicht still verworfen")]
    public void DefekterModtextSpeicherWirdNichtStillVerworfen()
    {
        string path = FilePath("bad-mod-texts.json");
        File.WriteAllText(path, "kaputt");
        Throws<InvalidDataException>(() => ModTextStore.Read(path));
        Eq("kaputt", File.ReadAllText(path));
    }

    [Fact(DisplayName = "Alle freigegebenen Modtexte erhalten Platzhalter, Tags und Dateinamen")]
    public void AlleFreigegebenenModtexteErhaltenPlatzhalterTagsUndDateinamen()
    {
        var texts = ModTextStore.Seed();
        Eq(texts.Count, texts.Select(e => LanguageRules.Normalize(e.Source)).Distinct().Count());
        foreach (var entry in texts.Where(e => e.Approved))
            Check(ModTextStore.ApprovalProblem(entry) == null);
    }

    [Fact(DisplayName = "Kontextkorrekturen ändern falsche Handlungen und Gegenteile")]
    public void KontextkorrekturenAendernFalscheHandlungenUndGegenteile()
    {
        var texts = ModTextStore.Seed().ToDictionary(e => e.Source);
        Eq("Fick mich doch selbst, du Feigling!", texts["Screw me yourself, you coward!"].German);
        Eq("Diese sexuelle Begegnung war zum Bereuen und zum Vergessen.", texts["That sexual encounter was both regrettable and forgettable."].German);
        Eq("Erektionen beim Tanzen", texts["Erection Affection"].German);
        Check(!texts.ContainsKey("Glaswood Tree"));
    }

    [Fact(DisplayName = "Platzhalter erzeugen keine vermeintliche technische Kennung")]
    public void PlatzhalterErzeugenKeineVermeintlicheTechnischeKennung()
    {
        foreach (string source in new[]
        {
            "Promote {1.SimFirstName}",
            "{0.SimName} Statistics",
            "Buff Name:",
            "Hidden households were found and made visible!",
            "(Debug) Create Female Horse"
        }

        )
            Check(WordLexicon.IsModText(source));
    }

    [Fact(DisplayName = "Leere oder beschädigte Modtexte können nicht freigegeben gespeichert werden")]
    public void LeereOderBeschaedigteModtexteKoennenNichtFreigegebenGespeichertWerden()
    {
        var entries = ModTextStore.Merge([], new[] { new ModTextEntry { Source = "A full test sentence", German = " ", Approved = true }, new ModTextEntry { Source = "Hello {0.Name}", German = "Hallo", Approved = true } });
        Eq(2, entries.Count);
        Check(entries.All(e => !e.Approved));
    }

    [Fact(DisplayName = "Übersetzbarer Variantentext ist keine leere Formatvorlage")]
    public void UebersetzbarerVariantentextIstKeineLeereFormatvorlage()
    {
        Check(WordLexicon.IsModText("<font color='#510061'>{F0.Belle of the Ball}{M0.Creme de la Creme}</font>"));
        Check(!WordLexicon.IsModText("<b>{0.String}</b>"));
    }

    [Fact(DisplayName = "Interne Kontextfälle bleiben auch nach Import und Neuladen außerhalb der Nutzerbestände")]
    public void InterneKontextfaelleBleibenAuchNachImportUndNeuladenAusserhalbDerNutze()
    {
        var store = new UserStore(FilePath("internal-vocabulary"));
        string input = FilePath("internal-vocabulary.dct");
        AtomicFile.Write(input, Dictionaries.Write(new[] { new DictionaryEntry("1", "Gross", "Brutto"), new DictionaryEntry("2", "Glaswood Tree", "Glaswood-Baum"), new DictionaryEntry("3", "Uniquewordxyz", "Eindeutiger Begriff") }));
        var editor = new Editor(store);
        editor.AddDictionaries(new[] { input });
        Check(editor.Dictionary.All(e => !DictionaryQuality.IsInternalReview(e.Source)));
        Check(store.LoadModTexts().All(e => !DictionaryQuality.IsInternalReview(e.Source)));
        Check(editor.Dictionary.Any(e => e.Source == "Uniquewordxyz"));
        store.SaveModTexts(new[] { new ModTextEntry { Source = "Glaswood Tree", German = "Glaswood-Baum", Approved = true } });
        Check(store.LoadModTexts().All(e => e.Source != "Glaswood Tree"));
        Check(new DictionaryTranslator(Dictionaries.Master()).Translate("Glaswood Tree") == null);
    }
}
