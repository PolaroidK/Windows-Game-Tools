namespace AoE4CheatTasten.UiTests;

/// <summary>
/// Einstieg des eigenen Prüfprozesses für FensterknopfTests: Mit --window-checks &lt;Protokoll&gt; laufen die
/// Mausprüfungen auf dem Desktop, auf dem der Prozess gestartet wurde. Der Testlauf selbst nutzt diesen Einstieg nicht.
/// </summary>
internal static class Program
{
    [STAThread]
    private static int Main(string[] args)
    {
        if (args is not ["--window-checks", var log]) return 2;
        Application.SetHighDpiMode(HighDpiMode.PerMonitorV2);
        Application.SetUnhandledExceptionMode(UnhandledExceptionMode.ThrowException);
        Application.EnableVisualStyles();
        Application.SetCompatibleTextRenderingDefault(false);
        using var writer = new StreamWriter(log) { AutoFlush = true };
        try { FensterknopfTests.RunOnDesktop(); return 0; }
        catch (Exception exception) { writer.WriteLine(exception); return 1; }
    }
}
