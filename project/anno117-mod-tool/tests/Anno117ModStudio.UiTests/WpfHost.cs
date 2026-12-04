using System.IO;
using System.Text.Json;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Media;
using System.Windows.Threading;
using Anno117ModStudio.Core;

[assembly: CollectionBehavior(DisableTestParallelization = true)]

namespace Anno117ModStudio.UiTests;

/// <summary>Kategorien der Teststufen nach dem Baustein dotnet-tests.</summary>
internal static class Kategorie
{
    public const string Name = "Category";
    public const string Grundlagen = "Grundlagen";
    public const string Grundtest = "Grundtest";
    public const string Oberflaeche = "Funktion:oberflaeche";
}

/// <summary>
/// Eine einzige WPF-Anwendung mit dem echten Designsystem auf einem eigenen STA-Thread für alle
/// Oberflächentests. Daten, Projekte und Spielpfade liegen in einem eigenen temporären
/// Anno117ModStudio-Ordner (ANNO117_MOD_STUDIO_TEST_ROOT); persönliche Profile bleiben unberührt.
/// Die Anwendung nimmt als Prüfpfad nur einen solchen Ordner im temporären Arbeitsbereich an.
/// </summary>
internal static class WpfHost
{
    public static readonly string Root = Path.Combine(Path.GetTempPath(), "Anno117ModStudio-UiTests-" + Guid.NewGuid().ToString("N"));
    private static readonly Lazy<Dispatcher> dispatcher = new(Start);
    private static GameAssetIndex? index;

    /// <summary>Synthetischer Spieldaten-Cache mit einem Spezialisten und verknüpften Boni.</summary>
    public static GameAssetIndex Index => index ??= CreateIndex();

    public static void Run(Action action) => dispatcher.Value.Invoke(action);

    private static Dispatcher Start()
    {
        Directory.CreateDirectory(Root);
        Environment.SetEnvironmentVariable("ANNO117_MOD_STUDIO_TEST_ROOT", Root);
        AppDomain.CurrentDomain.ProcessExit += (_, _) => { if (Directory.Exists(Root)) Directory.Delete(Root, true); };
        var ready = new TaskCompletionSource<Dispatcher>();
        var thread = new Thread(() =>
        {
            try
            {
                var app = new App();
                app.InitializeComponent();
                ready.SetResult(Dispatcher.CurrentDispatcher);
            }
            catch (Exception error) { ready.SetException(error); return; }
            Dispatcher.Run();
        }) { IsBackground = true, Name = "WPF-Testhost" };
        thread.SetApartmentState(ApartmentState.STA);
        thread.Start();
        return ready.Task.GetAwaiter().GetResult();
    }

    private static GameAssetIndex CreateIndex()
    {
        string folder = Path.Combine(Root, "fixture"); Directory.CreateDirectory(folder);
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
        File.WriteAllText(Path.Combine(Root, "index.json"), JsonSerializer.Serialize(new GameDataManifest(Root, "fixture", DateTimeOffset.Now, [], 0)));
        return GameAssetIndex.LoadCache(Root)!;
    }
}

/// <summary>Layout- und Baumhelfer für die Prüfungen echter WPF-Steuerelemente.</summary>
internal static class Oberflaeche
{
    public static void Layout(FrameworkElement control, double width, double height)
    {
        control.Measure(new Size(width, height)); control.Arrange(new Rect(0, 0, width, height)); control.UpdateLayout();
    }

    public static void CheckAlignment(CheckBox check)
    {
        check.ApplyTemplate();
        var frame = (FrameworkElement)check.Template.FindName("CheckBoxFrame", check);
        var label = (FrameworkElement)check.Template.FindName("CheckBoxLabel", check);
        var a = frame.TransformToAncestor(check).TransformBounds(new Rect(frame.RenderSize));
        var b = label.TransformToAncestor(check).TransformBounds(new Rect(label.RenderSize));
        Assert.True(check.ActualHeight >= 36 && a.Width == 18 && a.Height == 18 && b.Width > 0 && b.Height > 0, "Checkbox oder Beschriftung ist nicht sichtbar angeordnet.");
        Assert.True(Math.Abs(a.Top + a.Height / 2 - b.Top - b.Height / 2) <= 1, "Checkbox und Beschriftung sind vertikal versetzt.");
        Assert.True(a.Right <= b.Left && b.Right <= check.ActualWidth + 1, "Checkbox überlappt oder schneidet ihre Beschriftung ab.");
    }

    public static IEnumerable<T> Children<T>(DependencyObject parent) where T : DependencyObject
    {
        for (int i = 0; i < VisualTreeHelper.GetChildrenCount(parent); i++)
        {
            var child = VisualTreeHelper.GetChild(parent, i);
            if (child is T match) yield return match;
            foreach (var nested in Children<T>(child)) yield return nested;
        }
    }

    /// <summary>Ruft eine private Methode des Hauptfensters auf, wie es die Bedienung über Menü und Liste tut.</summary>
    public static void Invoke(MainWindow window, string name, string value) =>
        typeof(MainWindow).GetMethod(name, System.Reflection.BindingFlags.Instance | System.Reflection.BindingFlags.NonPublic)!.Invoke(window, [value]);
}
