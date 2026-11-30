using AoE4CheatTasten.Core;
using AoE4CheatTasten.Game;

namespace AoE4CheatTasten.Input;

public sealed class ScancodeInputSender(IGameDetector game, ModifierRelease modifiers) : IInputSender
{
    public Task<IInputSession> BeginAsync(CheatDefinition cheat, AppSettings settings, GameSession target, CancellationToken cancellationToken)
    {
        var keyboard = new KeyboardInput(game, target, settings, modifiers);
        keyboard.Guard(cancellationToken);
        return Task.FromResult<IInputSession>(new Session(keyboard, cheat.Text));
    }

    private sealed class Session(KeyboardInput keyboard, string text) : IInputSession
    {
        public Task OpenChatAsync(CancellationToken cancellationToken) => keyboard.EnterAsync(cancellationToken);
        public Task TypeTextAsync(CancellationToken cancellationToken) => keyboard.TypeAsync(text, cancellationToken);
        public Task SubmitAsync(CancellationToken cancellationToken) => keyboard.EnterAsync(cancellationToken);
        public ValueTask DisposeAsync() => ValueTask.CompletedTask;
    }
}
