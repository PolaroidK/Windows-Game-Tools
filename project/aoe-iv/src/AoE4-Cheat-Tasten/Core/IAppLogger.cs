namespace AoE4CheatTasten.Core;

public interface IAppLogger
{
    void Write(string message, Exception? exception = null);
    void CheatCompleted(CheatDefinition cheat, TimeSpan duration, string? error);
}
