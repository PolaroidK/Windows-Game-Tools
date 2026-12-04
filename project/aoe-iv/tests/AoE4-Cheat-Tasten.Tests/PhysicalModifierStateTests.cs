using AoE4CheatTasten.Core;

namespace AoE4CheatTasten.Tests;

[Trait(Kategorie.Name, Kategorie.Tastenkuerzel)]
public sealed class PhysicalModifierStateTests
{
    [Theory]
    [InlineData(0xA0, 0x2A, false)]
    [InlineData(0xA1, 0x36, false)]
    [InlineData(0xA1, 0x36, true)]
    [InlineData(0x10, 0x2A, false)]
    [InlineData(0x10, 0x36, false)]
    [InlineData(0x10, 0x36, true)]
    [InlineData(0xA1, 0xE036, false)]
    public void BothShiftKeysCountAsRegularShift(int key, int scan, bool extended)
    {
        var state = new PhysicalModifierState();
        Assert.True(state.Update((uint)key, (uint)scan, extended, false));
        Assert.Equal(HotkeyModifiers.Shift, state.Modifiers);
        state.Update((uint)key, (uint)scan, extended, true);
        Assert.Equal(HotkeyModifiers.None, state.Modifiers);
    }

    [Fact]
    public void ReleasingOneShiftKeepsTheOtherShiftPressed()
    {
        var state = new PhysicalModifierState();
        state.Update(0xA0, 0x2A, false, false);
        state.Update(0xA1, 0x36, true, false);
        state.Update(0xA0, 0x2A, false, true);
        Assert.Equal(HotkeyModifiers.Shift, state.Modifiers);
        state.Update(0xA1, 0x36, true, true);
        Assert.Equal(HotkeyModifiers.None, state.Modifiers);
    }

    [Theory]
    [InlineData(0xA0)]
    [InlineData(0x10)]
    public void FakeNumpadShiftEventsDoNotClearPhysicalShift(int fakeKey)
    {
        var state = new PhysicalModifierState();
        state.Update(0xA0, 0x2A, false, false);
        state.Update((uint)fakeKey, 0x2A, true, true);
        Assert.Equal(HotkeyModifiers.Shift, state.Modifiers);
        state.Update(0xA0, 0x2A, false, true);
        state.Update((uint)fakeKey, 0x2A, true, false);
        Assert.Equal(HotkeyModifiers.None, state.Modifiers);
    }

    [Theory]
    [InlineData(0xA0, 0x2A, 0x22A, false)]
    [InlineData(0xA0, 0x2A, 0x22A, true)]
    [InlineData(0xA1, 0x36, 0x236, false)]
    [InlineData(0xA1, 0x36, 0x236, true)]
    public void SimulatedNumpadShiftDoesNotChangeEitherPhysicalShift(int key, int physicalScan, int simulatedScan, bool extended)
    {
        var state = new PhysicalModifierState();
        var physicalExtended = key == 0xA1;
        state.Update((uint)key, (uint)physicalScan, physicalExtended, false);
        state.Update((uint)key, (uint)simulatedScan, extended, true);
        Assert.Equal(HotkeyModifiers.Shift, state.Modifiers);
        state.Update((uint)key, (uint)physicalScan, physicalExtended, true);
        state.Update((uint)key, (uint)simulatedScan, extended, false);
        Assert.Equal(HotkeyModifiers.None, state.Modifiers);
    }

    [Fact]
    public void RightShiftSwitchesTheOverlayAndMatchesShiftHotkeys()
    {
        var state = new PhysicalModifierState();
        state.Update(0xA3, 0x1D, true, false);
        var overlay = new OverlayState(new OverlaySettings());
        overlay.UpdateModifiers(state.Modifiers, false, TimeSpan.Zero);
        state.Update(0xA1, 0x36, true, false);
        overlay.UpdateModifiers(state.Modifiers, false, TimeSpan.FromMilliseconds(300));
        var display = overlay.GetDisplay(TimeSpan.FromMilliseconds(300));
        Assert.True(display.IsVisible);
        Assert.True(display.SecondaryGroup);
        Assert.Equal(HotkeyMap.CreateDefault().Get("it-is-known").Modifiers, state.Modifiers);
        state.Update(0xA1, 0x36, true, true);
        Assert.Equal(HotkeyMap.CreateDefault().Get("smorgasbord").Modifiers, state.Modifiers);
    }

    [Theory]
    [InlineData(0x11, false, HotkeyModifiers.Control)]
    [InlineData(0x11, true, HotkeyModifiers.Control)]
    [InlineData(0x12, false, HotkeyModifiers.Alt)]
    [InlineData(0x12, true, HotkeyModifiers.Alt)]
    public void GenericControlAndAltEventsAreAlsoRecognized(int key, bool extended, HotkeyModifiers expected)
    {
        var state = new PhysicalModifierState();
        Assert.True(PhysicalModifierState.IsModifier((uint)key));
        state.Update((uint)key, key == 0x11 ? 0x1Du : 0x38u, extended, false);
        Assert.Equal(expected, state.Modifiers);
        state.Update((uint)key, key == 0x11 ? 0x1Du : 0x38u, extended, true);
        Assert.Equal(HotkeyModifiers.None, state.Modifiers);
    }

    [Fact]
    public void ResetRemovesPreviousKeysAndSeedsBothShiftSides()
    {
        var state = new PhysicalModifierState();
        state.Update(0x5B, 0x5B, true, false);
        Assert.True(state.HasWindowsKey);
        state.Reset([0xA0, 0xA1, 0xA3]);
        Assert.False(state.HasWindowsKey);
        state.Update(0xA0, 0x2A, false, true);
        Assert.Equal(HotkeyModifiers.Control | HotkeyModifiers.Shift, state.Modifiers);
        state.Update(0xA1, 0x36, true, true);
        Assert.Equal(HotkeyModifiers.Control, state.Modifiers);
    }
}
