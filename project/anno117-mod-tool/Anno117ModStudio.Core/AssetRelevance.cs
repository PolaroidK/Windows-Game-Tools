using System.Globalization;

namespace Anno117ModStudio.Core;

public static class AssetRelevance
{
    // Nur strukturelle Ablaufknoten ohne eigene Spielkomponenten werden ausgeblendet.
    // Aufträge, Ziele, Funktionen, Dialoge und ihre Belohnungen bleiben auffindbar.
    private static readonly HashSet<string> FlowTemplates = new(StringComparer.Ordinal)
    {
        "Sequence", "Decision", "DecisionRoot", "Exit", "Loop", "DenyAndExit", "Success", "Failure",
        "Starter", "StateChecker", "ComplexCombination"
    };
    private static readonly HashSet<string> FlowComponents = new(StringComparer.Ordinal)
    {
        "Standard", "Sequence", "Decision", "DecisionRoot", "DecisionComponent", "QuestComponent",
        "QuestComponentConnector", "SpecialLogic", "Starter", "StateChecker", "ComplexCombination", "PreConditionList"
    };
    private static readonly HashSet<string> EditorTemplates = new(StringComparer.Ordinal)
    {
        "TestData_Simple", "TestData_Prop", "DummySequenceAsset", "MeshlessDummy", "CommentBox",
        "UnitShowcaseStartMarker", "CameraSequenceMarker", "SimpleEditorObjectWithLogo"
    };
    private static readonly HashSet<string> KnownValues = new(StringComparer.OrdinalIgnoreCase)
    {
        "WaterVolumeSupply", "WaterConsumption", "StreetDistance", "RadiusDistance", "ModuleBuildRadius",
        "TransporterCountMax", "CycleTime", "ProductionTime", "Productivity", "ProductivityUpgrade",
        "LoadingSpeed", "LoadingTime", "Speed", "MaxSpeed", "Capacity", "StorageCapacity", "Damage",
        "Hitpoints", "Workforce", "WorkforceAmount", "MovementSpeed", "StorageAmount", "MinPrice",
        "MaxPrice", "BasePrice", "TradePrice", "ReloadTime", "AttackRange", "HealRate", "HealthPoints",
        "StorageMax", "BaseSpeed", "ProcessingQueueParallelCount", "NeededPrestige", "AdditionalOutputCycle",
        "NeededArea", "InfluenceRadius", "SlotCount", "MaximumModificationCount", "MaximumModuleCount",
        "SourceSpreadMin", "SourceSpreadMax", "TraderDefaultItemRerollCosts", "TraderDefaultItemRerollCostIncrease",
        "TraderNicheItemRerollCosts", "TraderRarityItemRerollCosts", "BaseHealth", "SelfHealPerHealTick",
        "MaxTransporterRange", "AqueductConsumedWaterSupply", "LogicisticSpeedFactor", "CraftingTime"
    };

    public static bool IsRecommended(string path, string value)
    {
        if (!decimal.TryParse(value, NumberStyles.Float, CultureInfo.InvariantCulture, out _)) return false;
        string leaf = path.Split('/').Last().Split('[')[0];
        if (KnownValues.Contains(leaf)) return true;
        if (leaf == "Amount") return path.Contains("/Costs/") || path.Contains("/Maintenances/") || path.Contains("/Production/") || path.Contains("/Storage/") || path.Contains("/FactoryOutputs/") || path.Contains("/FactoryInputs/") || path.Contains("/AdditionalOutput/");
        if (leaf == "Value" && path.EndsWith("/AmountOrPercent/Value", StringComparison.Ordinal)) return true;
        if (leaf == "Limit") return path.Contains("/ModuleLimits/");
        if (leaf is "Factor" or "Value" or "Percent") return path.Contains("Productivity") || path.Contains("MovementSpeed") || path.Contains("StorageCapacity") || path.Contains("Workforce") || path.Contains("FactoryUpgrade");
        return false;
    }

    public static AssetClassification Classify(string template, IEnumerable<string> components)
    {
        var names = components.ToHashSet(StringComparer.Ordinal);
        string? Match(params string[] parts) => parts.FirstOrDefault(p => names.Contains(p) || template == p);
        AssetClassification Found(string category, string evidence) => new(category, $"{category}: erkannte Vorlage oder Komponente {evidence}.");

        // Exakte Komponentennamen vermeiden Verwechslungen, etwa FactoryUpgrade mit Factory7
        // oder ItemFilter mit einem ausrüstbaren Item. Basis- und Vorlagenkomponenten sind enthalten.
        if (Match("Item", "ItemWithBoost", "ItemWithUI", "ItemQuest", "ItemRacerPreset", "CollectionItem", "HallOfFameItem", "Specialist") is { } item)
            return Found("Items und Spezialisten", item);
        if (Match("Buff", "Effect", "ForwardBuff", "UnitStatusEffect", "ShipModuleBuffData") is { } buff)
            return Found("Boni und Effekte", buff);
        if (Match("FactoryBase", "Factory7", "Production", "ProductionChain", "ModuleOwner", "BuildingModule", "FreeAreaProductivity") is { } production)
            return Found("Produktion und Farmmodule", production);
        if (Match("Ornament", "OrnamentalBuilding", "Hedge", "Skin", "PlayerLogo", "Banner", "ParticipantColor") is { } ornament)
            return Found("Ornamente und Aussehen", ornament);
        if (Match("Warehouse", "StorageBase", "HarborDepot", "LoadingPier", "Transporter", "RepairCrane", "TradeBuilding", "ItemStorage") is { } storage)
            return Found("Lager und Logistik", storage);
        if (Match("Residence7", "ResidenceBuilding", "PopulationLevel", "PopulationGroup7", "Need", "CityStatus") is { } population)
            return Found("Bevölkerung und Bedürfnisse", population);
        if (Match("NavalUnit", "ShipModuleOwner", "ShipConfiguration", "ShipModule", "TradeRouteVehicle", "WorldMapShip") is { } ship)
            return Found("Schiffe und Schiffsmodule", ship);
        if (Match("Building", "BuildingBaseTiles", "AqueductProducer", "AqueductDistributor", "AqueductConnector", "Street", "Canal", "IrrigationSource", "IrrigationConsumer") is { } building)
            return Found("Gebäude und Infrastruktur", building);
        if (Match("Product", "ProductList", "ProductStorageList", "ProductFilter", "PassiveTradeAllGoods", "Trader", "RewardPool", "AssetPool", "Collectable", "CollectionItem") is { } goods)
            return Found("Waren, Handel und Belohnungen", goods);
        if (Match("Unit", "LandUnit", "DetachedElement", "LinkedElement", "Projectile", "AttackType", "AttackModifier", "ThirdPersonAttackType", "ThirdPersonCharacter", "IncidentResolverUnit", "UnitEquivalence", "MilitaryAssetGroup", "UnitSpawner") is { } unit)
            return Found("Einheiten und Kampf", unit);
        if (Match("Fertility", "FertilityPool", "FertilitySet", "Tree", "WorkArea", "Slot", "Island", "RandomIsland", "Region", "WorldMap", "WorldMapMarker", "MapGenerator", "MapTemplate", "MapTemplateType", "SessionModerate", "SessionModerateRandom", "SessionMeta", "Season", "SeasonPool") is { } world)
            return Found("Inseln, Rohstoffe und Umwelt", world);
        if (Match("Tech", "TechCategory", "TechFeatureUnlock", "UnlockableAsset", "UnlockableAssetNamed", "UnlockNextList", "FeatureUnlock", "ProgressLevel", "SettlementRight", "Patron") is { } unlock)
            return Found("Forschung, Religion und Freischaltungen", unlock);
        if (template.StartsWith("Diplomacy", StringComparison.Ordinal) || names.Contains("Participant") || names.Contains("AssemblyFaction"))
            return Found("Diplomatie und Teilnehmer", template);
        if (Match("Incident", "IncidentCounterMeasure", "IncidentInfection", "Festival", "FestivalDecision", "Parade", "MonumentEvent", "MonumentEventCategory", "SectorProject", "SectorProjectPhase", "VolcanoPhase") is { } incident)
            return Found("Ereignisse und Katastrophen", incident);

        if (FlowTemplates.Contains(template) && names.All(FlowComponents.Contains))
            return new("Technische Ablaufbausteine", $"Vorlage {template}: interner Ablaufknoten ohne zusätzliche Spielkomponente; in der Expertenansicht verfügbar.", true);
        if (EditorTemplates.Contains(template) && !names.Contains("Constructable") && !names.Contains("Health"))
            return new("Editor- und Testhilfen", $"Vorlage {template}: ausdrücklich als Editor-, Test- oder Markierungshilfe eingeordnet; in der Expertenansicht verfügbar.", true);

        if (template is "SequenceCharNotif" or "SequenceSpeechBubble" || template.Contains("Text", StringComparison.Ordinal) ||
            template.Contains("Notification", StringComparison.Ordinal) || template.Contains("Popup", StringComparison.Ordinal) ||
            template.Contains("InfoTip", StringComparison.Ordinal) || template.Contains("Infotip", StringComparison.Ordinal) || template.Contains("PaMSy", StringComparison.Ordinal) ||
            template is "MonumentEventCommentator" or "CriticalError" or "NonCriticalError")
            return Found("Texte, Dialoge und Meldungen", template);
        if (names.Contains("QuestComponent") || names.Contains("QuestObject") || template.Contains("Quest", StringComparison.Ordinal) ||
            template.Contains("Objective", StringComparison.Ordinal) || template is "Function" or "FunctionImmediate" or "ConditionList" or "ConditionVariableConfiguration" or "Trigger" or "TriggerIntermediateLevel" or "StoryLine" or "GovernorRequestAsset" or "GovernorRequestDynamicDecision" or "DEPRECATEDPlayerCounterContextPool")
            return Found("Aufträge, Ziele und Bedingungen", template);
        if (template.Contains("Scene", StringComparison.Ordinal) || template.StartsWith("UI", StringComparison.OrdinalIgnoreCase) ||
            template.StartsWith("Objectmenu", StringComparison.OrdinalIgnoreCase) || template.Contains("Menu", StringComparison.Ordinal) ||
            Match("Icon", "InfoLayerIcon", "MouseCursor", "MinimapDot", "Color", "ItemFilter", "ItemFilterKeywords", "KeywordFilter", "ItemKeywords", "ItemSearchConfig", "ConstructionMenu", "ConstructionCategory", "ConstructionStampCategory", "TutorialUiElement", "GamepadVibrationEffect", "GamepadAdaptiveTriggerEffect", "GamepadButtonMapping") != null)
            return Found("Oberfläche und Baumenüs", template);
        if (template.EndsWith("Feature", StringComparison.Ordinal) || template.EndsWith("Balancing", StringComparison.Ordinal) ||
            template.EndsWith("Config", StringComparison.Ordinal) || template.EndsWith("Configuration", StringComparison.Ordinal) ||
            Match("GlobalConfig", "DifficultySetup", "SinglePlayerGame", "MultiplayerConfig", "BuildSetting", "Target", "PlacementScore", "Matcher", "ContextMatcher", "ContextAndLocationPreset", "ValueAssetMap", "Achievement", "AchievementSet", "Title", "UplayProduct", "LanguagePackProduct", "AccountSettings", "CameraSettings", "DlcController", "Startup") != null)
            return Found("Spielregeln und Konfiguration", template);
        if (Match("Object", "Mesh", "Prop", "Inhabitant", "TrafficFeedbackUnit", "FeedbackUnitClass", "Portrait", "Video", "RFX", "AudioSpots", "EnvironmentMoodTheme", "EnvironmentLocationTheme",
            "CameraSequence", "FeedbackBuildingGroup", "AnimalSessionDesc", "AnimalGlobalDesc", "FeedbackDescription", "FeedbackParametersGlobal", "FleetDummy", "InteractionFeedback", "LoadingScreenFolder", "PortraitLightSetup", "FeedbackSessionDescriptionOverwritable") is { } visual)
            return Found("Grafik, Tiere und Atmosphäre", visual);
        return new("Weitere Spielinhalte", $"Vorlage {template}: noch keine eindeutige Fachkategorie; bleibt sichtbar, damit keine mögliche Modding-Funktion verloren geht.");
    }
}

public record AssetClassification(string Category, string Reason, bool IsTechnicalHelper = false);
