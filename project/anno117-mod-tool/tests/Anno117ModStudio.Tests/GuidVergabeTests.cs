using System.Xml.Linq;
using Anno117ModStudio.Core;

namespace Anno117ModStudio.Tests;

/// <summary>GUID-Vergabe: Bereiche, Vorschau ohne Reservierung, Kollisionsprüfung beim Speichern und Wiederherstellung nach Fehlern.</summary>
[Trait(Kategorie.Name, Kategorie.GuidVergabe)]
public sealed class GuidVergabeTests
{
    private readonly string root = Testordner.Neu();
    private readonly string project;
    private readonly string mods;
    private readonly string occupiedMod;
    private readonly string[] folders;

    /// <summary>Eigenes Projekt und ein Mods-Ordner mit deaktivierter Mod, die 2001000000 und den Bereich 2001000002–2001000004 belegt.</summary>
    public GuidVergabeTests()
    {
        project = ModService.CreateProject(Path.Combine(root, "Projects"), Pruefung.Optionen);
        mods = Path.Combine(root, "mods");
        Directory.CreateDirectory(Path.Combine(mods, "Sammlung", "-Deaktiviert"));
        occupiedMod = Path.Combine(mods, "Sammlung", "-Deaktiviert", "assets.include.xml");
        File.WriteAllText(occupiedMod, "<ModOps><Asset><Values><Standard><GUID>2001000000</GUID></Standard></Values></Asset><ModOp GUID='2001000002-2001000004' Type='remove'/></ModOps>");
        folders = [mods, Path.Combine(root, "Projects")];
    }

    private long ErstesAssetSpeichern() => AssetCreation.Save(project, "123", "Äcker & Höfe", "Fields", GuidRange.Personal, folders, [123]);

    [Fact(DisplayName = "Grenzen des Modding- und Privatbereichs")]
    public void Bereichsgrenzen() =>
        Assert.True(GuidPolicy.IsModdingGuid(1337471142) && GuidPolicy.IsModdingGuid(2147483647) && !GuidPolicy.IsModdingGuid(1337471141) && GuidPolicy.IsPersonalGuid(2001000000) && !GuidPolicy.IsPersonalGuid(2001010000), "GUID-Grenzen stimmen nicht.");

    [Fact(DisplayName = "Veröffentlichung findet nur den eigenen registrierten Block")]
    public void EigenerRegistrierterBlock()
    {
        var ranges = GuidRangeCatalog.Parse("| Name | Start ID | End ID |\n| Alex/Alternativ | 1.800.000.000 | 1.800.000.999 |\n| *Personal use* | 2.001.000.000 | 2.001.009.999 |\n| reserved for special cases | 2.147.480.000 | 2.147.483.647 |");
        Assert.True(GuidRangeCatalog.ForOwner(ranges, "alternativ").Single().Start == 1800000000 && GuidRangeCatalog.ForOwner(ranges, "NichtRegistriert").Count == 0 && GuidRangeCatalog.ForOwner(ranges, "Personal use").Count == 0 && GuidRangeCatalog.ForOwner(ranges, "reserved for special cases").Count == 0, "Fremder, privater oder besonderer Bereich wurde angeboten.");
    }

    [Fact(DisplayName = "GUID-Vorschau überspringt deaktivierte Mods und Bereichsselektoren")]
    public void VorschauUeberspringtBelegtes()
    {
        var preview = GuidAllocation.Scan(GuidRange.Personal, folders, [2001000001]);
        Assert.True(preview.NextGuid == 2001000005 && preview.FileCount >= 3, "Belegte GUID oder Bereich nicht erkannt.");
    }

    [Fact(DisplayName = "GUID-Vorschau verändert und reserviert nichts")]
    public void VorschauReserviertNichts()
    {
        string before = File.ReadAllText(Path.Combine(project, ModService.AssetsPath));
        var first = GuidAllocation.Scan(GuidRange.Personal, folders);
        var second = GuidAllocation.Scan(GuidRange.Personal, folders);
        Assert.True(first.NextGuid == second.NextGuid && before == File.ReadAllText(Path.Combine(project, ModService.AssetsPath)), "Eine Vorschau hat eine GUID verbraucht.");
    }

    [Fact(DisplayName = "Neues Asset bekommt erst beim Speichern GUID und beide Sprachdateien")]
    public void SpeichernVergibtGuid()
    {
        long allocated = ErstesAssetSpeichern();
        var xml = XDocument.Load(Path.Combine(project, ModService.AssetsPath));
        var asset = xml.Descendants("Asset").Single();
        Assert.True(allocated == 2001000001 && asset.Element("BaseAssetGUID")?.Value == "123" && asset.Element("Values")?.Element("Standard")?.Element("GUID")?.Value == allocated.ToString() && asset.Element("Values")?.Element("Text")?.Element("OasisId")?.Value == allocated.ToString(), "GUID, Ableitung oder Textverknüpfung fehlt.");
        foreach (var language in new[] { (AssetCreation.GermanTextsPath, "Äcker & Höfe"), (AssetCreation.EnglishTextsPath, "Fields") })
        {
            var text = XDocument.Load(Path.Combine(project, language.Item1)).Descendants("LineId").Single();
            Assert.True(text.Value == allocated.ToString() && text.Parent?.Element("Text")?.Value == language.Item2, "Sprachname oder LineID fehlt.");
        }
    }

    [Fact(DisplayName = "Speichern prüft neue Kollisionen nach der Vorschau erneut")]
    public void SpaeteKollision()
    {
        // Wie nach einem ersten gespeicherten Asset: die nächste freie GUID folgt erst hinter dem belegten Bereich.
        ErstesAssetSpeichern();
        long preview = GuidAllocation.Scan(GuidRange.Personal, folders).NextGuid;
        File.WriteAllText(Path.Combine(mods, "late.xml"), $"<ModOps><LineId>{preview}</LineId></ModOps>");
        long allocated = AssetCreation.Save(project, "123", "Neue Variante", "", GuidRange.Personal, folders, [123]);
        Assert.True(allocated == preview + 1 && XDocument.Load(Path.Combine(project, AssetCreation.EnglishTextsPath)).Descendants("LineId").Last().Parent?.Element("Text")?.Value == "Neue Variante", "Späte Kollision oder deutscher Ersatzname wurde nicht berücksichtigt.");
    }

    [Fact(DisplayName = "Nicht reguläres Mod-XML wird vollständig auf IDs geprüft")]
    public void NichtRegulaeresXml()
    {
        ErstesAssetSpeichern();
        long next = GuidAllocation.Scan(GuidRange.Personal, folders).NextGuid;
        File.WriteAllText(Path.Combine(mods, "broken.xml"), $"<ModOps><GUID>{next}</GUID>");
        var result = GuidAllocation.Scan(GuidRange.Personal, folders);
        Assert.True(result.NextGuid == next + 1 && result.TextFallbackCount == 1, "Kennung aus nicht regulärem XML übersehen.");
    }

    [Fact(DisplayName = "Fehlgeschlagenes Speichern stellt Dateien wieder her und verbraucht keine GUID")]
    public void FehlschlagStelltWiederHer()
    {
        string failedProject = ModService.CreateProject(Path.Combine(root, "Failure"), Pruefung.Optionen);
        string before = File.ReadAllText(Path.Combine(failedProject, ModService.AssetsPath));
        Directory.CreateDirectory(Path.Combine(failedProject, AssetCreation.EnglishTextsPath));
        long next = GuidAllocation.Scan(GuidRange.Personal, folders.Append(failedProject)).NextGuid;
        Pruefung.Reject(() => AssetCreation.Save(failedProject, "123", "Fehlversuch", "", GuidRange.Personal, folders, [123]));
        Assert.True(File.ReadAllText(Path.Combine(failedProject, ModService.AssetsPath)) == before && !File.Exists(Path.Combine(failedProject, AssetCreation.GermanTextsPath)) && GuidAllocation.Scan(GuidRange.Personal, folders.Append(failedProject)).NextGuid == next, "Teiländerung oder verbrauchte GUID nach Fehler.");
    }

    [Fact(DisplayName = "Zwei gleichzeitige Speichervorgänge erhalten verschiedene GUIDs")]
    public async Task ParalleleVergabe()
    {
        var results = await Task.WhenAll(Enumerable.Range(1, 2).Select(n => Task.Run(() => AssetCreation.Save(project, "123", "Parallel " + n, "", GuidRange.Personal, folders, [123]))));
        Assert.True(results.Distinct().Count() == 2, "Parallele Vergabe kollidiert.");
    }

    [Fact(DisplayName = "Öffentlicher Block und erschöpfter Bereich bleiben begrenzt")]
    public void BereichBleibtBegrenzt()
    {
        var tiny = new GuidRange(1800000000, 1800000001, "Prüfung");
        Assert.True(GuidAllocation.Scan(tiny, [], [1800000000]).NextGuid == 1800000001, "Eigener Block wird nicht verwendet.");
        Pruefung.Reject(() => GuidAllocation.Scan(tiny, [], [1800000000, 1800000001]));
        Pruefung.Reject(() => GuidAllocation.Scan(new(2000999999, 2001000001, "Falsch"), []));
    }

    [Fact(DisplayName = "Vorhandene Mods bleiben bei der GUID-Vergabe unverändert")]
    public void VorhandeneModsBleiben()
    {
        ErstesAssetSpeichern();
        Assert.True(File.ReadAllText(occupiedMod).Contains("<GUID>2001000000</GUID>") && !File.ReadAllText(occupiedMod).Contains("Äcker"), "Vorhandene Mod wurde verändert.");
    }
}
