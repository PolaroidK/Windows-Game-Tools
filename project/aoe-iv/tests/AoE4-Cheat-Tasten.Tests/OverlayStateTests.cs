using AoE4CheatTasten.Core;

namespace AoE4CheatTasten.Tests;

[Trait(Kategorie.Name, Kategorie.Overlay)]
public sealed class OverlayStateTests
{
    private static TimeSpan At(int milliseconds) => TimeSpan.FromMilliseconds(milliseconds);
    private static OverlayState Create(int holdDelay = 250) => new(new OverlaySettings { HoldDelayMs = holdDelay });

    [Fact]
    public void HoldingControlShowsOnlyAfterTheConfiguredDelay()
    {
        var state = Create();
        Assert.False(state.GetDisplay(At(0)).IsVisible);
        state.UpdateModifiers(HotkeyModifiers.Control, false, At(100));
        Assert.False(state.GetDisplay(At(349)).IsVisible);
        Assert.True(state.GetDisplay(At(350)).IsVisible);
        Assert.False(state.GetDisplay(At(350)).SecondaryGroup);
    }

    [Fact]
    public void ShortPressNeverFlashesAndReleaseHidesImmediately()
    {
        var state = Create();
        state.UpdateModifiers(HotkeyModifiers.Control, false, At(0));
        state.UpdateModifiers(HotkeyModifiers.None, false, At(100));
        Assert.False(state.GetDisplay(At(1000)).IsVisible);
        state.UpdateModifiers(HotkeyModifiers.Control, false, At(1100));
        Assert.True(state.GetDisplay(At(1350)).IsVisible);
        state.UpdateModifiers(HotkeyModifiers.None, false, At(1351));
        Assert.False(state.GetDisplay(At(1351)).IsVisible);
    }

    [Fact]
    public void ShiftSwitchesGroupsWithoutRestartingTheHoldDelay()
    {
        var state = Create();
        state.UpdateModifiers(HotkeyModifiers.Control, false, At(0));
        state.UpdateModifiers(HotkeyModifiers.Control | HotkeyModifiers.Shift, false, At(260));
        Assert.True(state.GetDisplay(At(260)).IsVisible);
        Assert.True(state.GetDisplay(At(260)).SecondaryGroup);
        state.UpdateModifiers(HotkeyModifiers.Control, false, At(261));
        Assert.False(state.GetDisplay(At(261)).SecondaryGroup);
        Assert.True(state.GetDisplay(At(261)).IsVisible);
    }

    [Fact]
    public void RepeatedModifierEventsDoNotPostponeShowing()
    {
        var state = Create();
        state.UpdateModifiers(HotkeyModifiers.Control, false, At(0));
        state.UpdateModifiers(HotkeyModifiers.Control, false, At(200));
        Assert.True(state.GetDisplay(At(250)).IsVisible);
    }

    [Fact]
    public void SentCheatRemainsHighlightedFor1500MillisecondsAfterRelease()
    {
        var state = Create();
        state.UpdateModifiers(HotkeyModifiers.Control, false, At(0));
        state.UpdateModifiers(HotkeyModifiers.None, false, At(100));
        state.CheatSent(CheatCatalog.Get("zeleport"), At(150));
        var display = state.GetDisplay(At(1649));
        Assert.True(display.IsVisible);
        Assert.False(display.SecondaryGroup);
        Assert.Equal("zeleport", display.HighlightedCheatId);
        Assert.False(state.GetDisplay(At(1650)).IsVisible);
        Assert.Null(state.GetDisplay(At(1650)).HighlightedCheatId);
    }

    [Fact]
    public void ReleasedSecondaryCheatShowsItsOwnGroup()
    {
        var state = Create();
        state.CheatSent(CheatCatalog.Get("it-is-known"), At(0));
        Assert.True(state.GetDisplay(At(0)).SecondaryGroup);
        Assert.Equal("it-is-known", state.GetDisplay(At(0)).HighlightedCheatId);
    }

    [Fact]
    public void HoldingKeepsTheCurrentGroupAfterHighlightExpires()
    {
        var state = Create();
        state.UpdateModifiers(HotkeyModifiers.Control, false, At(0));
        state.CheatSent(CheatCatalog.Get("zeleport"), At(100));
        Assert.True(state.GetDisplay(At(1700)).IsVisible);
        Assert.Null(state.GetDisplay(At(1700)).HighlightedCheatId);
    }

    [Fact]
    public void MostRecentSuccessfulCheatReplacesAndExtendsTheHighlight()
    {
        var state = Create();
        state.CheatSent(CheatCatalog.All[0], At(0));
        state.CheatSent(CheatCatalog.Get("photon-man"), At(1400));
        Assert.Equal("photon-man", state.GetDisplay(At(2000)).HighlightedCheatId);
        Assert.True(state.GetDisplay(At(2899)).IsVisible);
        Assert.False(state.GetDisplay(At(2900)).IsVisible);
    }

    [Fact]
    public void FocusResetClearsHoldingAndHighlight()
    {
        var state = Create();
        state.UpdateModifiers(HotkeyModifiers.Control, false, At(0));
        state.CheatSent(CheatCatalog.All[0], At(100));
        state.Reset();
        Assert.False(state.GetDisplay(At(300)).IsVisible);
        Assert.Null(state.GetDisplay(At(300)).HighlightedCheatId);
    }

    [Fact]
    public void AltConfigurationIgnoresControlAndWindowsKeySuppressesHolding()
    {
        var state = new OverlayState(new OverlaySettings { Modifier = HotkeyModifiers.Alt });
        state.UpdateModifiers(HotkeyModifiers.Control, false, At(0));
        Assert.False(state.GetDisplay(At(1000)).IsVisible);
        state.UpdateModifiers(HotkeyModifiers.Alt | HotkeyModifiers.Shift, false, At(1000));
        Assert.True(state.GetDisplay(At(1250)).SecondaryGroup);
        state.UpdateModifiers(HotkeyModifiers.Alt, true, At(1251));
        Assert.False(state.GetDisplay(At(1251)).IsVisible);
    }

    [Fact]
    public void ChangingSettingsRestartsTheHoldAndClearsTheHighlight()
    {
        var state = Create();
        state.UpdateModifiers(HotkeyModifiers.Control, false, At(0));
        state.CheatSent(CheatCatalog.All[0], At(100));
        state.Configure(new OverlaySettings { Modifier = HotkeyModifiers.Alt, HoldDelayMs = 0 });
        Assert.False(state.GetDisplay(At(300)).IsVisible);
        state.UpdateModifiers(HotkeyModifiers.Alt, false, At(301));
        Assert.True(state.GetDisplay(At(301)).IsVisible);
    }
}
