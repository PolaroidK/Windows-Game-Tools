using System.Drawing.Text;
using AoE4CheatTasten.Core;
using AoE4CheatTasten.UI;

namespace AoE4CheatTasten.UiTests;

/// <summary>Overlay-Layouts für beide Gruppen über DPI, Größe, Schrift und verfügbare Bildschirmfläche.</summary>
[Trait(Kategorie.Name, Kategorie.Overlay)]
public sealed class OverlayLayoutTests
{
    [Fact(DisplayName = "Overlay passt ohne Überlappung und abgeschnittene Tastenkürzel (96–192 DPI, 50–200 %, 8–24 pt)")]
    public void OverlayLayouts() => WinFormsHost.Run(() =>
    {
        var renderer = new OverlayRenderer();
        var map = HotkeyMap.CreateDefault();
        var checks = 0;
        using var bitmap = new Bitmap(1, 1);
        using var graphics = Graphics.FromImage(bitmap);
        graphics.TextRenderingHint = TextRenderingHint.AntiAliasGridFit;
        using var format = new StringFormat(StringFormat.GenericTypographic) { FormatFlags = StringFormatFlags.NoWrap };
        foreach (var available in new[] { new Size(1920, 1080), new Size(1280, 720), new Size(640, 480) })
        foreach (var dpi in new uint[] { 96, 144, 192 })
        foreach (var points in new[] { 8f, 11f, 24f })
        foreach (var percent in new[] { 50, 100, 200 })
        foreach (var secondary in new[] { false, true })
        {
            var settings = new OverlaySettings { FontSizePoints = points, SizePercent = percent };
            var layout = renderer.CreateLayout(settings, map, secondary, dpi, available);
            if (layout.Size.Width > available.Width || layout.Size.Height > available.Height)
                throw new InvalidOperationException($"Overlay passt nicht in {available}: {layout.Size}");
            using var font = new Font("Segoe UI", layout.FontPixels, FontStyle.Bold, GraphicsUnit.Pixel);
            var previousBottom = 0;
            foreach (var row in layout.Rows)
            {
                if (row.Bounds.Top < previousBottom || !row.Bounds.Contains(row.KeyBounds) || !row.Bounds.Contains(row.EffectBounds)
                    || row.KeyBounds.Right >= row.EffectBounds.Left || row.Bounds.Bottom >= layout.Size.Height)
                    throw new InvalidOperationException($"Überlappende Overlay-Zeile: {row.CheatId}");
                var textWidth = graphics.MeasureString(row.Shortcut, font, PointF.Empty, format).Width;
                if (textWidth > row.KeyBounds.Width)
                    throw new InvalidOperationException($"Abgeschnittenes Tastenkürzel: {row.Shortcut}");
                previousBottom = row.Bounds.Bottom;
            }
            checks++;
        }
        Assert.Equal(162, checks);
    });
}

/// <summary>
/// Hauptfenster, Einstellungen (100/150/200 %), Tastenkürzel-Dialog und Overlay mit Standardbelegung und
/// synthetischem Spielstatus. Die Fenster liegen außerhalb des Desktops mit WS_EX_NOACTIVATE und ändern den
/// Vordergrund nicht. Mit AOE4_CHEATS_VORSCHAU=&lt;Ordner&gt; bleiben die Aufnahmen dort für die Vorschau
/// (docs/VORSCHAU.md) erhalten, sonst werden sie mit dem Prüfordner gelöscht.
/// </summary>
[Trait(Kategorie.Name, Kategorie.Oberflaeche)]
public sealed class HauptfensterTests
{
    [Fact(DisplayName = "Hauptfenster, Einstellungen, Tastenkürzel-Dialog und Overlay halten Rahmen und Layout ein")]
    public void FensterUndAufnahmen()
    {
        using var folder = new Pruefordner();
        string? requested = Environment.GetEnvironmentVariable("AOE4_CHEATS_VORSCHAU");
        var output = string.IsNullOrWhiteSpace(requested) ? folder.Path : Path.GetFullPath(requested);
        Directory.CreateDirectory(output);
        WinFormsHost.Run(() => Run(output));
    }

    private static void Run(string output)
    {
        var settings = new OverlaySettings();
        var map = HotkeyMap.CreateDefault();
        var renderer = new OverlayRenderer();
        using var form = new MainForm();
        form.ShowMap(map);
        form.ShowOverlaySettings(settings);
        form.ShowState(new MainViewState("Warte auf Age of Empires IV", 0, 0,
            "Bereit. Starte eine Partie mit aktivierten Cheats.", false, false));
        Fenster.PrepareForCapture(form);
        FrameChecks.Validate(form);
        Fenster.Capture(form, Path.Combine(output, "aoe4-cheats-hauptfenster.png"));
        form.ClientSize = new Size(920, 680);
        form.PerformLayout();
        if (form.Size != new Size(920, 680) || form.ClientSize != form.Size)
            throw new InvalidOperationException("Der eigene Fensterrahmen verursacht einen Randversatz nach Größenänderung.");
        Fenster.Capture(form, Path.Combine(output, "hauptfenster-klein.png"));
        foreach (var scale in new[] { 1f, 1.5f, 2f })
        {
            using var dialog = form.CreateSettingsDialog(new AppSettings(), autostart: false);
            Fenster.PrepareForCapture(dialog);
            FrameChecks.Validate(dialog);
            if (scale != 1f)
            {
                dialog.Scale(new SizeF(scale, scale));
                dialog.Font = new Font(dialog.Font.FontFamily, 10 * scale);
            }
            var pages = Fenster.Descendants(dialog).OfType<SettingsPages>().Single();
            var autostart = Fenster.Descendants(dialog).OfType<CheckBox>().Single(control => control.Name == "WindowsAutostart");
            if (dialog.AutostartEnabled) throw new InvalidOperationException("Die Einstellungen zeigen Autostart unerwartet als aktiv.");
            autostart.Checked = true;
            pages.SelectedIndex = 1;
            if (!dialog.AutostartEnabled) throw new InvalidOperationException("Der Seitenwechsel hat die Autostart-Auswahl verworfen.");
            var suffix = scale == 1f ? "" : $"-{scale * 100:0}";
            ValidateSettingsPage(dialog);
            Fenster.Capture(dialog, Path.Combine(output, $"einstellungen-overlay{suffix}.png"));
            pages.SelectedIndex = 0;
            autostart.Checked = false;
            if (dialog.AutostartEnabled) throw new InvalidOperationException("Autostart lässt sich nicht abwählen.");
            ValidateSettingsPage(dialog);
            Fenster.Capture(dialog, Path.Combine(output, $"einstellungen{suffix}.png"));
            Fenster.Descendants(dialog).OfType<Button>().Single(button => button.Name == "CaptionClose").PerformClick();
            if (!dialog.IsDisposed) throw new InvalidOperationException("Der Fensterknopf hat die Einstellungen nicht geschlossen.");
        }
        using var hotkeyDialog = new HotkeyDialog(CheatCatalog.All[0], map.Get(CheatCatalog.All[0].Id), _ => null);
        Fenster.PrepareForCapture(hotkeyDialog);
        FrameChecks.Validate(hotkeyDialog);
        Fenster.Capture(hotkeyDialog, Path.Combine(output, "tastenkuerzel.png"));
        Fenster.CaptureOverlay(renderer, settings, map, false, null, Path.Combine(output, "aoe4-cheats-overlay.png"));
        Fenster.CaptureOverlay(renderer, settings, map, true, "it-is-known", Path.Combine(output, "overlay-gruppe2.png"));
        // Wechselt der Vordergrund zwischen anderen Anwendungen, ist das zulässig; nur der eigene Prozess darf ihn nicht übernehmen.
        var finalForeground = Fenster.GetForegroundWindow();
        Fenster.GetWindowThreadProcessId(finalForeground, out var foregroundProcess);
        if (foregroundProcess == Environment.ProcessId)
            throw new InvalidOperationException("Der Aufnahmeprozess hat den Vordergrund übernommen.");
    }

    private static void ValidateSettingsPage(SettingsDialog dialog)
    {
        foreach (var control in Fenster.Descendants(dialog).Where(control => control.Visible && control is Label or NumericUpDown or ComboBox or CheckBox))
        {
            if (control.Parent is not { } parent || !parent.ClientRectangle.Contains(control.Bounds))
                throw new InvalidOperationException($"Einstellung außerhalb des Inhaltsbereichs: {control.Text}");
            if (control is Label label)
            {
                var textSize = TextRenderer.MeasureText(label.Text, label.Font,
                    new Size(label.ClientSize.Width - label.Padding.Horizontal, int.MaxValue), TextFormatFlags.WordBreak);
                if (textSize.Height > label.ClientSize.Height - label.Padding.Vertical)
                    throw new InvalidOperationException($"Abgeschnittener Hinweis ({label.ClientSize}, benötigt {textSize}, Schrift {label.Font.Size}, DPI {label.DeviceDpi}): {label.Text}");
            }
        }
    }
}
