using System.IO;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Media;
using System.Windows.Media.Imaging;
using System.Windows.Threading;
using Sims4Translate.Core;

namespace Sims4Translate.UiTests;

/// <summary>
/// Rendert das echte Hauptfenster mit synthetischen Daten außerhalb der Arbeitsfläche, ohne Desktopaufnahme.
/// Mit SIMS4_TRANSLATE_VORSCHAU=&lt;neue PNG-Datei&gt; wird das Bild für die Dokumentation gespeichert.
/// </summary>
[Trait(Kategorie.Name, Kategorie.Oberflaeche)]
public sealed class VorschauTests : Oberflaechentest
{
    [Fact(DisplayName = "Vorschau des Hauptfensters lässt sich rendern")]
    public void VorschauDesHauptfenstersLaesstSichRendern() => Run(() =>
    {
        string? destination = Environment.GetEnvironmentVariable("SIMS4_TRANSLATE_VORSCHAU");
        if (!string.IsNullOrEmpty(destination))
        {
            destination = Path.GetFullPath(destination);
            if (!destination.EndsWith(".png", StringComparison.OrdinalIgnoreCase) || File.Exists(destination))
                throw new IOException("Für die Vorschau eine neue PNG-Datei wählen; bestehende Bilder zuerst prüfen.");
        }
        string source = PathFor("Beispielprojekt.csv");
        Csv.SaveRows(source, new[]
        {
            new TextRow { Id = "00000001", Source = "Hello {0.SimFirstName}!", German = "Hallo {0.SimFirstName}!", Status = "Validiert" },
            new TextRow { Id = "00000002", Source = "A peaceful evening in the garden.", German = "Ein ruhiger Abend im Garten.", Status = "Übersetzt" },
            new TextRow { Id = "00000003", Source = "Invite a friend", German = "" },
            new TextRow { Id = "00000004", Source = "The little house by the lake", German = "Das kleine Haus am See", Status = "Prüfen" }
        });
        Await(window.OpenPathAsync(source));
        window.Width = 1340;
        window.Height = 900;
        window.WindowStartupLocation = WindowStartupLocation.Manual;
        window.Left = -32000;
        window.Top = -32000;
        window.ShowActivated = false;
        window.ShowInTaskbar = false;
        window.Show();
        window.ApplyTemplate();
        window.Measure(new Size(1340, 900));
        window.Arrange(new Rect(0, 0, 1340, 900));
        Control<DataGrid>("RowsGrid").SelectedIndex = 0;
        Click("ValidateButton");
        window.UpdateLayout();
        Await(Dispatcher.CurrentDispatcher.InvokeAsync(() => { }, DispatcherPriority.ApplicationIdle).Task);
        var bitmap = new RenderTargetBitmap(1340, 900, 96, 96, PixelFormats.Pbgra32);
        bitmap.Render(window);
        var encoder = new PngBitmapEncoder();
        encoder.Frames.Add(BitmapFrame.Create(bitmap));
        using var image = new MemoryStream();
        encoder.Save(image);
        Check(image.Length > 0, "Die Vorschau ist leer.");
        if (string.IsNullOrEmpty(destination)) return;
        Directory.CreateDirectory(Path.GetDirectoryName(destination)!);
        using var output = new FileStream(destination, FileMode.CreateNew);
        image.WriteTo(output);
    });
}
