using Anno117ModStudio;
using Anno117ModStudio.Core;
using System.IO;
using System.Text.Json;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Controls.Primitives;
using System.Windows.Input;
using System.Windows.Media;

namespace Anno117ModStudio.UiChecks;

internal static class Program
{
    private static int passed;

    [STAThread]
    private static int Main(string[] args)
    {
        string root = Path.Combine(Path.GetTempPath(), "Anno117ModStudio-UiChecks-" + Guid.NewGuid().ToString("N"));
        string? previousRoot = Environment.GetEnvironmentVariable("ANNO117_MOD_STUDIO_TEST_ROOT");
        Environment.SetEnvironmentVariable("ANNO117_MOD_STUDIO_TEST_ROOT", root);
        var app = new App(); app.InitializeComponent();
        string folder = Path.Combine(root, "fixture"); Directory.CreateDirectory(folder);
        File.WriteAllText(Path.Combine(folder, "assets.xml"), """
        <AssetList><Assets>
          <Asset><Template>ItemWithBoost</Template><Values><Standard><GUID>133</GUID><Name>Specialist Mythic 15</Name></Standard><Text><OasisId>-1</OasisId></Text><Item><NeededPrestige>13000</NeededPrestige></Item><Effect><Buffs><Item><GUID>135</GUID></Item></Buffs></Effect><ItemWithBoost><BoostBuffs><Item><GUID>136</GUID></Item></BoostBuffs></ItemWithBoost></Values></Asset>
          <Asset><Template>BuildingBuff</Template><Values><Standard><GUID>135</GUID><Name>Buff</Name></Standard><Buff/><BuildingUpgrade><AdditionalAttributes><Prestige><AmountOrPercent><Value>2</Value><Percental>0</Percental></AmountOrPercent></Prestige></AdditionalAttributes></BuildingUpgrade></Values></Asset>
          <Asset><Template>BuildingBuff</Template><Values><Standard><GUID>136</GUID><Name>Boosted Buff</Name></Standard><Buff/><BuildingUpgrade><AdditionalFunctionalEffect>137</AdditionalFunctionalEffect><AdditionalAttributes><Prestige><AmountOrPercent><Value>4</Value><Percental>0</Percental></AmountOrPercent></Prestige></AdditionalAttributes></BuildingUpgrade></Values></Asset>
          <Asset><Template>Effect</Template><Values><Standard><GUID>137</GUID><Name>Functional Effect</Name></Standard><Effect><Buffs><Item><GUID>138</GUID></Item></Buffs></Effect></Values></Asset>
          <Asset><Template>BuildingBuff</Template><Values><Standard><GUID>138</GUID><Name>Functional Buff</Name></Standard><Buff/><BuildingUpgrade><AdditionalAttributes><Prestige><AmountOrPercent><Value>8</Value><Percental>0</Percental></AmountOrPercent></Prestige></AdditionalAttributes></BuildingUpgrade></Values></Asset>
        </Assets></AssetList>
        """);
        File.WriteAllText(Path.Combine(folder, "texts_german.xml"), "<TextExport><Texts><Text><LineId>-1</LineId><Text>Gabrias, der einzige ehrliche Holzfäller</Text></Text></Texts></TextExport>");
        File.WriteAllText(Path.Combine(folder, "templates.xml"), "<Templates/>");
        File.WriteAllText(Path.Combine(root, "index.json"), JsonSerializer.Serialize(new GameDataManifest(root, "fixture", DateTimeOffset.Now, [], 0)));
        var index = GameAssetIndex.LoadCache(root)!;
        try
        {
            foreach (var size in new[] { new Size(1060, 740), new Size(1280, 850), new Size(1600, 1000) })
            {
                var main = new MainWindow();
                var content = (FrameworkElement)main.Content;
                Layout(content, size.Width - 16, size.Height - 40);
                var formChecks = Children<CheckBox>(content).ToArray();
                Require(formChecks.Length == 4, "Die Formular-Checkboxen wurden nicht dargestellt.");
                foreach (CheckBox check in formChecks) CheckAlignment(check);
                var version = (TextBox)main.FindName("NewVersion");
                var difficulty = (ComboBox)main.FindName("NewDifficulty");
                Require(Math.Abs(version.ActualHeight - difficulty.ActualHeight) <= 1, "Eingabefeld und Auswahlliste haben unterschiedliche Höhen.");
                var heading = Children<TextBlock>(content).Single(t => t.Text == "Ein neues Mod-Projekt");
                Require(heading.Foreground is SolidColorBrush ink && ink.Color.R > 180, "Reiterauswahl macht Inhaltstext auf dunklem Grund unlesbar.");
                var create = Children<Button>(content).Single(b => b.Content?.ToString() == "Mod-Projekt erstellen →");
                Rect buttonBounds = create.TransformToAncestor(content).TransformBounds(new Rect(create.RenderSize));
                Require(buttonBounds.Bottom <= content.ActualHeight + 1 && buttonBounds.Right <= content.ActualWidth + 1, "Erstellen-Schaltfläche wird abgeschnitten.");
                Check($"Formular und Checkboxen bei {size.Width} × {size.Height}");

                var workspace = new AssetWorkspace(true); workspace.SetIndex(index);
                Layout(workspace, size.Width - 100, size.Height - 260);
                var search = Children<TextBox>(workspace).Single(); search.Text = "Gabrias";
                Layout(workspace, size.Width - 100, size.Height - 260);
                var list = Children<DataGrid>(workspace).Single();
                list.SelectedIndex = 0;
                var row = (DataGridRow)list.ItemContainerGenerator.ContainerFromIndex(0);
                Require(row != null, "Suchzeile wurde nicht dargestellt.");
                list.RaiseEvent(new MouseButtonEventArgs(Mouse.PrimaryDevice, 0, MouseButton.Left) { RoutedEvent = Control.MouseDoubleClickEvent, Source = row });
                Layout(workspace, size.Width - 100, size.Height - 260);
                var tabs = Children<TabControl>(workspace).First();
                Require(tabs.Items.Count == 2 && tabs.SelectedIndex == 1, "Doppelklick öffnet keinen Asset-Reiter.");
                var editor = (AssetEditor)((TabItem)tabs.SelectedItem).Content;
                foreach (CheckBox check in Children<CheckBox>(editor)) CheckAlignment(check);
                var grid = Children<DataGrid>(editor).Single();
                Require(grid.ActualHeight >= 120 && grid.ActualWidth >= 400 && grid.Items.Count == 4, "Einstellungen haben zu wenig Platz oder fehlen.");
                var valueScroller = Children<ScrollViewer>(grid).Single();
                Require(valueScroller.ComputedHorizontalScrollBarVisibility == Visibility.Collapsed && valueScroller.ExtentWidth <= valueScroller.ViewportWidth + 1, "Die Einstellungsansicht erfordert horizontales Scrollen.");
                var openedHeader = (StackPanel)((TabItem)tabs.SelectedItem).Header;
                Require(openedHeader.Children.OfType<TextBlock>().Single().Foreground is SolidColorBrush headerInk && headerInk.Color.R < 80, "Ausgewählter Asset-Reiter hat zu wenig Schriftkontrast.");
                var roles = Children<ListBox>(editor).Single(); roles.SelectedIndex = 2;
                Layout(workspace, size.Width - 100, size.Height - 260);
                var roleScroller = Children<ScrollViewer>(roles).Single();
                Require(roleScroller.ComputedHorizontalScrollBarVisibility == Visibility.Collapsed && roleScroller.ExtentWidth <= roleScroller.ViewportWidth + 1, "Lange Bonusbereiche erzeugen einen horizontalen Scrollbalken.");
                Require(grid.Columns[0].Visibility == Visibility.Collapsed && grid.Items.Cast<AssetProperty>().All(p => p.SourceGuid == "135"), "Bonusfilter zeigt falsche Daten.");
                grid.SelectedIndex = 0;
                AssetSelection? selected = null; workspace.Applied += value => selected = value;
                Children<Button>(editor).Single(b => b.Content?.ToString() == "Wert ändern →").RaiseEvent(new RoutedEventArgs(ButtonBase.ClickEvent));
                Require(selected?.CreatePatch("3").Attribute("GUID")?.Value == "135", "Asset-Reiter übernimmt die falsche Bonus-GUID.");
                tabs.SelectedIndex = 0;
                Layout(workspace, size.Width - 100, size.Height - 260);
                Children<Button>(workspace).Single(b => b.Content?.ToString() == "Eintrag öffnen →").RaiseEvent(new RoutedEventArgs(ButtonBase.ClickEvent));
                Require(tabs.Items.Count == 2 && tabs.SelectedIndex == 1, "Asset-Reiter wird doppelt geöffnet.");
                var header = (StackPanel)((TabItem)tabs.SelectedItem).Header;
                header.Children.OfType<Button>().Single().RaiseEvent(new RoutedEventArgs(ButtonBase.ClickEvent));
                Require(tabs.Items.Count == 1 && search.Text == "Gabrias", "Schließen verliert den Suchzustand.");
                Check($"Asset-Reiter, Bonusauswahl und Suchzustand bei {size.Width} × {size.Height}");
            }
            var box = new CheckBox { Content = "Mehrspieler" };
            Layout(box, 220, 36); CheckAlignment(box);
            box.IsChecked = true; box.UpdateLayout();
            Require(((UIElement)box.Template.FindName("CheckMark", box)).Visibility == Visibility.Visible, "Häkchen wird nicht angezeigt.");
            box.IsChecked = false; box.UpdateLayout();
            Require(((UIElement)box.Template.FindName("CheckMark", box)).Visibility == Visibility.Collapsed, "Häkchen bleibt nach dem Abwählen sichtbar.");
            Check("Checkbox-Zustände und feste Ausrichtung");
            var projectOptions = new NewModOptions("UI-Prüfung", "ui-test", "Alex", "1.0", "Gameplay", "unchanged", "", false, false, true, true);
            string project = ModService.CreateProject(Path.Combine(root, "Projects"), projectOptions);
            var reload = new MainWindow();
            void Invoke(string name, string value) => typeof(MainWindow).GetMethod(name, System.Reflection.BindingFlags.Instance | System.Reflection.BindingFlags.NonPublic)!.Invoke(reload, [value]);
            Invoke("LoadProject", project); Invoke("SelectFile", ModService.AssetsPath);
            ModService.AppendModOp(project, ModService.CreateModOp("replace", "133", "/Values/Standard/Name", "Name", "Gespeichert"));
            Invoke("LoadProject", project); Invoke("SelectFile", ModService.AssetsPath);
            Require(((TextBox)reload.FindName("Editor")).Text.Contains("Gespeichert") && !((TextBox)reload.FindName("Editor")).IsReadOnly && ((TextBlock)reload.FindName("FileLabel")).Text.EndsWith("assets.xml"), "Erneutes Laden derselben Datei lässt den Editor leer.");
            Check("Gespeicherte ModOp wird sofort im Editor angezeigt");
            var newAsset = new NewAssetWindow("Alex", () => null, _ => new(2001000000, 0, 3, [project]), (_, _, _, _) => throw new Exception("Unbeabsichtigtes Speichern"));
            var newContent = (FrameworkElement)newAsset.Content;
            Layout(newContent, 666, 610);
            var newSave = Children<Button>(newContent).Single(b => b.Content?.ToString() == "Asset als Mod speichern");
            Require(!newSave.IsEnabled && newSave.TransformToAncestor(newContent).TransformBounds(new Rect(newSave.RenderSize)).Bottom <= 611, "Unvollständiges Asset kann gespeichert werden oder die Schaltfläche wird abgeschnitten.");
            var newScroller = Children<ScrollViewer>(newContent).First(s => s.Content is StackPanel);
            Require(newScroller.ComputedHorizontalScrollBarVisibility == Visibility.Collapsed && Children<TextBlock>(newContent).Any(t => t.Text.Contains("Nächste freie GUID: 2001000000")), "GUID-Vorschau fehlt oder erfordert horizontales Scrollen.");
            Check("Neues Asset zeigt GUID-Vorschau und sichere Speichersperre");
            var modOp = new ModOpWindow();
            var modOpContent = (FrameworkElement)modOp.Content; Layout(modOpContent, 666, 610);
            Require(!Children<Button>(modOpContent).Single(b => b.Content?.ToString() == "Änderung als Mod speichern").IsEnabled && Children<TextBox>(modOpContent).Any(t => t.Text.StartsWith("Wähle oben ein Asset")), "Der Assistent beginnt ohne verständlichen nächsten Schritt.");
            Check("Assistent führt zuerst zur Asset-Auswahl");
            var actions = new ComboBox { ItemsSource = new[] { new { Code = "replace", Label = "Wert ersetzen" } }, DisplayMemberPath = "Label", SelectedIndex = 0 };
            var actionHost = new Window { Content = actions, Width = 460, Height = 100, ShowInTaskbar = false, ShowActivated = false, WindowStartupLocation = WindowStartupLocation.Manual, Left = -32000, Top = -32000 };
            actionHost.Show();
            Layout(actions, 420, 40);
            actions.Dispatcher.Invoke(() => { }, System.Windows.Threading.DispatcherPriority.ContextIdle);
            Layout(actions, 420, 40);
            Require(Children<TextBlock>(actions).Any(t => t.Text == "Wert ersetzen") && !Children<TextBlock>(actions).Any(t => t.Text.Contains("Code =")), "Die Aktion zeigt interne Datensätze statt der deutschen Beschriftung.");
            actionHost.Close();
            Check("Deutsche Beschriftung ausgewählter Aktionen");
            Require(AppPaths.DataDirectory.StartsWith(root + Path.DirectorySeparatorChar, StringComparison.OrdinalIgnoreCase) && AppPaths.GameDirectory.StartsWith(root + Path.DirectorySeparatorChar, StringComparison.OrdinalIgnoreCase), "Die Prüfung verwendet persönliche Daten- oder Spielpfade.");
            Check("Persönliche Einstellungen und Spielarchive bleiben außerhalb der Prüfung");
            Environment.SetEnvironmentVariable("ANNO117_MOD_STUDIO_TEST_ROOT", Path.GetPathRoot(root));
            bool rejected = false;
            try { _ = AppPaths.DataDirectory; } catch (InvalidOperationException) { rejected = true; }
            finally { Environment.SetEnvironmentVariable("ANNO117_MOD_STUDIO_TEST_ROOT", root); }
            Require(rejected, "Ein ungültiger Prüfpfad darf nicht auf das echte Benutzerprofil zurückfallen.");
            Check("Ungültige Prüfpfade werden sicher abgelehnt");
            string stage = Path.Combine(root, "sperrtest-staging");
            string promoted = Path.Combine(root, "sperrtest-ziel");
            Directory.CreateDirectory(stage);
            string locked = Path.Combine(stage, "beispiel.exe");
            File.WriteAllText(locked, "Synthetische Datei");
            using (var handle = new FileStream(locked, FileMode.Open, FileAccess.Read, FileShare.Read))
            {
                var release = Task.Run(() => { Thread.Sleep(1000); handle.Dispose(); });
                var move = typeof(InstallationService).GetMethod("MoveDirectory", System.Reflection.BindingFlags.NonPublic | System.Reflection.BindingFlags.Static)
                    ?? throw new InvalidOperationException("Installationsverschiebung fehlt.");
                move.Invoke(null, [stage, promoted]);
                release.GetAwaiter().GetResult();
            }
            Require(File.Exists(Path.Combine(promoted, "beispiel.exe")) && !Directory.Exists(stage), "Vorübergehende Dateisperre wurde nicht überbrückt.");
            Check("Installation überbrückt eine vorübergehende Dateisperre");
            string occupiedStage = Path.Combine(root, "belegtes-ziel-staging");
            Directory.CreateDirectory(occupiedStage);
            string sentinel = Path.Combine(promoted, "vorhandene-datei.txt");
            File.WriteAllText(sentinel, "Vorhandener Inhalt");
            bool occupiedRejected = false;
            try
            {
                typeof(InstallationService).GetMethod("MoveDirectory", System.Reflection.BindingFlags.NonPublic | System.Reflection.BindingFlags.Static)!.Invoke(null, [occupiedStage, promoted]);
            }
            catch (System.Reflection.TargetInvocationException error) when (error.InnerException is IOException) { occupiedRejected = true; }
            Require(occupiedRejected && Directory.Exists(occupiedStage) && File.ReadAllText(sentinel) == "Vorhandener Inhalt", "Ein belegtes Ziel muss unverändert bleiben.");
            Check("Belegte Installationsziele bleiben unverändert");
            if (args is ["--capture", var capture]) CapturePreview(root, capture);
            Console.WriteLine($"{passed} Oberflächenprüfungen bestanden.");
            return 0;
        }
        catch (Exception error) { Console.Error.WriteLine("FEHLER  " + error); return 1; }
        finally
        {
            Environment.SetEnvironmentVariable("ANNO117_MOD_STUDIO_TEST_ROOT", previousRoot);
            WorkingFiles.Recycle(root);
        }
    }

    private static void CapturePreview(string root, string output)
    {
        var options = new NewModOptions("Hafen mit mehr Lagerraum", "beispiel-hafen", "Beispielmodder", "1.0", "Gameplay", "unchanged", "Synthetisches Beispielprojekt für eine sichere Mod-Vorschau.", false, false, true, true);
        string project = ModService.CreateProject(Path.Combine(root, "Preview"), options);
        ModService.AppendModOp(project, ModService.CreateModOp("replace", "2001000000", "/Values/Standard/Name", "Name", "Mein Beispielhafen"));
        var document = System.Xml.Linq.XDocument.Load(Path.Combine(project, ModService.AssetsPath));
        using (var writer = System.Xml.XmlWriter.Create(Path.Combine(project, ModService.AssetsPath), new System.Xml.XmlWriterSettings { Indent = true, NewLineOnAttributes = true, OmitXmlDeclaration = true })) document.Save(writer);
        var main = new MainWindow();
        var flags = System.Reflection.BindingFlags.Instance | System.Reflection.BindingFlags.NonPublic;
        typeof(MainWindow).GetMethod("LoadProject", flags)!.Invoke(main, [project]);
        typeof(MainWindow).GetMethod("SelectFile", flags)!.Invoke(main, [ModService.AssetsPath]);
        Require(((TextBox)main.FindName("Editor")).Text.Contains("Mein Beispielhafen"), "Die Vorschau zeigt keine tatsächlich erzeugte ModOp.");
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
        string file = Path.GetFullPath(output); Directory.CreateDirectory(Path.GetDirectoryName(file)!);
        using var stream = File.Create(file); encoder.Save(stream);
        Console.WriteLine("Echte WPF-Vorschau mit synthetischer ModOp erzeugt: " + file);
    }

    private static void Layout(FrameworkElement control, double width, double height)
    {
        control.Measure(new Size(width, height)); control.Arrange(new Rect(0, 0, width, height)); control.UpdateLayout();
    }
    private static void CheckAlignment(CheckBox check)
    {
        check.ApplyTemplate();
        var frame = (FrameworkElement)check.Template.FindName("CheckBoxFrame", check);
        var label = (FrameworkElement)check.Template.FindName("CheckBoxLabel", check);
        var a = frame.TransformToAncestor(check).TransformBounds(new Rect(frame.RenderSize));
        var b = label.TransformToAncestor(check).TransformBounds(new Rect(label.RenderSize));
        Require(check.ActualHeight >= 36 && a.Width == 18 && a.Height == 18 && b.Width > 0 && b.Height > 0, "Checkbox oder Beschriftung ist nicht sichtbar angeordnet.");
        Require(Math.Abs(a.Top + a.Height / 2 - b.Top - b.Height / 2) <= 1, "Checkbox und Beschriftung sind vertikal versetzt.");
        Require(a.Right <= b.Left && b.Right <= check.ActualWidth + 1, "Checkbox überlappt oder schneidet ihre Beschriftung ab.");
    }
    private static IEnumerable<T> Children<T>(DependencyObject parent) where T : DependencyObject
    {
        for (int i = 0; i < VisualTreeHelper.GetChildrenCount(parent); i++)
        {
            var child = VisualTreeHelper.GetChild(parent, i);
            if (child is T match) yield return match;
            foreach (var nested in Children<T>(child)) yield return nested;
        }
    }
    private static void Require(bool condition, string message) { if (!condition) throw new InvalidOperationException(message); }
    private static void Check(string name) { passed++; Console.WriteLine("OK  " + name); }
}
