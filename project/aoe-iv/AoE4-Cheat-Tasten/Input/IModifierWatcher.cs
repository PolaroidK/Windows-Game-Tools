using AoE4CheatTasten.Core;
using AoE4CheatTasten.Game;

namespace AoE4CheatTasten.Input;

public sealed record HeldModifiers(HotkeyModifiers Modifiers, bool HasWindowsKey);

public interface IModifierWatcher : IDisposable
{
    event EventHandler<HeldModifiers>? Changed;
    HeldModifiers State { get; }
    string? Error { get; }
    void SetForeground(GameSession? session);
}
