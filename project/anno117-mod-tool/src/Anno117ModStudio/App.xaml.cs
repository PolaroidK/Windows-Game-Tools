using System.IO;
using System.Windows;

namespace Anno117ModStudio;
public partial class App : Application
{
    protected override void OnStartup(StartupEventArgs e)
    {
        base.OnStartup(e);
        try { AppPaths.TakeOverPreviousDataDirectory(); }
        catch (Exception error) when (error is IOException or UnauthorizedAccessException)
        {
            // Ohne Übernahme würde ein leerer neuer Datenordner die bisherigen Einstellungen dauerhaft verdecken.
            MessageBox.Show("Die bisherigen Einstellungen konnten nicht übernommen werden: " + error.Message + "\nBitte alle Fenster von Anno 117 Mod Studio schließen und erneut starten.",
                "Anno 117 Mod Studio", MessageBoxButton.OK, MessageBoxImage.Error);
            Shutdown(1);
            return;
        }
        MainWindow = new MainWindow();
        MainWindow.Show();
    }
}
