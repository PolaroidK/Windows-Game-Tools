using Anno117ModStudio.Core;
using System.Windows;
using System.Windows.Controls;
using System.Xml.Linq;

namespace Anno117ModStudio;

public sealed class InputWindow : Window
{
    private readonly TextBox input;
    public string Value => input.Text.Trim();
    public InputWindow(string title, string label, string initial)
    {
        Style = (Style)Application.Current.FindResource(typeof(Window));
        Title = title; Width = 590; Height = 215; ResizeMode = ResizeMode.NoResize;
        WindowStartupLocation = WindowStartupLocation.CenterOwner;
        var panel = new StackPanel { Margin = new Thickness(24) };
        panel.Children.Add(new TextBlock { Text = label, TextWrapping = TextWrapping.Wrap, Margin = new Thickness(0, 0, 0, 12) });
        input = new TextBox { Text = initial };
        panel.Children.Add(input);
        var buttons = new StackPanel { Orientation = Orientation.Horizontal, HorizontalAlignment = HorizontalAlignment.Right, Margin = new Thickness(0, 16, 0, 0) };
        var cancel = new Button { Content = "Abbrechen", IsCancel = true };
        var accept = new Button { Content = "Übernehmen", IsDefault = true };
        accept.Click += (_, _) => { if (Value.Length > 0) DialogResult = true; };
        buttons.Children.Add(cancel); buttons.Children.Add(accept); panel.Children.Add(buttons); Content = panel;
        Loaded += (_, _) => { input.Focus(); input.SelectAll(); };
    }
}

public sealed class ModOpWindow : Window
{
    private readonly ComboBox type = new() { ItemsSource = new[] { new ActionChoice("replace", "Wert ersetzen"), new ActionChoice("merge", "Inhalte zusammenführen"), new ActionChoice("remove", "Eintrag entfernen"), new ActionChoice("add", "Inhalte hinzufügen") }, DisplayMemberPath = "Label", SelectedValuePath = "Code", SelectedIndex = 0 };
    private readonly TextBox guid = new();
    private readonly TextBox path = new() { Text = "/Values/Standard/Name" };
    private readonly TextBox tag = new() { Text = "Name" };
    private readonly TextBox value = new();
    private readonly TextBox preview = new() { IsReadOnly = true, FontFamily = new System.Windows.Media.FontFamily("Consolas"), Height = 150, TextWrapping = TextWrapping.Wrap, VerticalContentAlignment = VerticalAlignment.Top, VerticalScrollBarVisibility = ScrollBarVisibility.Auto };
    private readonly TextBlock selectionLabel = new() { Text = "Wähle ein Asset und die gewünschte Einstellung.", TextWrapping = TextWrapping.Wrap, Margin = new Thickness(0, 8, 0, 8) };
    private readonly Button accept = new() { Content = "Änderung als Mod speichern", IsDefault = true, IsEnabled = false };
    public XElement? Operation { get; private set; }

    public ModOpWindow(Func<AssetSelection?>? search = null, AssetSelection? preset = null)
    {
        Style = (Style)Application.Current.FindResource(typeof(Window));
        Title = "Vorhandenes Asset ändern"; Width = 760; Height = 760; MinWidth = 650; MinHeight = 650;
        WindowStartupLocation = WindowStartupLocation.CenterOwner;
        var panel = new StackPanel { Margin = new Thickness(24) };
        panel.Children.Add(new TextBlock { Text = "Vorhandenes Asset ändern", FontSize = 23, Margin = new Thickness(0, 0, 0, 12) });
        var lookup = new Button { Content = "1 · Asset und Einstellung wählen…", HorizontalAlignment = HorizontalAlignment.Left };
        lookup.Click += (_, _) => { if (search?.Invoke() is { } selected) ApplySelection(selected); };
        panel.Children.Add(lookup);
        panel.Children.Add(selectionLabel);
        AddField(panel, "2 · Aktion", type);
        AddField(panel, "3 · Neuer Wert", value);
        var details = new StackPanel();
        AddField(details, "Vorhandene Ziel-GUID", guid); AddField(details, "Zielpfad (XPath)", path); AddField(details, "XML-Elementname", tag);
        panel.Children.Add(new Expander { Header = "XML-Details · manuelle Eingabe", Content = details, Margin = new Thickness(0, 12, 0, 12), Foreground = System.Windows.Media.Brushes.White });
        panel.Children.Add(new TextBlock { Text = "Vorhandene GUID beibehalten. Neue Inhalte im Projekt über „Neues Asset…“ erstellen.", TextWrapping = TextWrapping.Wrap, Margin = new Thickness(0, 0, 0, 12) });
        panel.Children.Add(preview);
        var buttons = new StackPanel { Orientation = Orientation.Horizontal, HorizontalAlignment = HorizontalAlignment.Right, Margin = new Thickness(0, 18, 0, 0) };
        buttons.Children.Add(new Button { Content = "Abbrechen", IsCancel = true });
        accept.Click += (_, _) => { try { Operation = Build(); DialogResult = true; } catch (Exception e) when (e is System.IO.InvalidDataException or System.Xml.XmlException or ArgumentException) { MessageBox.Show(this, e.Message, "Angaben prüfen"); } };
        buttons.Children.Add(accept);
        var layout = new DockPanel { Margin = new Thickness(24) };
        panel.Margin = new Thickness(0);
        DockPanel.SetDock(buttons, Dock.Bottom);
        layout.Children.Add(buttons);
        layout.Children.Add(new ScrollViewer { Content = panel, VerticalScrollBarVisibility = ScrollBarVisibility.Auto, HorizontalScrollBarVisibility = ScrollBarVisibility.Disabled });
        Content = layout;
        foreach (TextBox box in new[] { guid, path, tag, value }) box.TextChanged += (_, _) => UpdatePreview();
        type.SelectionChanged += (_, _) => { bool remove = type.SelectedValue?.ToString() == "remove"; tag.IsEnabled = !remove; value.IsEnabled = !remove; UpdatePreview(); };
        if (preset != null) ApplySelection(preset);
        UpdatePreview();
    }
    private XElement Build() => ModService.CreateModOp(type.SelectedValue?.ToString() ?? "replace", guid.Text.Trim(), path.Text.Trim(), tag.Text.Trim(), value.Text);
    private void ApplySelection(AssetSelection selected)
    {
        guid.Text = selected.TargetGuid;
        selectionLabel.Text = selected.Asset.Name + " · " + (selected.Property?.EditingLabel ?? "Interner Name") + " · Ziel-GUID " + selected.TargetGuid;
        path.Text = selected.Property?.Path ?? "/Values/Standard/Name";
        tag.Text = selected.Property?.Element ?? "Name";
        value.Text = selected.Property?.Value ?? selected.Asset.InternalName;
        type.SelectedValue = "replace";
    }
    private void UpdatePreview()
    {
        if (string.IsNullOrWhiteSpace(guid.Text)) { preview.Text = "Wähle oben ein Asset und eine Einstellung. Die GUID wird übernommen."; accept.IsEnabled = false; return; }
        try { preview.Text = Build().ToString(); accept.IsEnabled = true; }
        catch (Exception e) when (e is System.IO.InvalidDataException or System.Xml.XmlException or ArgumentException) { preview.Text = e.Message; accept.IsEnabled = false; }
    }
    private static void AddField(Panel panel, string label, Control control)
    {
        panel.Children.Add(new TextBlock { Text = label, Margin = new Thickness(0, 7, 0, 5) });
        panel.Children.Add(control);
    }
    private sealed record ActionChoice(string Code, string Label)
    {
        public override string ToString() => Label;
    }
}
