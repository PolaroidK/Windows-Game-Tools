namespace AoE4CheatTasten.Core;

public sealed record AppSettings
{
    public int Version { get; init; } = 1;
    public int ChatOpenDelayMs { get; init; } = 50;
    public int CharacterDelayMs { get; init; } = 10;
    public int KeyHoldDelayMs { get; init; } = 8;
    public int AfterSubmitDelayMs { get; init; } = 35;
    public OverlaySettings Overlay { get; init; } = new();

    public void Validate()
    {
        if (Version != 1) throw new ArgumentException("Unbekannte Version der Einstellungsdatei.");
        if (Overlay is null) throw new ArgumentException("Die Overlay-Einstellungen fehlen.");
        Overlay.Validate();
        var delays = new[] { ChatOpenDelayMs, CharacterDelayMs, KeyHoldDelayMs, AfterSubmitDelayMs };
        if (delays.Any(value => value is < 0 or > 2000))
            throw new ArgumentException("Pausen müssen zwischen 0 und 2.000 ms liegen.");
    }
}
