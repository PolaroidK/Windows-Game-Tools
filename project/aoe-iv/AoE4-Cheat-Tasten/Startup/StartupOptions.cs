namespace AoE4CheatTasten.Startup;

public sealed record StartupOptions(bool ShowWindow)
{
    // Automatische und wiederholte Starts dürfen kein Fenster in den Vordergrund holen.
    public static StartupOptions Parse(string[] args) => new(
        args.Contains("--show", StringComparer.OrdinalIgnoreCase)
        && !args.Contains("--minimized", StringComparer.OrdinalIgnoreCase));
}
