using System.Drawing.Imaging;
using System.Runtime.ExceptionServices;
using System.Runtime.InteropServices;
using AoE4CheatTasten.UI;

[assembly: CollectionBehavior(DisableTestParallelization = true)]

namespace AoE4CheatTasten.UiTests;

/// <summary>Kategorien der Teststufen nach dem Baustein dotnet-tests.</summary>
internal static class Kategorie
{
    public const string Name = "Category";
    public const string Overlay = "Funktion:overlay";
    public const string Start = "Funktion:start";
    public const string Oberflaeche = "Funktion:oberflaeche";
}

/// <summary>
/// Führt jede Oberflächenprüfung auf einem eigenen STA-Thread aus, wie die Anwendung mit
/// PerMonitorV2 und ohne Fehlerdialoge. Fenster liegen außerhalb des Desktops oder auf einem
/// eigenen, unsichtbaren Windows-Desktop.
/// </summary>
internal static class WinFormsHost
{
    static WinFormsHost()
    {
        Application.SetHighDpiMode(HighDpiMode.PerMonitorV2);
        Application.SetUnhandledExceptionMode(UnhandledExceptionMode.ThrowException);
        Application.EnableVisualStyles();
        Application.SetCompatibleTextRenderingDefault(false);
    }

    /// <summary>Führt die Prüfung auf einem neuen STA-Thread aus, optional auf einem anderen Desktop.</summary>
    public static void Run(Action action, nint desktop = 0, int timeoutMilliseconds = 60000)
    {
        ExceptionDispatchInfo? failure = null;
        var thread = new Thread(() =>
        {
            try
            {
                if (desktop != 0 && !SetThreadDesktop(desktop)) throw new System.ComponentModel.Win32Exception(Marshal.GetLastWin32Error());
                action();
            }
            catch (Exception error) { failure = ExceptionDispatchInfo.Capture(error); }
        }) { IsBackground = true, Name = "WinForms-Prüfung" };
        thread.SetApartmentState(ApartmentState.STA);
        thread.Start();
        if (!thread.Join(timeoutMilliseconds)) throw new TimeoutException("Die isolierte Oberflächenprüfung hängt.");
        failure?.Throw();
    }

    [DllImport("user32.dll", SetLastError = true)]
    [return: MarshalAs(UnmanagedType.Bool)]
    private static extern bool SetThreadDesktop(nint desktop);
}

/// <summary>Gemeinsame Fensterhelfer: Aufnahme ohne Aktivierung, Steuerelementbaum und Bildausgabe.</summary>
internal static class Fenster
{
    public static void PrepareForCapture(Form form)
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

    public static IEnumerable<Control> Descendants(Control parent)
    {
        foreach (Control child in parent.Controls)
        {
            yield return child;
            foreach (var descendant in Descendants(child)) yield return descendant;
        }
    }

    public static void Capture(Form form, string path)
    {
        using var bitmap = new Bitmap(form.Width, form.Height);
        form.DrawToBitmap(bitmap, new Rectangle(Point.Empty, form.Size));
        bitmap.Save(path, ImageFormat.Png);
    }

    public static void CaptureOverlay(OverlayRenderer renderer, AoE4CheatTasten.Core.OverlaySettings settings, AoE4CheatTasten.Core.HotkeyMap map,
        bool secondary, string? highlight, string path)
    {
        var layout = renderer.CreateLayout(settings, map, secondary, 96, new Size(1280, 1000));
        using var bitmap = new Bitmap(layout.Size.Width, layout.Size.Height);
        using var graphics = Graphics.FromImage(bitmap);
        renderer.Paint(graphics, layout, highlight);
        bitmap.Save(path, ImageFormat.Png);
    }

    [DllImport("user32.dll")]
    public static extern nint GetForegroundWindow();

    [DllImport("user32.dll")]
    public static extern uint GetWindowThreadProcessId(nint window, out uint processId);

    [DllImport("user32.dll", EntryPoint = "GetWindowLongPtrW")]
    private static extern nint GetWindowLongPtr(nint window, int index);

    [DllImport("user32.dll", EntryPoint = "SetWindowLongPtrW")]
    private static extern nint SetWindowLongPtr(nint window, int index, nint value);
}

/// <summary>Eigener Prüfordner unter build/aoe-iv/tests/, der nach der Prüfung gelöscht wird.</summary>
internal sealed class Pruefordner : IDisposable
{
    public string Path { get; } = System.IO.Path.Combine(FindRepository(), "build", "aoe-iv", "tests", Guid.NewGuid().ToString("N"));

    public Pruefordner() => Directory.CreateDirectory(Path);

    public void Dispose()
    {
        if (Directory.Exists(Path)) Directory.Delete(Path, true);
    }

    private static string FindRepository()
    {
        for (var directory = new DirectoryInfo(AppContext.BaseDirectory); directory != null; directory = directory.Parent)
            if (File.Exists(System.IO.Path.Combine(directory.FullName, "agent-rules.json"))) return directory.FullName;
        throw new InvalidOperationException("Repository-Stamm mit agent-rules.json nicht gefunden.");
    }
}
