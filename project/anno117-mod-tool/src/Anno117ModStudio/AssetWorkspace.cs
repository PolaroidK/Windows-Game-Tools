using Anno117ModStudio.Core;
using System.Windows;
using System.Windows.Automation;
using System.Windows.Controls;
using System.Windows.Data;
using System.Windows.Media;

namespace Anno117ModStudio;

public sealed class AssetWorkspace : UserControl
{
    private GameAssetIndex? index;
    private readonly bool requireProperty;
    private readonly TabControl tabs = new();
    private readonly AssetBrowser browser = new();
    private readonly Dictionary<string, (TabItem Tab, AssetEditor Editor)> documents = [];
    public event Action<AssetSelection>? Applied;

    public AssetWorkspace(bool requireProperty)
    {
        this.requireProperty = requireProperty;
        tabs.Items.Add(new TabItem { Header = "Suche", Content = browser });
        browser.Margin = new Thickness(12);
        browser.Opened += OpenAsset;
        Content = tabs;
    }

    public void SetIndex(GameAssetIndex data)
    {
        index = data; browser.SetIndex(data);
        foreach (var pair in documents.ToArray())
        {
            var asset = data.Assets.FirstOrDefault(a => a.Guid == pair.Key);
            if (asset == null) { tabs.Items.Remove(pair.Value.Tab); documents.Remove(pair.Key); }
            else pair.Value.Editor.SetIndex(data, asset);
        }
    }

    private void OpenAsset(AssetRecord asset)
    {
        if (index == null) return;
        if (documents.TryGetValue(asset.Guid, out var existing)) { tabs.SelectedItem = existing.Tab; return; }
        var editor = new AssetEditor(index, asset, requireProperty) { Margin = new Thickness(16) };
        editor.Applied += selected => Applied?.Invoke(selected);
        var header = new StackPanel { Orientation = Orientation.Horizontal };
        var headerTitle = new TextBlock { Text = asset.Name, MaxWidth = 210, TextTrimming = TextTrimming.CharacterEllipsis, VerticalAlignment = VerticalAlignment.Center };
        var titleStyle = new Style(typeof(TextBlock));
        titleStyle.Setters.Add(new Setter(TextBlock.ForegroundProperty, Brushes.White));
        titleStyle.Triggers.Add(new DataTrigger
        {
            Binding = new Binding("IsSelected") { RelativeSource = new RelativeSource(RelativeSourceMode.FindAncestor, typeof(TabItem), 1) }, Value = true,
            Setters = { new Setter(TextBlock.ForegroundProperty, new SolidColorBrush(Color.FromRgb(16, 28, 43))) }
        });
        headerTitle.Style = titleStyle; header.Children.Add(headerTitle);
        var close = new Button { Content = "×", ToolTip = "Reiter schließen", MinHeight = 24, Height = 24, Width = 24, Padding = new Thickness(0), Margin = new Thickness(10, 0, 0, 0), Background = Brushes.Transparent, FontSize = 18 };
        var closeStyle = new Style(typeof(Button), (Style)Application.Current.FindResource(typeof(Button)));
        closeStyle.Setters.Add(new Setter(ForegroundProperty, Brushes.White));
        closeStyle.Triggers.Add(new DataTrigger
        {
            Binding = new Binding("IsSelected") { RelativeSource = new RelativeSource(RelativeSourceMode.FindAncestor, typeof(TabItem), 1) }, Value = true,
            Setters = { new Setter(ForegroundProperty, new SolidColorBrush(Color.FromRgb(16, 28, 43))) }
        });
        close.Style = closeStyle;
        header.Children.Add(close);
        var tab = new TabItem { Header = header, ToolTip = asset.Name + " · GUID " + asset.Guid, Content = editor };
        AutomationProperties.SetName(tab, asset.Name);
        close.Click += (_, e) => { documents.Remove(asset.Guid); tabs.Items.Remove(tab); e.Handled = true; };
        documents[asset.Guid] = (tab, editor);
        tabs.Items.Add(tab); tabs.SelectedItem = tab;
    }
}
