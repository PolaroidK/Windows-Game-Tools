namespace AoE4CheatTasten.UI;

public static class AppIcon
{
    private static readonly Lazy<Icon> Value = new(() =>
    {
        using var stream = typeof(AppIcon).Assembly.GetManifestResourceStream("AoE4Cheats.App.ico")
            ?? throw new InvalidOperationException("Das Programmicon fehlt.");
        using var icon = new Icon(stream, new Size(256, 256));
        return (Icon)icon.Clone();
    });

    public static Icon Instance => Value.Value;
}
