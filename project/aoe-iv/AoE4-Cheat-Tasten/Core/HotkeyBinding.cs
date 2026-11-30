using System.Text.Json.Serialization;

namespace AoE4CheatTasten.Core;

[Flags]
public enum HotkeyModifiers { None = 0, Alt = 1, Control = 2, Shift = 4 }

// Die Werte entsprechen den virtuellen Windows-Tastencodes, ohne Windows-Abhängigkeit.
public enum HotkeyKey
{
    Space = 0x20, PageUp = 0x21, PageDown = 0x22, End = 0x23, Home = 0x24,
    Left = 0x25, Up = 0x26, Right = 0x27, Down = 0x28, Insert = 0x2D, Delete = 0x2E,
    D0 = 0x30, D1, D2, D3, D4, D5, D6, D7, D8, D9,
    A = 0x41, B, C, D, E, F, G, H, I, J, K, L, M, N, O, P, Q, R, S, T, U, V, W, X, Y, Z,
    NumPad0 = 0x60, NumPad1, NumPad2, NumPad3, NumPad4, NumPad5, NumPad6, NumPad7, NumPad8, NumPad9,
    Multiply = 0x6A, Add = 0x6B, Subtract = 0x6D, Decimal = 0x6E, Divide = 0x6F,
    F1 = 0x70, F2, F3, F4, F5, F6, F7, F8, F9, F10, F11, F12, F13, F14, F15, F16, F17, F18, F19, F20, F21, F22, F23, F24
}

public sealed record HotkeyBinding(string CheatId, HotkeyKey Key, HotkeyModifiers Modifiers = HotkeyModifiers.None)
{
    [JsonIgnore]
    public string DisplayName
    {
        get
        {
            var parts = new List<string>();
            if (Modifiers.HasFlag(HotkeyModifiers.Control)) parts.Add("Strg");
            if (Modifiers.HasFlag(HotkeyModifiers.Alt)) parts.Add("Alt");
            if (Modifiers.HasFlag(HotkeyModifiers.Shift)) parts.Add("Shift");
            parts.Add(Key switch
            {
                >= HotkeyKey.NumPad0 and <= HotkeyKey.NumPad9 => $"Numpad {(int)Key - (int)HotkeyKey.NumPad0}",
                >= HotkeyKey.D0 and <= HotkeyKey.D9 => ((int)Key - (int)HotkeyKey.D0).ToString(),
                HotkeyKey.Space => "Leertaste", HotkeyKey.PageUp => "Bild ↑", HotkeyKey.PageDown => "Bild ↓",
                HotkeyKey.End => "Ende", HotkeyKey.Home => "Pos1", HotkeyKey.Insert => "Einfg", HotkeyKey.Delete => "Entf",
                HotkeyKey.Left => "←", HotkeyKey.Right => "→", HotkeyKey.Up => "↑", HotkeyKey.Down => "↓",
                HotkeyKey.Multiply => "Numpad ×", HotkeyKey.Add => "Numpad +", HotkeyKey.Subtract => "Numpad −",
                HotkeyKey.Decimal => "Numpad ,", HotkeyKey.Divide => "Numpad /", _ => Key.ToString()
            });
            return string.Join("+", parts);
        }
    }

    public void Validate()
    {
        if (!Enum.IsDefined(Key) || Key == HotkeyKey.F12)
            throw new ArgumentException("Diese Taste wird nicht unterstützt. F12 ist für Windows-Debugger reserviert.");
        if ((Modifiers & ~(HotkeyModifiers.Control | HotkeyModifiers.Alt | HotkeyModifiers.Shift)) != 0)
            throw new ArgumentException("Ungültige Zusatztasten.");
        if (Key == HotkeyKey.F4 && Modifiers.HasFlag(HotkeyModifiers.Alt))
            throw new ArgumentException("Alt+F4 ist für das Schließen von Fenstern reserviert.");
    }
}
