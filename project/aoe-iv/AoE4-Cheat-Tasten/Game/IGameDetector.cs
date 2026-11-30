namespace AoE4CheatTasten.Game;

public sealed record GameSession(nint WindowHandle, int ProcessId, string ProcessName, bool? IsElevated);
public sealed record GameState(bool IsRunning, GameSession? ForegroundGame, bool IsAppElevated, string? Warning = null);

public interface IGameDetector : IDisposable
{
    event EventHandler<GameState>? StateChanged;
    GameState State { get; }
    bool IsForeground(GameSession session);
    void Start();
}
