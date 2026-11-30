using System.Text.RegularExpressions;

namespace Anno117ModStudio.Core;

public static class AssetLanguage
{
    private static readonly Dictionary<string, string> Terms = new(StringComparer.OrdinalIgnoreCase)
    {
        ["Aqueduct"]="Aquädukt", ["Roman"]="Römisch", ["Celtic"]="Keltisch", ["Basin"]="Becken", ["Warehouse"]="Lagerhaus",
        ["Farm"]="Farm", ["Factory"]="Produktionsbetrieb", ["Mine"]="Mine", ["Building"]="Gebäude", ["Public"]="Öffentlich",
        ["Ship"]="Schiff", ["Flagship"]="Flaggschiff", ["Unit"]="Einheit", ["Street"]="Straße", ["Road"]="Straße",
        ["Item"]="Item", ["Specialist"]="Spezialist", ["Pool"]="Sammlung", ["Asset"]="Asset", ["Group"]="Gruppe",
        ["Quest"]="Auftrag", ["Reward"]="Belohnung", ["Condition"]="Bedingung", ["Trigger"]="Auslöser", ["Action"]="Aktion",
        ["Production"]="Produktion", ["Productivity"]="Produktivität", ["Product"]="Produkt", ["Storage"]="Lager", ["Capacity"]="Kapazität",
        ["Water"]="Wasser", ["Wood"]="Holz", ["Timber"]="Bauholz", ["Iron"]="Eisen", ["Flour"]="Mehl", ["Bread"]="Brot",
        ["Grain"]="Getreide", ["Oil"]="Öl", ["Clay"]="Lehm", ["Brick"]="Ziegel", ["Bricks"]="Ziegel", ["Stone"]="Stein",
        ["Salt"]="Salz", ["Fish"]="Fisch", ["Honey"]="Honig", ["Bees"]="Bienen", ["Wine"]="Wein", ["Grapes"]="Trauben",
        ["Text"]="Text", ["Icon"]="Symbol", ["Skin"]="Aussehen", ["Template"]="Vorlage", ["Upgrade"]="Ausbaustufe",
        ["Downgrade"]="Rückstufung", ["Unlock"]="Freischaltung", ["Tech"]="Forschung", ["Feature"]="Funktion", ["Buff"]="Bonus",
        ["Island"]="Insel", ["Region"]="Region", ["World"]="Welt", ["Map"]="Karte", ["Slot"]="Bauplatz",
        ["Harbor"]="Hafen", ["Harbour"]="Hafen", ["Trade"]="Handel", ["Trader"]="Händler", ["Route"]="Route",
        ["Military"]="Militär", ["Combat"]="Kampf", ["Damage"]="Schaden", ["Health"]="Gesundheit", ["Fire"]="Feuer",
        ["Religion"]="Religion", ["Happiness"]="Zufriedenheit", ["Prestige"]="Prestige", ["Knowledge"]="Wissen",
        ["Population"]="Bevölkerung", ["Residence"]="Wohnhaus", ["Resident"]="Einwohner", ["Workforce"]="Arbeitskräfte", ["Worker"]="Arbeiter",
        ["Money"]="Geld", ["Cost"]="Kosten", ["Maintenance"]="Unterhalt", ["Resource"]="Ressource",
        ["Decoration"]="Dekoration", ["Ornament"]="Ornament", ["Tree"]="Baum", ["Trees"]="Bäume", ["Forest"]="Wald",
        ["Marsh"]="Sumpf", ["Fertility"]="Fruchtbarkeit", ["River"]="Fluss", ["Mountain"]="Berg", ["Sea"]="Meer",
        ["Tutorial"]="Einführung", ["Notification"]="Benachrichtigung", ["Menu"]="Menü", ["Button"]="Schaltfläche",
        ["Sound"]="Klang", ["Music"]="Musik", ["Animation"]="Animation", ["Effect"]="Effekt", ["Visual"]="Darstellung",
        ["Default"]="Standard", ["Main"]="Haupt", ["Small"]="Klein", ["Large"]="Groß", ["Max"]="Maximum", ["Min"]="Minimum",
        ["Easy"]="Leicht", ["Medium"]="Mittel", ["Hard"]="Schwer", ["Event"]="Ereignis", ["Global"]="Global",
        ["Game"]="Spiel", ["Setup"]="Einrichtung", ["Session"]="Region", ["Rival"]="Rivale", ["Participant"]="Teilnehmer",
        ["Temple"]="Tempel", ["Amphitheatre"]="Amphitheater", ["Hippodrome"]="Hippodrom", ["Palace"]="Palast",
        ["Construction"]="Bau", ["Category"]="Kategorie", ["Connector"]="Verbindung", ["Producer"]="Erzeuger",
        ["Distributor"]="Verteiler", ["Module"]="Modul", ["Owner"]="Besitzer", ["Collection"]="Sammlung",
        ["Detached"]="Eigenständiges", ["Element"]="Element", ["Decision"]="Entscheidung", ["Root"]="Wurzel",
        ["Sequence"]="Ablauf", ["Soldier"]="Soldat", ["Infantry"]="Infanterie", ["Axe"]="Axt", ["Sword"]="Schwert",
        ["Pirate"]="Pirat", ["Raid"]="Überfall", ["Early"]="Früh", ["Late"]="Spät",
        ["Title"]="Titel", ["Achievement"]="Erfolg", ["Set"]="Reihe", ["Long"]="Lang", ["Short"]="Kurz",
        ["Tiles"]="Felder", ["Tile"]="Feld", ["Prop"]="Dekorationsobjekt", ["Variable"]="Variable"
    };

    public static string TechnicalName(string name)
    {
        if (name == "ItemWithBoost") return "Spezialist mit Zusatzbonus";
        if (name == "ItemWithUI") return "Item mit Sonderaktion";
        if (name == "BuildingBuff") return "Gebäudebonus";
        if (name == "ShipBuff") return "Schiffsbonus";
        string split = Regex.Replace(name, "([a-z])([A-Z])", "$1 $2").Replace('_', ' ');
        return string.Join(" ", split.Split(' ', StringSplitOptions.RemoveEmptyEntries).Select(t => Terms.GetValueOrDefault(t, t)));
    }

    public static string PropertyLabel(string path)
    {
        string name = path.Split('/').Last().Split('[')[0];
        if (name == "Amount" && path.Contains("/Maintenances/")) return "Unterhalt: Menge";
        if (name == "Amount" && path.Contains("/Costs/")) return "Baukosten: Menge";
        if (name == "Amount" && path.Contains("/FactoryOutputs/")) return "Produktionsmenge";
        if (name == "Amount" && path.Contains("/FactoryInputs/")) return "Benötigte Rohstoffmenge";
        if (name == "Limit" && path.Contains("/ModuleLimits/")) return "Maximale Modulanzahl";
        return name switch
        {
            "WaterVolumeSupply" => "Wasserversorgung", "WaterConsumption" => "Wasserverbrauch",
            "StreetDistance" => "Reichweite entlang von Straßen", "RadiusDistance" => "Wirkungsradius",
            "ModuleBuildRadius" => "Bauradius für Module", "TransporterCountMax" => "Maximale Transporterzahl",
            "CycleTime" => "Produktionszyklus", "ProductionTime" => "Produktionszeit",
            "Productivity" => "Produktivität", "ProductivityUpgrade" => "Produktivitätsbonus",
            "LoadingSpeed" => "Verladegeschwindigkeit", "LoadingTime" => "Verladezeit",
            "Speed" => "Geschwindigkeit", "MaxSpeed" => "Höchstgeschwindigkeit", "BaseSpeed" => "Grundgeschwindigkeit",
            "Capacity" => "Kapazität", "StorageCapacity" => "Lagerkapazität", "StorageMax" => "Maximale Lagerkapazität", "Amount" => "Menge",
            "ProcessingQueueParallelCount" => "Parallele Verladeplätze",
            "NeededArea" => "Benötigte Wald- oder Freifläche", "InfluenceRadius" => "Einzugsradius",
            "SlotCount" => "Item- und Laderaumplätze", "MaximumModificationCount" => "Maximale Schiffsmodule",
            "MaximumModuleCount" => "Maximale Module dieses Typs", "CraftingTime" => "Bau- oder Herstellungszeit",
            "SourceSpreadMin" => "Minimale Bewässerungsausbreitung", "SourceSpreadMax" => "Maximale Bewässerungsausbreitung",
            "TraderDefaultItemRerollCosts" => "Sortiment erneuern: Kosten", "TraderDefaultItemRerollCostIncrease" => "Sortiment erneuern: Kostensteigerung",
            "TraderNicheItemRerollCosts" => "Fachsortiment erneuern: Kosten", "TraderRarityItemRerollCosts" => "Seltenheitsauswahl erneuern: Kosten",
            "BaseHealth" => "Grundtrefferpunkte", "SelfHealPerHealTick" => "Selbstheilung je Heilungsintervall",
            "MaxTransporterRange" => "Maximale Transportreichweite", "AqueductConsumedWaterSupply" => "Benötigte Wasserversorgung",
            "LogicisticSpeedFactor" => "Geschwindigkeitsfaktor auf Straßen",
            "Name" => "Interner Name", "GUID" => "Eindeutige Kennung (GUID)", "NeededPrestige" => "Benötigtes Prestige",
            "IconFilename" => "Symboldatei", "InfoDescription" => "Referenz zum Beschreibungstext",
            "Damage" => "Schaden", "Hitpoints" => "Trefferpunkte", "Workforce" => "Arbeitskräfte",
            "Ingredient" => "Zutat (Asset-GUID)", "Product" => "Produkt (Asset-GUID)",
            "Time" => "Zeitwert", "OasisId" => "Referenz zum Spieltext", "Filename" => "Dateipfad",
            _ => "Technischer Wert: " + TechnicalName(name)
        };
    }

    public static string CategoryLabel(string code) => code switch
    {
        "Gameplay" => "Spielablauf", "Content" => "Inhalte", "Cosmetic" => "Aussehen",
        "QoL" => "Komfort", "Cheat" => "Schummelhilfe", "Tools" => "Werkzeuge", _ => code
    };
}
