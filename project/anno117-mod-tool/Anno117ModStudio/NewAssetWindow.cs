using Anno117ModStudio.Core;
using System.Diagnostics;
using System.IO;
using System.Net.Http;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Media;

namespace Anno117ModStudio;

public sealed class NewAssetWindow : Window
{
    private readonly ComboBox mode = new() { ItemsSource = new[] { "Privat verwenden", "Veröffentlichen" }, SelectedIndex = 0 };
    private readonly TextBox owner;
    private readonly ComboBox blocks = new() { DisplayMemberPath = "Label" };
    private readonly TextBox german = new();
    private readonly TextBox english = new();
    private readonly TextBlock sourceLabel = new() { Text = "Noch keine Vorlage gewählt", TextWrapping = TextWrapping.Wrap };
    private readonly TextBlock rangeLabel = new() { TextWrapping = TextWrapping.Wrap };
    private readonly TextBlock availability = new() { TextWrapping = TextWrapping.Wrap };
    private readonly TextBlock feedback = new() { TextWrapping = TextWrapping.Wrap, Foreground = new SolidColorBrush(Color.FromRgb(226, 189, 120)), Margin = new Thickness(0, 12, 0, 0) };
    private readonly CheckBox ownsBlock = new() { Content = "Dieser reservierte Block gehört mir" };
    private readonly StackPanel publicOptions = new();
    private readonly StackPanel panel = new();
    private readonly Button save = new() { Content = "Asset als Mod speichern", IsEnabled = false, Background = new SolidColorBrush(Color.FromRgb(199, 163, 94)), Foreground = Brushes.Black };
    private readonly Button check = new() { Content = "Reservierten Bereich prüfen" };
    private readonly Func<AssetSelection?> choose;
    private readonly Func<GuidRange, GuidAvailability> scan;
    private readonly Func<AssetRecord, string, string, GuidRange, long> commit;
    private AssetRecord? source;
    private GuidRange? range = GuidRange.Personal;
    private bool scanValid;
    private bool saving;
    private readonly CancellationTokenSource lifetime = new();
    public long? SavedGuid { get; private set; }

    public NewAssetWindow(string creator, Func<AssetSelection?> choose, Func<GuidRange, GuidAvailability> scan, Func<AssetRecord, string, string, GuidRange, long> commit)
    {
        this.choose = choose; this.scan = scan; this.commit = commit;
        owner = new TextBox { Text = creator };
        Style = (Style)Application.Current.FindResource(typeof(Window));
        Title = "Neues Asset erstellen"; Width = 760; Height = 800; MinWidth = 680; MinHeight = 650;
        WindowStartupLocation = WindowStartupLocation.CenterOwner;
        var layout = new DockPanel { Margin = new Thickness(24) };
        var footerArea = new StackPanel();
        footerArea.Children.Add(feedback);
        var footer = new StackPanel { Orientation = Orientation.Horizontal, HorizontalAlignment = HorizontalAlignment.Right, Margin = new Thickness(0, 16, 0, 0) };
        footer.Children.Add(new Button { Content = "Abbrechen", IsCancel = true }); footer.Children.Add(save);
        footerArea.Children.Add(footer);
        DockPanel.SetDock(footerArea, Dock.Bottom); layout.Children.Add(footerArea);
        panel.Children.Add(new TextBlock { Text = "Eine neue Variante erstellen", FontSize = 23, Margin = new Thickness(0, 0, 0, 12) });
        AddField(panel, "1 · Vorhandenes Asset als Vorlage", sourceLabel);
        var select = new Button { Content = "Vorlage aus den Spieldaten wählen…", HorizontalAlignment = HorizontalAlignment.Left, Margin = new Thickness(0, 8, 0, 8) };
        select.Click += (_, _) =>
        {
            if (choose() is not { } selection) return;
            source = selection.Asset; sourceLabel.Text = source.Name + " · GUID " + source.Guid;
            if (string.IsNullOrWhiteSpace(german.Text)) german.Text = source.Name + " – Eigene Variante";
            ValidateSave();
        };
        panel.Children.Add(select);
        AddField(panel, "2 · Deutscher Name im Spiel", german);
        AddField(panel, "Englischer Name (optional, sonst ebenfalls Deutsch)", english);
        AddField(panel, "3 · Verwendung", mode);
        AddField(publicOptions, "Dein Moddername in der Community-GUID-Liste", owner);
        var row = new WrapPanel { Margin = new Thickness(0, 8, 0, 0) };
        row.Children.Add(check);
        var reserve = new Button { Content = "Bereich reservieren ↗" };
        reserve.Click += (_, _) => Process.Start(new ProcessStartInfo(GuidPolicy.Source) { UseShellExecute = true });
        row.Children.Add(reserve); publicOptions.Children.Add(row);
        AddField(publicOptions, "Dein registrierter GUID-Block", blocks); publicOptions.Children.Add(ownsBlock);
        panel.Children.Add(publicOptions);
        AddField(panel, "Automatischer GUID-Bereich", rangeLabel);
        panel.Children.Add(availability);
        var rescan = new Button { Content = "Belegung erneut prüfen", HorizontalAlignment = HorizontalAlignment.Left, Margin = new Thickness(0, 10, 0, 0) };
        rescan.Click += (_, _) => RefreshAvailability(); panel.Children.Add(rescan);
        panel.Children.Add(new TextBlock { Text = "Die GUID wird erst beim Speichern zugewiesen. Belegte IDs werden übersprungen.", TextWrapping = TextWrapping.Wrap, Margin = new Thickness(0, 12, 0, 0) });
        panel.Children.Add(new TextBlock { Text = "Die neue Variante übernimmt die Vorlage. Baumenü oder Händler anschließend verknüpfen.", TextWrapping = TextWrapping.Wrap, Foreground = new SolidColorBrush(Color.FromRgb(171, 190, 209)), Margin = new Thickness(0, 8, 0, 0) });
        layout.Children.Add(new ScrollViewer { Content = panel, VerticalScrollBarVisibility = ScrollBarVisibility.Auto, HorizontalScrollBarVisibility = ScrollBarVisibility.Disabled });
        Content = layout;
        mode.SelectionChanged += async (_, _) => { ChangeMode(); if (mode.SelectedIndex == 1) await CheckPublicRange(); };
        blocks.SelectionChanged += (_, _) => { range = mode.SelectedIndex == 0 ? GuidRange.Personal : blocks.SelectedItem as GuidRange; ownsBlock.IsChecked = false; RefreshAvailability(); };
        owner.TextChanged += (_, _) => { blocks.ItemsSource = null; range = mode.SelectedIndex == 0 ? GuidRange.Personal : null; RefreshAvailability(); };
        german.TextChanged += (_, _) => ValidateSave();
        ownsBlock.Checked += (_, _) => ValidateSave(); ownsBlock.Unchecked += (_, _) => ValidateSave();
        check.Click += async (_, _) => await CheckPublicRange();
        save.Click += async (_, _) => await Save();
        Closed += (_, _) => lifetime.Cancel();
        ChangeMode();
    }

    private void ChangeMode()
    {
        publicOptions.Visibility = mode.SelectedIndex == 1 ? Visibility.Visible : Visibility.Collapsed;
        range = mode.SelectedIndex == 0 ? GuidRange.Personal : blocks.SelectedItem as GuidRange;
        feedback.Text = ""; RefreshAvailability();
    }
    private async Task CheckPublicRange()
    {
        check.IsEnabled = false; blocks.ItemsSource = null;
        string requestedOwner = owner.Text.Trim(); feedback.Text = "Community-Liste wird geprüft …";
        try
        {
            var matches = GuidRangeCatalog.ForOwner(await GuidRangeCatalog.LoadAsync(lifetime.Token), requestedOwner);
            if (!owner.Text.Trim().Equals(requestedOwner, StringComparison.Ordinal)) return;
            blocks.ItemsSource = matches; blocks.SelectedIndex = matches.Count > 0 ? 0 : -1;
            feedback.Text = matches.Count > 0 ? "Reservierung gefunden. Bitte bestätigen, dass der Block dir gehört." : "Kein reservierter Block für diesen Namen. Über „Bereich reservieren“ zuerst einen eigenen Block eintragen lassen.";
        }
        catch (Exception e) when (e is HttpRequestException or OperationCanceledException or InvalidDataException)
        { feedback.Text = "Community-Liste nicht prüfbar. Bitte später erneut prüfen. " + e.Message; }
        finally { check.IsEnabled = true; }
    }
    private void RefreshAvailability()
    {
        scanValid = false;
        rangeLabel.Text = range == null ? "Zuerst deinen reservierten Bereich prüfen." : $"{range.Start:N0} bis {range.End:N0}";
        availability.Text = "";
        availability.ToolTip = null;
        if (range != null)
        {
            try
            {
                var result = scan(range);
                availability.Text = $"Nächste freie GUID: {result.NextGuid} (Vorschau) · {result.FileCount:N0} Dateien geprüft";
                availability.ToolTip = "Geprüfte Ordner:\n" + string.Join("\n", result.Folders) + (result.TextFallbackCount > 0 ? $"\n{result.TextFallbackCount} nicht reguläre XML-Dateien vollständig als Text auf IDs geprüft." : "");
                scanValid = true;
            }
            catch (Exception e) when (e is IOException or UnauthorizedAccessException or InvalidDataException)
            { availability.Text = e.Message; }
        }
        ValidateSave();
    }
    private void ValidateSave() => save.IsEnabled = !saving && source != null && !string.IsNullOrWhiteSpace(german.Text) && scanValid && range != null && (mode.SelectedIndex == 0 || ownsBlock.IsChecked == true);
    private async Task Save()
    {
        if (source == null || range == null) return;
        var selectedRange = range;
        saving = true; panel.IsEnabled = false; ValidateSave(); feedback.Text = "Prüfe Belegung und speichere …";
        try
        {
            if (mode.SelectedIndex == 1)
            {
                var current = GuidRangeCatalog.ForOwner(await GuidRangeCatalog.LoadAsync(lifetime.Token), owner.Text);
                if (!current.Contains(selectedRange)) throw new InvalidDataException("Die Reservierung hat sich geändert. Bitte deinen Bereich erneut prüfen.");
            }
            lifetime.Token.ThrowIfCancellationRequested();
            SavedGuid = commit(source, german.Text, english.Text, selectedRange);
            DialogResult = true;
        }
        catch (Exception e) when (e is IOException or UnauthorizedAccessException or InvalidDataException or System.Xml.XmlException or HttpRequestException or OperationCanceledException or ArgumentException)
        { feedback.Text = "Nicht gespeichert: " + e.Message; RefreshAvailability(); }
        finally { saving = false; panel.IsEnabled = true; ValidateSave(); }
    }
    private static void AddField(Panel panel, string label, FrameworkElement control)
    {
        panel.Children.Add(new TextBlock { Text = label, TextWrapping = TextWrapping.Wrap, Margin = new Thickness(0, 10, 0, 5) }); panel.Children.Add(control);
    }
}
