using Sims4Translate.Core;

namespace Sims4Translate.Tests;

/// <summary>Mod-Sortierung, Pfadgrenzen, Resource.cfg und Mod-Prüfung.</summary>
[Trait(Kategorie.Name, Kategorie.ModOrdner)]
public sealed class ModOrdnerTests : Testbasis
{
    [Fact(DisplayName = "Mod-Sortierung erhält Inhalte und lässt Konflikte stehen")]
    public void ModSortierungErhaeltInhalteUndLaesstKonflikteStehen()
    {
        string root = FilePath("mods"), src = Path.Combine(root, "mc_tuning.package");
        Directory.CreateDirectory(root);
        Fixture().Save(src, false);
        string script = Path.Combine(root, "mc_main.ts4script");
        File.WriteAllText(script, "script-content");
        string cfg = Path.Combine(root, "Resource.cfg");
        File.WriteAllText(cfg, "Priority 500\nPackedFile *.package\n");
        var plan = ModTools.Plan(root, true);
        Eq(2, plan.Moves.Count);
        ModTools.Apply(plan);
        Eq("script-content", File.ReadAllText(Path.Combine(root, "MC Command Center/mc_main.ts4script")));
        Check(Package.Load(Path.Combine(root, "MC Command Center/mc_tuning.package")).Entries.Count == 3);
        Check(File.ReadAllText(cfg).Contains("Priority 1000"));
        Eq("Priority 500\nPackedFile *.package\n", File.ReadAllText(cfg + ".bak"));
        Eq(0, ModTools.Plan(root, true).Moves.Count);
    }

    [Fact(DisplayName = "Mod-Sortierung stale Plan verändert nichts")]
    public void ModSortierungStalePlanVeraendertNichts()
    {
        string root = FilePath("mods-stale");
        Directory.CreateDirectory(root);
        string src = Path.Combine(root, "mc_test.ts4script");
        File.WriteAllText(src, "source");
        var plan = ModTools.Plan(root, true);
        Directory.CreateDirectory(Path.GetDirectoryName(plan.Moves[0].Target)!);
        File.WriteAllText(plan.Moves[0].Target, "existing");
        Throws<IOException>(() => ModTools.Apply(plan));
        Eq("source", File.ReadAllText(src));
        Eq("existing", File.ReadAllText(plan.Moves[0].Target));
    }

    [Fact(DisplayName = "Pfadgrenzen")]
    public void Pfadgrenzen()
    {
        Check(!ModTools.Inside(FilePath("mods"), FilePath("mods-other/test")));
        Throws<InvalidDataException>(() => ModTools.SafePath(FilePath("mods"), FilePath("other/test")));
    }

    [Fact(DisplayName = "Resource.cfg idempotent")]
    public void ResourceCfgIdempotent()
    {
        string root = FilePath("cfg");
        Directory.CreateDirectory(root);
        File.WriteAllText(Path.Combine(root, "Resource.cfg"), "Priority 500\nPackedFile custom/*.package\n# Kommentar\n");
        ModTools.EnsurePriority(root);
        string first = File.ReadAllText(Path.Combine(root, "Resource.cfg"));
        ModTools.EnsurePriority(root);
        Eq(first, File.ReadAllText(Path.Combine(root, "Resource.cfg")));
        Check(first.Contains("PackedFile custom/*.package"));
    }

    [Fact(DisplayName = "Resource.cfg gemischter Block erhält eigene Ladeeinträge")]
    public void ResourceCfgGemischterBlockErhaeltEigeneLadeeintraege()
    {
        string root = FilePath("cfg-mixed");
        Directory.CreateDirectory(root);
        string p = Path.Combine(root, "Resource.cfg");
        File.WriteAllText(p, "Priority 700\nPackedFile custom/*.package\nPackedFile */a_Uebersetzung/*.package\n# Eigener Kommentar\n");
        ModTools.EnsurePriority(root);
        var text = File.ReadAllText(p);
        Check(text.Contains("Priority 700\nPackedFile custom/*.package"));
        Check(text.Contains("# Eigener Kommentar"));
    }

    [Fact(DisplayName = "Audit erkennt Fehler und übersetzte Texte")]
    public void AuditErkenntFehlerUndUebersetzteTexte()
    {
        Eq("Fehler", ModTools.Audit(FilePath("not-found.package")).Priority);
        string p = FilePath("audit.package");
        Fixture().Save(p, false);
        var a = ModTools.Audit(p);
        Eq(1, a.Total);
        Eq(0, a.Open);
    }
}
