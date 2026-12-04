using System.IO;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Media;
using Sims4Translate;
using Sims4Translate.Core;

namespace Sims4Translate.UiTests;

/// <summary>Stufe 2: Die echte Oberfläche baut sich auf und bearbeitet ein Package, ohne die Originalquelle zu verändern.</summary>
[Trait(Kategorie.Name, Kategorie.Grundtest)]
public sealed class OberflaechenGrundtest : Oberflaechentest
{
    [Fact(DisplayName = "WPF-Oberfläche/Styles/Logo lassen sich vollständig aufbauen")]
    public void WPFOberflaecheStylesLogoLassenSichVollstaendigAufbauen() => Run(() =>
    {
        window.ApplyTemplate();
        window.Measure(new Size(1300, 900));
        window.Arrange(new Rect(0, 0, 1300, 900));
        window.UpdateLayout();
        Check(window.Icon != null);
        Equal(Color.FromRgb(0x10, 0x1B, 0x2C), ((SolidColorBrush)window.FindResource("Canvas")).Color);
        Check(window.FindResource(typeof(DataGrid)) is Style);
        Check(window.FindResource(typeof(ContextMenu)) is Style);
        Check(window.FindResource(typeof(ComboBox)) is Style);
    });

    [Fact(DisplayName = "Package öffnen/editieren/speichern erhält Originalquelle")]
    public void PackageOeffnenEditierenSpeichernErhaeltOriginalquelle() => Run(() =>
    {
        string path = PathFor("source.package"), target = PathFor("translation.package");
        var stbl = Stbl.Write(new[] { new StblString(42, "Hello {0.Name}", 7) });
        Package.Create(new[] { new Resource(Resource.StblType, 0, 0, 77, 0, 1, (uint)stbl.Length, stbl), new Resource(7, 8, 9, 10, 0, 1, 4, new byte[] { 1, 2, 3, 4 }) }).Save(path, false);
        var before = File.ReadAllBytes(path);
        Await(window.OpenPathAsync(path, true, target));
        Control<DataGrid>("RowsGrid").SelectedIndex = 0;
        Control<TextBox>("GermanEditor").Text = "Hallo {0.Name}";
        Click("ApplyEditButton");
        Click("SaveButton");
        Check(before.SequenceEqual(File.ReadAllBytes(path)));
        Equal("Hallo {0.Name}", Stbl.Read(Package.Load(target).Entries[0].Data())[0].Text);
        Equal(1, Package.Load(target).Entries.Count);
        Equal((uint)8, Package.Load(target).Entries[0].High >> 24);
    });
}

/// <summary>Fensterleisten, eigene Dateiauswahl, Wörterbuch- und Modtextfenster.</summary>
[Trait(Kategorie.Name, Kategorie.Oberflaeche)]
public sealed class FensterUndDateiauswahlTests : Oberflaechentest
{
    [Fact(DisplayName = "Leere Oberfläche sperrt Speichern")]
    public void LeereOberflaecheSperrtSpeichern() => Run(() =>
    {
        Check(!Button("SaveButton").IsEnabled);
    });

    [Fact(DisplayName = "Eigene Fensterleisten minimieren/maximieren/wiederherstellen")]
    public void EigeneFensterleistenMinimierenMaximierenWiederherstellen() => Run(() =>
    {
        var w = new Sims4Translate.Design.BrandedWindow
        {
            Content = new TextBlock
            {
                Text = "Test"
            }
        };
        w.ApplyTemplate();
        w.Measure(new Size(700, 400));
        w.Arrange(new Rect(0, 0, 700, 400));
        Button Part(string name) => (Button)w.Template.FindName(name, w);
        Part("PART_Maximize").RaiseEvent(new RoutedEventArgs(System.Windows.Controls.Primitives.ButtonBase.ClickEvent));
        Equal(WindowState.Maximized, w.WindowState);
        Part("PART_Maximize").RaiseEvent(new RoutedEventArgs(System.Windows.Controls.Primitives.ButtonBase.ClickEvent));
        Equal(WindowState.Normal, w.WindowState);
        Part("PART_Minimize").RaiseEvent(new RoutedEventArgs(System.Windows.Controls.Primitives.ButtonBase.ClickEvent));
        Equal(WindowState.Minimized, w.WindowState);
        w.WindowState = WindowState.Normal;
        Equal(WindowStyle.None, w.WindowStyle);
        w.Close();
    });

    [Fact(DisplayName = "Dateiauswahl listet nur passenden Typ und Ordner")]
    public void DateiauswahlListetNurPassendenTypUndOrdner() => Run(() =>
    {
        string dir = PathFor("picker");
        Directory.CreateDirectory(Path.Combine(dir, "Unterordner"));
        File.WriteAllText(Path.Combine(dir, "Text.csv"), "source;german");
        File.WriteAllText(Path.Combine(dir, "Andere.txt"), "test");
        var picker = new FilePickerWindow(PickerMode.Open, "CSV|*.csv", dir, "", false, dialogs);
        picker.ApplyTemplate();
        Equal(2, picker.EntriesGrid.Items.Count);
        picker.FileNameBox.Text = "Text.csv";
        Check(picker.TryAccept());
        Equal(Path.Combine(dir, "Text.csv"), picker.SelectedPaths.Single());
        picker.Close();
    });

    [Fact(DisplayName = "Dateiauswahl navigiert mit vollständigem Pfad")]
    public void DateiauswahlNavigiertMitVollstaendigemPfad() => Run(() =>
    {
        PickerOrdner();
        string dir = PathFor("picker");
        var picker = new FilePickerWindow(PickerMode.Folder, "Ordner|*", dir, "", false, dialogs);
        Check(picker.Browse(Path.Combine(dir, "Unterordner")));
        Check(picker.TryAccept());
        Equal(Path.Combine(dir, "Unterordner"), picker.SelectedPaths.Single());
        Check(!picker.Browse(PathFor("existiert-nicht")));
        Check(picker.ErrorLabel.Text.Length > 0);
        picker.Close();
    });

    [Fact(DisplayName = "Dateiauswahl prüft Dateityp und Existenz")]
    public void DateiauswahlPrueftDateitypUndExistenz() => Run(() =>
    {
        PickerOrdner();
        var picker = new FilePickerWindow(PickerMode.Open, "CSV|*.csv", PathFor("picker"), "", false, dialogs);
        picker.FileNameBox.Text = "Andere.txt";
        Check(!picker.TryAccept());
        picker.FileNameBox.Text = "Fehlt.csv";
        Check(!picker.TryAccept());
        picker.Close();
    });

    [Fact(DisplayName = "Speicherauswahl ergänzt Endung und respektiert Ablehnung")]
    public void SpeicherauswahlErgaenztEndungUndRespektiertAblehnung() => Run(() =>
    {
        PickerOrdner();
        var picker = new FilePickerWindow(PickerMode.Save, "CSV|*.csv", PathFor("picker"), "Neu", false, dialogs);
        Check(picker.TryAccept());
        Check(picker.SelectedPaths.Single().EndsWith("Neu.csv", StringComparison.Ordinal));
        picker.FileNameBox.Text = "Text.csv";
        dialogs.ConfirmValue = false;
        Check(!picker.TryAccept());
        dialogs.ConfirmValue = true;
        Check(picker.TryAccept());
        Check(!File.Exists(PathFor("picker/Neu.csv")));
        picker.Close();
    });

    [Fact(DisplayName = "Mehrfachauswahl erhält alle ausgewählten Dateien")]
    public void MehrfachauswahlErhaeltAlleAusgewaehltenDateien() => Run(() =>
    {
        string dir = PathFor("picker-multi");
        Directory.CreateDirectory(dir);
        File.WriteAllText(Path.Combine(dir, "a.dct"), "a");
        File.WriteAllText(Path.Combine(dir, "b.dct"), "b");
        var picker = new FilePickerWindow(PickerMode.Open, "DCT|*.dct", dir, "", true, dialogs);
        picker.EntriesGrid.SelectAll();
        Check(picker.TryAccept());
        Equal(2, picker.SelectedPaths.Length);
        picker.Close();
    });

    [Fact(DisplayName = "Wörterbuchfenster durchsucht Begriffe und zeigt keine internen Kontextfälle")]
    public void WoerterbuchfensterDurchsuchtBegriffeUndZeigtKeineInternenKontextfaelle() => Run(() =>
    {
        var review = new DictionaryWindow(window.Editor.Dictionary.Concat(new[] { new DictionaryEntry("internal", "Gross", "Brutto") }).ToList());
        review.ApplyTemplate();
        review.Measure(new Size(1000, 600));
        review.Arrange(new Rect(0, 0, 1000, 600));
        Equal(WindowStyle.None, review.WindowStyle);
        var panel = (Grid)review.Content;
        var search = panel.Children.OfType<TextBox>().Single();
        var entries = panel.Children.OfType<DataGrid>().Single();
        Equal(window.Editor.Dictionary.Count, entries.Items.Count);
        Check(entries.Columns.All(c => c.Header as string is "Englisch" or "Deutsch"));
        search.Text = "Schenkelverkehr";
        Check(entries.Items.Cast<DictionaryEntry>().Any(e => e.Source == "Thighjob"));
        Check(entries.Items.Cast<DictionaryEntry>().All(e => e.Source.Contains(search.Text, StringComparison.OrdinalIgnoreCase) || e.German.Contains(search.Text, StringComparison.OrdinalIgnoreCase)));
        search.Text = "unfindbar-xyz";
        Equal(0, entries.Items.Count);
        search.Clear();
        Equal(window.Editor.Dictionary.Count, entries.Items.Count);
        review.Close();
    });

    [Fact(DisplayName = "Getrennter Modtext-Bereich mit eigenem Fenster")]
    public void GetrennterModtextBereichMitEigenemFenster() => Run(() =>
    {
        var modWindow = new ModTextsWindow(window.Store, dialogs);
        modWindow.ApplyTemplate();
        modWindow.Measure(new Size(1200, 780));
        modWindow.Arrange(new Rect(0, 0, 1200, 780));
        Equal(WindowStyle.None, modWindow.WindowStyle);
        Check(window.Store.LoadMaster().All(e => WordLexicon.IsWord(e.Source)));
        modWindow.Close();
    });
}

/// <summary>Bearbeitung über echte Steuerelemente: Laden, Detailbearbeitung, Validieren, Rückgängig, Speichern, Filter und Reparaturen.</summary>
[Trait(Kategorie.Name, Kategorie.Oberflaeche)]
public sealed class BearbeitungTests : Oberflaechentest
{
    [Fact(DisplayName = "CSV laden zeigt echte Datenzeilen")]
    public void CSVLadenZeigtEchteDatenzeilen() => Run(() =>
    {
        LoadCsv();
        Equal(2, window.Editor.Rows.Count);
        Equal(2, Control<DataGrid>("RowsGrid").Items.Count);
        Check(Button("SaveButton").IsEnabled);
    });

    [Fact(DisplayName = "Detailbearbeitung über echten Button")]
    public void DetailbearbeitungUeberEchtenButton() => Run(() =>
    {
        LoadCsv();
        Control<DataGrid>("RowsGrid").SelectedIndex = 0;
        Control<TextBox>("GermanEditor").Text = "Hallo Welt";
        Click("ApplyEditButton");
        Equal("Hallo Welt", window.Editor.Rows[0].German);
        Equal("Manuell", window.Editor.Rows[0].Status);
        Check(window.Editor.Dirty);
    });

    [Fact(DisplayName = "Validieren und mehrfaches Lernen ohne Dubletten")]
    public void ValidierenUndMehrfachesLernenOhneDubletten() => Run(() =>
    {
        LoadCsv();
        Bearbeiten();
        Click("ValidateButton");
        Equal("Validiert", window.Editor.Rows[0].Status);
        int n = window.Store.LoadMaster().Count;
        Click("ValidateButton");
        Click("ValidateButton");
        Equal(n, window.Store.LoadMaster().Count);
    });

    [Fact(DisplayName = "Ändern hebt Validierung auf, Undo stellt sie wieder her")]
    public void AendernHebtValidierungAufUndoStelltSieWiederHer() => Run(() =>
    {
        LoadCsv();
        Bearbeiten();
        Click("ValidateButton");
        Control<TextBox>("GermanEditor").Text = "Neue Übersetzung";
        Click("ApplyEditButton");
        Equal("Manuell", window.Editor.Rows[0].Status);
        Click("UndoButton");
        Equal("Hallo Welt", window.Editor.Rows[0].German);
        Equal("Validiert", window.Editor.Rows[0].Status);
        Equal("Hallo Welt", Control<TextBox>("GermanEditor").Text);
    });

    [Fact(DisplayName = "Speichern-Button schreibt CSV und Prüfstand")]
    public void SpeichernButtonSchreibtCSVUndPruefstand() => Run(() =>
    {
        LoadCsv();
        Bearbeiten();
        Click("ValidateButton");
        Click("SaveButton");
        Check(!window.Editor.Dirty);
        Equal("Hallo Welt", Csv.ReadRows(window.Editor.Path!)[0].German);
        Check(File.Exists(Path.Combine(window.Store.Root, "package_state.json")));
    });

    [Fact(DisplayName = "Suchfilter und Statusfilter")]
    public void SuchfilterUndStatusfilter() => Run(() =>
    {
        LoadCsv();
        Bearbeiten();
        Click("ValidateButton");
        Click("SaveButton");
        Control<TextBox>("SearchBox").Text = "Other";
        Equal(1, Control<DataGrid>("RowsGrid").Items.Count);
        Control<TextBox>("SearchBox").Text = "";
        Control<ComboBox>("StateFilter").SelectedItem = "Validiert";
        Equal(1, Control<DataGrid>("RowsGrid").Items.Count);
        Control<ComboBox>("StateFilter").SelectedItem = "Alle";
        Equal(2, Control<DataGrid>("RowsGrid").Items.Count);
    });

    [Fact(DisplayName = "Wörterbuch anwenden und Rückgängig")]
    public void WoerterbuchAnwendenUndRueckgaengig() => Run(() =>
    {
        LoadCsv("Hello");
        string p = PathFor("custom.dct");
        Dictionaries.Save(p, new[] { new DictionaryEntry("1", "Hello", "Hallo zusammen") });
        window.Editor.AddDictionaries(new[] { p });
        window.ApplyDictionary();
        Check(window.Editor.Rows[0].German.StartsWith("Hallo"));
        Click("UndoButton");
        Equal("", window.Editor.Rows[0].German);
    });

    [Fact(DisplayName = "Suchen/Ersetzen und Undo")]
    public void SuchenErsetzenUndUndo() => Run(() =>
    {
        LoadCsv("Hello", "Hallo Welt");
        dialogs.Prompts.Enqueue("Welt");
        dialogs.Prompts.Enqueue("zusammen");
        window.SearchReplace();
        Equal("Hallo zusammen", window.Editor.Rows[0].German);
        Click("UndoButton");
        Equal("Hallo Welt", window.Editor.Rows[0].German);
    });

    [Fact(DisplayName = "Pronomenreparatur bewahrt validierte Zeilen")]
    public void PronomenreparaturBewahrtValidierteZeilen() => Run(() =>
    {
        LoadCsv("Original", "mit {0.SimPronounObjective}");
        window.Repair("pronouns");
        Equal("mit {M0.ihm}{F0.ihr}", window.Editor.Rows[0].German);
        window.Editor.Validate(new[] { window.Editor.Rows[0] });
        window.Repair("pronouns");
        Equal("Validiert", window.Editor.Rows[0].Status);
    });

    [Fact(DisplayName = "Wicked-Begriffe und Offline-Glättung")]
    public void WickedBegriffeUndOfflineGlaettung() => Run(() =>
    {
        LoadCsv("WickedWhims", "Böse Launen");
        window.Repair("brand");
        Equal("WickedWhims", window.Editor.Rows[0].German);
    });

    [Fact(DisplayName = "Fehlende Texte exportieren")]
    public void FehlendeTexteExportieren() => Run(() =>
    {
        LoadCsv();
        string path = PathFor("missing.csv");
        window.ExportMissing(path);
        Equal(2, Csv.ReadRows(path).Count);
    });

    [Fact(DisplayName = "Modtext-Aktion übernimmt geprüfte Fassung in echte Tabelle")]
    public void ModtextAktionUebernimmtGepruefteFassungInEchteTabelle() => Run(() =>
    {
        LoadCsv("A synthetic whole text");
        window.Store.SaveModTexts(ModTextStore.Merge(window.Store.LoadModTexts(), new[] { new ModTextEntry { Source = "A synthetic whole text", German = "Ein sinnvoll übersetzter ganzer Text", Approved = true } }));
        window.Editor.ApplyModTexts();
        Equal("Ein sinnvoll übersetzter ganzer Text", window.Editor.Rows[0].German);
        window.Editor.ReloadVocabulary();
        Check(Control<TextBlock>("StatsLabel").Text.Contains("Modtexte:"));
        Check(Control<TextBlock>("StatsLabel").Text.Contains($"{window.Editor.Dictionary.Count} Wörter"));
        Check(!Control<TextBlock>("StatsLabel").Text.Contains("gesperrt"));
    });
}

/// <summary>Online-Übersetzung mit nachgebildetem HTTP, Abbruch, Bestätigung und Mod-Prüfung im isolierten Profil.</summary>
[Trait(Kategorie.Name, Kategorie.Oberflaeche)]
public sealed class OnlineUndModPruefungTests : Oberflaechentest
{
    [Fact(DisplayName = "Online-Übersetzung mit nachgebildetem HTTP")]
    public void OnlineUebersetzungMitNachgebildetemHTTP() => Run(() =>
    {
        LoadCsv("Hello {0.Name}");
        Await(window.TranslateAsync(new[] { window.Editor.Rows[0] }));
        Equal("Hallo {0.Name}", window.Editor.Rows[0].German);
        Check(!window.Busy);
        Check(Control<TextBox>("GermanEditor").IsEnabled);
    });

    [Fact(DisplayName = "Online verändert validierte Zeilen nicht")]
    public void OnlineVeraendertValidierteZeilenNicht() => Run(() =>
    {
        LoadCsv("Hello {0.Name}");
        Await(window.TranslateAsync(new[] { window.Editor.Rows[0] }));
        window.Editor.Validate(new[] { window.Editor.Rows[0] });
        string before = window.Editor.Rows[0].German;
        Await(window.TranslateAsync(new[] { window.Editor.Rows[0] }));
        Equal(before, window.Editor.Rows[0].German);
        Equal("Validiert", window.Editor.Rows[0].Status);
    });

    [Fact(DisplayName = "Fehlerhafte Online-Antwort übernimmt keine Teilresultate")]
    public void FehlerhafteOnlineAntwortUebernimmtKeineTeilresultate() => Run(() =>
    {
        LoadCsv("Hello {0.Name}");
        window.Editor.Rows.Add(new TextRow { Id = "bad", Source = "INVALID {0.Name}" });
        try
        {
            Await(window.TranslateAsync(window.Editor.Rows));
            throw new Exception("Fehler fehlt");
        }
        catch (InvalidDataException)
        {
            Equal("", window.Editor.Rows[0].German);
            Equal("", window.Editor.Rows[^1].German);
            Check(!window.Busy);
        }
    });

    [Fact(DisplayName = "Abbruch sperrt Bearbeitung und übernimmt nichts")]
    public void AbbruchSperrtBearbeitungUndUebernimmtNichts() => Run(() =>
    {
        LoadCsv("WAIT");
        var task = window.TranslateAsync(new[] { window.Editor.Rows[0] });
        Check(window.Busy);
        Check(!Control<TextBox>("GermanEditor").IsEnabled);
        Click("CancelButton");
        Await(task);
        Check(!window.Busy);
        Equal("", window.Editor.Rows[0].German);
    });

    [Fact(DisplayName = "Abgelehnte Online-Bestätigung sendet nichts")]
    public void AbgelehnteOnlineBestaetigungSendetNichts() => Run(() =>
    {
        LoadCsv();
        dialogs.ConfirmValue = false;
        Await(window.TranslateAsync(window.Editor.Rows));
        Equal("", window.Editor.Rows[0].German);
        dialogs.ConfirmValue = true;
    });

    [Fact(DisplayName = "Mod-Prüfung schreibt Bericht ausschließlich in Testprofil")]
    public void ModPruefungSchreibtBerichtAusschliesslichInTestprofil() => Run(() =>
    {
        string mods = PathFor("mods");
        Directory.CreateDirectory(mods);
        Package.Create(new[] { new Resource(Resource.StblType, 0, 0, 1, 0, 1, 0, []).Replace(Stbl.Write(new[] { new StblString(1, "Enable your settings") })) }).Save(Path.Combine(mods, "test.package"), false);
        Await(window.AuditAsync(mods));
        Check(File.Exists(Path.Combine(window.Store.Root, "last_package_audit.csv")));
    });

    [Fact(DisplayName = "Geschützte Daten bleiben außerhalb des Testprofils unberührt")]
    public void GeschuetzteDatenBleibenAusserhalbDesTestprofilsUnberuehrt() => Run(() =>
    {
        Check(window.Store.Root.StartsWith(root, StringComparison.OrdinalIgnoreCase));
        Check(!window.Store.Root.Equals(UserStore.DefaultRoot, StringComparison.OrdinalIgnoreCase));
        Equal(0, dialogs.Errors.Count);
    });
}
