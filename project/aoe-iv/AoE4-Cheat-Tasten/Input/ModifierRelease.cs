using AoE4CheatTasten.Core;

namespace AoE4CheatTasten.Input;

public sealed class ModifierRelease(IModifierWatcher watcher)
{
    public void Release()
    {
        var layout = NativeMethods.GetKeyboardLayout(0);
        // Auch physisch noch gehaltenes Strg/Shift lösen. Der Zustand wird danach
        // nicht wiederhergestellt; nur der Watcher merkt sich das physische Halten.
        int[] modifiers = [0xA0, 0xA1, 0xA2, 0xA3, 0xA4, 0xA5, 0x5B, 0x5C];
        var held = watcher.State;
        var release = modifiers.Where(key => (NativeMethods.GetAsyncKeyState(key) & 0x8000) != 0 || key switch
            {
                0xA0 or 0xA1 => held.Modifiers.HasFlag(HotkeyModifiers.Shift),
                0xA2 or 0xA3 => held.Modifiers.HasFlag(HotkeyModifiers.Control),
                0xA4 or 0xA5 => held.Modifiers.HasFlag(HotkeyModifiers.Alt),
                _ => held.HasWindowsKey
            })
            .Select(key => KeyboardInput.CreateKey(key, true, layout)).ToArray();
        KeyboardInput.Send(release);
    }
}
