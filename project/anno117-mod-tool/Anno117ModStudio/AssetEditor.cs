using Anno117ModStudio.Core;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Data;
using System.Windows.Input;
using System.Windows.Media;

namespace Anno117ModStudio;

public sealed class AssetEditor : UserControl
{
    private GameAssetIndex index;
    private AssetRecord asset;
    private readonly bool requireProperty;
    private readonly TextBlock title = new() { FontSize = 23, FontWeight = FontWeights.SemiBold, TextTrimming = TextTrimming.CharacterEllipsis };
    private readonly TextBlock identity = new() { Foreground = Brushes.LightSteelBlue, TextTrimming = TextTrimming.CharacterEllipsis, Margin = new Thickness(0, 6, 0, 14) };
    private readonly TextBox query = new() { Tag = "Einstellungen suchen …", ToolTip = "Einstellungen filtern" };
    private readonly CheckBox technical = new() { Content = "Technische Eigenschaften" };
    private readonly ListBox roles = new() { Margin = new Thickness(0, 0, 12, 0) };
    private readonly DataGrid properties = new() { SelectionMode = DataGridSelectionMode.Single, SelectionUnit = DataGridSelectionUnit.FullRow, CanUserResizeColumns = false, RowHeight = double.NaN, MinRowHeight = 38 };
    private readonly TextBox xml = new() { IsReadOnly = true, AcceptsReturn = true, TextWrapping = TextWrapping.NoWrap, FontFamily = new FontFamily("Consolas"), FontSize = 12, VerticalContentAlignment = VerticalAlignment.Top, VerticalScrollBarVisibility = ScrollBarVisibility.Auto, HorizontalScrollBarVisibility = ScrollBarVisibility.Auto };
    private readonly TextBlock empty = new() { Text = "Keine passenden Einstellungen", Foreground = Brushes.LightSteelBlue, HorizontalAlignment = HorizontalAlignment.Center, VerticalAlignment = VerticalAlignment.Center, IsHitTestVisible = false };
    private readonly TextBlock source = new() { Foreground = Brushes.LightSteelBlue, VerticalAlignment = VerticalAlignment.Center, TextTrimming = TextTrimming.CharacterEllipsis };
    private readonly TextBlock provenance = new() { TextWrapping = TextWrapping.Wrap, Foreground = Brushes.LightSteelBlue };
    private readonly Button edit;
    public event Action<AssetSelection>? Applied;
    private record RoleOption(string Code, string Label);
    private AssetSelection Selection => new(asset, properties.SelectedItem as AssetProperty);

    public AssetEditor(GameAssetIndex index, AssetRecord asset, bool requireProperty)
    {
        this.index = index; this.asset = asset; this.requireProperty = requireProperty;
        edit = new Button { Content = requireProperty ? "Wert ändern →" : "Auswahl übernehmen →", IsEnabled = !requireProperty, Background = new SolidColorBrush(Color.FromRgb(199, 163, 94)), Foreground = Brushes.Black };
        var layout = new Grid();
        layout.RowDefinitions.Add(new() { Height = GridLength.Auto });
        layout.RowDefinitions.Add(new() { Height = new GridLength(1, GridUnitType.Star) });
        layout.RowDefinitions.Add(new() { Height = GridLength.Auto });
        var heading = new StackPanel(); heading.Children.Add(title); heading.Children.Add(identity);
        var controls = new Grid { Margin = new Thickness(0, 0, 0, 10) };
        controls.ColumnDefinitions.Add(new() { Width = new GridLength(1, GridUnitType.Star) });
        controls.ColumnDefinitions.Add(new() { Width = GridLength.Auto });
        Grid.SetColumn(technical, 1); technical.Margin = new Thickness(12, 0, 0, 0);
        technical.VerticalAlignment = query.VerticalAlignment = VerticalAlignment.Center;
        controls.Children.Add(query); controls.Children.Add(technical);
        heading.Children.Add(controls); layout.Children.Add(heading);
        var contentTabs = new TabControl();
        var values = new Grid { Margin = new Thickness(0, 10, 0, 0) };
        values.ColumnDefinitions.Add(new() { Width = new GridLength(240) });
        values.ColumnDefinitions.Add(new() { Width = new GridLength(1, GridUnitType.Star) });
        roles.ItemContainerStyle = new Style(typeof(ListBoxItem), (Style)Application.Current.FindResource(typeof(ListBoxItem))) { Setters = { new Setter(PaddingProperty, new Thickness(6, 10, 6, 10)), new Setter(HorizontalContentAlignmentProperty, HorizontalAlignment.Stretch) } };
        var roleText = new FrameworkElementFactory(typeof(TextBlock));
        roleText.SetBinding(TextBlock.TextProperty, new Binding("Label")); roleText.SetValue(TextBlock.TextWrappingProperty, TextWrapping.Wrap);
        roles.ItemTemplate = new DataTemplate { VisualTree = roleText }; values.Children.Add(roles);
        ScrollViewer.SetHorizontalScrollBarVisibility(roles, ScrollBarVisibility.Disabled);
        ScrollViewer.SetVerticalScrollBarVisibility(roles, ScrollBarVisibility.Auto);
        var gridArea = new Grid(); Grid.SetColumn(gridArea, 1); values.Children.Add(gridArea);
        AssetBrowser.AddColumn(properties, "Bereich / Bonus", "Role", 1.5, true);
        AssetBrowser.AddColumn(properties, "Einstellung", "EditingLabel", 2.5, true);
        AssetBrowser.AddColumn(properties, "Spielwert", "DisplayValue", 0.8, true);
        AssetBrowser.AddColumn(properties, "Ziel-GUID", "SourceGuid", 110);
        ScrollViewer.SetHorizontalScrollBarVisibility(properties, ScrollBarVisibility.Disabled);
        foreach (var column in properties.Columns.Take(2).Cast<DataGridTextColumn>())
        {
            var wrapped = new Style(typeof(TextBlock), column.ElementStyle);
            wrapped.Setters.Add(new Setter(TextBlock.TextWrappingProperty, TextWrapping.Wrap));
            wrapped.Setters.Add(new Setter(MarginProperty, new Thickness(6, 8, 6, 8)));
            column.ElementStyle = wrapped;
        }
        properties.RowStyle = new Style(typeof(DataGridRow)) { Setters = { new Setter(ToolTipProperty, new Binding("Path")) } };
        gridArea.Children.Add(properties); gridArea.Children.Add(empty);
        contentTabs.Items.Add(new TabItem { Header = "Einstellungen", Content = values });
        contentTabs.Items.Add(new TabItem { Header = "Original-XML", Content = xml });
        contentTabs.Items.Add(new TabItem { Header = "Datenherkunft", Content = new ScrollViewer { Content = provenance, Margin = new Thickness(12), VerticalScrollBarVisibility = ScrollBarVisibility.Auto } });
        Grid.SetRow(contentTabs, 1); layout.Children.Add(contentTabs);
        var footer = new DockPanel { Margin = new Thickness(0, 14, 0, 0) };
        var buttons = new StackPanel { Orientation = Orientation.Horizontal };
        DockPanel.SetDock(buttons, Dock.Right); footer.Children.Add(buttons);
        var copy = new Button { Content = "GUID kopieren", Margin = new Thickness(8, 0, 8, 0) };
        edit.Margin = new Thickness(0);
        copy.Click += (_, _) => Clipboard.SetText(Selection.TargetGuid);
        edit.Click += (_, _) => Apply(); buttons.Children.Add(copy); buttons.Children.Add(edit); footer.Children.Add(source);
        Grid.SetRow(footer, 2); layout.Children.Add(footer); Content = layout;
        query.TextChanged += (_, _) => Filter();
        technical.Checked += (_, _) => UpdateRoles(); technical.Unchecked += (_, _) => UpdateRoles();
        roles.SelectionChanged += (_, _) => Filter();
        properties.SelectionChanged += (_, _) =>
        {
            edit.IsEnabled = properties.SelectedItem is AssetProperty property ? property.Path != "/Values/Standard/GUID" : !this.requireProperty;
            source.Text = properties.SelectedItem is AssetProperty p ? p.Role + " · Ziel-GUID " + p.SourceGuid : "GUID " + this.asset.Guid;
            xml.Text = this.index.AssetXml(Selection.TargetGuid);
        };
        properties.MouseDoubleClick += (_, e) =>
        {
            if (e.OriginalSource is DependencyObject target && ItemsControl.ContainerFromElement(properties, target) is DataGridRow && edit.IsEnabled)
            { Apply(); e.Handled = true; }
        };
        properties.KeyDown += (_, e) => { if (e.Key == Key.Enter && edit.IsEnabled) { Apply(); e.Handled = true; } };
        SetIndex(index, asset);
    }

    private void Apply() { if (edit.IsEnabled) Applied?.Invoke(Selection); }

    public void SetIndex(GameAssetIndex data, AssetRecord record)
    {
        index = data; asset = record;
        title.Text = record.Name; title.ToolTip = record.Name;
        identity.Text = record.Category + " · GUID " + record.Guid + " · " + record.TemplateLabel;
        identity.ToolTip = identity.Text;
        provenance.Text = record.ClassificationReason + "\n\n" + record.NameSource + "\nInterner Originalname: " + record.InternalName +
            "\n\nVerknüpfte Bonuswerte stammen aus ausdrücklich hinterlegten Effektverweisen. Geerbte Eigenschaftswerte und Template-Standardwerte werden noch nicht vollständig aufgelöst. Bereits installierte Mod-Patches werden nicht simuliert.\n\n" +
            string.Join("\n", data.Manifest.Sources.Select(s => System.IO.Path.GetFileName(s.Key) + " aus " + s.Value));
        xml.Text = data.AssetXml(record.Guid); source.Text = "GUID " + record.Guid;
        UpdateRoles();
    }

    private void UpdateRoles()
    {
        string selected = (roles.SelectedItem as RoleOption)?.Code ?? "";
        var groups = index.EditingProperties(asset.Guid).Where(p => technical.IsChecked == true || p.IsRecommended).GroupBy(p => p.Role).ToArray();
        var options = new[] { new RoleOption("", "Alle Einstellungen") }.Concat(groups.Select(g => new RoleOption(g.Key, $"{g.Key} ({g.Count()})"))).ToArray();
        roles.ItemsSource = options; roles.SelectedItem = options.FirstOrDefault(o => o.Code == selected) ?? options[0]; Filter();
    }

    private void Filter()
    {
        string role = (roles.SelectedItem as RoleOption)?.Code ?? "";
        string term = query.Text.Trim();
        var matches = index.EditingProperties(asset.Guid).Where(p => technical.IsChecked == true || p.IsRecommended)
            .Where(p => role.Length == 0 || p.Role == role)
            .Where(p => term.Length == 0 || $"{p.EditingLabel} {p.Role} {p.SourceGuid} {p.Path}".Contains(term, StringComparison.CurrentCultureIgnoreCase)).ToList();
        properties.ItemsSource = matches; empty.Visibility = matches.Count == 0 ? Visibility.Visible : Visibility.Collapsed;
        properties.Columns[0].Visibility = role.Length == 0 ? Visibility.Visible : Visibility.Collapsed;
        edit.IsEnabled = !requireProperty; source.Text = "GUID " + asset.Guid; xml.Text = index.AssetXml(asset.Guid);
    }
}
