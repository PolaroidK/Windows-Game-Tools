using Anno117ModStudio.Core;
using System.Globalization;
using System.Windows;
using System.Windows.Controls;
using System.Xml.Linq;

namespace Anno117ModStudio;

public sealed class GuidedValueWindow : Window
{
    public XElement? Operation { get; private set; }
    public GuidedValueWindow(AssetSelection selected)
    {
        var property = selected.Property ?? throw new ArgumentException("Bitte eine Einstellung auswählen.");
        Title = "Spieleinstellung ändern"; Width = 650; Height = 530; ResizeMode = ResizeMode.NoResize;
        Style = (Style)Application.Current.FindResource(typeof(Window));
        WindowStartupLocation = WindowStartupLocation.CenterOwner;
        var panel = new StackPanel { Margin = new Thickness(24) };
        panel.Children.Add(new TextBlock { Text = "1  Asset ausgewählt", FontSize = 20, FontWeight = FontWeights.SemiBold });
        panel.Children.Add(new TextBlock { Text = selected.Asset.Name + "\n" + property.Role + " · Ziel-GUID " + selected.TargetGuid, TextWrapping = TextWrapping.Wrap, Margin = new Thickness(0, 8, 0, 20) });
        panel.Children.Add(new TextBlock { Text = "2  " + property.EditingLabel, FontSize = 20, FontWeight = FontWeights.SemiBold, TextWrapping = TextWrapping.Wrap });
        panel.Children.Add(new TextBlock { Text = "Basis-Spielwert (ohne Mods): " + property.DisplayValue, TextWrapping = TextWrapping.Wrap, Margin = new Thickness(0, 8, 0, 12) });
        panel.Children.Add(new TextBlock { Text = "Dein neuer Wert" + (property.Unit.Length > 0 ? " (" + property.Unit + ")" : ""), Margin = new Thickness(0, 0, 0, 5) });
        var value = new TextBox { Text = property.Value };
        panel.Children.Add(value);
        bool numeric = decimal.TryParse(property.Value, NumberStyles.Float, CultureInfo.InvariantCulture, out decimal original);
        if (numeric)
        {
            var shortcuts = new WrapPanel { Margin = new Thickness(0, 10, 0, 0) };
            foreach (var (label, factor) in new[] { ("Halbieren", 0.5m), ("Verdoppeln", 2m), ("+10 %", 1.1m) })
            {
                var button = new Button { Content = label };
                button.Click += (_, _) => value.Text = (original * factor).ToString(CultureInfo.InvariantCulture);
                shortcuts.Children.Add(button);
            }
            panel.Children.Add(shortcuts);
        }
        panel.Children.Add(new TextBlock { Text = "3  Änderung in deine Mod übernehmen", FontSize = 19, FontWeight = FontWeights.SemiBold, Margin = new Thickness(0, 16, 0, 8) });
        panel.Children.Add(new TextBlock { Text = "Als Mod-Patch speichern.", TextWrapping = TextWrapping.Wrap });
        CheckBox? shared = null;
        if (property.OtherOwnerCount > 0)
        {
            shared = new CheckBox { Content = $"Gemeinsamen Bonus ändern ({property.OtherOwnerCount} weitere Spielinhalte)", Margin = new Thickness(0, 8, 0, 0) };
            panel.Children.Add(shared);
        }
        var advanced = new Expander { Header = "Technische Zuordnung", Foreground = System.Windows.Media.Brushes.LightSteelBlue, Margin = new Thickness(0, 10, 0, 8), Content = new TextBlock { Text = property.Path, TextWrapping = TextWrapping.Wrap } };
        panel.Children.Add(advanced);
        var buttons = new StackPanel { Orientation = Orientation.Horizontal, HorizontalAlignment = HorizontalAlignment.Right };
        buttons.Children.Add(new Button { Content = "Abbrechen", IsCancel = true });
        var accept = new Button { Content = "Änderung übernehmen", IsDefault = true };
        accept.Click += (_, _) =>
        {
            if (numeric && !decimal.TryParse(value.Text.Replace(',', '.'), NumberStyles.Float, CultureInfo.InvariantCulture, out _))
            { MessageBox.Show(this, "Bitte eine Zahl als neuen Wert eintragen.", "Neuer Wert"); return; }
            string content = numeric ? decimal.Parse(value.Text.Replace(',', '.'), NumberStyles.Float, CultureInfo.InvariantCulture).ToString(CultureInfo.InvariantCulture) : value.Text;
            if (shared != null && shared.IsChecked != true) { MessageBox.Show(this, "Dieser Bonus wird gemeinsam verwendet. Bestätige die Änderung für die weiteren Spielinhalte.", "Gemeinsamer Bonus"); return; }
            Operation = selected.CreatePatch(content);
            DialogResult = true;
        };
        buttons.Children.Add(accept);
        var layout = new DockPanel { Margin = new Thickness(24) };
        panel.Margin = new Thickness(0);
        DockPanel.SetDock(buttons, Dock.Bottom); layout.Children.Add(buttons);
        layout.Children.Add(new ScrollViewer { Content = panel, VerticalScrollBarVisibility = ScrollBarVisibility.Auto });
        Content = layout;
    }
}
