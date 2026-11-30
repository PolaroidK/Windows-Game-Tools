using System.Text.RegularExpressions;

namespace Anno117ModStudio.Core;

public static class AssetEffects
{
    // Ausschließlich echte Effektverknüpfungen verfolgen. Zielgebäude, Waren und
    // Symbolreferenzen sind keine Bestandteile des bearbeiteten Spezialisten.
    private static readonly Dictionary<string, string> Roles = new(StringComparer.Ordinal)
    {
        ["/Values/Effect/Buffs/Item/GUID"] = "Grundbonus",
        ["/Values/ItemWithBoost/BoostBuffs/Item/GUID"] = "Verstärkter Bonus",
        ["/Values/Item/MythicEffect"] = "Mythischer Inselbonus",
        ["/Values/BuildingUpgrade/AdditionalFunctionalEffect"] = "Gebäudeeffekt",
        ["/Values/Building/FunctionalEffects/Item/FunctionalEffect"] = "Gebäudeeffekt",
        ["/Values/PublicService/PublicServiceEffect"] = "Öffentlicher Dienst",
        ["/Values/BuildingRank/Ranks/Item/RankEffects/Item/Effect"] = "Gebäuderang",
        ["/Values/BuildingRank/Ranks/Item/AdditionalEffect"] = "Zusatzbonus des Gebäuderangs",
        ["/Values/AqueductConsumer/AqueductConsumptionBuffEffect/Item/ProductivityBuff"] = "Bewässerungsbonus",
        ["/Values/Tech/Rewards/Effects/Item/EffectAsset"] = "Forschungsbonus",
        ["/Values/Patron/LocalEffects/Item/GUID"] = "Lokaler Religionsbonus",
        ["/Values/Patron/DominantEffects/Item/GUID"] = "Vorherrschender Religionsbonus",
        ["/Values/Festival/FestivalEffects/Item/Effect"] = "Festbonus",
        ["/Values/Festival/OnRecruitmentEffects/Item/Effect"] = "Fest-Rekrutierungsbonus",
        ["/Values/Incident/EscalationEffects/Item/Effect"] = "Eskalationswirkung",
        ["/Values/IncidentCounterMeasure/CounterMeasureEffects/Item/Effect"] = "Gegenmaßnahme",
        ["/Values/Buffable/DefaultBuffGUID"] = "Grundbonus",
        ["/Values/Diplomacy/AllianceEffect"] = "Bündnisbonus",
        ["/Values/AssemblyFaction/ProvidedBonus"] = "Fraktionsbonus",
        ["/Values/Effect/TimedEffect/NextEffectAfterDuration"] = "Zeitlicher Folgeeffekt",
        ["/Values/EffectForward/ForwardEffect"] = "Weitergeleiteter Effekt",
        ["/Values/Season/SeasonEffects/Effects/Item/SeasonEffect/SeasonEffectAsset"] = "Jahreszeitenbonus",
        ["/Values/SectorProject/SectorProjectFinishedEffect"] = "Projektabschluss",
        ["/Values/SectorProjectPhase/ContributionRewards/Item/RewardEffect"] = "Projektbelohnung",
        ["/Values/VolcanoPhase/Buffs/Item/Buff"] = "Vulkanwirkung"
    };

    public static string? LinkRole(string path)
    {
        string normalized = Regex.Replace(path, @"\[\d+\]", "");
        if (!Roles.TryGetValue(normalized, out string? role)) return null;
        if (normalized.Contains("/BuildingRank/Ranks/"))
        {
            var rank = Regex.Match(path, @"/Ranks/Item\[(\d+)\]");
            role += " " + (rank.Success ? rank.Groups[1].Value : "1");
        }
        return role;
    }

    public static IReadOnlyList<RelatedEffect> Traverse(string root, IReadOnlyDictionary<string, RelatedEffect[]> links)
    {
        var found = new Dictionary<string, HashSet<string>>();
        var queue = new Queue<RelatedEffect>();
        queue.Enqueue(new(root, ""));
        var seen = new HashSet<(string, string)> { (root, "") };
        while (queue.TryDequeue(out var parent))
            foreach (var link in links.GetValueOrDefault(parent.Guid, []))
            {
                if (link.Guid == root) continue;
                string role = parent.Role.Length > 0 && (link.Role == "Grundbonus" || parent.Role.Contains(link.Role, StringComparison.Ordinal)) ? parent.Role :
                    parent.Role.Length > 0 ? parent.Role + " · " + link.Role : link.Role;
                if (!seen.Add((link.Guid, role))) continue;
                if (!found.TryGetValue(link.Guid, out var roles)) found[link.Guid] = roles = [];
                roles.Add(role);
                queue.Enqueue(new(link.Guid, role));
            }
        return found.Select(p => new RelatedEffect(p.Key, string.Join(" / ", p.Value))).ToList();
    }
}
