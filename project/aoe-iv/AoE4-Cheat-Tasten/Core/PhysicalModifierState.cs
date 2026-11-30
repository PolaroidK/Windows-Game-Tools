namespace AoE4CheatTasten.Core;

// Verarbeitet Tastaturereignisse ohne WinForms oder native Aufrufe.
// Beide Seiten bleiben einzeln gespeichert, zählen aber als derselbe Modifier.
public sealed class PhysicalModifierState
{
    private readonly HashSet<int> _held = [];

    public HotkeyModifiers Modifiers =>
        (_held.Overlaps([0xA0, 0xA1]) ? HotkeyModifiers.Shift : 0)
        | (_held.Overlaps([0xA2, 0xA3]) ? HotkeyModifiers.Control : 0)
        | (_held.Overlaps([0xA4, 0xA5]) ? HotkeyModifiers.Alt : 0);
    public bool HasWindowsKey => _held.Overlaps([0x5B, 0x5C]);

    public static bool IsModifier(uint virtualKey) => virtualKey is 0x10 or 0x11 or 0x12 or >= 0xA0 and <= 0xA5 or 0x5B or 0x5C;

    public void Reset(IEnumerable<int> heldKeys)
    {
        _held.Clear();
        foreach (var key in heldKeys) Update((uint)key, 0, false, false);
    }

    public bool Update(uint virtualKey, uint scanCode, bool extended, bool keyUp)
    {
        if (!IsModifier(virtualKey)) return false;
        var scan = scanCode & 0xFF;
        extended |= (scanCode & 0xFF00) == 0xE000;
        var shift = virtualKey is 0x10 or 0xA0 or 0xA1;
        // Der Treiber kennzeichnet künstliche Shift-Wechsel am Ziffernblock
        // im Scancode mit SCANCODE_SIMULATED (0x0200). Rechtes Shift kann
        // dagegen auch bei einem echten Tastendruck das Extended-Flag tragen.
        if (shift && ((scanCode & 0x0200) != 0 || (scan == 0x2A && extended))) return true;

        var key = virtualKey switch
        {
            0x10 => scan == 0x36 ? 0xA1 : 0xA0,
            0x11 => extended ? 0xA3 : 0xA2,
            0x12 => extended ? 0xA5 : 0xA4,
            _ => (int)virtualKey
        };
        if (keyUp) _held.Remove(key);
        else _held.Add(key);
        return true;
    }
}
