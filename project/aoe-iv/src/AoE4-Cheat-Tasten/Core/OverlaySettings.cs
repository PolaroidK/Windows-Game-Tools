namespace AoE4CheatTasten.Core;

public enum OverlayCorner { TopLeft, TopRight, BottomLeft, BottomRight }

public sealed record OverlaySettings
{
    public const int HighlightDurationMs = 1500;
    public int HoldDelayMs { get; init; } = 250;
    public OverlayCorner Position { get; init; } = OverlayCorner.TopRight;
    public int SizePercent { get; init; } = 100;
    public int OpacityPercent { get; init; } = 88;
    public float FontSizePoints { get; init; } = 11;
    public HotkeyModifiers Modifier { get; init; } = HotkeyModifiers.Control;

    public void Validate()
    {
        ValidateModifier(Modifier);
        if (!Enum.IsDefined(Position)) throw new ArgumentException("Ungültige Overlay-Position.");
        if (HoldDelayMs is < 0 or > 3000) throw new ArgumentException("Die Overlay-Haltezeit muss zwischen 0 und 3.000 ms liegen.");
        if (SizePercent is < 50 or > 200) throw new ArgumentException("Die Overlay-Größe muss zwischen 50 und 200 % liegen.");
        if (OpacityPercent is < 20 or > 100) throw new ArgumentException("Die Overlay-Deckkraft muss zwischen 20 und 100 % liegen.");
        if (!float.IsFinite(FontSizePoints) || FontSizePoints is < 8 or > 24)
            throw new ArgumentException("Die Overlay-Schriftgröße muss zwischen 8 und 24 pt liegen.");
    }

    public static void ValidateModifier(HotkeyModifiers modifier)
    {
        if (modifier is not HotkeyModifiers.Control and not HotkeyModifiers.Alt)
            throw new ArgumentException("Für Overlay und Hotkeys bitte Strg oder Alt wählen.");
    }
}
