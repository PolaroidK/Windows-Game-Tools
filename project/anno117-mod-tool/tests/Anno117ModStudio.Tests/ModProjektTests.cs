using System.IO.Compression;
using System.Xml.Linq;
using Anno117ModStudio.Core;

namespace Anno117ModStudio.Tests;

/// <summary>Mod-Projekte: Anlegen, ModOps, Metadaten, Paketierung, Installation und Profile.</summary>
[Trait(Kategorie.Name, Kategorie.ModProjekte)]
public sealed class ModProjektTests
{
    private readonly string root = Testordner.Neu();
    private string NewProject() => ModService.CreateProject(Path.Combine(root, "Projects"), Pruefung.Optionen);

    [Fact(DisplayName = "Bestehendes Projekt wird nicht überschrieben")]
    public void BestehendesProjektBleibt()
    {
        NewProject();
        Pruefung.Reject(() => ModService.CreateProject(Path.Combine(root, "Projects"), Pruefung.Optionen));
    }

    [Fact(DisplayName = "Pfad außerhalb des Projekts wird abgelehnt")]
    public void PfadAusserhalb() { string project = NewProject(); Pruefung.Reject(() => ModService.WriteText(project, "../outside.xml", "bad")); }

    [Fact(DisplayName = "Absolute Pfade werden abgelehnt")]
    public void AbsolutePfade() { string project = NewProject(); Pruefung.Reject(() => ModService.ResolveChild(project, Path.GetFullPath("outside.xml"))); }

    [Fact(DisplayName = "XML-Werte werden sicher maskiert")]
    public void XmlMaskierung()
    {
        var op = ModService.CreateModOp("replace", "19691", "/Values/Standard/Name", "Name", "Äcker & <Wasser>");
        var parsed = XElement.Parse(op.ToString());
        Assert.True(parsed.Element("Name")?.Value == "Äcker & <Wasser>", "XML-Wert ging verloren.");
    }

    [Fact(DisplayName = "Ungültige GUID wird abgelehnt")]
    public void UngueltigeGuid() => Pruefung.Reject(() => ModService.CreateModOp("merge", "not-a-guid", "/Values/Standard", "Name", "Test"));

    [Fact(DisplayName = "Remove erzeugt keinen neuen Inhalt")]
    public void RemoveOhneInhalt() => Assert.False(ModService.CreateModOp("remove", "123", "/Values/Standard/Name", "", "").Elements().Any(), "Remove hat unerwarteten Inhalt.");

    [Fact(DisplayName = "ModOps ergänzen erhält XML-Kommentare")]
    public void ModOpsErhaltenKommentare()
    {
        string project = NewProject();
        ModService.AppendModOp(project, ModService.CreateModOp("replace", "19691", "/Values/Standard/Name", "Name", "Mein Name"));
        var doc = XDocument.Load(Path.Combine(project, ModService.AssetsPath));
        Assert.True(doc.DescendantNodes().OfType<XComment>().Any() && doc.Descendants("ModOp").Count() == 1, "Kommentar oder ModOp fehlt.");
    }

    [Fact(DisplayName = "JSONC-Kommentare und nachgestellte Kommas")]
    public void JsoncWirdGelesen()
    {
        string file = Path.Combine(root, "modinfo.jsonc");
        File.WriteAllText(file, "{ // Kommentar\n\"Anno\":8,\"ModID\":\"https://example.org\",}");
        Assert.True(ModService.ReadMetadata(file)["ModID"]?.ToString() == "https://example.org", "JSONC oder URL falsch gelesen.");
    }

    [Fact(DisplayName = "Ungültiges XML wird gemeldet")]
    public void UngueltigesXml()
    {
        string project = NewProject();
        ModService.WriteText(project, "broken.xml", "<ModOps>");
        Assert.True(ModService.Validate(project).Any(i => i.IsError && i.File == "broken.xml"), "XML-Fehler wurde nicht erkannt.");
    }

    [Fact(DisplayName = "ZIP hat einen Mod-Hauptordner und keine Builddateien")]
    public void ZipStruktur()
    {
        string project = NewProject();
        ModService.WriteText(project, "bin/unused.txt", "ignore");
        string zipPath = Path.Combine(root, "mod.zip");
        ModService.Package(project, zipPath);
        using var zip = ZipFile.OpenRead(zipPath);
        Assert.True(zip.Entries.Any(e => e.FullName == Pruefung.Optionen.Id + "/modinfo.json") && !zip.Entries.Any(e => e.FullName.Contains("/bin/")), "Paketstruktur falsch.");
    }

    [Fact(DisplayName = "ZIP im Quellprojekt wird abgelehnt")]
    public void ZipImQuellprojekt() { string project = NewProject(); Pruefung.Reject(() => ModService.Package(project, Path.Combine(project, "recursive.zip"))); }

    [Fact(DisplayName = "Installation und Aktualisierung mit Sicherung")]
    public void InstallationMitSicherung()
    {
        string project = NewProject(), mods = Path.Combine(root, "mods");
        var first = ModService.Deploy(project, mods, false);
        string before = File.ReadAllText(Path.Combine(first.Target, "modinfo.json"));
        ModService.WriteText(project, "custom.txt", "neue Version");
        var update = ModService.Deploy(project, mods, true);
        Assert.True(update.Backup != null && File.ReadAllText(Path.Combine(update.Backup, "modinfo.json")) == before && File.Exists(Path.Combine(update.Target, "custom.txt")), "Sicherung oder Aktualisierung fehlt.");
    }

    [Fact(DisplayName = "Selbstinstallation wird abgelehnt")]
    public void Selbstinstallation() { string project = NewProject(); Pruefung.Reject(() => ModService.Deploy(project, Path.GetDirectoryName(project)!, true)); }

    /// <summary>Installierte Mod samt Aktualisierung und einer Kopie mit derselben ModID in einer Sammlung.</summary>
    private string ModsMitSammlung()
    {
        string project = NewProject(), mods = Path.Combine(root, "mods");
        ModService.Deploy(project, mods, false);
        ModService.WriteText(project, "custom.txt", "neue Version");
        ModService.Deploy(project, mods, true);
        ModService.CloneProject(project, Path.Combine(mods, "Sammlung"), "ZweiteMod");
        File.WriteAllText(Path.Combine(mods, "active-profile.txt"), "EnableNewMods\n# test-mod-alex\n");
        return mods;
    }

    [Fact(DisplayName = "Profilstatus und verschachtelte Sammlung")]
    public void ProfilUndSammlung()
    {
        var catalog = ModCatalog.Scan(ModsMitSammlung());
        Assert.True(catalog.Count == 2 && catalog.All(m => m.Activation == "Deaktiviert" && m.Health == "Doppelte ModID"), "Profil oder Sammlung falsch erkannt.");
    }

    [Fact(DisplayName = "Neues Profil über profile.txt")]
    public void ProfilZeiger()
    {
        string mods = ModsMitSammlung();
        Directory.CreateDirectory(Path.Combine(mods, "profiles"));
        File.WriteAllText(Path.Combine(mods, "profiles", "test.txt"), "test-mod-alex\n");
        File.WriteAllText(Path.Combine(mods, "profile.txt"), "profiles/test.txt");
        Assert.True(ModCatalog.Scan(mods).All(m => m.Activation == "Aktiv laut Profil"), "Profilzeiger wurde nicht berücksichtigt.");
    }

    [Fact(DisplayName = "Zweiteilige Mod-Versionen bleiben kompatibel")]
    public void ZweiteiligeVersionen()
    {
        string project = NewProject();
        var m = ModService.ReadMetadata(Path.Combine(project, "modinfo.json"));
        m["Version"] = "1.7";
        ModService.WriteText(project, "modinfo.json", m.ToJsonString());
        Assert.False(ModService.Validate(project).Any(i => i.IsError), "Vorhandene Mod mit älterem Versionsschema wurde blockiert.");
    }

    [Fact(DisplayName = "Erzeugte Modinfo enthält Deutsch und Spielschlüssel")]
    public void ModinfoDeutsch()
    {
        string project = NewProject();
        var metadata = ModService.ReadMetadata(Path.Combine(project, "modinfo.json"));
        Assert.True(metadata["Category"]?["German"]?.ToString() == "Spielablauf" && metadata["ModName"]?["German"]?.ToString() == Pruefung.Optionen.Name && metadata["Difficulty"]?.ToString() == "easier", "Deutsche Beschriftung oder Spielschlüssel fehlt.");
    }

    [Fact(DisplayName = "Falscher Spielordner wird als Installationsziel abgelehnt")]
    public void SpielordnerAlsZiel()
    {
        string project = NewProject();
        var game = new Spielordner();
        Pruefung.Reject(() => ModService.Deploy(project, game.Game, false));
    }

    [Fact(DisplayName = "Spiel-GUID als Patchziel bleibt erlaubt")]
    public void SpielGuidAlsPatchziel() =>
        Assert.True(ModService.CreateModOp("replace", "19691", "/Values/AqueductProducer/WaterVolumeSupply", "WaterVolumeSupply", "200").Attribute("GUID")?.Value == "19691", "Vorhandenes Spielasset wurde fälschlich blockiert.");
}
