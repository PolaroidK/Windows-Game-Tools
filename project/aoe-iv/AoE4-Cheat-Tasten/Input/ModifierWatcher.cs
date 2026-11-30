using System.ComponentModel;
using System.Runtime.InteropServices;
using AoE4CheatTasten.Core;
using AoE4CheatTasten.Game;
using AoE4CheatTasten.Hotkeys;

namespace AoE4CheatTasten.Input;

// Der Hook läuft ausschließlich im eigenen Prozess und verändert keine Ereignisse.
public sealed class ModifierWatcher : IModifierWatcher
{
    private readonly IAppLogger _logger;
    private readonly PhysicalKeyboardState _keyboard = new();
    private readonly NativeMethods.KeyboardProc _callback;
    private readonly MessageWindow _window;
    private GameSession? _target;
    private nint _hook;
    private int _generation;

    public ModifierWatcher(IAppLogger logger)
    {
        _logger = logger;
        _callback = OnKeyboard;
        _window = new MessageWindow(generation =>
        {
            if (generation == _generation) Changed?.Invoke(this, State);
        });
    }

    public event EventHandler<HeldModifiers>? Changed;
    public HeldModifiers State { get; private set; } = new(HotkeyModifiers.None, false);
    public string? Error { get; private set; }

    public void SetForeground(GameSession? session)
    {
        if (_target == session) return;
        Stop();
        Error = null;
        if (session is null) return;
        _target = session;
        _keyboard.Seed();
        _hook = NativeMethods.SetWindowsHookEx(13, _callback, NativeMethods.GetModuleHandle(null), 0);
        if (_hook == 0)
        {
            var exception = new Win32Exception(Marshal.GetLastWin32Error());
            Error = "Modifier-Erfassung nicht verfügbar: " + exception.Message;
            _logger.Write(Error, exception);
            _target = null;
            return;
        }
        UpdateState();
    }

    private nint OnKeyboard(int code, nint wParam, nint lParam)
    {
        if (code < 0 || _target is not { } target || NativeMethods.GetForegroundWindow() != target.WindowHandle)
            return NativeMethods.CallNextHookEx(_hook, code, wParam, lParam);
        var data = Marshal.PtrToStructure<NativeMethods.LowLevelKey>(lParam);
        // Synthetische Key-Ups der App beenden kein physisches Halten von Strg/Shift/Alt.
        if (data.ExtraInfo != NativeMethods.InputTag && _keyboard.UpdateModifier(data)) UpdateState();
        return NativeMethods.CallNextHookEx(_hook, code, wParam, lParam);
    }

    private void UpdateState()
    {
        var next = new HeldModifiers(_keyboard.Modifiers, _keyboard.HasWindowsKey);
        if (next == State) return;
        State = next;
        NativeMethods.PostMessage(_window.Handle, NativeMethods.WmModifiersChanged, _generation, 0);
    }

    private void Stop()
    {
        _generation++;
        if (_hook != 0) NativeMethods.UnhookWindowsHookEx(_hook);
        _hook = 0;
        _target = null;
        State = new HeldModifiers(HotkeyModifiers.None, false);
        Changed?.Invoke(this, State);
    }

    public void Dispose()
    {
        Stop();
        _window.DestroyHandle();
        GC.KeepAlive(_callback);
    }

    private sealed class MessageWindow : NativeWindow
    {
        private readonly Action<int> _changed;
        internal MessageWindow(Action<int> changed)
        {
            _changed = changed;
            CreateHandle(new CreateParams { Caption = "AoE4-ModifierWatcher", Parent = new nint(-3) });
        }
        protected override void WndProc(ref Message message)
        {
            if (message.Msg == NativeMethods.WmModifiersChanged) _changed((int)message.WParam);
            base.WndProc(ref message);
        }
    }
}
