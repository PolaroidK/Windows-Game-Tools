using AoE4CheatTasten.Startup;

namespace AoE4CheatTasten.Tests;

[Trait(Kategorie.Name, Kategorie.Start)]
public sealed class StartupOptionsTests
{
    [Fact]
    public void DefaultLaunchStaysInTray() => Assert.False(StartupOptions.Parse([]).ShowWindow);

    [Fact]
    public void ExplicitOpenShowsWindow() => Assert.True(StartupOptions.Parse(["--SHOW"]).ShowWindow);

    [Fact]
    public void BackgroundLaunchNeverActivatesWindow() =>
        Assert.False(StartupOptions.Parse(["--show", "--MINIMIZED"]).ShowWindow);
}
