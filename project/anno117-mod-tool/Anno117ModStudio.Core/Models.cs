namespace Anno117ModStudio.Core;

public record NewModOptions(string Name, string Id, string Creator, string Version,
    string Category, string Difficulty, string Description, bool RequiresNewGame,
    bool SafeToRemove, bool Multiplayer, bool Campaign);

public record ValidationIssue(string File, string Message, bool IsError = true)
{
    public string Severity => IsError ? "Fehler" : "Hinweis";
}

public record ModRecord(string Name, string Id, string Version, string Creator,
    string Folder, string Activation, string Health, string Notes);

public record DeploymentResult(string Target, string? Backup);
