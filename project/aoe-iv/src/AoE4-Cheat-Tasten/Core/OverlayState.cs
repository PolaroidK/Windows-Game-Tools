namespace AoE4CheatTasten.Core;

public sealed record OverlayDisplay(bool IsVisible, bool SecondaryGroup, string? HighlightedCheatId);

// Reine Zeit- und Zustandslogik; die UI liefert monotone Zeitwerte statt Wanduhrzeit.
public sealed class OverlayState
{
    private OverlaySettings _settings;
    private TimeSpan? _heldSince;
    private bool _shift;
    private CheatDefinition? _lastSent;
    private TimeSpan _highlightUntil;

    public OverlayState(OverlaySettings settings)
    {
        settings.Validate();
        _settings = settings;
    }

    public void Configure(OverlaySettings settings)
    {
        settings.Validate();
        _settings = settings;
        Reset();
    }

    public void UpdateModifiers(HotkeyModifiers modifiers, bool windowsKey, TimeSpan now)
    {
        var held = modifiers.HasFlag(_settings.Modifier) && !windowsKey;
        if (held) _heldSince ??= now;
        else _heldSince = null;
        _shift = modifiers.HasFlag(HotkeyModifiers.Shift);
    }

    public void CheatSent(CheatDefinition cheat, TimeSpan now)
    {
        _lastSent = CheatCatalog.Get(cheat.Id);
        _highlightUntil = now + TimeSpan.FromMilliseconds(OverlaySettings.HighlightDurationMs);
    }

    public OverlayDisplay GetDisplay(TimeSpan now)
    {
        var highlight = _lastSent is not null && now < _highlightUntil;
        var heldLongEnough = _heldSince is { } start && now - start >= TimeSpan.FromMilliseconds(_settings.HoldDelayMs);
        var secondary = heldLongEnough ? _shift
            : highlight && CheatCatalog.Secondary.Any(cheat => cheat.Id == _lastSent!.Id);
        return new OverlayDisplay(heldLongEnough || highlight, secondary, highlight ? _lastSent!.Id : null);
    }

    public void Reset()
    {
        _heldSince = null;
        _shift = false;
        _lastSent = null;
        _highlightUntil = TimeSpan.Zero;
    }
}
