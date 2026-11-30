using System.IO;
using System.Diagnostics;
using System.Runtime.InteropServices;
using System.Windows;

namespace Anno117ModStudio;
public partial class App : Application
{
    protected override void OnStartup(StartupEventArgs e)
    {
        base.OnStartup(e);
        if (e.Args is [var check] && check.StartsWith("--test-", StringComparison.Ordinal))
        {
            ShutdownMode = ShutdownMode.OnExplicitShutdown;
            _ = RunIsolatedCheckAsync(check);
            return;
        }
        if (e.Args.Length > 0 && e.Args[0].Equals("--cleanup", StringComparison.OrdinalIgnoreCase))
        {
            ShutdownMode = ShutdownMode.OnExplicitShutdown;
            _ = CleanupInstallationAsync(e.Args);
            return;
        }

        string currentPath = Environment.ProcessPath ?? string.Empty;
        bool setupLaunch = Path.GetFileNameWithoutExtension(currentPath).EndsWith("-Setup", StringComparison.OrdinalIgnoreCase);
        Window window = e.Args.Contains("--uninstall", StringComparer.OrdinalIgnoreCase)
            ? new UninstallWindow()
            : setupLaunch ? new SetupWindow() : new MainWindow();
        MainWindow = window;
        window.Show();
    }

    private async Task CleanupInstallationAsync(string[] args)
    {
        try
        {
            if (args.Length != 3 || !int.TryParse(args[1], out int processId))
                throw new ArgumentException("Der Deinstallationsaufruf ist ungültig.");

            string installDirectory = Path.GetFullPath(args[2]);
            string expectedDirectory = Path.GetFullPath(AppPaths.InstallDirectory);
            if (!installDirectory.Equals(expectedDirectory, StringComparison.OrdinalIgnoreCase))
                throw new InvalidOperationException("Der Deinstallationsordner ist ungültig.");

            try
            {
                using Process parent = Process.GetProcessById(processId);
                await parent.WaitForExitAsync();
            }
            catch (ArgumentException) { }

            if (Directory.Exists(installDirectory)) Directory.Delete(installDirectory, recursive: true);
            string? executable = Environment.ProcessPath;
            if (AppPaths.TestRoot == null && !string.IsNullOrWhiteSpace(executable)) MoveFileEx(executable, null, MoveFileDelayUntilReboot);
        }
        catch (Exception error)
        {
            string logPath = Path.Combine(AppPaths.TestRoot ?? Path.GetTempPath(), "Anno117ModStudio-Uninstall.log");
            await File.WriteAllTextAsync(logPath, error.ToString());
        }
        finally
        {
            Shutdown();
        }
    }

    private async Task RunIsolatedCheckAsync(string action)
    {
        string? root = null;
        int exitCode = 0;
        try
        {
            root = AppPaths.TestRoot ?? throw new InvalidOperationException("Der Prüfmodus benötigt einen isolierten Prüfpfad.");
            Directory.CreateDirectory(root);
            if (action == "--test-install") InstallationService.Install(Environment.ProcessPath ?? throw new IOException("Setup-Datei fehlt."));
            else if (action == "--test-start")
            {
                var main = new MainWindow { Left = -32000, Top = -32000, WindowStartupLocation = WindowStartupLocation.Manual, ShowInTaskbar = false, ShowActivated = false };
                MainWindow = main; main.Show();
                await main.Dispatcher.InvokeAsync(() => { }, System.Windows.Threading.DispatcherPriority.ApplicationIdle);
                if (main.Title != "Anno 117 Mod Studio 1.0" || main.ActualWidth < 1000) throw new InvalidDataException("Die installierte Oberfläche oder Produktversion stimmt nicht.");
                main.Close();
            }
            else if (action == "--test-uninstall") UninstallWindow.Remove();
            else throw new ArgumentException("Unbekannter Prüfmodus.");
            File.WriteAllText(Path.Combine(root, "result.json"), System.Text.Json.JsonSerializer.Serialize(new { ok = true, action, version = "1.0", registryKey = AppPaths.UninstallKey, licenseCharacters = InstallationService.Notices().Length }));
        }
        catch (Exception error)
        {
            exitCode = 12;
            if (root != null) File.WriteAllText(Path.Combine(root, "result.json"), System.Text.Json.JsonSerializer.Serialize(new { ok = false, action, error = error.ToString() }));
        }
        finally { Shutdown(exitCode); }
    }

    private const uint MoveFileDelayUntilReboot = 0x00000004;

    [DllImport("kernel32.dll", EntryPoint = "MoveFileExW", CharSet = CharSet.Unicode, SetLastError = true)]
    private static extern bool MoveFileEx(string existingFileName, string? newFileName, uint flags);
}
