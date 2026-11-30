using System.Windows;
using System.Windows.Controls;
using System.Windows.Media;
using Sims4Translate.Design;

namespace Sims4Translate;
public interface IUserInteraction
{
    string? Open(string filter);
    string[] OpenMany(string filter);
    string? Save(string filter, string suggested);
    string? Folder(string initial);
    bool Confirm(string title, string message);
    void Inform(string title, string message);
    string? Prompt(string title, string label, string value = "");
    string? Select(string title, IReadOnlyList<string> items);
    (string Provider, int Batch, string Model, string Key)? Settings(string provider, int batch, string model, string key);
}

public sealed class DesktopInteraction : IUserInteraction
{
    string location;
    public DesktopInteraction(string? initialDirectory = null)
    {
        location = initialDirectory ?? Environment.GetFolderPath(Environment.SpecialFolder.MyDocuments);
    }

    FilePickerWindow Picker(PickerMode mode, string filter, string suggested = "", bool multi = false, string? initial = null) => new(mode, filter, initial ?? location, suggested, multi, this);
    string[] ShowPicker(FilePickerWindow picker)
    {
        if (picker.ShowDialog() != true)
            return[];
        location = picker.CurrentDirectory;
        return picker.SelectedPaths;
    }

    public string? Open(string filter) => ShowPicker(Picker(PickerMode.Open, filter)).FirstOrDefault();
    public string[] OpenMany(string filter) => ShowPicker(Picker(PickerMode.Open, filter, multi: true));
    public string? Save(string filter, string suggested) => ShowPicker(Picker(PickerMode.Save, filter, suggested)).FirstOrDefault();
    public string? Folder(string initial) => ShowPicker(Picker(PickerMode.Folder, "Ordner|*", initial: System.IO.Directory.Exists(initial) ? initial : location)).FirstOrDefault();
    public bool Confirm(string title, string message)
    {
        var d = Dialog(title, message);
        AddButtons(d, "Bestätigen");
        return d.ShowDialog() == true;
    }

    public void Inform(string title, string message)
    {
        var d = Dialog(title, message);
        AddButtons(d, "Schließen", false);
        d.ShowDialog();
    }

    public string? Prompt(string title, string label, string value = "")
    {
        var d = Dialog(title, label);
        var box = Field(d, value);
        AddButtons(d, "Übernehmen");
        return d.ShowDialog() == true ? box.Text : null;
    }

    public string? Select(string title, IReadOnlyList<string> items)
    {
        var d = Dialog(title, "Eintrag auswählen:");
        var list = new ListBox
        {
            ItemsSource = items,
            MinHeight = 170,
            MaxHeight = 400
        };
        list.SelectedIndex = items.Count > 0 ? 0 : -1;
        Body(d).Children.Add(list);
        AddButtons(d, "Öffnen");
        return d.ShowDialog() == true ? list.SelectedItem as string : null;
    }

    public (string Provider, int Batch, string Model, string Key)? Settings(string provider, int batch, string model, string key)
    {
        var d = Dialog("Online-Einstellungen", "");
        Body(d).Children.Add(new TextBlock { Text = "Anbieter" });
        var providers = new ComboBox
        {
            ItemsSource = new[]
            {
                "Google",
                "Groq KI"
            },
            SelectedItem = provider,
            Margin = new(0, 5, 0, 12)
        };
        Body(d).Children.Add(providers);
        Body(d).Children.Add(new TextBlock { Text = "Zeilen pro Stapel" });
        var size = Field(d, batch.ToString());
        Body(d).Children.Add(new TextBlock { Text = "Groq-Modell" });
        var modelBox = Field(d, model);
        Body(d).Children.Add(new TextBlock { Text = "Groq-API-Schlüssel" });
        var secret = new PasswordBox
        {
            ToolTip = "Wird lokal im Benutzerprofil gespeichert.",
            Password = key,
            Margin = new(0, 5, 0, 12),
            Padding = new(8),
            Background = (Brush)d.FindResource("Surface"),
            Foreground = (Brush)d.FindResource("Ink"),
            BorderBrush = (Brush)d.FindResource("Line")
        };
        Body(d).Children.Add(secret);
        AddButtons(d, "Speichern");
        return d.ShowDialog() == true ? ((string)providers.SelectedItem, int.TryParse(size.Text, out int n) ? Math.Clamp(n, 1, 1_000_000) : 100, modelBox.Text.Trim(), secret.Password.Trim()) : null;
    }

    static Window Dialog(string title, string message)
    {
        var w = new BrandedWindow
        {
            Title = title,
            Width = 650,
            SizeToContent = SizeToContent.Height,
            MaxHeight = 850,
            WindowStartupLocation = WindowStartupLocation.CenterOwner,
            ResizeMode = ResizeMode.CanResize
        };
        if (Application.Current?.MainWindow?.IsVisible == true)
            w.Owner = Application.Current.MainWindow;
        if (Application.Current == null)
        {
            w.Resources.MergedDictionaries.Add(new ResourceDictionary { Source = new Uri("pack://application:,,,/Sims4-Translate;component/Design/DesignSystem.xaml") });
            w.Resources.MergedDictionaries.Add(new ResourceDictionary { Source = new Uri("pack://application:,,,/Sims4-Translate;component/Design/EditorStyles.xaml") });
        }

        var body = new StackPanel
        {
            Margin = new(24)
        };
        if (!string.IsNullOrWhiteSpace(message))
            body.Children.Add(new TextBlock { Text = message, Margin = new(0, 0, 0, 18) });
        w.Content = new ScrollViewer
        {
            Content = body,
            VerticalScrollBarVisibility = ScrollBarVisibility.Auto
        };
        w.SourceInitialized += (_, _) => WindowTheme.Apply(w);
        return w;
    }

    static StackPanel Body(Window w) => (StackPanel)((ScrollViewer)w.Content).Content;
    static TextBox Field(Window w, string value)
    {
        var box = new TextBox
        {
            Text = value,
            Margin = new(0, 5, 0, 12)
        };
        Body(w).Children.Add(box);
        return box;
    }

    static void AddButtons(Window w, string accept, bool cancel = true)
    {
        var buttons = new StackPanel
        {
            Orientation = Orientation.Horizontal,
            HorizontalAlignment = HorizontalAlignment.Right,
            Margin = new(0, 16, 0, 0)
        };
        var ok = new Button
        {
            Content = accept,
            IsDefault = true
        };
        ok.Click += (_, _) => w.DialogResult = true;
        buttons.Children.Add(ok);
        if (cancel)
        {
            var no = new Button
            {
                Content = "Abbrechen",
                IsCancel = true
            };
            buttons.Children.Add(no);
        }

        Body(w).Children.Add(buttons);
    }
}
