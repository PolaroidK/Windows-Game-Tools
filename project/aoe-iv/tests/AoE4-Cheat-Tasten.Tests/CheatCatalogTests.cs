using AoE4CheatTasten.Core;

namespace AoE4CheatTasten.Tests;

[Trait(Kategorie.Name, Kategorie.Cheats)]
public sealed class CheatCatalogTests
{
    [Fact]
    public void CatalogContainsExactlyTheRequestedCheatsInOrder()
    {
        string[] expected = ["smorgasbord", "inna jiffy", "zeleport", "photon man", "king size beds", "anti-poke",
            "take it for granite", "i have an app idea", "full meal deal", "knock on wood", "it is known", "it was known",
            "age me up scotty", "at the core", "one of us", "big bad sheep", "minimally minimal"];
        Assert.Equal(expected, CheatCatalog.All.Select(cheat => cheat.Text));
        Assert.Equal(17, CheatCatalog.All.Select(cheat => cheat.Id).Distinct().Count());
        Assert.All(CheatCatalog.All, cheat =>
        {
            Assert.False(string.IsNullOrWhiteSpace(cheat.Effect));
            Assert.Same(cheat, CheatCatalog.Get(cheat.Id));
        });
    }

    [Fact]
    public void UnknownCheatIsRejected() => Assert.Throws<ArgumentException>(() => CheatCatalog.Get("unbekannt"));

    [Fact]
    public void CatalogDefinesBothOverlayGroupsAndEveryDefaultGesture()
    {
        Assert.Equal(10, CheatCatalog.Primary.Count);
        Assert.Equal(7, CheatCatalog.Secondary.Count);
        Assert.Equal(CheatCatalog.All, CheatCatalog.Primary.Concat(CheatCatalog.Secondary));
        Assert.All(CheatCatalog.Primary, cheat => Assert.False(cheat.DefaultShift));
        Assert.All(CheatCatalog.Secondary, cheat => Assert.True(cheat.DefaultShift));
        Assert.Same(CheatCatalog.Primary, CheatCatalog.GetGroup(false));
        Assert.Same(CheatCatalog.Secondary, CheatCatalog.GetGroup(true));
        Assert.Equal(17, CheatCatalog.All.Select(cheat => (cheat.DefaultKey, cheat.DefaultShift)).Distinct().Count());
    }
}
