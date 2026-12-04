using System.Xml.Linq;
using Anno117ModStudio.Core;

namespace Anno117ModStudio.Tests;

/// <summary>Spieldaten: RDA-Archive, Index mit Patchvorrang und Cache, Benennung, Relevanzfilter und verknüpfte Boni.</summary>
[Trait(Kategorie.Name, Kategorie.Spieldaten)]
public sealed class SpieldatenTests
{
    private const string ExtraAssets =
        "<Asset><BaseAssetGUID>123</BaseAssetGUID><Values><Standard><GUID>124</GUID></Standard></Values></Asset><Asset><Template>Decision</Template><Values><Standard><GUID>125</GUID></Standard></Values></Asset>" +
        "<Asset><Template>Item</Template><Values><Standard><GUID>126</GUID><Name>Specialist</Name></Standard><Item><Rarity>Rare</Rarity></Item></Values></Asset>" +
        "<Asset><Template>TemplateOnlyFactory</Template><Values><Standard><GUID>127</GUID></Standard></Values></Asset>" +
        "<Asset><BaseAssetGUID>127</BaseAssetGUID><Values><Standard><GUID>128</GUID></Standard></Values></Asset>" +
        "<Asset><Template>FutureUnknownContent</Template><Values><Standard><GUID>129</GUID></Standard></Values></Asset>" +
        "<Asset><BaseAssetGUID>131</BaseAssetGUID><Values><Standard><GUID>130</GUID></Standard></Values></Asset><Asset><BaseAssetGUID>130</BaseAssetGUID><Values><Standard><GUID>131</GUID></Standard></Values></Asset>";

    private const string EffectAssets = """
<Asset><Template>ItemWithBoost</Template><Values><Standard><GUID>133</GUID><Name>Specialist One</Name></Standard><Text><OasisId>-1</OasisId></Text><Item/><Effect><Buffs><Item><GUID>135</GUID></Item></Buffs><Targets><Item><GUID>136</GUID></Item></Targets></Effect><ItemWithBoost><BoostBuffs><Item><GUID>137</GUID></Item></BoostBuffs></ItemWithBoost></Values></Asset>
<Asset><Template>Item</Template><Values><Standard><GUID>134</GUID><Name>Specialist Two</Name></Standard><Text><OasisId>-1</OasisId></Text><Item/><Effect><Buffs><Item><GUID>135</GUID></Item></Buffs></Effect></Values></Asset>
<Asset><Template>BuildingBuff</Template><Values><Standard><GUID>135</GUID><Name>Shared Buff</Name></Standard><Buff/><BuildingUpgrade><AdditionalAttributes><Prestige><AmountOrPercent><Value>2</Value><Percental>1</Percental></AmountOrPercent></Prestige></AdditionalAttributes></BuildingUpgrade></Values></Asset>
<Asset><Template>Production</Template><Values><Standard><GUID>136</GUID><Name>Target Factory</Name></Standard><FactoryBase><CycleTime>30</CycleTime></FactoryBase></Values></Asset>
<Asset><Template>BuildingBuff</Template><Values><Standard><GUID>137</GUID><Name>Boosted Buff</Name></Standard><Buff/><BuildingUpgrade><AdditionalAttributes><Prestige><AmountOrPercent><Value>4</Value><Percental>0</Percental></AmountOrPercent></Prestige></AdditionalAttributes></BuildingUpgrade></Values></Asset>
""";

    /// <summary>Index mit geerbten, unbenannten, unbekannten und zyklisch vererbten Assets (Patchfassung 320).</summary>
    private static GameAssetIndex IndexMitVererbung()
    {
        var game = new Spielordner();
        game.Patch(320, ExtraAssets);
        return game.Load();
    }

    /// <summary>Index mit Spezialisten und verknüpften Boni (Patchfassung 330).</summary>
    private static GameAssetIndex IndexMitBoni()
    {
        var game = new Spielordner();
        game.Patch(330, EffectAssets);
        return game.Load();
    }

    [Theory(DisplayName = "RDA lesen: Kompression, Kodierung, Speicherblock")]
    [InlineData(0u)]
    [InlineData(3u)]
    [InlineData(5u)]
    [InlineData(7u)]
    public void RdaLesen(uint flags)
    {
        string file = Path.Combine(Testordner.Neu(), $"fixture-{flags}.rda");
        Rda.Write(file, new() { ["data/test.xml"] = "<Text>Äcker &amp; Mühlen</Text>" }, flags);
        using var archive = new RdaArchive(file);
        Assert.True(System.Text.Encoding.UTF8.GetString(archive.ReadFile("data/test.xml")!) == "<Text>Äcker &amp; Mühlen</Text>", "Archivinhalt falsch.");
    }

    [Fact(DisplayName = "Unbekannte Archivformate werden abgelehnt")]
    public void UnbekanntesArchiv()
    {
        string file = Path.Combine(Testordner.Neu(), "invalid.rda");
        File.WriteAllText(file, "not a supported RDA file");
        Pruefung.Reject(() => { using var archive = new RdaArchive(file); });
    }

    [Fact(DisplayName = "Neueste Patchfassung, deutscher Name und Pfadübernahme")]
    public void NeuestePatchfassung()
    {
        var index = new Spielordner().Load();
        Assert.True(index.Search("lagerhaus").Single().Guid == "123" && index.Properties("123").Single(p => p.Element == "Capacity").Value == "200" && index.Manifest.Sources[ModService.AssetsPath] == "zz_patchfiles_300.rda", "Patchvorrang oder deutsche Benennung fehlt.");
    }

    [Fact(DisplayName = "Unveränderte Archive verwenden den aktuellen Cache")]
    public void CacheBleibt()
    {
        var game = new Spielordner();
        game.Load();
        var first = GameAssetIndex.LoadCache(game.Cache)!;
        var current = game.Load();
        Assert.True(first.Manifest.IndexedAt == current.Manifest.IndexedAt, "Cache wurde unnötig neu erstellt.");
    }

    [Fact(DisplayName = "Neue Archive werden automatisch berücksichtigt")]
    public void NeueArchive()
    {
        var game = new Spielordner();
        game.Load();
        game.Patch(310, capacity: "300");
        Assert.True(game.Load().Properties("123").Single(p => p.Element == "Capacity").Value == "300", "Neues Archiv wurde nicht eingelesen.");
    }

    [Fact(DisplayName = "Bearbeitung speichert ModOps und lässt Spielarchive unverändert")]
    public void BearbeitungLaesstArchiveUnveraendert()
    {
        var game = new Spielordner();
        game.Load();
        string project = ModService.CreateProject(Path.Combine(Testordner.Neu(), "Projects"), Pruefung.Optionen);
        string before = GameAssetIndex.Fingerprint(game.Game);
        ModService.AppendModOp(project, ModService.CreateModOp("replace", "123", "/Values/Storage/Capacity", "Capacity", "600"));
        Assert.True(GameAssetIndex.Fingerprint(game.Game) == before && XDocument.Load(Path.Combine(project, ModService.AssetsPath)).Descendants("ModOp").Any(op => op.Attribute("GUID")?.Value == "123"), "Spielarchiv wurde verändert oder Mod-Patch fehlt.");
    }

    [Fact(DisplayName = "Deutsche Feldbezeichnungen und technische Übersetzung")]
    public void Feldbezeichnungen() =>
        Assert.True(AssetLanguage.PropertyLabel("/Values/AqueductProducer/WaterVolumeSupply") == "Wasserversorgung" && AssetLanguage.TechnicalName("Roman Warehouse") == "Römisch Lagerhaus", "Bezeichnung fehlt.");

    [Fact(DisplayName = "Geerbte und unbenannte Assets haben lesbare Namen")]
    public void GeerbteNamen()
    {
        var index = IndexMitVererbung();
        var inherited = index.Assets.Single(a => a.Guid == "124");
        Assert.True(inherited.Name == "Lagerhaus" && inherited.InternalName == "Warehouse Roman" && index.Assets.All(a => !string.IsNullOrWhiteSpace(a.Name) && !string.IsNullOrWhiteSpace(a.InternalName)), "Geerbter Name oder gekennzeichneter Ersatz fehlt.");
    }

    [Fact(DisplayName = "Filter erkennt Spielwerte statt Kennungen")]
    public void SpielwerteStattKennungen() =>
        Assert.True(AssetRelevance.IsRecommended("/Values/Storage/Capacity", "100") && !AssetRelevance.IsRecommended("/Values/Standard/GUID", "123") && !AssetRelevance.IsRecommended("/Values/Quest/Value", "100"), "Technischer Wert wurde als Spielwert eingeordnet.");

    [Fact(DisplayName = "Relevanzfilter trennt Lagergebäude und Hilfsasset")]
    public void LagergebaeudeUndHilfsasset()
    {
        var index = IndexMitVererbung();
        Assert.True(index.Assets.Single(a => a.Guid == "123").IsVisibleByDefault && !index.Assets.Single(a => a.Guid == "125").IsVisibleByDefault, "Hilfsasset wurde in die Standardsicht aufgenommen.");
    }

    [Fact(DisplayName = "Geerbte Spielinhalte bleiben ohne eigene Zahlenfelder sichtbar")]
    public void GeerbteInhalteSichtbar()
    {
        var child = IndexMitVererbung().Assets.Single(a => a.Guid == "124");
        Assert.True(child.IsVisibleByDefault && child.Category == "Lager und Logistik" && child.EditableValueCount == 0, "Geerbtes Lagergebäude wurde ausgeblendet.");
    }

    [Fact(DisplayName = "Items und reine Vorlagenkomponenten brauchen keine Zahlenfelder")]
    public void ItemsUndVorlagen()
    {
        var index = IndexMitVererbung();
        Assert.True(index.Assets.Single(a => a.Guid == "126") is { IsVisibleByDefault: true, Category: "Items und Spezialisten", EditableValueCount: 0 } &&
            new[] { "127", "128" }.All(id => index.Assets.Single(a => a.Guid == id) is { IsVisibleByDefault: true, Category: "Produktion und Farmmodule" }), "Item oder Vorlagenvererbung wurde übersehen.");
    }

    [Fact(DisplayName = "Neue Vorlagen und Vererbungszyklen werden nicht still ausgeblendet")]
    public void UnbekannteVorlagenUndZyklen()
    {
        var index = IndexMitVererbung();
        Assert.True(new[] { "129", "130", "131" }.All(id => index.Assets.Single(a => a.Guid == id).IsVisibleByDefault), "Unbekannter Spielinhalt wurde ausgeblendet oder Vererbung nicht beendet.");
    }

    [Fact(DisplayName = "Ablaufvorlage mit zusätzlicher Produktionskomponente bleibt sichtbar")]
    public void AblaufMitProduktion() =>
        Assert.False(AssetRelevance.Classify("Sequence", ["Standard", "Sequence", "Factory7"]).IsTechnicalHelper, "Spielkomponente wurde vom Ablaufnamen verdrängt.");

    [Fact(DisplayName = "Itemfilter und Fabrikboni werden nicht mit Items und Betrieben verwechselt")]
    public void ItemfilterUndFabrikboni() =>
        Assert.True(AssetRelevance.Classify("ItemFilter", ["ItemFilter"]).Category == "Oberfläche und Baumenüs" && AssetRelevance.Classify("BuildingBuff", ["Buff", "FactoryUpgrade"]).Category == "Boni und Effekte", "Teilzeichenfolge führte zu einer falschen Kategorie.");

    [Fact(DisplayName = "Auftragsziele, Dialoge und Funktionen bleiben bearbeitbar")]
    public void AuftraegeBleibenBearbeitbar() =>
        Assert.True(new[] { ("Objective", "QuestComponent"), ("SequenceCharNotif", "Sequence"), ("Function", "Function") }.All(p => !AssetRelevance.Classify(p.Item1, [p.Item2]).IsTechnicalHelper), "Auftragsinhalt wurde ausgeblendet.");

    [Fact(DisplayName = "Effektverknüpfungen folgen keinen Waren, Symbolen oder Zielgebäuden")]
    public void Effektverknuepfungen() =>
        Assert.True(AssetEffects.LinkRole("/Values/Effect/Buffs/Item[2]/GUID") == "Grundbonus" && AssetEffects.LinkRole("/Values/Effect/Targets/Item/GUID") == null && AssetEffects.LinkRole("/Values/FactoryBase/FactoryOutputs/Item/Product") == null && AssetEffects.LinkRole("/Values/Standard/IconFilename") == null, "Fremdes Asset wurde als Teilbonus eingeordnet.");

    [Fact(DisplayName = "Verknüpfte Boni bleiben nach Rolle getrennt und Zyklen enden")]
    public void BoniNachRolle()
    {
        var effects = AssetEffects.Traverse("1", new Dictionary<string, RelatedEffect[]> { ["1"] = [new("2", "Grundbonus"), new("3", "Verstärkter Bonus")], ["2"] = [new("4", "Grundbonus")], ["3"] = [new("4", "Grundbonus")], ["4"] = [new("1", "Grundbonus")] });
        Assert.True(effects.Count == 3 && effects.Single(e => e.Guid == "4").Role.Contains("Grundbonus") && effects.Single(e => e.Guid == "4").Role.Contains("Verstärkter Bonus"), "Rolle fehlt oder Effektzyklus wurde nicht beendet.");
    }

    [Fact(DisplayName = "Bonuswerte werden auf ihrer Quell-GUID gepatcht")]
    public void BonusAufQuellGuid()
    {
        var root = new AssetRecord("123", "Spezialist", "Specialist", "Item", "", "");
        var property = new AssetProperty("/Values/FactoryUpgrade/AdditionalOutput/Item/Amount", "Amount", "1") { SourceGuid = "456", Role = "Grundbonus" };
        var selection = new AssetSelection(root, property);
        Assert.True(selection.CreatePatch("2").Attribute("GUID")?.Value == "456" && selection.CreatePatch("2").Element("Amount")?.Value == "2", "Patch wurde auf das Item statt auf seinen Bonus geschrieben.");
        Pruefung.Reject(() => new AssetSelection(root, new("/Values/Standard/GUID", "GUID", "123")).CreatePatch("999"));
    }

    [Fact(DisplayName = "Zusatzproduktion und Attributboni werden erkannt, Referenzen nicht")]
    public void ZusatzproduktionUndAttributboni() =>
        Assert.True(AssetRelevance.IsRecommended("/Values/FactoryUpgrade/AdditionalOutput/Item/Amount", "1") && AssetRelevance.IsRecommended("/Values/BuildingUpgrade/AdditionalAttributes/Prestige/AmountOrPercent/Value", "2") && !AssetRelevance.IsRecommended("/Values/FactoryUpgrade/AdditionalOutput/Item/Product", "31698"), "Bonus oder Referenz falsch eingeordnet.");

    [Fact(DisplayName = "Relevanzfilter erkennt typische Werte der installierten Mods")]
    public void TypischeModWerte() =>
        Assert.True(AssetRelevance.IsRecommended("/Values/Movement/BaseSpeed", "4.77") && AssetRelevance.IsRecommended("/Values/Warehouse/WarehouseStorage/StorageMax", "100") && AssetRelevance.IsRecommended("/Values/ModuleOwner/ModuleLimits/Main/Limit", "40") && AssetRelevance.IsRecommended("/Values/FactoryBase/FactoryOutputs/Item/Amount", "2"), "Eine typische Mod-Einstellung fehlt im Filter.");

    [Fact(DisplayName = "Gleichnamige Spezialisten bleiben eigenständig, verknüpfte Boni werden zugeordnet")]
    public void GleichnamigeSpezialisten()
    {
        var index = IndexMitBoni();
        Assert.True(index.Assets.Single(a => a.Guid == "133").IsVisibleByDefault && index.Assets.Single(a => a.Guid == "134").IsVisibleByDefault && !index.Assets.Single(a => a.Guid == "135").IsVisibleByDefault && index.RelatedEffects("133").All(e => e.Guid != "136"), "Namensgleichheit oder Zielreferenz führte zur falschen Zusammenfassung.");
    }

    [Fact(DisplayName = "Gemeinsam verwendete Boni und Prozentwerte werden gekennzeichnet")]
    public void GemeinsameBoni()
    {
        var values = IndexMitBoni().EditingProperties("133").Where(p => p.IsRecommended).ToList();
        var shared = values.Single(p => p.SourceGuid == "135");
        var boosted = values.Single(p => p.SourceGuid == "137");
        Assert.True(shared.OtherOwnerCount == 1 && shared.DisplayValue == "2 %" && boosted.OtherOwnerCount == 0 && boosted.DisplayValue == "4" && boosted.Role.Contains("Verstärkter Bonus"), "Gemeinsame Wirkung, Prozentangabe oder Bonusvariante fehlt.");
    }

    [Fact(DisplayName = "Verknüpfte Bonus-GUID findet den zuständigen Spieleintrag")]
    public void BonusGuidSuche() =>
        Assert.True(IndexMitBoni().Search("135").Any(a => a.Guid == "133" && a.IsVisibleByDefault), "Suche nach Bonus-GUID verliert den zugehörigen Spezialisten.");

    [Fact(DisplayName = "Waldflächen, Schiffsslots und Händlerkosten sind geführt verfügbar")]
    public void WaldflaechenSlotsHaendler() =>
        Assert.True(AssetRelevance.IsRecommended("/Values/FreeAreaProductivity/NeededArea", "40") && AssetRelevance.IsRecommended("/Values/ItemContainer/SlotCount", "11") && AssetRelevance.IsRecommended("/Values/Trader/TraderDefaultItemRerollCosts", "-1000"), "Ein tatsächlich verwendetes Mod-Feld wird übersehen.");
}
