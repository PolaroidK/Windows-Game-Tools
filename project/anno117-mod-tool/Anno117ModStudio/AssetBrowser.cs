using Anno117ModStudio.Core;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Data;
using System.Windows.Input;
using System.Windows.Media;

namespace Anno117ModStudio;

public sealed class AssetBrowser : UserControl
{
    private GameAssetIndex? index;
    private readonly TextBox query = new();
    private readonly CheckBox expert = new() { Content = "Einzelne Bausteine" };
    private readonly CheckBox numericOnly = new() { Content = "Nur erkannte Zahlenfelder" };
    private readonly ComboBox category = new() { Width = 255, Margin = new Thickness(0, 0, 16, 0) };
    private readonly TextBlock count = new() { Margin = new Thickness(0, 5, 0, 10), Foreground = Brushes.LightSteelBlue };
    private readonly DataGrid assets = new() { SelectionMode = DataGridSelectionMode.Single, SelectionUnit = DataGridSelectionUnit.FullRow };
    public event Action<AssetRecord>? Opened;

    public AssetBrowser()
    {
        var layout = new Grid();
        layout.RowDefinitions.Add(new() { Height = GridLength.Auto });
        layout.RowDefinitions.Add(new() { Height = new GridLength(1, GridUnitType.Star) });
        layout.RowDefinitions.Add(new() { Height = GridLength.Auto });
        var search = new StackPanel();
        search.Children.Add(new TextBlock { Text = "GUID, deutscher Name, interner Name oder Vorlage", Margin = new Thickness(0, 0, 0, 5) });
        search.Children.Add(query);
        var filters = new Grid { Margin = new Thickness(0, 8, 0, 0) };
        filters.ColumnDefinitions.Add(new() { Width = GridLength.Auto });
        filters.ColumnDefinitions.Add(new() { Width = GridLength.Auto });
        filters.ColumnDefinitions.Add(new() { Width = GridLength.Auto });
        Grid.SetColumn(expert, 1); Grid.SetColumn(numericOnly, 2);
        category.VerticalAlignment = expert.VerticalAlignment = numericOnly.VerticalAlignment = VerticalAlignment.Center;
        filters.Children.Add(category); filters.Children.Add(expert); filters.Children.Add(numericOnly);
        search.Children.Add(filters); search.Children.Add(count); layout.Children.Add(search);
        AddColumn(assets, "GUID", "Guid", 95); AddColumn(assets, "Name", "Name", 2, true);
        AddColumn(assets, "Interner Originalname", "InternalName", 2, true); AddColumn(assets, "Vorlage", "TemplateLabel", 1.2, true);
        Grid.SetRow(assets, 1); layout.Children.Add(assets);
        var buttons = new StackPanel { Orientation = Orientation.Horizontal, Margin = new Thickness(0, 12, 0, 0) };
        var open = new Button { Content = "Eintrag öffnen →", Background = new SolidColorBrush(Color.FromRgb(199, 163, 94)), Foreground = Brushes.Black, IsEnabled = false };
        open.Click += (_, _) => OpenSelected();
        var copy = new Button { Content = "GUID kopieren", IsEnabled = false };
        copy.Click += (_, _) => { if (assets.SelectedItem is AssetRecord selected) Clipboard.SetText(selected.Guid); };
        buttons.Children.Add(open); buttons.Children.Add(copy); Grid.SetRow(buttons, 2); layout.Children.Add(buttons);
        Content = layout;
        query.TextChanged += (_, _) => Search();
        expert.Checked += (_, _) => UpdateCategories(); expert.Unchecked += (_, _) => UpdateCategories();
        numericOnly.Checked += (_, _) => Search(); numericOnly.Unchecked += (_, _) => Search();
        category.SelectionChanged += (_, _) => Search();
        assets.SelectionChanged += (_, _) => open.IsEnabled = copy.IsEnabled = assets.SelectedItem is AssetRecord;
        assets.MouseDoubleClick += (_, e) =>
        {
            if (e.OriginalSource is DependencyObject target && ItemsControl.ContainerFromElement(assets, target) is DataGridRow)
            { OpenSelected(); e.Handled = true; }
        };
        assets.KeyDown += (_, e) => { if (e.Key == Key.Enter) { OpenSelected(); e.Handled = true; } };
        count.Text = "Spieldaten werden eingelesen …";
    }

    private void OpenSelected() { if (assets.SelectedItem is AssetRecord asset) Opened?.Invoke(asset); }
    public void SetIndex(GameAssetIndex data) { index = data; UpdateCategories(); }

    private void UpdateCategories()
    {
        if (index == null) return;
        string selected = category.SelectedItem?.ToString() ?? "Alle Spielbereiche";
        var categories = new[] { "Alle Spielbereiche" }.Concat(index.Assets.Where(a => expert.IsChecked == true || a.IsVisibleByDefault)
            .Select(a => a.Category).Distinct().Order()).ToArray();
        category.ItemsSource = categories;
        category.SelectedItem = categories.Contains(selected) ? selected : categories[0];
        Search();
    }

    private void Search()
    {
        if (index == null) return;
        var matches = index.Search(query.Text.Trim()).Where(a => expert.IsChecked == true || a.IsVisibleByDefault)
            .Where(a => numericOnly.IsChecked != true || a.SuggestedValueCount > 0)
            .Where(a => category.SelectedIndex <= 0 || a.Category == category.SelectedItem?.ToString()).ToList();
        assets.ItemsSource = matches.Take(500).ToList();
        count.Text = $"{matches.Count:N0} Treffer" + (matches.Count > 500 ? " • erste 500 angezeigt" : "");
    }

    internal static void AddColumn(DataGrid grid, string title, string path, double size, bool star = false)
    {
        var style = new Style(typeof(TextBlock));
        style.Setters.Add(new Setter(TextBlock.TextTrimmingProperty, TextTrimming.CharacterEllipsis));
        style.Setters.Add(new Setter(ToolTipProperty, new Binding(path)));
        style.Setters.Add(new Setter(MarginProperty, new Thickness(6, 0, 6, 0)));
        style.Setters.Add(new Setter(VerticalAlignmentProperty, VerticalAlignment.Center));
        grid.Columns.Add(new DataGridTextColumn { Header = title, Binding = new Binding(path), ElementStyle = style, Width = new DataGridLength(size, star ? DataGridLengthUnitType.Star : DataGridLengthUnitType.Pixel) });
    }
}

public sealed class AssetPickerWindow : Window
{
    public AssetSelection? Selection { get; private set; }
    public AssetPickerWindow(GameAssetIndex index, bool requireProperty = false)
    {
        Title = "GUID und Eigenschaft suchen"; Width = 1180; Height = 820; MinWidth = 1000; MinHeight = 650;
        Style = (Style)Application.Current.FindResource(typeof(Window));
        WindowStartupLocation = WindowStartupLocation.CenterOwner;
        var workspace = new AssetWorkspace(requireProperty) { Margin = new Thickness(16) };
        workspace.SetIndex(index);
        workspace.Applied += selected => { Selection = selected; DialogResult = true; };
        Content = workspace;
    }
}
