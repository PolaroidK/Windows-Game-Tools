using AoE4CheatTasten.Core;
using AoE4CheatTasten.Game;

namespace AoE4CheatTasten.Hotkeys;

public sealed record HotkeyPressed(HotkeyBinding Binding, GameSession Target);
public sealed record HotkeyStatus(int RegisteredCount, IReadOnlyList<string> Errors);

public interface IHotkeyService : IDisposable
{
    event EventHandler<HotkeyPressed>? Pressed;
    event EventHandler<HotkeyStatus>? StatusChanged;
    HotkeyStatus Status { get; }
    void SetMap(HotkeyMap map);
    void SetForeground(GameSession? session);
    void SetInputInProgress(bool value);
    string? CheckAvailability(HotkeyBinding binding);
}
