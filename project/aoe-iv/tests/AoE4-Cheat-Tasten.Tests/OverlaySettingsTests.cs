using AoE4CheatTasten.Core;

namespace AoE4CheatTasten.Tests;

[Trait(Kategorie.Name, Kategorie.Overlay)]
public sealed class OverlaySettingsTests
{
    [Fact]
    public void DefaultsUseControlAnd250Milliseconds()
    {
        var settings = new OverlaySettings();
        settings.Validate();
        Assert.Equal(HotkeyModifiers.Control, settings.Modifier);
        Assert.Equal(250, settings.HoldDelayMs);
        Assert.Equal(OverlayCorner.TopRight, settings.Position);
        Assert.Equal(100, settings.SizePercent);
        Assert.Equal(88, settings.OpacityPercent);
        Assert.Equal(11, settings.FontSizePoints);
        Assert.Equal(1500, OverlaySettings.HighlightDurationMs);
    }

    [Theory]
    [InlineData("delay", -1)]
    [InlineData("delay", 3001)]
    [InlineData("size", 49)]
    [InlineData("size", 201)]
    [InlineData("opacity", 19)]
    [InlineData("opacity", 101)]
    [InlineData("font", 7)]
    [InlineData("font", 25)]
    public void OutOfRangeValuesAreRejected(string field, int value)
    {
        var defaults = new OverlaySettings();
        var invalid = field switch
        {
            "delay" => defaults with { HoldDelayMs = value }, "size" => defaults with { SizePercent = value },
            "opacity" => defaults with { OpacityPercent = value }, _ => defaults with { FontSizePoints = value }
        };
        Assert.Throws<ArgumentException>(invalid.Validate);
    }

    [Fact]
    public void InvalidEnumsAndNonFiniteFontSizesAreRejected()
    {
        Assert.Throws<ArgumentException>(() => new OverlaySettings { Position = (OverlayCorner)99 }.Validate());
        Assert.Throws<ArgumentException>(() => new OverlaySettings { Modifier = HotkeyModifiers.Shift }.Validate());
        Assert.Throws<ArgumentException>(() => new OverlaySettings { FontSizePoints = float.NaN }.Validate());
        Assert.Throws<ArgumentException>(() => new OverlaySettings { FontSizePoints = float.PositiveInfinity }.Validate());
        Assert.Throws<ArgumentException>(() => new AppSettings { Overlay = null! }.Validate());
    }

    [Fact]
    public void BoundaryValuesAndAltAreValid()
    {
        new OverlaySettings { HoldDelayMs = 0, SizePercent = 50, OpacityPercent = 20, FontSizePoints = 8 }.Validate();
        new OverlaySettings { HoldDelayMs = 3000, SizePercent = 200, OpacityPercent = 100, FontSizePoints = 24, Modifier = HotkeyModifiers.Alt }.Validate();
    }
}
