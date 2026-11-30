using AoE4CheatTasten.Core;
using AoE4CheatTasten.Game;

namespace AoE4CheatTasten.Input;

public interface IInputSender
{
    Task<IInputSession> BeginAsync(CheatDefinition cheat, AppSettings settings, GameSession target, CancellationToken cancellationToken);
}

public interface IInputSession : IAsyncDisposable
{
    Task OpenChatAsync(CancellationToken cancellationToken);
    Task TypeTextAsync(CancellationToken cancellationToken);
    Task SubmitAsync(CancellationToken cancellationToken);
}
