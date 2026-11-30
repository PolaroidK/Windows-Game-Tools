using System.Diagnostics;
using AoE4CheatTasten.Core;
using AoE4CheatTasten.Game;
using AoE4CheatTasten.Input;

namespace AoE4CheatTasten.UI;

public sealed class OverlayController : IDisposable
{
    private readonly OverlayForm _form;
    private readonly IModifierWatcher _modifiers;
    private readonly IGameDetector _game;
    private readonly IAppLogger _logger;
    private readonly OverlayState _state;
    private readonly Stopwatch _clock = Stopwatch.StartNew();
    private readonly System.Windows.Forms.Timer _timer = new() { Interval = 16 };
    private OverlaySettings _settings;
    private HotkeyMap _map;
    private GameSession? _target;
    private bool _failed;

    public OverlayController(OverlayForm form, IModifierWatcher modifiers, IGameDetector game, IAppLogger logger,
        OverlaySettings settings, HotkeyMap map)
    {
        (_form, _modifiers, _game, _logger, _settings, _map) = (form, modifiers, game, logger, settings, map);
        _state = new OverlayState(settings);
        _modifiers.Changed += OnModifiersChanged;
        _timer.Tick += (_, _) => Refresh();
    }

    public void SetForeground(GameSession? session)
    {
        if (_target == session) return;
        _target = session;
        _failed = false;
        _state.Reset();
        _form.Hide();
        if (session is null) _timer.Stop();
        else
        {
            OnModifiersChanged(this, _modifiers.State);
            _timer.Start();
        }
    }

    public void Configure(OverlaySettings settings, HotkeyMap map)
    {
        _settings = settings;
        _map = map;
        _state.Configure(settings);
        _failed = false;
        OnModifiersChanged(this, _modifiers.State);
    }

    public void CheatSent(CheatDefinition cheat)
    {
        if (_target is not { } target || !_game.IsForeground(target)) return;
        _state.CheatSent(cheat, _clock.Elapsed);
        Refresh();
    }

    private void OnModifiersChanged(object? sender, HeldModifiers held)
    {
        _state.UpdateModifiers(held.Modifiers, held.HasWindowsKey, _clock.Elapsed);
        Refresh();
    }

    private void Refresh()
    {
        if (_failed || _target is not { } target || !_game.IsForeground(target))
        { _form.Hide(); return; }
        try { _form.UpdateOverlay(target, _settings, _map, _state.GetDisplay(_clock.Elapsed)); }
        catch (Exception exception) when (exception is System.ComponentModel.Win32Exception or ArgumentException or InvalidOperationException)
        {
            _form.Hide();
            _failed = true;
            _logger.Write("Overlay konnte nicht angezeigt werden.", exception);
        }
    }

    public void Dispose()
    {
        _modifiers.Changed -= OnModifiersChanged;
        _timer.Dispose();
        _form.Dispose();
    }
}
