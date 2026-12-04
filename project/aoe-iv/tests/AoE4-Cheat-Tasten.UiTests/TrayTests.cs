using AoE4CheatTasten.Core;
using AoE4CheatTasten.Game;
using AoE4CheatTasten.Hotkeys;
using AoE4CheatTasten.Input;
using AoE4CheatTasten.Logging;
using AoE4CheatTasten.Startup;
using AoE4CheatTasten.UI;

namespace AoE4CheatTasten.UiTests;

/// <summary>Synthetischer Tray-Ablauf ohne echte Hooks, Eingaben oder Autostart-Änderungen.</summary>
[Trait(Kategorie.Name, Kategorie.Start)]
public sealed class TrayTests
{
    [Fact(DisplayName = "Tray-Start, Spielstart und -ende, eigene Minimieren- und Schließen-Knöpfe und Beenden")]
    public void TrayAblauf()
    {
        using var folder = new Pruefordner();
        WinFormsHost.Run(() => Run(Path.Combine(folder.Path, "synthetic-profile")));
    }

    private static void Run(string directory)
    {
        var store = new SettingsStore(directory);
        var loaded = store.Load();
        var logger = new FileLogger(Path.Combine(directory, "test.log"));
        using var form = new MainForm();
        using var tray = new TrayController(form, showIcon: false);
        var game = new SyntheticGame();
        var modifiers = new SyntheticModifiers();
        var hotkeys = new SyntheticHotkeys();
        var runner = new CheatRunner(new RejectingInput(), game, logger);
        var overlay = new OverlayController(new OverlayForm(new OverlayRenderer()), modifiers, game, logger,
            loaded.Settings.Overlay, loaded.Hotkeys);
        var controller = new ApplicationController(form, tray, game, hotkeys, runner, store,
            new AutostartService(), logger, loaded, modifiers, overlay);
        try
        {
            controller.Start(minimized: true);
            if (form.Visible) throw new InvalidOperationException("Der Tray-Start hat das Hauptfenster geöffnet.");
            game.SetRunning(true);
            if (form.Visible) throw new InvalidOperationException("Der Spielstart hat das Hauptfenster geöffnet.");
            game.SetRunning(false);
            if (form.Visible) throw new InvalidOperationException("Das Spielende hat das Hauptfenster geöffnet.");
            Fenster.PrepareForCapture(form);
            Fenster.Descendants(form).OfType<Button>().Single(button => button.Name == "CaptionMinimize").PerformClick();
            if (form.Visible || form.IsDisposed) throw new InvalidOperationException("Minimieren muss das Fenster im Tray lassen.");
            form.WindowState = FormWindowState.Normal;
            Fenster.PrepareForCapture(form);
            Fenster.Descendants(form).OfType<Button>().Single(button => button.Name == "CaptionClose").PerformClick();
            if (form.IsDisposed || form.Visible) throw new InvalidOperationException("Schließen muss das Fenster im Tray lassen.");
        }
        finally
        {
            controller.DisposeAsync().AsTask().GetAwaiter().GetResult();
            tray.CloseApplication();
        }
        if (!game.Disposed || !modifiers.Disposed || !hotkeys.Disposed)
            throw new InvalidOperationException("Die Hintergrunddienste wurden nicht freigegeben.");
    }

    private sealed class SyntheticGame : IGameDetector
    {
        public GameState State { get; private set; } = new(false, null, false);
        public event EventHandler<GameState>? StateChanged;
        public bool Disposed { get; private set; }
        public void SetRunning(bool running)
        {
            State = State with { IsRunning = running };
            StateChanged?.Invoke(this, State);
        }
        public bool IsForeground(GameSession session) => false;
        public void Start() { }
        public void Dispose() => Disposed = true;
    }

    private sealed class SyntheticModifiers : IModifierWatcher
    {
        public event EventHandler<HeldModifiers>? Changed { add { } remove { } }
        public HeldModifiers State { get; } = new(HotkeyModifiers.None, false);
        public string? Error => null;
        public bool Disposed { get; private set; }
        public void SetForeground(GameSession? session) { }
        public void Dispose() => Disposed = true;
    }

    private sealed class SyntheticHotkeys : IHotkeyService
    {
        public event EventHandler<HotkeyPressed>? Pressed { add { } remove { } }
        public event EventHandler<HotkeyStatus>? StatusChanged { add { } remove { } }
        public HotkeyStatus Status { get; } = new(0, []);
        public bool Disposed { get; private set; }
        public void SetMap(HotkeyMap map) { }
        public void SetForeground(GameSession? session) { }
        public void SetInputInProgress(bool value) { }
        public string? CheckAvailability(HotkeyBinding binding) => null;
        public void Dispose() => Disposed = true;
    }

    private sealed class RejectingInput : IInputSender
    {
        public Task<IInputSession> BeginAsync(CheatDefinition cheat, AppSettings settings, GameSession target, CancellationToken cancellationToken) =>
            throw new InvalidOperationException("Die UI-Prüfung darf keine Eingabe senden.");
    }
}
