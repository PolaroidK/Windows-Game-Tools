using System.Runtime.InteropServices;
using AoE4CheatTasten.Core;
using AoE4CheatTasten.Hotkeys;
using AoE4CheatTasten.Input;

namespace AoE4CheatTasten.UI;

public sealed class HotkeyCaptureControl : Button
{
    private readonly PhysicalKeyboardState _keyboard = new();
    private readonly NativeMethods.KeyboardProc _callback;
    private nint _hook;

    public HotkeyCaptureControl()
    {
        _callback = CaptureKey;
        Text = "Hier klicken und Tastenkürzel drücken";
        AccessibleName = "Neues Tastenkürzel aufnehmen";
        Height = 55;
    }

    public event EventHandler<(HotkeyKey Key, HotkeyModifiers Modifiers)>? Captured;
    public event EventHandler<string>? CaptureError;

    protected override void OnEnter(EventArgs eventArgs)
    {
        base.OnEnter(eventArgs);
        _keyboard.Seed();
        _hook = NativeMethods.SetWindowsHookEx(13, _callback, NativeMethods.GetModuleHandle(null), 0);
        if (_hook == 0) CaptureError?.Invoke(this, "Tastenerfassung konnte nicht gestartet werden.");
    }

    protected override void OnLeave(EventArgs eventArgs)
    {
        StopCapture();
        base.OnLeave(eventArgs);
    }

    private nint CaptureKey(int code, nint wParam, nint lParam)
    {
        if (code < 0 || !ContainsFocus || NativeMethods.GetForegroundWindow() != FindForm()?.Handle)
            return NativeMethods.CallNextHookEx(_hook, code, wParam, lParam);
        var data = Marshal.PtrToStructure<NativeMethods.LowLevelKey>(lParam);
        if (data.ExtraInfo == NativeMethods.InputTag || data.VirtualKey is (uint)Keys.Escape or (uint)Keys.Tab or (uint)Keys.Return)
            return NativeMethods.CallNextHookEx(_hook, code, wParam, lParam);
        if (_keyboard.UpdateModifier(data)) return 1;
        if ((data.Flags & NativeMethods.HookKeyUp) != 0) return 1;
        var key = PhysicalKeyboardState.GetKey(data.VirtualKey, data.Scan, (data.Flags & NativeMethods.HookExtended) != 0);
        var modifiers = _keyboard.Modifiers;
        var windows = _keyboard.HasWindowsKey;
        BeginInvoke(() =>
        {
            if (windows || key is null) CaptureError?.Invoke(this, "Bitte eine Buchstaben-, Zahlen-, Funktions- oder Ziffernblocktaste ohne Windows-Taste wählen.");
            else Captured?.Invoke(this, (key.Value, modifiers));
        });
        return 1;
    }

    private void StopCapture()
    {
        if (_hook != 0) NativeMethods.UnhookWindowsHookEx(_hook);
        _hook = 0;
    }

    protected override void Dispose(bool disposing)
    {
        if (disposing) StopCapture();
        base.Dispose(disposing);
        GC.KeepAlive(_callback);
    }
}
