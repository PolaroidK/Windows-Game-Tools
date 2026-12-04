using Sims4Translate.Core;

namespace Sims4Translate.Tests;

/// <summary>Prüfstand, Einstellungen und letzte Arbeit im Benutzerprofil.</summary>
[Trait(Kategorie.Name, Kategorie.Speicher)]
public sealed class SpeicherTests : Testbasis
{
    [Fact(DisplayName = "Prüfstand und alte SHA1-Schlüssel kompatibel")]
    public void PruefstandUndAlteSHA1SchluesselKompatibel()
    {
        var store = new UserStore(FilePath("state"));
        var r = new TextRow
        {
            Id = "0:0000002A",
            Source = "Hello",
            German = "Hallo",
            Status = "Validiert"
        };
        store.SaveState(new[] { r });
        r.Status = "";
        Eq(1, store.RestoreState(new[] { r }));
        Eq("Validiert", r.Status);
        r.Source = "  HELLO  ";
        r.Status = "";
        Eq(1, store.RestoreState(new[] { r }));
    }

    [Fact(DisplayName = "Beschädigter Prüfstand wird nicht überschrieben")]
    public void BeschaedigterPruefstandWirdNichtUeberschrieben()
    {
        var store = new UserStore(FilePath("bad-state"));
        Directory.CreateDirectory(store.Root);
        string p = Path.Combine(store.Root, "package_state.json");
        File.WriteAllText(p, "kaputt");
        Throws<InvalidDataException>(() => store.SaveState(new[] { new TextRow { Status = "Validiert" } }));
        Eq("kaputt", File.ReadAllText(p));
    }

    [Fact(DisplayName = "Einstellungen und altes Online-INI")]
    public void EinstellungenUndAltesOnlineINI()
    {
        string p = FilePath("settings.ini");
        File.WriteAllText(p, "[online]\nprovider=groq\nbatch_size=-2\n[ai]\nmodel=test-model\napi_key=fixture-key\n");
        var s = Settings.Load(p);
        Eq("Groq KI", s.Provider);
        Eq(1, s.BatchSize);
        s.Save(p);
        Eq(s, Settings.Load(p));
    }

    [Fact(DisplayName = "Letzte Arbeit hält 20 eindeutige Pfade")]
    public void LetzteArbeitHaelt20EindeutigePfade()
    {
        var store = new UserStore(FilePath("recent"));
        for (int n = 0; n < 25; n++)
            store.Remember(FilePath(n + ".csv"), new[] { new TextRow() });
        Eq(20, store.Recent().Count);
        store.Remember(FilePath("24.csv"), []);
        Eq(20, store.Recent().Count);
    }
}
