using System.IO;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Controls.Primitives;
using System.Windows.Input;
using System.Windows.Media;
using Anno117ModStudio.Core;
using static Anno117ModStudio.UiTests.Oberflaeche;

namespace Anno117ModStudio.UiTests;

/// <summary>Stufe 2: Das Hauptfenster lädt ein Mod-Projekt, eine gespeicherte ModOp und zeigt sie nach erneutem Laden.</summary>
[Trait(Kategorie.Name, Kategorie.Grundtest)]
public sealed class OberflaechenGrundtest
{
    [Fact(DisplayName = "Gespeicherte ModOp wird sofort im Editor angezeigt")]
    public void GespeicherteModOpImEditor() => WpfHost.Run(() =>
    {
        var projectOptions = new NewModOptions("UI-Prüfung", "ui-test", "Alex", "1.0", "Gameplay", "unchanged", "", false, false, true, true);
        string project = ModService.CreateProject(Path.Combine(WpfHost.Root, "Projects", Guid.NewGuid().ToString("N")), projectOptions);
        var reload = new MainWindow();
        Invoke(reload, "LoadProject", project); Invoke(reload, "SelectFile", ModService.AssetsPath);
        ModService.AppendModOp(project, ModService.CreateModOp("replace", "133", "/Values/Standard/Name", "Name", "Gespeichert"));
        Invoke(reload, "LoadProject", project); Invoke(reload, "SelectFile", ModService.AssetsPath);
        Assert.True(((TextBox)reload.FindName("Editor")).Text.Contains("Gespeichert") && !((TextBox)reload.FindName("Editor")).IsReadOnly && ((TextBlock)reload.FindName("FileLabel")).Text.EndsWith("assets.xml"), "Erneutes Laden derselben Datei lässt den Editor leer.");
    });
}

/// <summary>Stufe 1: Isolierte Pfade und einmalige Übernahme des bisherigen Datenordners.</summary>
[Trait(Kategorie.Name, Kategorie.Grundlagen)]
public sealed class DatenordnerTests
{
    [Fact(DisplayName = "Persönliche Einstellungen und Spielarchive bleiben außerhalb der Prüfung")]
    public void PfadeBleibenIsoliert() => WpfHost.Run(() =>
        Assert.True(AppPaths.DataDirectory.StartsWith(WpfHost.Root + Path.DirectorySeparatorChar, StringComparison.OrdinalIgnoreCase) && AppPaths.GameDirectory.StartsWith(WpfHost.Root + Path.DirectorySeparatorChar, StringComparison.OrdinalIgnoreCase), "Die Prüfung verwendet persönliche Daten- oder Spielpfade."));

    [Fact(DisplayName = "Ungültige Prüfpfade werden sicher abgelehnt")]
    public void UngueltigerPruefpfad() => WpfHost.Run(() =>
    {
        Environment.SetEnvironmentVariable("ANNO117_MOD_STUDIO_TEST_ROOT", Path.GetPathRoot(WpfHost.Root));
        bool rejected = false;
        try { _ = AppPaths.DataDirectory; } catch (InvalidOperationException) { rejected = true; }
        finally { Environment.SetEnvironmentVariable("ANNO117_MOD_STUDIO_TEST_ROOT", WpfHost.Root); }
        Assert.True(rejected, "Ein ungültiger Prüfpfad darf nicht auf das echte Benutzerprofil zurückfallen.");
    });

    [Fact(DisplayName = "Bisheriger Datenordner wird einmalig unter der Solvex-Kennung übernommen")]
    public void DatenordnerWirdUebernommen() => WpfHost.Run(() =>
    {
        string migration = Path.Combine(WpfHost.Root, "migration", Guid.NewGuid().ToString("N"));
        string previousData = Path.Combine(migration, "Anno117ModStudio"), currentData = Path.Combine(migration, AppPaths.Identifier);
        Directory.CreateDirectory(previousData);
        File.WriteAllText(Path.Combine(previousData, "settings.json"), "{\"synthetic\":true}");
        Assert.True(AppPaths.TakeOverDirectory(previousData, currentData) && !Directory.Exists(previousData) && File.ReadAllText(Path.Combine(currentData, "settings.json")) == "{\"synthetic\":true}", "Der bisherige Datenordner wurde nicht übernommen und aufgeräumt.");
        Directory.CreateDirectory(previousData);
        Assert.True(!AppPaths.TakeOverDirectory(previousData, currentData) && Directory.Exists(previousData), "Ein vorhandener neuer Datenordner wurde durch den bisherigen ersetzt.");
    });
}

/// <summary>Formular, Asset-Reiter, Dialoge und Steuerelemente des echten Hauptfensters.</summary>
[Trait(Kategorie.Name, Kategorie.Oberflaeche)]
public sealed class OberflaechenTests
{
    [Theory(DisplayName = "Formular und Checkboxen")]
    [InlineData(1060, 740)]
    [InlineData(1280, 850)]
    [InlineData(1600, 1000)]
    public void FormularUndCheckboxen(double width, double height) => WpfHost.Run(() =>
    {
        var main = new MainWindow();
        var content = (FrameworkElement)main.Content;
        Layout(content, width - 16, height - 40);
        var formChecks = Children<CheckBox>(content).ToArray();
        Assert.True(formChecks.Length == 4, "Die Formular-Checkboxen wurden nicht dargestellt.");
        foreach (CheckBox check in formChecks) CheckAlignment(check);
        var version = (TextBox)main.FindName("NewVersion");
        var difficulty = (ComboBox)main.FindName("NewDifficulty");
        Assert.True(Math.Abs(version.ActualHeight - difficulty.ActualHeight) <= 1, "Eingabefeld und Auswahlliste haben unterschiedliche Höhen.");
        var heading = Children<TextBlock>(content).Single(t => t.Text == "Ein neues Mod-Projekt");
        Assert.True(heading.Foreground is SolidColorBrush ink && ink.Color.R > 180, "Reiterauswahl macht Inhaltstext auf dunklem Grund unlesbar.");
        var create = Children<Button>(content).Single(b => b.Content?.ToString() == "Mod-Projekt erstellen →");
        Rect buttonBounds = create.TransformToAncestor(content).TransformBounds(new Rect(create.RenderSize));
        Assert.True(buttonBounds.Bottom <= content.ActualHeight + 1 && buttonBounds.Right <= content.ActualWidth + 1, "Erstellen-Schaltfläche wird abgeschnitten.");
    });

    [Theory(DisplayName = "Asset-Reiter, Bonusauswahl und Suchzustand")]
    [InlineData(1060, 740)]
    [InlineData(1280, 850)]
    [InlineData(1600, 1000)]
    public void AssetReiter(double width, double height) => WpfHost.Run(() =>
    {
        var workspace = new AssetWorkspace(true); workspace.SetIndex(WpfHost.Index);
        Layout(workspace, width - 100, height - 260);
        var search = Children<TextBox>(workspace).Single(); search.Text = "Gabrias";
        Layout(workspace, width - 100, height - 260);
        var list = Children<DataGrid>(workspace).Single();
        list.SelectedIndex = 0;
        var row = (DataGridRow)list.ItemContainerGenerator.ContainerFromIndex(0);
        Assert.True(row != null, "Suchzeile wurde nicht dargestellt.");
        list.RaiseEvent(new MouseButtonEventArgs(Mouse.PrimaryDevice, 0, MouseButton.Left) { RoutedEvent = Control.MouseDoubleClickEvent, Source = row });
        Layout(workspace, width - 100, height - 260);
        var tabs = Children<TabControl>(workspace).First();
        Assert.True(tabs.Items.Count == 2 && tabs.SelectedIndex == 1, "Doppelklick öffnet keinen Asset-Reiter.");
        var editor = (AssetEditor)((TabItem)tabs.SelectedItem).Content;
        foreach (CheckBox check in Children<CheckBox>(editor)) CheckAlignment(check);
        var grid = Children<DataGrid>(editor).Single();
        Assert.True(grid.ActualHeight >= 120 && grid.ActualWidth >= 400 && grid.Items.Count == 4, "Einstellungen haben zu wenig Platz oder fehlen.");
        var valueScroller = Children<ScrollViewer>(grid).Single();
        Assert.True(valueScroller.ComputedHorizontalScrollBarVisibility == Visibility.Collapsed && valueScroller.ExtentWidth <= valueScroller.ViewportWidth + 1, "Die Einstellungsansicht erfordert horizontales Scrollen.");
        var openedHeader = (StackPanel)((TabItem)tabs.SelectedItem).Header;
        Assert.True(openedHeader.Children.OfType<TextBlock>().Single().Foreground is SolidColorBrush headerInk && headerInk.Color.R < 80, "Ausgewählter Asset-Reiter hat zu wenig Schriftkontrast.");
        var roles = Children<ListBox>(editor).Single(); roles.SelectedIndex = 2;
        Layout(workspace, width - 100, height - 260);
        var roleScroller = Children<ScrollViewer>(roles).Single();
        Assert.True(roleScroller.ComputedHorizontalScrollBarVisibility == Visibility.Collapsed && roleScroller.ExtentWidth <= roleScroller.ViewportWidth + 1, "Lange Bonusbereiche erzeugen einen horizontalen Scrollbalken.");
        Assert.True(grid.Columns[0].Visibility == Visibility.Collapsed && grid.Items.Cast<AssetProperty>().All(p => p.SourceGuid == "135"), "Bonusfilter zeigt falsche Daten.");
        grid.SelectedIndex = 0;
        AssetSelection? selected = null; workspace.Applied += value => selected = value;
        Children<Button>(editor).Single(b => b.Content?.ToString() == "Wert ändern →").RaiseEvent(new RoutedEventArgs(ButtonBase.ClickEvent));
        Assert.True(selected?.CreatePatch("3").Attribute("GUID")?.Value == "135", "Asset-Reiter übernimmt die falsche Bonus-GUID.");
        tabs.SelectedIndex = 0;
        Layout(workspace, width - 100, height - 260);
        Children<Button>(workspace).Single(b => b.Content?.ToString() == "Eintrag öffnen →").RaiseEvent(new RoutedEventArgs(ButtonBase.ClickEvent));
        Assert.True(tabs.Items.Count == 2 && tabs.SelectedIndex == 1, "Asset-Reiter wird doppelt geöffnet.");
        var header = (StackPanel)((TabItem)tabs.SelectedItem).Header;
        header.Children.OfType<Button>().Single().RaiseEvent(new RoutedEventArgs(ButtonBase.ClickEvent));
        Assert.True(tabs.Items.Count == 1 && search.Text == "Gabrias", "Schließen verliert den Suchzustand.");
    });

    [Fact(DisplayName = "Checkbox-Zustände und feste Ausrichtung")]
    public void CheckboxZustaende() => WpfHost.Run(() =>
    {
        var box = new CheckBox { Content = "Mehrspieler" };
        Layout(box, 220, 36); CheckAlignment(box);
        box.IsChecked = true; box.UpdateLayout();
        Assert.True(((UIElement)box.Template.FindName("CheckMark", box)).Visibility == Visibility.Visible, "Häkchen wird nicht angezeigt.");
        box.IsChecked = false; box.UpdateLayout();
        Assert.True(((UIElement)box.Template.FindName("CheckMark", box)).Visibility == Visibility.Collapsed, "Häkchen bleibt nach dem Abwählen sichtbar.");
    });

    [Fact(DisplayName = "Neues Asset zeigt GUID-Vorschau und sichere Speichersperre")]
    public void NeuesAssetVorschau() => WpfHost.Run(() =>
    {
        string project = Path.Combine(WpfHost.Root, "Projects", "Vorschau");
        var newAsset = new NewAssetWindow("Alex", () => null, _ => new(2001000000, 0, 3, [project]), (_, _, _, _) => throw new InvalidOperationException("Unbeabsichtigtes Speichern"));
        var newContent = (FrameworkElement)newAsset.Content;
        Layout(newContent, 666, 610);
        var newSave = Children<Button>(newContent).Single(b => b.Content?.ToString() == "Asset als Mod speichern");
        Assert.True(!newSave.IsEnabled && newSave.TransformToAncestor(newContent).TransformBounds(new Rect(newSave.RenderSize)).Bottom <= 611, "Unvollständiges Asset kann gespeichert werden oder die Schaltfläche wird abgeschnitten.");
        var newScroller = Children<ScrollViewer>(newContent).First(s => s.Content is StackPanel);
        Assert.True(newScroller.ComputedHorizontalScrollBarVisibility == Visibility.Collapsed && Children<TextBlock>(newContent).Any(t => t.Text.Contains("Nächste freie GUID: 2001000000")), "GUID-Vorschau fehlt oder erfordert horizontales Scrollen.");
    });

    [Fact(DisplayName = "Assistent führt zuerst zur Asset-Auswahl")]
    public void AssistentBeginntMitAuswahl() => WpfHost.Run(() =>
    {
        var modOp = new ModOpWindow();
        var modOpContent = (FrameworkElement)modOp.Content; Layout(modOpContent, 666, 610);
        Assert.True(!Children<Button>(modOpContent).Single(b => b.Content?.ToString() == "Änderung als Mod speichern").IsEnabled && Children<TextBox>(modOpContent).Any(t => t.Text.StartsWith("Wähle oben ein Asset")), "Der Assistent beginnt ohne verständlichen nächsten Schritt.");
    });

    [Fact(DisplayName = "Deutsche Beschriftung ausgewählter Aktionen")]
    public void DeutscheAktionsbeschriftung() => WpfHost.Run(() =>
    {
        var actions = new ComboBox { ItemsSource = new[] { new { Code = "replace", Label = "Wert ersetzen" } }, DisplayMemberPath = "Label", SelectedIndex = 0 };
        var actionHost = new Window { Content = actions, Width = 460, Height = 100, ShowInTaskbar = false, ShowActivated = false, WindowStartupLocation = WindowStartupLocation.Manual, Left = -32000, Top = -32000 };
        actionHost.Show();
        try
        {
            Layout(actions, 420, 40);
            actions.Dispatcher.Invoke(() => { }, System.Windows.Threading.DispatcherPriority.ContextIdle);
            Layout(actions, 420, 40);
            Assert.True(Children<TextBlock>(actions).Any(t => t.Text == "Wert ersetzen") && !Children<TextBlock>(actions).Any(t => t.Text.Contains("Code =")), "Die Aktion zeigt interne Datensätze statt der deutschen Beschriftung.");
        }
        finally { actionHost.Close(); }
    });

    /// <summary>
    /// Rendert das echte Hauptfenster mit einem synthetischen Mod-Projekt erst, nachdem die erzeugte ModOp im
    /// Editor steht. Mit ANNO117_MOD_STUDIO_VORSCHAU=&lt;PNG-Datei&gt; entsteht daraus das Vorschaubild (docs/VORSCHAU.md),
    /// sonst nur eine temporäre Aufnahme im Prüfordner.
    /// </summary>
    [Fact(DisplayName = "Vorschau zeigt eine tatsächlich erzeugte ModOp")]
    public void Vorschau() => WpfHost.Run(() =>
    {
        string? requested = Environment.GetEnvironmentVariable("ANNO117_MOD_STUDIO_VORSCHAU");
        string output = string.IsNullOrWhiteSpace(requested) ? Path.Combine(WpfHost.Root, "vorschau", "mod-editor.png") : Path.GetFullPath(requested);
        var options = new NewModOptions("Hafen mit mehr Lagerraum", "beispiel-hafen", "Beispielmodder", "1.0", "Gameplay", "unchanged", "Synthetisches Beispielprojekt für eine sichere Mod-Vorschau.", false, false, true, true);
        string project = ModService.CreateProject(Path.Combine(WpfHost.Root, "Preview", Guid.NewGuid().ToString("N")), options);
        ModService.AppendModOp(project, ModService.CreateModOp("replace", "2001000000", "/Values/Standard/Name", "Name", "Mein Beispielhafen"));
        var document = System.Xml.Linq.XDocument.Load(Path.Combine(project, ModService.AssetsPath));
        using (var writer = System.Xml.XmlWriter.Create(Path.Combine(project, ModService.AssetsPath), new System.Xml.XmlWriterSettings { Indent = true, NewLineOnAttributes = true, OmitXmlDeclaration = true })) document.Save(writer);
        var main = new MainWindow();
        Invoke(main, "LoadProject", project);
        Invoke(main, "SelectFile", ModService.AssetsPath);
        Assert.True(((TextBox)main.FindName("Editor")).Text.Contains("Mein Beispielhafen"), "Die Vorschau zeigt keine tatsächlich erzeugte ModOp.");
        ((TextBlock)main.FindName("ProjectLabel")).Text = "Beispielprojekt · Hafen mit mehr Lagerraum";
        ((TextBlock)main.FindName("Status")).Text = "Synthetisches Mod-Projekt geladen · Original-Spielarchive bleiben unverändert.";
        var content = (FrameworkElement)main.Content;
        Layout(content, 1280, 820);
        var bitmap = new System.Windows.Media.Imaging.RenderTargetBitmap(1280, 820, 96, 96, PixelFormats.Pbgra32);
        var backdrop = new DrawingVisual();
        using (DrawingContext drawing = backdrop.RenderOpen()) drawing.DrawRectangle(main.Background, null, new Rect(0, 0, 1280, 820));
        bitmap.Render(backdrop);
        bitmap.Render(content);
        var encoder = new System.Windows.Media.Imaging.PngBitmapEncoder();
        encoder.Frames.Add(System.Windows.Media.Imaging.BitmapFrame.Create(bitmap));
        Directory.CreateDirectory(Path.GetDirectoryName(output)!);
        using var stream = File.Create(output); encoder.Save(stream);
    });
}
