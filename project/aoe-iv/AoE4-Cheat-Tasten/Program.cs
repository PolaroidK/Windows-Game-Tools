using AoE4CheatTasten.Core;
using AoE4CheatTasten.Game;
using AoE4CheatTasten.Hotkeys;
using AoE4CheatTasten.Input;
using AoE4CheatTasten.Logging;
using AoE4CheatTasten.Startup;
using AoE4CheatTasten.UI;

namespace AoE4CheatTasten;

internal static class Program
{
    [STAThread]
    private static void Main(string[] args)
    {
        ApplicationConfiguration.Initialize();
        var userData = new UserDataDirectory(Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData), AppContext.BaseDirectory);
        var logger = new FileLogger(Path.Combine(userData.DirectoryPath, "AoE4-Cheats.log"));
        Application.ThreadException += (_, eventArgs) =>
        {
            logger.Write("Unerwarteter Oberflächenfehler.", eventArgs.Exception);
            MessageBox.Show(eventArgs.Exception.Message, "AoE4-Cheats", MessageBoxButtons.OK, MessageBoxIcon.Error);
        };
        AppDomain.CurrentDomain.UnhandledException += (_, eventArgs) => logger.Write("Unbehandelter Fehler: " + eventArgs.ExceptionObject);
        try
        {
            var autostart = new AutostartService();
            if (autostart.ConfigureFromArguments(args)) return;
            var options = StartupOptions.Parse(args);
            using var instance = new SingleInstance();
            if (!instance.IsPrimary)
            {
                if (options.ShowWindow) instance.NotifyPrimary();
                return;
            }
            userData.Prepare();
            try { autostart.RefreshEnabledEntry(); }
            catch (Exception exception) when (exception is IOException or UnauthorizedAccessException or System.Security.SecurityException)
            { logger.Write("Der vorhandene Autostart-Eintrag konnte nicht auf den neuen Programmpfad umgestellt werden.", exception); }
            var store = new SettingsStore(userData.DirectoryPath);
            var loaded = store.Load();
            var game = new GameDetector(logger);
            var modifierWatcher = new ModifierWatcher(logger);
            var hotkeys = new HotkeyService(loaded.Hotkeys, modifierWatcher, logger);
            var modifiers = new ModifierRelease(modifierWatcher);
            IInputSender input = new ScancodeInputSender(game, modifiers);
            var runner = new CheatRunner(input, game, logger);
            using var form = new MainForm();
            using var tray = new TrayController(form);
            var overlay = new OverlayController(new OverlayForm(new OverlayRenderer()), modifierWatcher, game, logger, loaded.Settings.Overlay, loaded.Hotkeys);
            using var context = new ApplicationContext();
            var controller = new ApplicationController(form, tray, game, hotkeys, runner, store, autostart, logger, loaded, modifierWatcher, overlay);
            form.FormClosed += (_, _) => context.ExitThread();
            instance.Activated += (_, _) => tray.ShowWindow();
            instance.StartWatching();
            logger.Write("App gestartet.");
            controller.Start(minimized: !options.ShowWindow);
            try { Application.Run(context); }
            finally { controller.DisposeAsync().AsTask().GetAwaiter().GetResult(); }
        }
        catch (Exception exception)
        {
            logger.Write("Start fehlgeschlagen.", exception);
            MessageBox.Show($"Die App konnte nicht gestartet werden. Bitte den Benutzerdatenordner prüfen:\n{userData.DirectoryPath}\n\n{exception.Message}",
                "AoE4-Cheats", MessageBoxButtons.OK, MessageBoxIcon.Error);
        }
    }
}
