using AoE4CheatTasten.Core;
using AoE4CheatTasten.Game;
using AoE4CheatTasten.Input;

namespace AoE4CheatTasten.Tests;

internal sealed class FakeGame : IGameDetector
{
    internal static GameSession Target { get; } = new(123, 42, "RelicCardinal", false);
    public GameState State { get; private set; } = new(true, Target, false);
    public event EventHandler<GameState>? StateChanged;
    public bool IsForeground(GameSession session) => State.ForegroundGame == session;
    public void LoseFocus()
    {
        State = State with { ForegroundGame = null };
        StateChanged?.Invoke(this, State);
    }
    public void Start() { }
    public void Dispose() { }
}

internal sealed class FakeLogger : IAppLogger
{
    internal List<(CheatDefinition Cheat, TimeSpan Duration, string? Error)> Results { get; } = [];
    public void Write(string message, Exception? exception = null) { }
    public void CheatCompleted(CheatDefinition cheat, TimeSpan duration, string? error) => Results.Add((cheat, duration, error));
}

internal sealed class FakeInput : IInputSender
{
    internal List<string> Calls { get; } = [];
    internal Func<string, CancellationToken, Task>? OnCall { get; set; }
    internal int ActiveSessions { get; private set; }
    internal int MaximumSessions { get; private set; }
    internal AppSettings? ReceivedSettings { get; private set; }

    public async Task<IInputSession> BeginAsync(CheatDefinition cheat, AppSettings settings, GameSession target, CancellationToken cancellationToken)
    {
        ReceivedSettings = settings;
        await RecordAsync(cheat.Id + ":begin", cancellationToken);
        ActiveSessions++;
        MaximumSessions = Math.Max(MaximumSessions, ActiveSessions);
        return new Session(this, cheat.Id);
    }

    private async Task RecordAsync(string call, CancellationToken token)
    {
        token.ThrowIfCancellationRequested();
        Calls.Add(call);
        if (OnCall is not null) await OnCall(call, token);
    }

    private sealed class Session(FakeInput owner, string id) : IInputSession
    {
        public Task OpenChatAsync(CancellationToken cancellationToken) => owner.RecordAsync(id + ":open", cancellationToken);
        public Task TypeTextAsync(CancellationToken cancellationToken) => owner.RecordAsync(id + ":text", cancellationToken);
        public Task SubmitAsync(CancellationToken cancellationToken) => owner.RecordAsync(id + ":submit", cancellationToken);
        public ValueTask DisposeAsync()
        {
            owner.Calls.Add(id + ":restore");
            owner.ActiveSessions--;
            return ValueTask.CompletedTask;
        }
    }
}
