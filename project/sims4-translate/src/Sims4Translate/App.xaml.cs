using System.Windows;
using Sims4Translate.Core;

namespace Sims4Translate;
public partial class App : Application
{
    protected override void OnStartup(StartupEventArgs e)
    {
        base.OnStartup(e);
        string root = UserStore.DefaultRoot;
        int p = Array.IndexOf(e.Args, "--data-dir");
        if (p >= 0 && p + 1 < e.Args.Length)
            root = System.IO.Path.GetFullPath(e.Args[p + 1]);
        int smoke = Array.IndexOf(e.Args, "--smoke-test");
        if (smoke >= 0 && smoke + 1 < e.Args.Length)
        {
            try
            {
                PackagedSmoke.Run(e.Args[smoke + 1]);
                Shutdown(0);
            }
            catch
            {
                Shutdown(1);
            }

            return;
        }

        try
        {
            // Beim ersten Start mit dem Standardprofil wird das bisherige Profil übernommen; Prüfläufe berühren es nicht.
            if (p < 0)
                UserStore.TakeOverPreviousRoot(UserStore.PreviousRoot, root);
            var window = new MainWindow(new UserStore(root), new DesktopInteraction(p >= 0 ? root : null));
            MainWindow = window;
            window.Show();
        }
        catch (Exception ex)when (ex is System.IO.IOException or System.IO.InvalidDataException or UnauthorizedAccessException or System.Text.Json.JsonException)
        {
            new DesktopInteraction().Inform("Start nicht möglich", ex.Message);
            Shutdown(1);
        }
    }
}
