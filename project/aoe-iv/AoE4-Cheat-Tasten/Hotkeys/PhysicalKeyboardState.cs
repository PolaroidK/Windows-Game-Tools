using AoE4CheatTasten.Core;
using AoE4CheatTasten.Input;

namespace AoE4CheatTasten.Hotkeys;

internal sealed class PhysicalKeyboardState
{
    private readonly PhysicalModifierState _state = new();
    internal HotkeyModifiers Modifiers => _state.Modifiers;
    internal bool HasWindowsKey => _state.HasWindowsKey;
    internal static bool IsModifier(uint key) => PhysicalModifierState.IsModifier(key);

    internal void Seed()
    {
        int[] modifiers = [0xA0, 0xA1, 0xA2, 0xA3, 0xA4, 0xA5, 0x5B, 0x5C];
        _state.Reset(modifiers.Where(key => (NativeMethods.GetAsyncKeyState(key) & 0x8000) != 0));
    }

    internal bool UpdateModifier(NativeMethods.LowLevelKey data) => _state.Update(data.VirtualKey, data.Scan,
        (data.Flags & NativeMethods.HookExtended) != 0, (data.Flags & NativeMethods.HookKeyUp) != 0);

    internal static HotkeyKey? GetKey(uint virtualKey, uint scan, bool extended)
    {
        // Physische Ziffernblock-Tasten bleiben auch mit Num-Lock aus und Shift dieselben.
        var number = extended ? -1 : scan switch
        {
            0x52 => 0, 0x4F => 1, 0x50 => 2, 0x51 => 3, 0x4B => 4,
            0x4C => 5, 0x4D => 6, 0x47 => 7, 0x48 => 8, 0x49 => 9, _ => -1
        };
        if (number >= 0) return (HotkeyKey)((int)HotkeyKey.NumPad0 + number);
        if (!extended && scan == 0x53) return HotkeyKey.Decimal;
        var key = (HotkeyKey)virtualKey;
        return Enum.IsDefined(key) ? key : null;
    }
}
