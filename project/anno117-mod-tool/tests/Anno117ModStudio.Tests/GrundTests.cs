using Anno117ModStudio.Core;

namespace Anno117ModStudio.Tests;

/// <summary>Stufe 1: Bereinigung der eigenen Arbeitsdateien.</summary>
[Trait(Kategorie.Name, Kategorie.Grundlagen)]
public sealed class GrundlagenTests
{
    [Fact(DisplayName = "Papierkorbbereinigung schützt Wurzel und Nachbarpfade")]
    public void PapierkorbSchuetztWurzel()
    {
        string root = Testordner.Neu();
        Pruefung.Reject(() => WorkingFiles.Recycle(root, root));
        Pruefung.Reject(() => WorkingFiles.Recycle(root + "-fremd", root));
    }

    [Fact(DisplayName = "Gewöhnliche Prüfdateien werden wiederherstellbar bereinigt")]
    public void PruefdateienWerdenBereinigt()
    {
        string root = Testordner.Neu();
        string folder = Path.Combine(root, "Papierkorb mit Umlauten äöü"); Directory.CreateDirectory(folder);
        string file = Path.Combine(folder, "synthetisch.txt"); File.WriteAllText(file, "synthetisch");
        WorkingFiles.Recycle(file, root); Assert.False(File.Exists(file), "Prüfdatei blieb zurück.");
        WorkingFiles.Recycle(folder, root); Assert.False(Directory.Exists(folder), "Prüfordner blieb zurück.");
    }
}

/// <summary>Stufe 2: Ein neues Mod-Projekt entsteht vollständig und liest sich danach unverändert wieder ein.</summary>
[Trait(Kategorie.Name, Kategorie.Grundtest)]
public sealed class GrundtestTests
{
    [Fact(DisplayName = "Anlegen und Anno-117-Metadaten")]
    public void AnlegenUndMetadaten()
    {
        var options = Pruefung.Optionen;
        string project = ModService.CreateProject(Path.Combine(Testordner.Neu(), "Projects"), options);
        var meta = ModService.ReadMetadata(Path.Combine(project, "modinfo.json"));
        Assert.True(meta["Anno"]?.ToString() == "8" && meta["ModID"]?.ToString() == options.Id && ModService.Localized(meta["ModName"]) == options.Name, "Metadaten weichen ab.");
    }

    [Fact(DisplayName = "Keine Strukturfehler im neuen Projekt")]
    public void KeineStrukturfehler()
    {
        string project = ModService.CreateProject(Path.Combine(Testordner.Neu(), "Projects"), Pruefung.Optionen);
        Assert.False(ModService.Validate(project).Any(i => i.IsError), "Unerwarteter Strukturfehler.");
    }
}
