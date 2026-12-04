using AoE4CheatTasten.Core;

namespace AoE4CheatTasten.Tests;

[Trait(Kategorie.Name, Kategorie.Einstellungen)]
public sealed class AppSettingsTests
{
    [Fact]
    public void DefaultsUseTheConfiguredTypingPauses()
    {
        var settings = new AppSettings();
        settings.Validate();
        Assert.Equal(1, settings.Version);
        Assert.Equal(50, settings.ChatOpenDelayMs);
        Assert.Equal(10, settings.CharacterDelayMs);
    }

    [Theory]
    [InlineData(-1)]
    [InlineData(2001)]
    public void EveryPauseIsValidated(int invalid)
    {
        var settings = new AppSettings();
        Assert.Throws<ArgumentException>(() => (settings with { ChatOpenDelayMs = invalid }).Validate());
        Assert.Throws<ArgumentException>(() => (settings with { CharacterDelayMs = invalid }).Validate());
        Assert.Throws<ArgumentException>(() => (settings with { KeyHoldDelayMs = invalid }).Validate());
        Assert.Throws<ArgumentException>(() => (settings with { AfterSubmitDelayMs = invalid }).Validate());
    }

    [Fact]
    public void UnknownSettingsVersionIsRejected() =>
        Assert.Throws<ArgumentException>(() => new AppSettings { Version = 99 }.Validate());
}
