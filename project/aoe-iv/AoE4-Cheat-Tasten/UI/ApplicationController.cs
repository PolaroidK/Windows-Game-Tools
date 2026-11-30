using AoE4CheatTasten.Core;
using AoE4CheatTasten.Game;
using AoE4CheatTasten.Hotkeys;
using AoE4CheatTasten.Input;
using AoE4CheatTasten.Logging;
using AoE4CheatTasten.Startup;

namespace AoE4CheatTasten.UI;

public sealed class ApplicationController : IAsyncDisposable
{
    private readonly MainForm _form;
    private readonly TrayController _tray;
    private readonly IGameDetector _game;
    private readonly IHotkeyService _hotkeys;
    private readonly CheatRunner _runner;
    private readonly SettingsStore _store;
    private readonly AutostartService _autostart;
    private readonly FileLogger _logger;
    private readonly IModifierWatcher _modifiers;
    private readonly OverlayController _overlay;
    private AppSettings _settings;
    private HotkeyMap _map;
    private string? _notice;
    private bool _disposing;

    public ApplicationController(MainForm form, TrayController tray, IGameDetector game, IHotkeyService hotkeys,
        CheatRunner runner, SettingsStore store, AutostartService autostart, FileLogger logger, LoadedSettings loaded,
        IModifierWatcher modifiers, OverlayController overlay)
    {
        (_form, _tray, _game, _hotkeys, _runner, _store, _autostart, _logger) = (form, tray, game, hotkeys, runner, store, autostart, logger);
        (_modifiers, _overlay) = (modifiers, overlay);
        _settings = loaded.Settings;
        _map = loaded.Hotkeys;
        _notice = loaded.Warnings.Count > 0 ? string.Join(" ", loaded.Warnings) : null;
        foreach (var warning in loaded.Warnings) _logger.Write(warning);
        _form.SettingsRequested += OnSettings;
        _form.EditHotkeyRequested += OnEditHotkey;
        _form.ExitRequested += OnExit;
        _tray.SettingsRequested += OnSettings;
        _tray.ExitRequested += OnExit;
        _game.StateChanged += OnGameChanged;
        _hotkeys.Pressed += OnHotkey;
        _hotkeys.StatusChanged += OnHotkeyStatus;
        _runner.StateChanged += OnRunnerState;
        _runner.CheatSent += OnCheatSent;
    }

    public void Start(bool minimized)
    {
        _ = _form.Handle; // Verstecktes Fenster auch bei --minimized sauber schließen können.
        _form.ShowMap(_map);
        _form.ShowOverlaySettings(_settings.Overlay);
        _game.Start();
        Render();
        if (!minimized) _tray.ShowWindow();
    }

    private void OnGameChanged(object? sender, GameState state)
    {
        if (_disposing) return;
        // Der Modifier-Hook wird zuerst installiert. HotkeyService reicht Modifier
        // an ihn weiter und sieht beim anschließenden Numpad-Ereignis den neuen Zustand.
        _modifiers.SetForeground(state.ForegroundGame);
        _hotkeys.SetForeground(state.ForegroundGame);
        _overlay.SetForeground(state.ForegroundGame);
        if (state.ForegroundGame is null && _runner.State.IsRunning)
            _runner.CancelPending("Abgebrochen: Das Spiel hat den Fokus verloren.");
        Render();
    }

    private void OnHotkey(object? sender, HotkeyPressed pressed)
    {
        if (_disposing) return;
        _notice = null;
        _runner.Enqueue(CheatCatalog.Get(pressed.Binding.CheatId), _settings, pressed.Target);
    }

    private void OnRunnerState(object? sender, RunnerState state)
    {
        if (_disposing) return;
        _hotkeys.SetInputInProgress(state.IsRunning);
        Render();
    }

    private void OnHotkeyStatus(object? sender, HotkeyStatus state) => Render();
    private void OnCheatSent(object? sender, CheatDefinition cheat) => _overlay.CheatSent(cheat);

    private void OnEditHotkey(object? sender, CheatDefinition cheat)
    {
        using var dialog = new HotkeyDialog(cheat, _map.Get(cheat.Id),
            binding => _map.FindConflict(binding) ?? _hotkeys.CheckAvailability(binding));
        if (dialog.ShowDialog(_form) != DialogResult.OK) return;
        try
        {
            var updated = _map.WithBinding(dialog.Binding);
            _store.SaveHotkeys(updated, _settings.Overlay.Modifier);
            _map = updated;
            _hotkeys.SetMap(updated);
            _form.ShowMap(updated);
            _overlay.Configure(_settings.Overlay, updated);
            _notice = "Tastenkürzel gespeichert.";
            Render();
        }
        catch (Exception exception) when (exception is IOException or UnauthorizedAccessException or ArgumentException)
        { ShowError("Tastenkürzel konnte nicht gespeichert werden.", exception); }
    }

    private void OnSettings(object? sender, EventArgs eventArgs)
    {
        try
        {
            using var dialog = _form.CreateSettingsDialog(_settings, _autostart.IsEnabled());
            if (dialog.ShowDialog(_form) != DialogResult.OK) return;
            var updated = dialog.Settings;
            updated.Validate();
            var map = updated.Overlay.Modifier == _settings.Overlay.Modifier ? _map : _map.WithModifier(updated.Overlay.Modifier);
            _store.SaveHotkeys(map, updated.Overlay.Modifier);
            _store.SaveSettings(updated);
            _settings = updated;
            _map = map;
            _hotkeys.SetMap(map);
            _overlay.Configure(updated.Overlay, map);
            _form.ShowMap(map);
            _form.ShowOverlaySettings(updated.Overlay);
            _autostart.SetEnabled(dialog.AutostartEnabled);
            _notice = "Einstellungen gespeichert.";
            Render();
        }
        catch (Exception exception) when (exception is IOException or UnauthorizedAccessException or ArgumentException or System.Security.SecurityException)
        { ShowError("Einstellungen konnten nicht vollständig gespeichert werden.", exception); }
    }

    private void ShowError(string message, Exception exception)
    {
        _notice = message + " " + exception.Message;
        _logger.Write(message, exception);
        Render();
        MessageBox.Show(_form, _notice, "AoE4-Cheats", MessageBoxButtons.OK, MessageBoxIcon.Error);
    }

    private void Render()
    {
        if (_form.IsDisposed) return;
        var game = _game.State;
        var runner = _runner.State;
        var hotkeys = _hotkeys.Status;
        var gameText = game.ForegroundGame is not null ? "Age of Empires IV erkannt"
            : game.IsRunning ? "Age of Empires IV im Hintergrund" : "Warte auf Age of Empires IV";
        var error = game.Warning ?? _modifiers.Error ?? _logger.LastError ?? hotkeys.Errors.FirstOrDefault();
        var detail = error ?? _notice ?? runner.LastMessage ?? "Bereit. Starte eine Partie mit aktivierten Cheats.";
        _form.ShowState(new MainViewState(gameText, hotkeys.RegisteredCount, runner.PendingCount, detail,
            error is not null || detail.StartsWith("Fehler:", StringComparison.Ordinal), game.ForegroundGame is not null));
        _tray.SetStatus($"AoE4-Cheats · {hotkeys.RegisteredCount}/17 Hotkeys");
    }

    private async void OnExit(object? sender, EventArgs eventArgs)
    {
        if (_disposing) return;
        await DisposeAsync();
        _tray.CloseApplication();
    }

    public async ValueTask DisposeAsync()
    {
        if (_disposing) return;
        _disposing = true;
        _game.StateChanged -= OnGameChanged;
        _hotkeys.Pressed -= OnHotkey;
        _hotkeys.StatusChanged -= OnHotkeyStatus;
        _runner.StateChanged -= OnRunnerState;
        _runner.CheatSent -= OnCheatSent;
        _hotkeys.SetForeground(null);
        _overlay.SetForeground(null);
        _modifiers.SetForeground(null);
        await _runner.DisposeAsync();
        _hotkeys.Dispose();
        _overlay.Dispose();
        _modifiers.Dispose();
        _game.Dispose();
        _logger.Write("App beendet.");
    }
}
