using System.Text;
using AoE4CheatTasten.Core;

namespace AoE4CheatTasten.Logging;

public sealed class FileLogger(string path) : IAppLogger
{
    private readonly object _gate = new();
    public string Path { get; } = System.IO.Path.GetFullPath(path);
    public string? LastError { get; private set; }

    public void Write(string message, Exception? exception = null) =>
        Append($"{message}{(exception is null ? "" : $" | {exception}")}");

    public void CheatCompleted(CheatDefinition cheat, TimeSpan duration, string? error) =>
        Append($"Cheat=\"{cheat.Text}\" | Dauer={duration.TotalMilliseconds:F1} ms | {(error is null ? "OK" : $"Fehler={error}")}");

    private void Append(string message)
    {
        lock (_gate)
        {
            try
            {
                if (File.Exists(Path) && new FileInfo(Path).Length > 2 * 1024 * 1024)
                    File.Move(Path, Path + ".1", overwrite: true);
                File.AppendAllText(Path, $"{DateTimeOffset.Now:yyyy-MM-dd HH:mm:ss.fff zzz} | {message}{Environment.NewLine}", Encoding.UTF8);
                LastError = null;
            }
            catch (Exception exception) when (exception is IOException or UnauthorizedAccessException)
            {
                LastError = $"Log-Datei kann nicht geschrieben werden: {exception.Message}";
            }
        }
    }
}
