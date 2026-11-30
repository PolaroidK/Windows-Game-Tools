using Microsoft.Win32;
using System.Diagnostics;
using System.IO;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Media;

namespace Anno117ModStudio;

public sealed class UninstallWindow : Window
{
    private static string UninstallKey => AppPaths.UninstallKey;
    private static string ShortcutPath => AppPaths.ShortcutPath;

    public UninstallWindow()
    {
        Title = "Anno 117 Mod Studio entfernen";
        Width = 560;
        Height = 300;
        MinWidth = 520;
        MinHeight = 260;
        WindowStartupLocation = WindowStartupLocation.CenterScreen;
        Style = (Style)Application.Current.FindResource(typeof(Window));

        var content = new StackPanel { Margin = new Thickness(28) };
        content.Children.Add(new TextBlock { Text = "Anno 117 Mod Studio entfernen", FontSize = 24, FontWeight = FontWeights.SemiBold, Foreground = Brushes.White });
        content.Children.Add(new TextBlock { Text = "Das Programm und seine Dateien im Installationsordner werden entfernt. Deine Mods und Projekte in Dokumente bleiben erhalten.", TextWrapping = TextWrapping.Wrap, Margin = new Thickness(0, 14, 0, 22) });
        var buttons = new StackPanel { Orientation = Orientation.Horizontal, HorizontalAlignment = HorizontalAlignment.Right };
        buttons.Children.Add(new Button { Content = "Abbrechen", IsCancel = true });
        var remove = new Button { Content = "Deinstallieren", IsDefault = true, Background = new SolidColorBrush(Color.FromRgb(199, 163, 94)), Foreground = Brushes.Black };
        remove.Click += (_, _) => Uninstall();
        buttons.Children.Add(remove);
        content.Children.Add(buttons);
        Content = content;
    }

    private void Uninstall()
    {
        try { Remove(); }
        catch (Exception error) { MessageBox.Show(this, error.Message, "Deinstallation fehlgeschlagen", MessageBoxButton.OK, MessageBoxImage.Error); }
    }

    public static void Remove()
    {
        string installDirectory = Path.TrimEndingDirectorySeparator(AppContext.BaseDirectory);
        try
        {
            using RegistryKey? key = Registry.CurrentUser.OpenSubKey(UninstallKey);
            string? registeredPath = key?.GetValue("InstallLocation") as string;
            if (string.IsNullOrWhiteSpace(registeredPath) || !Path.GetFullPath(registeredPath).Equals(installDirectory, StringComparison.OrdinalIgnoreCase))
                throw new InvalidOperationException("Der registrierte Installationsordner stimmt nicht mit diesem Programm überein.");

            string cleanupExecutable = Path.Combine(AppPaths.TestRoot ?? Path.GetTempPath(), "Anno117ModStudio-Uninstall-" + Guid.NewGuid().ToString("N") + ".exe");
            File.Copy(Environment.ProcessPath ?? throw new InvalidOperationException("Die App-Datei wurde nicht gefunden."), cleanupExecutable);
            var start = new ProcessStartInfo(cleanupExecutable) { UseShellExecute = false, CreateNoWindow = true, WindowStyle = ProcessWindowStyle.Hidden };
            start.ArgumentList.Add("--cleanup");
            start.ArgumentList.Add(Environment.ProcessId.ToString());
            start.ArgumentList.Add(installDirectory);
            using Process cleanupProcess = Process.Start(start)
                ?? throw new InvalidOperationException("Der Deinstallationsvorgang konnte nicht gestartet werden.");

            if (File.Exists(ShortcutPath)) File.Delete(ShortcutPath);
            Registry.CurrentUser.DeleteSubKeyTree(UninstallKey, throwOnMissingSubKey: false);
            Application.Current.Shutdown();
        }
        catch (Exception error) when (error is IOException or UnauthorizedAccessException or InvalidOperationException or System.ComponentModel.Win32Exception)
        {
            throw new IOException("Deinstallation fehlgeschlagen.", error);
        }
    }
}
