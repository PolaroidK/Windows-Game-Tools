using Sims4Translate.Core;

namespace Sims4Translate.Tests;

/// <summary>Package-Sitzungen und Editor: Sprachpaare, Fremdressourcen, Export und Rückgängig.</summary>
[Trait(Kategorie.Name, Kategorie.Pakete)]
public sealed class PaketeTests : Testbasis
{
    [Fact(DisplayName = "Editor lädt EN/DE-Paar und erhält Fremdressourcen")]
    public void EditorLaedtENDEPaarUndErhaeltFremdressourcen()
    {
        string p = FilePath("pair.package");
        Fixture().Save(p, false);
        var bytes = File.ReadAllBytes(p);
        var session = PackageSession.Open(p);
        Eq(1, session.Rows.Count);
        Eq("Hello {0.SimFirstName}", session.Rows[0].Source);
        session.Rows[0].German = "Guten Tag {0.SimFirstName}";
        session.Save(p);
        Check(File.ReadAllBytes(p + ".bak").SequenceEqual(bytes));
        var saved = Package.Load(p);
        Check(saved.Entries[2].Raw.SequenceEqual(Fixture().Entries[2].Raw));
        Eq("Hello {0.SimFirstName}", Stbl.Read(saved.Entries[0].Data())[0].Text);
        Eq("Guten Tag {0.SimFirstName}", Stbl.Read(saved.Entries[1].Data())[0].Text);
    }

    [Fact(DisplayName = "Fehler beim Speichern verändert Sitzung/Original nicht")]
    public void FehlerBeimSpeichernVeraendertSitzungOriginalNicht()
    {
        string p = FilePath("transaction.package");
        Fixture().Save(p, false);
        var bytes = File.ReadAllBytes(p);
        var session = PackageSession.Open(p);
        session.Rows[0].StringKey = 17;
        session.Rows[0].German = "Änderung";
        Throws<InvalidDataException>(() => session.Save(p));
        Check(bytes.SequenceEqual(File.ReadAllBytes(p)));
        Eq("Hallo {0.SimFirstName}", Stbl.Read(session.Package.Entries[1].Data())[0].Text);
    }

    [Fact(DisplayName = "STBL-Export und zweites Speichern")]
    public void STBLExportUndZweitesSpeichern()
    {
        string p = FilePath("export-source.package"), target = FilePath("export-de.package");
        Fixture().Save(p, false);
        var s = PackageSession.Open(p);
        s.Save(target, true);
        Eq(1, Package.Load(target).Entries.Count);
        s.Rows[0].German = "Neu";
        s.Save(target);
        Eq("Neu", Stbl.Read(Package.Load(target).Entries[0].Data())[0].Text);
    }

    [Fact(DisplayName = "Editor Rückgängig/Validieren/Filter")]
    public void EditorRueckgaengigValidierenFilter()
    {
        string p = FilePath("editor.csv");
        Csv.SaveRows(p, new[] { new TextRow { Id = "1", Source = "Hello", German = "" } });
        var e = new Editor(new UserStore(FilePath("editor-data")));
        e.Load(p);
        e.Change(e.Rows, _ => ("Hallo", "Manuell"));
        e.Validate(e.Rows);
        Eq("Validiert", e.Rows[0].Status);
        e.Change(e.Rows, _ => ("Grüße", "Manuell"));
        e.Undo();
        Eq("Hallo", e.Rows[0].German);
        Eq("Validiert", e.Rows[0].Status);
        Check(Editor.Matches(e.Rows[0], "HELLO", "Validiert", "Alle Instanzen"));
        e.Save(p);
        Check(!e.Dirty);
    }
}
