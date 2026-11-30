namespace AoE4CheatTasten.Core;

public static class CheatCatalog
{
    public const int PrimaryCount = 10;
    public static IReadOnlyList<CheatDefinition> All { get; } = Array.AsReadOnly(new[]
    {
        new CheatDefinition("smorgasbord", "smorgasbord", "100.000 von allen Rohstoffen", HotkeyKey.NumPad1),
        new CheatDefinition("inna-jiffy", "inna jiffy", "Sofort bauen, forschen und produzieren", HotkeyKey.NumPad2),
        new CheatDefinition("zeleport", "zeleport", "Auswahl zur Mausposition teleportieren", HotkeyKey.NumPad3),
        new CheatDefinition("photon-man", "photon man", "Photon-Man-Einheit erzeugen", HotkeyKey.NumPad4),
        new CheatDefinition("king-size-beds", "king size beds", "Maximales Bevölkerungslimit", HotkeyKey.NumPad5),
        new CheatDefinition("anti-poke", "anti-poke", "Einheiten und Gebäude unverwundbar", HotkeyKey.NumPad6),
        new CheatDefinition("take-it-for-granite", "take it for granite", "100.000 Stein", HotkeyKey.NumPad7),
        new CheatDefinition("i-have-an-app-idea", "i have an app idea", "100.000 Gold", HotkeyKey.NumPad8),
        new CheatDefinition("full-meal-deal", "full meal deal", "100.000 Nahrung", HotkeyKey.NumPad9),
        new CheatDefinition("knock-on-wood", "knock on wood", "100.000 Holz", HotkeyKey.NumPad0),
        new CheatDefinition("it-is-known", "it is known", "Karte aufdecken/verbergen", HotkeyKey.NumPad1, true),
        new CheatDefinition("it-was-known", "it was known", "Kriegsnebel entfernen", HotkeyKey.NumPad2, true),
        new CheatDefinition("age-me-up-scotty", "age me up scotty", "Sofort ins nächste Zeitalter", HotkeyKey.NumPad3, true),
        new CheatDefinition("at-the-core", "at the core", "Je eine Kern-Einheit erzeugen", HotkeyKey.NumPad4, true),
        new CheatDefinition("one-of-us", "one of us", "Ausgewählte Einheiten konvertieren", HotkeyKey.NumPad5, true),
        new CheatDefinition("big-bad-sheep", "big bad sheep", "Schafe in Wölfe verwandeln", HotkeyKey.NumPad6, true),
        new CheatDefinition("minimally-minimal", "minimally minimal", "Spieloberfläche ein-/ausblenden", HotkeyKey.NumPad7, true)
    });

    public static IReadOnlyList<CheatDefinition> Primary { get; } = Array.AsReadOnly(All.Where(cheat => !cheat.DefaultShift).ToArray());
    public static IReadOnlyList<CheatDefinition> Secondary { get; } = Array.AsReadOnly(All.Where(cheat => cheat.DefaultShift).ToArray());

    public static IReadOnlyList<CheatDefinition> GetGroup(bool secondary) => secondary ? Secondary : Primary;

    public static CheatDefinition Get(string id) =>
        All.FirstOrDefault(cheat => cheat.Id == id)
        ?? throw new ArgumentException($"Unbekannter Cheat: {id}", nameof(id));
}
