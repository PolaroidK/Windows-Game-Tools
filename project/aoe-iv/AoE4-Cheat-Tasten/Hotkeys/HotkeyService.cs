using System.ComponentModel;
using System.Runtime.InteropServices;
using AoE4CheatTasten.Core;
using AoE4CheatTasten.Game;
using AoE4CheatTasten.Input;

namespace AoE4CheatTasten.Hotkeys;

public sealed class HotkeyService : IHotkeyService
{
    private readonly MessageWindow _window;
    private readonly NativeMethods.KeyboardProc _callback;
    private readonly IAppLogger _logger;
    private readonly IModifierWatcher _modifiers;
    private readonly Dictionary<int, HotkeyBinding> _active = [];
    private readonly HashSet<int> _reserved = [];
    private readonly HashSet<(uint Scan, bool Extended)> _held = [];
    private HotkeyMap _map;
    private GameSession? _target;
    private nint _hook;
    private bool _inputInProgress;
    private int _generation, _nextId;

    public HotkeyService(HotkeyMap map, IModifierWatcher modifiers, IAppLogger logger)
    {
        _map = map;
        _logger = logger;
        _modifiers = modifiers;
        _callback = OnKeyboard;
        _window = new MessageWindow(Dispatch);
    }

    public event EventHandler<HotkeyPressed>? Pressed;
    public event EventHandler<HotkeyStatus>? StatusChanged;
    public HotkeyStatus Status { get; private set; } = new(0, Array.Empty<string>());

    public void SetMap(HotkeyMap map)
    {
        var target = _target;
        Deactivate();
        _map = map;
        SetForeground(target);
    }

    public void SetForeground(GameSession? session)
    {
        if (_target == session) return;
        Deactivate();
        if (session is null) return;
        _target = session;
        _hook = NativeMethods.SetWindowsHookEx(13, _callback, NativeMethods.GetModuleHandle(null), 0);
        if (_hook == 0)
        {
            var error = new Win32Exception(Marshal.GetLastWin32Error());
            _logger.Write("Tastaturerfassung konnte nicht gestartet werden.", error);
            _target = null;
            SetStatus(["Tastaturerfassung nicht verfügbar: " + error.Message]);
            return;
        }
        ReserveBindings();
    }

    public void SetInputInProgress(bool value)
    {
        if (_inputInProgress == value) return;
        _inputInProgress = value;
        if (value) ReleaseReservations();
        else if (_target is not null) ReserveBindings();
    }

    public string? CheckAvailability(HotkeyBinding binding)
    {
        try { binding.Validate(); }
        catch (ArgumentException exception) { return exception.Message; }
        if (_active.Values.Any(item => item.Key == binding.Key && item.Modifiers == binding.Modifiers)) return null;
        var id = NextId();
        if (!NativeMethods.RegisterHotKey(_window.Handle, id, (uint)binding.Modifiers | NativeMethods.ModNoRepeat, (uint)binding.Key))
            return $"{binding.DisplayName} ist durch Windows oder eine andere Anwendung belegt (Fehler {Marshal.GetLastWin32Error()}).";
        NativeMethods.UnregisterHotKey(_window.Handle, id);
        return null;
    }

    private void ReserveBindings()
    {
        ReleaseReservations();
        var existingIds = _active.ToDictionary(pair => pair.Value.CheatId, pair => pair.Key);
        _active.Clear();
        var errors = new List<string>();
        foreach (var binding in _map.Bindings)
        {
            // Bereits gepostete echte Hotkeys bleiben nach einer Eingabe zustellbar.
            var id = existingIds.TryGetValue(binding.CheatId, out var existing) ? existing : NextId();
            if (!NativeMethods.RegisterHotKey(_window.Handle, id, (uint)binding.Modifiers | NativeMethods.ModNoRepeat, (uint)binding.Key))
            {
                errors.Add($"{binding.DisplayName} belegt (Fehler {Marshal.GetLastWin32Error()})");
                continue;
            }
            _active.Add(id, binding);
            _reserved.Add(id);
        }
        // Während SendInput reserviert Windows keine der synthetisch benötigten Tasten.
        // Der Hook erfasst weiterhin echte Hotkeys und legt sie in die Warteschlange.
        if (_inputInProgress) ReleaseReservations();
        SetStatus(errors);
    }

    private nint OnKeyboard(int code, nint wParam, nint lParam)
    {
        if (code < 0 || _target is not { } target || NativeMethods.GetForegroundWindow() != target.WindowHandle)
            return NativeMethods.CallNextHookEx(_hook, code, wParam, lParam);
        var data = Marshal.PtrToStructure<NativeMethods.LowLevelKey>(lParam);
        if (data.ExtraInfo == NativeMethods.InputTag)
            return NativeMethods.CallNextHookEx(_hook, code, wParam, lParam);
        // Der nachgeschaltete ModifierWatcher führt den physischen Zustand fort.
        if (PhysicalKeyboardState.IsModifier(data.VirtualKey)) return NativeMethods.CallNextHookEx(_hook, code, wParam, lParam);
        var identity = (data.Scan, (data.Flags & NativeMethods.HookExtended) != 0);
        if ((data.Flags & NativeMethods.HookKeyUp) != 0)
        {
            if (_held.Remove(identity)) return 1;
            return NativeMethods.CallNextHookEx(_hook, code, wParam, lParam);
        }
        if (_held.Contains(identity)) return 1; // Kein Auto-Repeat.
        var key = PhysicalKeyboardState.GetKey(data.VirtualKey, data.Scan, identity.Item2);
        var held = _modifiers.State;
        if (held.HasWindowsKey || key is null) return NativeMethods.CallNextHookEx(_hook, code, wParam, lParam);
        foreach (var (id, binding) in _active)
        {
            if (binding.Key != key || binding.Modifiers != held.Modifiers) continue;
            _held.Add(identity);
            // Im Hook keine Dateizugriffe oder asynchrone Arbeit starten.
            NativeMethods.PostMessage(_window.Handle, NativeMethods.WmDispatchHotkey, id, _generation);
            return 1;
        }
        return NativeMethods.CallNextHookEx(_hook, code, wParam, lParam);
    }

    private void Dispatch(int message, int id, int generation)
    {
        if (message != NativeMethods.WmDispatchHotkey || generation != _generation) return;
        if (_target is not { } target || NativeMethods.GetForegroundWindow() != target.WindowHandle) return;
        NativeMethods.GetWindowThreadProcessId(target.WindowHandle, out var processId);
        if (processId != target.ProcessId || !_active.TryGetValue(id, out var binding)) return;
        Pressed?.Invoke(this, new HotkeyPressed(binding, target));
    }

    private void Deactivate()
    {
        _generation++;
        ReleaseReservations();
        if (_hook != 0) NativeMethods.UnhookWindowsHookEx(_hook);
        _hook = 0;
        _target = null;
        _active.Clear();
        _held.Clear();
        SetStatus([]);
    }

    private void ReleaseReservations()
    {
        foreach (var id in _reserved) NativeMethods.UnregisterHotKey(_window.Handle, id);
        _reserved.Clear();
    }

    private int NextId() { _nextId = _nextId % 0xB000 + 1; return _nextId; }

    private void SetStatus(IReadOnlyList<string> errors)
    {
        Status = new HotkeyStatus(_active.Count, errors);
        StatusChanged?.Invoke(this, Status);
        foreach (var error in errors) _logger.Write("Hotkey-Konflikt: " + error);
    }

    public void Dispose()
    {
        Deactivate();
        _window.DestroyHandle();
        GC.KeepAlive(_callback);
    }

    private sealed class MessageWindow : NativeWindow
    {
        private readonly Action<int, int, int> _dispatch;
        internal MessageWindow(Action<int, int, int> dispatch)
        {
            _dispatch = dispatch;
            CreateHandle(new CreateParams { Caption = "AoE4-Cheats-Hotkeys", Parent = new nint(-3) });
        }
        protected override void WndProc(ref Message message)
        {
            if (message.Msg is NativeMethods.WmDispatchHotkey or NativeMethods.WmHotkey)
                _dispatch(message.Msg, (int)message.WParam, (int)message.LParam);
            base.WndProc(ref message);
        }
    }
}
