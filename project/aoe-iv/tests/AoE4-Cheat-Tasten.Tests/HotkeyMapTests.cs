using AoE4CheatTasten.Core;

namespace AoE4CheatTasten.Tests;

[Trait(Kategorie.Name, Kategorie.Tastenkuerzel)]
public sealed class HotkeyMapTests
{
    [Fact]
    public void DefaultsMatchNumpadOneToNineZeroAndShiftOneToSeven()
    {
        var map = HotkeyMap.CreateDefault();
        Assert.Equal(17, map.Bindings.Count);
        Assert.Equal(10, map.Bindings.Count(binding => binding.Modifiers == HotkeyModifiers.Control));
        Assert.Equal(7, map.Bindings.Count(binding => binding.Modifiers == (HotkeyModifiers.Control | HotkeyModifiers.Shift)));
        Assert.Equal(HotkeyKey.NumPad0, map.Get("knock-on-wood").Key);
        Assert.Equal(HotkeyKey.NumPad3, map.Get("zeleport").Key);
        Assert.Equal(HotkeyKey.NumPad4, map.Get("photon-man").Key);
        Assert.Equal("Strg+Shift+Numpad 7", map.Get("minimally-minimal").DisplayName);
        for (var index = 0; index < 9; index++)
            Assert.Equal((HotkeyKey)((int)HotkeyKey.NumPad1 + index), map.Bindings[index].Key);
        for (var index = 10; index < 17; index++)
            Assert.Equal((HotkeyKey)((int)HotkeyKey.NumPad1 + index - 10), map.Bindings[index].Key);
    }

    [Fact]
    public void DuplicateGestureIsRejectedAndNamesTheConflict()
    {
        var map = HotkeyMap.CreateDefault();
        var candidate = map.Bindings[1] with { Key = HotkeyKey.NumPad1 };
        Assert.Contains("bereits", map.FindConflict(candidate));
        Assert.Throws<ArgumentException>(() => map.WithBinding(candidate));
        Assert.Equal(HotkeyKey.NumPad2, map.Bindings[1].Key);
    }

    [Fact]
    public void UpdatingOneBindingKeepsTheOriginalMapAndAllowsItsOwnGesture()
    {
        var map = HotkeyMap.CreateDefault();
        Assert.Null(map.FindConflict(map.Bindings[0]));
        var updated = map.WithBinding(map.Bindings[0] with { Key = HotkeyKey.F9, Modifiers = HotkeyModifiers.Control });
        Assert.Equal(HotkeyKey.NumPad1, map.Bindings[0].Key);
        Assert.Equal("Strg+F9", updated.Bindings[0].DisplayName);
        Assert.Equal(map.Bindings.Skip(1), updated.Bindings.Skip(1));
    }

    [Fact]
    public void ShiftMakesTheSameBaseKeyADifferentGesture()
    {
        var map = HotkeyMap.CreateDefault();
        Assert.NotEqual(map.Bindings[0].Modifiers, map.Bindings[10].Modifiers);
        Assert.Null(map.FindConflict(map.Bindings[10]));
    }

    [Fact]
    public void IncompleteDuplicateAndUnknownCheatMapsAreRejected()
    {
        var bindings = HotkeyMap.CreateDefault().Bindings;
        Assert.Throws<ArgumentException>(() => new HotkeyMap(bindings.Take(16)));
        Assert.Throws<ArgumentException>(() => new HotkeyMap(bindings.Skip(1).Append(bindings[0] with { CheatId = "unbekannt" })));
        Assert.Throws<ArgumentException>(() => new HotkeyMap(bindings.Skip(1).Append(bindings[0] with { CheatId = bindings[1].CheatId })));
        Assert.Throws<ArgumentException>(() => new HotkeyMap(bindings.Skip(1).Append(bindings[0] with { Key = bindings[1].Key })));
    }

    [Theory]
    [InlineData(HotkeyKey.F12, HotkeyModifiers.None)]
    [InlineData((HotkeyKey)13, HotkeyModifiers.None)]
    [InlineData(HotkeyKey.F4, HotkeyModifiers.Alt)]
    [InlineData(HotkeyKey.F9, (HotkeyModifiers)8)]
    public void UnsupportedAndReservedKeysAreRejected(HotkeyKey key, HotkeyModifiers modifiers)
    {
        var binding = new HotkeyBinding("smorgasbord", key, modifiers);
        Assert.Throws<ArgumentException>(binding.Validate);
        Assert.NotNull(HotkeyMap.CreateDefault().FindConflict(binding));
    }

    [Fact]
    public void DisplayNamesAreReadableAndGerman()
    {
        Assert.Equal("Strg+Alt+Shift+Entf", new HotkeyBinding("smorgasbord", HotkeyKey.Delete,
            HotkeyModifiers.Control | HotkeyModifiers.Alt | HotkeyModifiers.Shift).DisplayName);
        Assert.Equal("7", new HotkeyBinding("smorgasbord", HotkeyKey.D7).DisplayName);
    }

    [Fact]
    public void AltCanReplaceControlWithoutChangingKeysOrShiftGroups()
    {
        var original = HotkeyMap.CreateDefault();
        var custom = original.WithBinding(original.Bindings[0] with { Key = HotkeyKey.F8 });
        var changed = custom.WithModifier(HotkeyModifiers.Alt);
        Assert.Equal(HotkeyKey.F8, changed.Bindings[0].Key);
        Assert.Equal("Alt+F8", changed.Bindings[0].DisplayName);
        Assert.Equal("Alt+Shift+Numpad 7", changed.Bindings[^1].DisplayName);
        Assert.Equal(HotkeyModifiers.Control, custom.Bindings[0].Modifiers);
        Assert.Equal(HotkeyMap.CreateDefault(HotkeyModifiers.Alt).Bindings, original.WithModifier(HotkeyModifiers.Alt).Bindings);
    }

    [Theory]
    [InlineData(HotkeyModifiers.None)]
    [InlineData(HotkeyModifiers.Shift)]
    [InlineData(HotkeyModifiers.Control | HotkeyModifiers.Alt)]
    public void InvalidPrimaryModifiersAreRejected(HotkeyModifiers modifier)
    {
        Assert.Throws<ArgumentException>(() => HotkeyMap.CreateDefault(modifier));
        Assert.Throws<ArgumentException>(() => HotkeyMap.CreateDefault().WithModifier(modifier));
    }

    [Fact]
    public void ModifierChangeDetectsConflictingCustomKeys()
    {
        var map = HotkeyMap.CreateDefault();
        map = map.WithBinding(map.Bindings[0] with { Key = HotkeyKey.F8 });
        map = map.WithBinding(map.Bindings[1] with { Key = HotkeyKey.F8, Modifiers = HotkeyModifiers.Alt });
        Assert.Throws<ArgumentException>(() => map.WithModifier(HotkeyModifiers.Alt));
    }
}
