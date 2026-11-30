using System.Drawing.Imaging;
using System.Drawing.Text;
using System.Runtime.InteropServices;
using AoE4CheatTasten.Core;
using AoE4CheatTasten.UI;

internal static class Program
{
    [STAThread]
    private static void Main(string[] args)
    {
        Application.SetHighDpiMode(HighDpiMode.PerMonitorV2);
        Application.SetUnhandledExceptionMode(UnhandledExceptionMode.ThrowException);
        Application.EnableVisualStyles();
        Application.SetCompatibleTextRenderingDefault(false);
        if (args is ["--window-checks", var log])
        {
            using var writer = new StreamWriter(log) { AutoFlush = true };
            Console.SetOut(writer);
            try { CaptionMouseChecks.RunOnDesktop(); }
            catch (Exception exception) { writer.WriteLine(exception); Environment.ExitCode = 1; }
            return;
        }
        var foreground = GetForegroundWindow();
        var output = Path.GetFullPath(args.Length > 0 ? args[0] : "build/ui-preview");
        Directory.CreateDirectory(output);
        var settings = new OverlaySettings();
        var map = HotkeyMap.CreateDefault();
        var renderer = new OverlayRenderer();
        ValidateLayouts(renderer, map);
        AutostartChecks.Run();
        CaptionMouseChecks.Run(output);
        TrayChecks.Run(Path.Combine(output, "synthetic-profile"));
        using var form = new MainForm();
        form.ShowMap(map);
        form.ShowOverlaySettings(settings);
        form.ShowState(new MainViewState("Warte auf Age of Empires IV", 0, 0,
            "Bereit. Starte eine Partie mit aktivierten Cheats.", false, false));
        PrepareForCapture(form);
        FrameChecks.Validate(form);
        Capture(form, Path.Combine(output, "aoe4-cheats-hauptfenster.png"));
        form.ClientSize = new Size(920, 680);
        form.PerformLayout();
        if (form.Size != new Size(920, 680) || form.ClientSize != form.Size)
            throw new InvalidOperationException("Der eigene Fensterrahmen verursacht einen Randversatz nach Größenänderung.");
        Capture(form, Path.Combine(output, "hauptfenster-klein.png"));
        foreach (var scale in new[] { 1f, 1.5f, 2f })
        {
            using var dialog = form.CreateSettingsDialog(new AppSettings(), autostart: false);
            PrepareForCapture(dialog);
            FrameChecks.Validate(dialog);
            if (scale != 1f)
            {
                dialog.Scale(new SizeF(scale, scale));
                dialog.Font = new Font(dialog.Font.FontFamily, 10 * scale);
            }
            var pages = Descendants(dialog).OfType<SettingsPages>().Single();
            var autostart = Descendants(dialog).OfType<CheckBox>().Single(control => control.Name == "WindowsAutostart");
            if (dialog.AutostartEnabled) throw new InvalidOperationException("Die Einstellungen zeigen Autostart unerwartet als aktiv.");
            autostart.Checked = true;
            pages.SelectedIndex = 1;
            if (!dialog.AutostartEnabled) throw new InvalidOperationException("Der Seitenwechsel hat die Autostart-Auswahl verworfen.");
            var suffix = scale == 1f ? "" : $"-{scale * 100:0}";
            ValidateSettingsPage(dialog);
            Capture(dialog, Path.Combine(output, $"einstellungen-overlay{suffix}.png"));
            pages.SelectedIndex = 0;
            autostart.Checked = false;
            if (dialog.AutostartEnabled) throw new InvalidOperationException("Autostart lässt sich nicht abwählen.");
            ValidateSettingsPage(dialog);
            Capture(dialog, Path.Combine(output, $"einstellungen{suffix}.png"));
            Descendants(dialog).OfType<Button>().Single(button => button.Name == "CaptionClose").PerformClick();
            if (!dialog.IsDisposed) throw new InvalidOperationException("Der Fensterknopf hat die Einstellungen nicht geschlossen.");
        }
        using var hotkeyDialog = new HotkeyDialog(CheatCatalog.All[0], map.Get(CheatCatalog.All[0].Id), _ => null);
        PrepareForCapture(hotkeyDialog);
        FrameChecks.Validate(hotkeyDialog);
        Capture(hotkeyDialog, Path.Combine(output, "tastenkuerzel.png"));
        CaptureOverlay(renderer, settings, map, false, null, Path.Combine(output, "aoe4-cheats-overlay.png"));
        CaptureOverlay(renderer, settings, map, true, "it-is-known", Path.Combine(output, "overlay-gruppe2.png"));
        var finalForeground = GetForegroundWindow();
        GetWindowThreadProcessId(finalForeground, out var foregroundProcess);
        if (foregroundProcess == Environment.ProcessId)
            throw new InvalidOperationException("Der Aufnahmeprozess hat den Vordergrund übernommen.");
        if (finalForeground != foreground)
            Console.WriteLine("Während der Aufnahme wechselte der Vordergrund zwischen anderen Anwendungen; kein Aufnahmefenster wurde aktiviert.");
        Console.WriteLine($"UI-Aufnahmen außerhalb des Desktops ohne Fokuswechsel erstellt: {output}");
    }

    internal static void PrepareForCapture(Form form)
    {
        // Benutzer dürfen während der Aufnahme andere Apps öffnen. Nur eine Aktivierung
        // unserer eigenen Fenster verletzt die Isolation, auch wenn sie nur kurz dauert.
        form.Activated += (_, _) =>
        {
            if (GetForegroundWindow() == form.Handle)
                throw new InvalidOperationException("Ein Aufnahmefenster hat den Vordergrund übernommen.");
        };
        form.StartPosition = FormStartPosition.Manual;
        form.Location = new Point(-32000, -32000);
        form.ShowInTaskbar = false;
        var style = GetWindowLongPtr(form.Handle, -20);
        SetWindowLongPtr(form.Handle, -20, style | 0x08000000); // NOACTIVATE
        form.Show();
        form.PerformLayout();
    }

    internal static IEnumerable<Control> Descendants(Control parent)
    {
        foreach (Control child in parent.Controls)
        {
            yield return child;
            foreach (var descendant in Descendants(child)) yield return descendant;
        }
    }

    private static void ValidateSettingsPage(SettingsDialog dialog)
    {
        foreach (var control in Descendants(dialog).Where(control => control.Visible && control is Label or NumericUpDown or ComboBox or CheckBox))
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

    [DllImport("user32.dll")]
    private static extern nint GetForegroundWindow();

    [DllImport("user32.dll")]
    private static extern uint GetWindowThreadProcessId(nint window, out uint processId);

    [DllImport("user32.dll", EntryPoint = "GetWindowLongPtrW")]
    private static extern nint GetWindowLongPtr(nint window, int index);

    [DllImport("user32.dll", EntryPoint = "SetWindowLongPtrW")]
    private static extern nint SetWindowLongPtr(nint window, int index, nint value);

    private static void Capture(Form form, string path)
    {
        using var bitmap = new Bitmap(form.Width, form.Height);
        form.DrawToBitmap(bitmap, new Rectangle(Point.Empty, form.Size));
        bitmap.Save(path, ImageFormat.Png);
    }

    private static void CaptureOverlay(OverlayRenderer renderer, OverlaySettings settings, HotkeyMap map,
        bool secondary, string? highlight, string path)
    {
        var layout = renderer.CreateLayout(settings, map, secondary, 96, new Size(1280, 1000));
        using var bitmap = new Bitmap(layout.Size.Width, layout.Size.Height);
        using var graphics = Graphics.FromImage(bitmap);
        renderer.Paint(graphics, layout, highlight);
        bitmap.Save(path, ImageFormat.Png);
    }

    private static void ValidateLayouts(OverlayRenderer renderer, HotkeyMap map)
    {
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
        Console.WriteLine($"{checks} Overlay-Layouts geprüft (96–192 DPI, 50–200 %, 8–24 pt, beide Gruppen).");
    }
}
