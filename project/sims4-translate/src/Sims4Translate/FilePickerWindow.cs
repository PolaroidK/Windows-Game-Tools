using System.IO;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Data;
using System.Windows.Input;
using Sims4Translate.Design;

namespace Sims4Translate;
public enum PickerMode
{
    Open,
    Save,
    Folder
}

public sealed record PickerEntry(string Name, string Path, bool IsFolder, string Type, string Size);
public sealed record PickerFilter(string Name, string[] Patterns)
{
    public override string ToString() => Name;
}

public sealed class FilePickerWindow : BrandedWindow
{
    readonly PickerMode mode;
    readonly bool multi;
    readonly IUserInteraction dialogs;
    readonly Stack<string> history = [];
    public TextBox Address { get; } = new();
    public TextBox FileNameBox { get; } = new();
    public DataGrid EntriesGrid { get; } = new()
    {
        IsReadOnly = true,
        SelectionMode = DataGridSelectionMode.Extended
    };
    public ComboBox TypeBox { get; } = new();
    public TextBlock ErrorLabel { get; } = new();
    public string CurrentDirectory { get; private set; } = "";
    public string[] SelectedPaths { get; private set; } = [];

    public FilePickerWindow(PickerMode mode, string filter, string initial, string suggested, bool multi, IUserInteraction dialogs)
    {
        this.mode = mode;
        this.multi = multi;
        this.dialogs = dialogs;
        Title = mode switch
        {
            PickerMode.Save => "Datei speichern",
            PickerMode.Folder => "Ordner auswählen",
            _ => "Datei öffnen"
        };
        Width = 960;
        Height = 680;
        MinWidth = 700;
        MinHeight = 480;
        WindowStartupLocation = WindowStartupLocation.CenterOwner;
        if (Application.Current?.MainWindow?.IsVisible == true)
            Owner = Application.Current.MainWindow;
        var grid = new Grid
        {
            Margin = new(20)
        };
        grid.RowDefinitions.Add(new() { Height = GridLength.Auto });
        grid.RowDefinitions.Add(new() { Height = new(1, GridUnitType.Star) });
        grid.RowDefinitions.Add(new() { Height = GridLength.Auto });
        grid.RowDefinitions.Add(new() { Height = GridLength.Auto });
        var navigation = new DockPanel
        {
            Margin = new(0, 0, 0, 12)
        };
        var back = new Button
        {
            Content = "Zurück"
        };
        back.Click += (_, _) =>
        {
            if (history.Count > 0)
                Browse(history.Pop(), false);
        };
        navigation.Children.Add(back);
        var up = new Button
        {
            Content = "Eine Ebene höher"
        };
        up.Click += (_, _) =>
        {
            string? parent = Path.GetDirectoryName(Path.TrimEndingDirectorySeparator(CurrentDirectory));
            if (parent != null)
                Browse(parent);
        };
        navigation.Children.Add(up);
        var locations = new ComboBox
        {
            Width = 170,
            Margin = new(0, 0, 10, 0),
            ItemsSource = DriveInfo.GetDrives().Where(d => d.IsReady).Select(d => d.RootDirectory.FullName).ToList()
        };
        locations.ToolTip = "Laufwerk wählen";
        locations.SelectionChanged += (_, _) =>
        {
            if (locations.SelectedItem is string drive)
                Browse(drive);
        };
        navigation.Children.Add(locations);
        Address.ToolTip = "Ordnerpfad eingeben und Enter drücken";
        Address.KeyDown += (_, e) =>
        {
            if (e.Key == Key.Enter)
            {
                Browse(Address.Text);
                e.Handled = true;
            }
        };
        navigation.Children.Add(Address);
        grid.Children.Add(navigation);
        EntriesGrid.Columns.Add(new DataGridTextColumn { Header = "Name", Binding = new Binding(nameof(PickerEntry.Name)), Width = new DataGridLength(1, DataGridLengthUnitType.Star) });
        EntriesGrid.Columns.Add(new DataGridTextColumn { Header = "Typ", Binding = new Binding(nameof(PickerEntry.Type)), Width = 120 });
        EntriesGrid.Columns.Add(new DataGridTextColumn { Header = "Größe", Binding = new Binding(nameof(PickerEntry.Size)), Width = 100 });
        EntriesGrid.MouseDoubleClick += (_, _) =>
        {
            if (EntriesGrid.SelectedItem is PickerEntry e)
            {
                if (e.IsFolder)
                    Browse(e.Path);
                else
                    Accept();
            }
        };
        EntriesGrid.SelectionChanged += (_, _) =>
        {
            if (EntriesGrid.SelectedItem is PickerEntry e && !e.IsFolder)
                FileNameBox.Text = e.Name;
        };
        Grid.SetRow(EntriesGrid, 1);
        grid.Children.Add(EntriesGrid);
        var bottom = new Grid
        {
            Margin = new(0, 14, 0, 0)
        };
        bottom.ColumnDefinitions.Add(new() { Width = new(1, GridUnitType.Star) });
        bottom.ColumnDefinitions.Add(new() { Width = new(220) });
        FileNameBox.ToolTip = mode == PickerMode.Folder ? "Gewählter Ordner" : "Dateiname oder vollständiger Pfad";
        FileNameBox.KeyDown += (_, e) =>
        {
            if (e.Key == Key.Enter)
            {
                Accept();
                e.Handled = true;
            }
        };
        bottom.Children.Add(FileNameBox);
        var pieces = filter.Split('|');
        var filters = new List<PickerFilter>();
        for (int i = 0; i + 1 < pieces.Length; i += 2)
            filters.Add(new(pieces[i], pieces[i + 1].Split(';')));
        if (filters.Count == 0)
            filters.Add(new("Alle Dateien", new[] { "*" }));
        TypeBox.ItemsSource = filters;
        TypeBox.SelectedIndex = 0;
        TypeBox.Margin = new(12, 0, 0, 0);
        TypeBox.SelectionChanged += (_, _) =>
        {
            if (CurrentDirectory.Length > 0)
                Browse(CurrentDirectory, false);
        };
        Grid.SetColumn(TypeBox, 1);
        bottom.Children.Add(TypeBox);
        Grid.SetRow(bottom, 2);
        grid.Children.Add(bottom);
        var actions = new DockPanel
        {
            Margin = new(0, 14, 0, 0)
        };
        var buttons = new StackPanel
        {
            Orientation = Orientation.Horizontal,
            HorizontalAlignment = HorizontalAlignment.Right
        };
        DockPanel.SetDock(buttons, Dock.Right);
        var makeFolder = new Button
        {
            Content = "Neuer Ordner"
        };
        makeFolder.Click += (_, _) =>
        {
            string? name = dialogs.Prompt("Neuer Ordner", "Ordnername:");
            if (string.IsNullOrWhiteSpace(name))
                return;
            try
            {
                if (name.IndexOfAny(Path.GetInvalidFileNameChars()) >= 0 || name is "." or "..")
                    throw new IOException("Ungültiger Ordnername.");
                string path = Path.Combine(CurrentDirectory, name);
                Directory.CreateDirectory(path);
                Browse(path);
            }
            catch (Exception e)when (e is IOException or UnauthorizedAccessException or ArgumentException)
            {
                ErrorLabel.Text = e.Message;
            }
        };
        buttons.Children.Add(makeFolder);
        var ok = new Button
        {
            Content = mode switch
            {
                PickerMode.Save => "Speichern",
                PickerMode.Folder => "Ordner wählen",
                _ => "Öffnen"
            },
            IsDefault = true
        };
        ok.Click += (_, _) => Accept();
        buttons.Children.Add(ok);
        buttons.Children.Add(new Button { Content = "Abbrechen", IsCancel = true });
        actions.Children.Add(buttons);
        ErrorLabel.SetResourceReference(ForegroundProperty, "Error");
        actions.Children.Add(ErrorLabel);
        Grid.SetRow(actions, 3);
        grid.Children.Add(actions);
        Content = grid;
        if (Path.IsPathRooted(suggested))
        {
            string? folder = Path.GetDirectoryName(suggested);
            if (folder != null && Directory.Exists(folder))
                initial = folder;
            suggested = Path.GetFileName(suggested);
        }

        FileNameBox.Text = suggested;
        Browse(initial);
        if (mode == PickerMode.Folder)
        {
            FileNameBox.IsReadOnly = true;
            TypeBox.IsEnabled = false;
        }
    }

    public bool Browse(string path, bool remember = true)
    {
        try
        {
            path = Path.GetFullPath(path);
            if (!Directory.Exists(path))
                throw new DirectoryNotFoundException("Ordner wurde nicht gefunden.");
            var filter = TypeBox.SelectedItem as PickerFilter;
            var entries = Directory.EnumerateFileSystemEntries(path).Select(p =>
            {
                var info = new FileInfo(p);
                bool directory = (info.Attributes & FileAttributes.Directory) != 0;
                return new PickerEntry(Path.GetFileName(p), p, directory, directory ? "Ordner" : Path.GetExtension(p), directory ? "" : $"{(info.Length + 1023) / 1024:N0} KB");
            }).Where(e => e.IsFolder || (mode != PickerMode.Folder && filter != null && filter.Patterns.Any(pattern => System.IO.Enumeration.FileSystemName.MatchesSimpleExpression(pattern, e.Name, true)))).OrderByDescending(e => e.IsFolder).ThenBy(e => e.Name, StringComparer.OrdinalIgnoreCase).ToList();
            if (remember && CurrentDirectory.Length > 0 && !CurrentDirectory.Equals(path, StringComparison.OrdinalIgnoreCase))
                history.Push(CurrentDirectory);
            CurrentDirectory = path;
            Address.Text = path;
            EntriesGrid.ItemsSource = entries;
            if (mode == PickerMode.Folder)
                FileNameBox.Text = path;
            ErrorLabel.Text = "";
            return true;
        }
        catch (Exception e)when (e is IOException or UnauthorizedAccessException or ArgumentException or NotSupportedException)
        {
            ErrorLabel.Text = e.Message;
            return false;
        }
    }

    public bool TryAccept()
    {
        try
        {
            if (mode == PickerMode.Folder)
            {
                SelectedPaths = EntriesGrid.SelectedItem is PickerEntry folder && folder.IsFolder ? new[]
                {
                    folder.Path
                }

                : new[]
                {
                    CurrentDirectory
                };
                return Directory.Exists(SelectedPaths[0]);
            }

            if (mode == PickerMode.Open && multi && EntriesGrid.SelectedItems.Count > 1)
            {
                SelectedPaths = EntriesGrid.SelectedItems.Cast<PickerEntry>().Where(e => !e.IsFolder).Select(e => e.Path).ToArray();
                return SelectedPaths.Length > 0;
            }

            string name = FileNameBox.Text.Trim();
            if (name.Length == 0 && EntriesGrid.SelectedItem is PickerEntry entry)
                name = entry.Path;
            if (name.Length == 0)
                throw new IOException("Bitte einen Dateinamen wählen.");
            string path = Path.GetFullPath(Path.IsPathRooted(name) ? name : Path.Combine(CurrentDirectory, name));
            if (Directory.Exists(path))
            {
                Browse(path);
                return false;
            }

            var filter = (PickerFilter)TypeBox.SelectedItem;
            if (mode == PickerMode.Save && !Path.HasExtension(path) && filter.Patterns[0].StartsWith("*.") && !filter.Patterns[0][2..].Contains('*'))
                path += filter.Patterns[0][1..];
            if (!filter.Patterns.Any(pattern => System.IO.Enumeration.FileSystemName.MatchesSimpleExpression(pattern, Path.GetFileName(path), true)))
                throw new IOException("Der Dateityp passt nicht zum gewählten Format.");
            if (mode == PickerMode.Open && !File.Exists(path))
                throw new FileNotFoundException("Datei wurde nicht gefunden.");
            if (mode == PickerMode.Save)
            {
                if (!Directory.Exists(Path.GetDirectoryName(path)))
                    throw new DirectoryNotFoundException("Der Zielordner existiert nicht.");
                if (File.Exists(path) && !dialogs.Confirm("Datei vorhanden", "Vorhandene Datei als Ziel verwenden? Beim Speichern wird sie ersetzt."))
                    return false;
            }

            SelectedPaths = new[]
            {
                path
            };
            return true;
        }
        catch (Exception e)when (e is IOException or UnauthorizedAccessException or ArgumentException or NotSupportedException)
        {
            ErrorLabel.Text = e.Message;
            return false;
        }
    }

    void Accept()
    {
        if (TryAccept() && IsVisible)
            DialogResult = true;
    }
}
