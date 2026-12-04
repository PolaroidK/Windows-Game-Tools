using Sims4Translate.Core;

namespace Sims4Translate.Tests;

/// <summary>Stufe 1: Datenordner-Übernahme und atomare Dateien.</summary>
[Trait(Kategorie.Name, Kategorie.Grundlagen)]
public sealed class GrundlagenTests : Testbasis
{
    [Fact(DisplayName = "Bisheriges Profil wird einmalig unter der Solvex-Kennung übernommen")]
    public void BisherigesProfilWirdEinmaligUnterDerSolvexKennungUebernommen()
    {
        string previous = FilePath(Path.Combine("profile", "Sims4Uebersetzer")), current = FilePath(Path.Combine("profile", UserStore.Identifier));
        Directory.CreateDirectory(Path.Combine(previous, "dictionary"));
        File.WriteAllText(Path.Combine(previous, "settings.ini"), "[synthetic]");
        Check(UserStore.TakeOverPreviousRoot(previous, current), "Profil wurde nicht übernommen");
        Check(!Directory.Exists(previous), "Bisheriges Profil blieb liegen");
        Eq("[synthetic]", File.ReadAllText(new UserStore(current).SettingsPath));
        Directory.CreateDirectory(previous);
        Check(!UserStore.TakeOverPreviousRoot(previous, current) && Directory.Exists(previous), "Vorhandenes neues Profil wurde ersetzt");
    }

    [Fact(DisplayName = "Atomare Dateien hinterlassen keine temporären Reste")]
    public void AtomareDateienHinterlassenKeineTemporaerenReste()
    {
        string p = FilePath("atomic/state.json");
        AtomicFile.Text(p, "erst");
        AtomicFile.Text(p, "neu");
        Eq("neu", File.ReadAllText(p));
        Eq(1, Directory.GetFiles(Path.GetDirectoryName(p)!).Length);
    }
}

/// <summary>Stufe 2: Eine Mod wird als deutsche Arbeitskopie übersetzt, gespeichert und neu gelesen; das Original bleibt unverändert.</summary>
[Trait(Kategorie.Name, Kategorie.Grundtest)]
public sealed class GrundtestTests : Testbasis
{
    [Fact(DisplayName = "Arbeitskopie ist deutsche Locale, Original bleibt unverändert")]
    public void ArbeitskopieIstDeutscheLocaleOriginalBleibtUnveraendert()
    {
        string p = FilePath("source.package"), target = FilePath("a_Uebersetzung/source_Deutsch.package");
        var source = Package.Create(new[] { Table(0, "Hello World"), Fixture().Entries[2] });
        source.Save(p, false);
        var before = File.ReadAllBytes(p);
        var session = PackageSession.CreateWorkCopy(p, target);
        Eq((uint)8, session.Package.Entries[0].High >> 24);
        Eq(1, session.Package.Entries.Count);
        session.Rows[0].German = "Hallo Welt";
        session.Save(target);
        Check(before.SequenceEqual(File.ReadAllBytes(p)));
        Eq("Hallo Welt", Stbl.Read(Package.Load(target).Entries[0].Data())[0].Text);
    }
}
