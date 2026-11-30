using Anno117ModStudio.Core;
using Microsoft.Win32;
using System.ComponentModel;
using System.Diagnostics;
using System.IO;
using System.Text;
using System.Text.Json;
using System.Windows;
using System.Windows.Controls;

namespace Anno117ModStudio;

public partial class MainWindow : Window
{
    private static readonly string AppTitle = "Anno 117 Mod Studio " + typeof(MainWindow).Assembly.GetName().Version?.ToString(2);
    private string? project;
    private string? currentFile;
    private bool dirty;
    private bool loading;
    private IReadOnlyList<ModRecord> records = [];
    private GameAssetIndex? gameIndex;
    private readonly AssetWorkspace assetBrowser;
    private static string GameCache => Path.Combine(AppPaths.DataDirectory, "GameData");
    private static string SettingsFile => Path.Combine(AppPaths.DataDirectory, "settings.json");

    public MainWindow()
    {
        InitializeComponent();
        Title = AppTitle;
        assetBrowser = new AssetWorkspace(true);
        AssetBrowserHost.Content = assetBrowser;
        assetBrowser.Applied += selected => Guard(() => ShowGuidedValue(selected));
        WorkspacePath.Text = AppPaths.ProjectsDirectory;
        ModsPath.Text = AppPaths.ModsDirectory;
        GameFolder.Text = AppPaths.GameDirectory;
        try
        {
            if (File.Exists(SettingsFile))
            {
                var settings = JsonSerializer.Deserialize<Dictionary<string, string>>(File.ReadAllText(SettingsFile));
                if (settings?.GetValueOrDefault("Workspace") is { Length: > 0 } workspace) WorkspacePath.Text = workspace;
                if (settings?.GetValueOrDefault("Mods") is { Length: > 0 } mods) ModsPath.Text = mods;
                if (settings?.GetValueOrDefault("Game") is { Length: > 0 } game) GameFolder.Text = game;
            }
        }
        catch (Exception e) when (e is IOException or JsonException) { Status.Text = "Einstellungen konnten nicht gelesen werden; Standardpfade werden verwendet."; }
        InputBindings.Add(new System.Windows.Input.KeyBinding(new SaveCommand(this), System.Windows.Input.Key.S, System.Windows.Input.ModifierKeys.Control));
        Loaded += async (_, _) => await RefreshGameData(false);
    }

    private void Guard(Action action)
    {
        try { action(); }
        catch (Exception e) when (e is IOException or UnauthorizedAccessException or InvalidDataException or JsonException or System.Xml.XmlException or ArgumentException or InvalidOperationException or Win32Exception)
        { MessageBox.Show(this, e.Message, "Aktion konnte nicht abgeschlossen werden", MessageBoxButton.OK, MessageBoxImage.Warning); }
    }

    private string? PickFolder(string title, string initial = "")
    {
        var dialog = new OpenFolderDialog { Title = title, InitialDirectory = Directory.Exists(initial) ? initial : Environment.GetFolderPath(Environment.SpecialFolder.MyDocuments) };
        return dialog.ShowDialog(this) == true ? dialog.FolderName : null;
    }

    private void Workspace_Click(object sender, RoutedEventArgs e) => Guard(() =>
    {
        if (PickFolder("Ordner für Mod-Quellprojekte", WorkspacePath.Text) is { } path) { WorkspacePath.Text = path; SaveSettings(); }
    });

    private void Create_Click(object sender, RoutedEventArgs e) => Guard(() =>
    {
        if (!ConfirmSave()) return;
        EnsureWorkingLocation(WorkspacePath.Text);
        var options = new NewModOptions(NewName.Text.Trim(), NewId.Text.Trim(), NewCreator.Text.Trim(), NewVersion.Text.Trim(), ((ComboBoxItem)NewCategory.SelectedItem).Tag.ToString()!, ((ComboBoxItem)NewDifficulty.SelectedItem).Tag.ToString()!, NewDescription.Text.Trim(), RequiresNewGame.IsChecked == true, SafeToRemove.IsChecked == true, Multiplayer.IsChecked == true, Campaign.IsChecked == true);
        string path = ModService.CreateProject(WorkspacePath.Text, options);
        LoadProject(path);
        SelectFile("modinfo.json");
        Status.Text = "Projekt erstellt: " + path;
    });

    private void OpenProject_Click(object sender, RoutedEventArgs e) => Guard(() =>
    {
        if (!ConfirmSave()) return;
        if (PickFolder("Mod-Projekt öffnen", WorkspacePath.Text) is { } path) LoadProject(path);
    });

    private void LoadProject(string path)
    {
        EnsureWorkingLocation(path);
        if (ModService.FindMetadata(path) == null) throw new InvalidDataException("Der gewählte Ordner ist kein Mod-Projekt. Bitte den Ordner mit modinfo.json oder modinfo.jsonc auswählen.");
        var files = ModService.ProjectFiles(path);
        project = Path.GetFullPath(path);
        currentFile = null;
        loading = true;
        ProjectFiles.SelectedItem = null;
        ProjectFiles.ItemsSource = files;
        Editor.Clear();
        Editor.IsReadOnly = true;
        loading = false;
        SetDirty(false);
        ProjectLabel.Text = project;
        FileLabel.Text = "Datei auswählen";
        Tabs.SelectedIndex = 1;
        Status.Text = $"{files.Count} Projektdateien geladen.";
    }

    private void SelectFile(string relative) => ProjectFiles.SelectedItem = ProjectFiles.Items.Cast<string>().FirstOrDefault(p => p.Equals(relative.Replace('/', Path.DirectorySeparatorChar), StringComparison.OrdinalIgnoreCase));

    private void ProjectFiles_SelectionChanged(object sender, SelectionChangedEventArgs e)
    {
        if (loading || project == null || ProjectFiles.SelectedItem is not string relative) return;
        if (!ConfirmSave())
        {
            loading = true;
            ProjectFiles.SelectedItem = currentFile;
            loading = false;
            return;
        }
        Guard(() =>
        {
            string full = ModService.ResolveChild(project, relative);
            string ext = Path.GetExtension(full).ToLowerInvariant();
            if (!new[] { ".json", ".jsonc", ".xml", ".lua", ".txt", ".md", ".cfg", ".ifo", ".prp", ".csv" }.Contains(ext))
                throw new InvalidDataException("Diese Datei ist kein unterstütztes Textformat. Grafiken und Binärdateien bitte in einem passenden externen Werkzeug bearbeiten.");
            if (new FileInfo(full).Length > 16 * 1024 * 1024) throw new InvalidDataException("Dateien über 16 MB bitte mit einem externen Editor öffnen.");
            string text = File.ReadAllText(full, new UTF8Encoding(false, true));
            loading = true;
            Editor.Text = text;
            Editor.IsReadOnly = false;
            currentFile = relative;
            loading = false;
            SetDirty(false);
            FileLabel.Text = relative;
        });
    }

    private void SetDirty(bool value) { dirty = value; Title = AppTitle + (dirty ? " • Ungespeichert" : ""); }
    private void Editor_TextChanged(object sender, TextChangedEventArgs e) { if (!loading && currentFile != null) SetDirty(true); }

    private bool SaveCurrent()
    {
        if (project == null || currentFile == null) return true;
        try
        {
            ModService.WriteText(project, currentFile, Editor.Text);
            SetDirty(false);
            Status.Text = "Gespeichert: " + currentFile;
            return true;
        }
        catch (Exception e) when (e is IOException or UnauthorizedAccessException or InvalidDataException)
        { MessageBox.Show(this, e.Message, "Speichern fehlgeschlagen", MessageBoxButton.OK, MessageBoxImage.Error); return false; }
    }

    private bool ConfirmSave()
    {
        if (!dirty) return true;
        var response = MessageBox.Show(this, "Änderungen an der geöffneten Datei speichern?", "Ungespeicherte Änderungen", MessageBoxButton.YesNoCancel, MessageBoxImage.Question);
        if (response == MessageBoxResult.Cancel) return false;
        if (response == MessageBoxResult.Yes) return SaveCurrent();
        SetDirty(false);
        return true;
    }

    private bool RequireProject()
    {
        if (project != null) return true;
        MessageBox.Show(this, "Bitte zuerst eine Mod erstellen oder ein Projekt öffnen.", "Projekt öffnen");
        return false;
    }

    private void EnsureWorkingLocation(string path)
    {
        string full = Path.GetFullPath(path).TrimEnd(Path.DirectorySeparatorChar);
        foreach (string protectedPath in new[] { GameFolder.Text, ModsPath.Text }.Where(p => !string.IsNullOrWhiteSpace(p)))
        {
            string prefix = Path.GetFullPath(protectedPath).TrimEnd(Path.DirectorySeparatorChar);
            if (full.Equals(prefix, StringComparison.OrdinalIgnoreCase) || full.StartsWith(prefix + Path.DirectorySeparatorChar, StringComparison.OrdinalIgnoreCase))
                throw new InvalidDataException("Die Spielinstallation und installierte Mods werden nicht als Quellprojekt bearbeitet. Bitte unter Installierte Mods eine Projektkopie in deinem getrennten Projektordner erstellen.");
        }
    }

    private void Save_Click(object sender, RoutedEventArgs e) { if (RequireProject()) SaveCurrent(); }

    private void NewFile_Click(object sender, RoutedEventArgs e) => Guard(() =>
    {
        if (!RequireProject() || !ConfirmSave()) return;
        var prompt = new InputWindow("Neue Projektdatei", "Relativer Pfad, zum Beispiel data/base/config/gui/texts_german.xml", "") { Owner = this };
        if (prompt.ShowDialog() != true) return;
        string full = ModService.ResolveChild(project!, prompt.Value);
        if (File.Exists(full)) throw new IOException("Diese Datei existiert bereits.");
        ModService.WriteText(project!, prompt.Value, prompt.Value.EndsWith("assets.xml", StringComparison.OrdinalIgnoreCase) ? "<ModOps>\n</ModOps>\n" : "");
        LoadProject(project!);
        SelectFile(prompt.Value);
    });

    private void ModOp_Click(object sender, RoutedEventArgs e) => Guard(() => ShowModOp(null));

    private void NewAsset_Click(object sender, RoutedEventArgs e) => Guard(() =>
    {
        if (!RequireProject() || !ConfirmSave()) return;
        if (gameIndex == null) { Tabs.SelectedIndex = 4; MessageBox.Show(this, "Bitte zuerst die Spieldaten einlesen, danach eine Vorlage wählen.", "Spieldaten fehlen"); return; }
        EnsureWorkingLocation(project!);
        string[] roots = new[] { ModsPath.Text, Path.Combine(GameFolder.Text, "mods"), WorkspacePath.Text, Path.GetDirectoryName(project!)!, project! }.Where(p => !string.IsNullOrWhiteSpace(p)).ToArray();
        long[] gameGuids = gameIndex.Assets.Select(a => long.Parse(a.Guid, System.Globalization.CultureInfo.InvariantCulture)).ToArray();
        string creator = ModService.ReadMetadata(ModService.FindMetadata(project!)!)["CreatorName"]?.ToString() ?? NewCreator.Text;
        var dialog = new NewAssetWindow(creator, PickAsset,
            range => GuidAllocation.Scan(range, roots, gameGuids),
            (source, german, english, range) => AssetCreation.Save(project!, source.Guid, german, english, range, roots, gameGuids)) { Owner = this };
        if (dialog.ShowDialog() != true || dialog.SavedGuid == null) return;
        LoadProject(project!); SelectFile(ModService.AssetsPath);
        Status.Text = $"Neues Asset mit GUID {dialog.SavedGuid} gespeichert · deutsche und englische Sprachdatei ergänzt.";
    });

    private void ShowModOp(AssetSelection? preset)
    {
        if (!RequireProject() || !ConfirmSave()) return;
        var dialog = new ModOpWindow(() => PickAsset(true), preset) { Owner = this };
        if (dialog.ShowDialog() != true || dialog.Operation == null) return;
        ModService.AppendModOp(project!, dialog.Operation);
        LoadProject(project!);
        SelectFile(ModService.AssetsPath);
        Tabs.SelectedIndex = 1;
        Status.Text = "ModOp ergänzt. Die GUID und der XPath müssen in den Spieldaten existieren.";
    }

    private AssetSelection? PickAsset() => PickAsset(false);

    private AssetSelection? PickAsset(bool requireProperty)
    {
        if (gameIndex == null)
        {
            MessageBox.Show(this, "Bitte zuerst im Reiter GUID-Suche die lokalen Spieldaten einlesen.", "Noch kein Suchindex");
            return null;
        }
        var picker = new AssetPickerWindow(gameIndex, requireProperty) { Owner = Application.Current.Windows.OfType<Window>().FirstOrDefault(w => w.IsActive) ?? this };
        return picker.ShowDialog() == true ? picker.Selection : null;
    }

    private void GuidedEdit_Click(object sender, RoutedEventArgs e) => Guard(() =>
    {
        if (!RequireProject() || !ConfirmSave()) return;
        if (gameIndex == null) { Tabs.SelectedIndex = 4; MessageBox.Show(this, "Bitte zuerst die Spieldaten einlesen. Danach kannst du Assets nach Namen suchen.", "GUID-Suche vorbereiten"); return; }
        var picker = new AssetPickerWindow(gameIndex, true) { Owner = this };
        if (picker.ShowDialog() == true && picker.Selection != null) ShowGuidedValue(picker.Selection);
    });

    private void ShowGuidedValue(AssetSelection selected)
    {
        if (!RequireProject() || !ConfirmSave()) return;
        if (selected.Property == null) throw new InvalidDataException("Bitte eine konkrete Einstellung aus der Eigenschaftsliste auswählen.");
        if (selected.Property.Path == "/Values/Standard/GUID") throw new InvalidDataException("Die GUID ist die Identität des Assets. Wähle eine Spieleinstellung wie Kapazität, Reichweite oder Kosten.");
        var dialog = new GuidedValueWindow(selected) { Owner = this };
        if (dialog.ShowDialog() != true || dialog.Operation == null) return;
        ModService.AppendModOp(project!, dialog.Operation);
        LoadProject(project!);
        SelectFile(ModService.AssetsPath);
        Status.Text = "Änderung als Mod-Patch gespeichert. Die Spieldaten bleiben unverändert: " + selected.Property.Label;
    }

    private void SetGameIndex(GameAssetIndex index)
    {
        gameIndex = index;
        assetBrowser.SetIndex(index);
        bool current = index.IsCurrent;
        IndexStatus.Text = $"Datenstand {index.Manifest.IndexedAt.LocalDateTime:g} • " + (current ? "aktuell" : "neu einlesen");
        IndexStatus.ToolTip = $"{index.Assets.Count:N0} Assets aus {index.Manifest.ArchiveCount} berücksichtigten Archiven\n{index.Manifest.GameFolder}\n" +
            string.Join("\n", index.Manifest.Sources.Select(s => Path.GetFileName(s.Key) + " aus " + s.Value));
    }

    private void GameFolder_Click(object sender, RoutedEventArgs e) => Guard(() =>
    {
        if (PickFolder("Anno-117-Spielordner mit Bin und maindata", GameFolder.Text) is { } folder) { GameFolder.Text = folder; SaveSettings(); }
    });

    private async void BuildIndex_Click(object sender, RoutedEventArgs e) => await RefreshGameData(true);

    private async Task RefreshGameData(bool force)
    {
        IndexButton.IsEnabled = false;
        string folder = GameFolder.Text.Trim();
        try
        {
            var progress = new Progress<string>(message => IndexStatus.Text = message);
            var index = await Task.Run(() => force ? GameAssetIndex.Build(folder, GameCache, progress) : GameAssetIndex.LoadCurrent(folder, GameCache, progress));
            SetGameIndex(index);
            SaveSettings();
            Status.Text = $"GUID-Suche bereit • {index.Assets.Count(a => a.IsVisibleByDefault):N0} Spielinhalte";
        }
        catch (Exception ex) when (ex is IOException or UnauthorizedAccessException or InvalidDataException or System.Xml.XmlException or ArgumentException)
        { IndexStatus.Text = "Einlesen fehlgeschlagen: " + ex.Message; }
        finally { IndexButton.IsEnabled = true; }
    }

    private IReadOnlyList<ValidationIssue>? CheckProject()
    {
        if (!RequireProject() || !SaveCurrent()) return null;
        var issues = ModService.Validate(project!);
        ValidationGrid.ItemsSource = issues;
        Status.Text = $"Strukturprüfung: {issues.Count(i => i.IsError)} Fehler, {issues.Count(i => !i.IsError)} Hinweise.";
        return issues;
    }

    private void Validate_Click(object sender, RoutedEventArgs e) => Guard(() => { if (CheckProject() != null) Tabs.SelectedIndex = 3; });

    private bool ReadyToDeliver()
    {
        var issues = CheckProject();
        if (issues == null) return false;
        if (issues.Any(i => i.IsError)) { Tabs.SelectedIndex = 3; MessageBox.Show(this, "Bitte vor der Auslieferung die angezeigten Strukturfehler beheben.", "Projekt prüfen"); return false; }
        return true;
    }

    private void Package_Click(object sender, RoutedEventArgs e) => Guard(() =>
    {
        if (!ReadyToDeliver()) return;
        var dialog = new SaveFileDialog { Title = "Mod als ZIP exportieren", FileName = Path.GetFileName(project) + ".zip", Filter = "ZIP-Archiv|*.zip" };
        if (dialog.ShowDialog(this) != true) return;
        ModService.Package(project!, dialog.FileName);
        Status.Text = "Mod-ZIP erstellt: " + dialog.FileName;
    });

    private void Deploy_Click(object sender, RoutedEventArgs e) => Guard(() =>
    {
        if (!ReadyToDeliver()) return;
        string? destination = PickFolder("Anno-117-Modordner für Installation", ModsPath.Text);
        if (destination == null) return;
        string target = Path.Combine(destination, Path.GetFileName(project!));
        bool overwrite = Directory.Exists(target);
        string message = overwrite ? "Die installierte Mod aktualisieren? Die bisherige Version wird vorher in einem separaten Sicherungsordner aufbewahrt.\n\n" + target : "Die Mod in diesen Ordner installieren?\n\n" + target;
        if (MessageBox.Show(this, message + "\n\nBeende Anno vor der Installation.", "Mod installieren", MessageBoxButton.YesNo, MessageBoxImage.Question) != MessageBoxResult.Yes) return;
        var result = ModService.Deploy(project!, destination, overwrite);
        ModsPath.Text = destination;
        SaveSettings();
        MessageBox.Show(this, "Installiert nach:\n" + result.Target + (result.Backup == null ? "" : "\n\nVorherige Version gesichert unter:\n" + result.Backup) + "\n\nDie Aktivierung im Spielprofil bitte kontrollieren.", "Installation abgeschlossen");
    });

    private void ModsFolder_Click(object sender, RoutedEventArgs e) => Guard(() => { if (PickFolder("Modordner auswählen", ModsPath.Text) is { } path) { ModsPath.Text = path; SaveSettings(); Scan(); } });
    private void Scan_Click(object sender, RoutedEventArgs e) => Guard(Scan);
    private void Scan() { records = ModCatalog.Scan(ModsPath.Text); ModsGrid.ItemsSource = records; Status.Text = $"{records.Count} installierte Mods eingelesen."; SaveSettings(); }
    private ModRecord SelectedMod() => ModsGrid.SelectedItem as ModRecord ?? throw new InvalidOperationException("Bitte zuerst eine Mod in der Tabelle auswählen.");
    private void ModsGrid_SelectionChanged(object sender, SelectionChangedEventArgs e) { if (ModsGrid.SelectedItem is ModRecord mod) ModDetails.Text = $"{mod.Folder}\n{mod.Notes}"; }

    private void Clone_Click(object sender, RoutedEventArgs e) => Guard(() =>
    {
        if (!ConfirmSave()) return;
        var mod = SelectedMod();
        EnsureWorkingLocation(WorkspacePath.Text);
        var prompt = new InputWindow("Projektkopie erstellen", "Name des neuen Quellprojektordners", Path.GetFileName(mod.Folder) + "-bearbeitung") { Owner = this };
        if (prompt.ShowDialog() != true) return;
        string target = ModService.CloneProject(mod.Folder, WorkspacePath.Text, prompt.Value);
        LoadProject(target);
        SelectFile(Path.GetFileName(ModService.FindMetadata(target)!));
    });
    private void OpenModFolder_Click(object sender, RoutedEventArgs e) => Guard(() => OpenPath(SelectedMod().Folder));
    private void SearchMod_Click(object sender, RoutedEventArgs e) => Guard(() => OpenPath("https://mod.io/g/anno-117-pax-romana/m?query=" + Uri.EscapeDataString(SelectedMod().Name)));
    private void BackupMod_Click(object sender, RoutedEventArgs e) => Guard(() =>
    {
        var mod = SelectedMod();
        var dialog = new SaveFileDialog { Title = "Mod sichern", FileName = Path.GetFileName(mod.Folder) + "-Sicherung.zip", Filter = "ZIP-Archiv|*.zip" };
        if (dialog.ShowDialog(this) == true) { ModService.Package(mod.Folder, dialog.FileName); Status.Text = "Sicherung erstellt: " + dialog.FileName; }
    });
    private void ExportInventory_Click(object sender, RoutedEventArgs e) => Guard(() =>
    {
        if (records.Count == 0) Scan();
        var dialog = new SaveFileDialog { Title = "Modbestand exportieren", FileName = "Anno117-Modbestand.json", Filter = "JSON-Bericht|*.json" };
        if (dialog.ShowDialog(this) == true) File.WriteAllText(dialog.FileName, JsonSerializer.Serialize(records, new JsonSerializerOptions { WriteIndented = true }), new UTF8Encoding(false));
    });

    private void SaveSettings()
    {
        Directory.CreateDirectory(Path.GetDirectoryName(SettingsFile)!);
        File.WriteAllText(SettingsFile, JsonSerializer.Serialize(new Dictionary<string, string> { ["Workspace"] = WorkspacePath.Text, ["Mods"] = ModsPath.Text, ["Game"] = GameFolder.Text }));
    }
    private void Window_Closing(object? sender, CancelEventArgs e)
    {
        if (!ConfirmSave()) { e.Cancel = true; return; }
        try { SaveSettings(); } catch (Exception ex) when (ex is IOException or UnauthorizedAccessException) { /* Einstellungen sind für den Start nicht erforderlich. */ }
    }
    private static void OpenPath(string path) => Process.Start(new ProcessStartInfo(path) { UseShellExecute = true });
    private void Docs_Click(object sender, RoutedEventArgs e) => Guard(() => OpenPath("https://jakobharder.github.io/anno-mod-loader/"));
    private void GuidRanges_Click(object sender, RoutedEventArgs e)
    {
        var answer = MessageBox.Show(this, "Vorhandene Assets ändern: vorhandene Spiel-GUID als Ziel verwenden. Dafür wird keine neue GUID benötigt.\n\nNeue Assets / LineIDs:\nSicherer Gesamtbereich: 1.337.471.142–2.147.483.647\nPrivate unveröffentlichte Inhalte: 2.001.000.000–2.001.009.999\n\nFür eine Veröffentlichung einen eigenen freien Block in der Community-Liste reservieren. Der Gesamtbereich enthält bereits vergebene Blöcke. Diese App nimmt keine Reservierung vor.\n\nGeprüfter Quellenstand: 05.11.2026. Aktuelle Liste im Browser öffnen?", "Anno-117-GUID-Bereiche", MessageBoxButton.YesNo, MessageBoxImage.Information);
        if (answer == MessageBoxResult.Yes) Guard(() => OpenPath(GuidPolicy.Source));
    }

    private sealed class SaveCommand(MainWindow window) : System.Windows.Input.ICommand
    {
        public event EventHandler? CanExecuteChanged { add { } remove { } }
        public bool CanExecute(object? parameter) => true;
        public void Execute(object? parameter) => window.SaveCurrent();
    }
}
