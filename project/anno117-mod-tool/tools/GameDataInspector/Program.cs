// Diagnosewerkzeug für echte Spieldaten (nur lesend): GUID-Vorschau über Mod-Ordner, Index einer
// Spielinstallation mit Stichproben bekannter Inhalte und Einsicht in RDA-Archive. Automatische
// Prüfungen verwenden ausschließlich synthetische Daten (tests/Anno117ModStudio.Tests/).
using Anno117ModStudio.Core;

if (args is ["--scan-guids", .. var folders])
{
    Console.WriteLine(GuidAllocation.Scan(GuidRange.Personal, folders));
    return 0;
}

if (args is ["--index-game", var gamePath, var cacheRoot])
{
    var index = GameAssetIndex.Build(gamePath, cacheRoot);
    Console.WriteLine($"{index.Assets.Count} Assets aus {index.Manifest.ArchiveCount} berücksichtigten Archiven; aktuell: {index.IsCurrent}.");
    Console.WriteLine($"{index.Assets.Count(a => a.IsVisibleByDefault)} Spielinhalte; {index.Assets.Count(a => a.IsTechnicalHelper)} technische Hilfsbausteine; {index.Assets.Count(a => a.EditableValueCount > 0)} Assets mit erkannten Zahlenfeldern.");
    foreach (var group in index.Assets.GroupBy(a => a.Category).OrderBy(g => g.Key)) Console.WriteLine($"{group.Key}: {group.Count()}");
    Console.WriteLine(System.Text.Json.JsonSerializer.Serialize(index.Manifest));
    foreach (var asset in index.Search("Aquädukt").Take(12)) Console.WriteLine($"{asset.Guid} | {asset.Name} | {asset.InternalName} | {asset.Template}");
    var known = index.Search("19691").FirstOrDefault(a => a.Guid == "19691") ?? throw new Exception("Erwartete Basis-GUID wurde nicht gefunden.");
    if (index.Assets.Any(a => string.IsNullOrWhiteSpace(a.Name) || string.IsNullOrWhiteSpace(a.InternalName))) throw new Exception("Leere Namensspalten im Index.");
    foreach (string guid in new[] { "44464", "90996", "90997", "90998" })
    {
        var asset = index.Assets.Single(a => a.Guid == guid);
        Console.WriteLine($"Namensprüfung {guid}: {asset.Name} | {asset.InternalName}");
    }
    if (!index.Properties(known.Guid).Any(p => p.Path == "/Values/AqueductProducer/WaterVolumeSupply")) throw new Exception("Eigenschaftspfad wurde nicht gefunden.");
    var cached = GameAssetIndex.LoadCache(cacheRoot) ?? throw new Exception("Cache konnte nicht geladen werden.");
    if (cached.Assets.Count != index.Assets.Count) throw new Exception("Cache-Inhalt weicht ab.");
    foreach (string query in new[] { "Holzfäller", "Ziegelei" })
    {
        var matches = index.Search(query);
        if (!matches.Any(a => a.IsVisibleByDefault)) throw new Exception($"Spielinhalt fehlt in der Standardsicht: {query}");
        if (!matches.Any(a => a.Category == "Produktion und Farmmodule")) throw new Exception($"Produktionsgebäude fehlt: {query}");
        foreach (var asset in matches.OrderByDescending(a => a.Category == "Produktion und Farmmodule").Take(8)) Console.WriteLine($"Filterprüfung {query}: {asset.Guid} | {asset.Name} | {asset.Category} | {asset.EditableValueCount} Zahlenfelder");
    }
    var items = index.Assets.Where(a => a.Template is "Item" or "ItemWithBoost" or "ItemQuest" or "ItemWithUI").ToList();
    if (items.Count == 0 || items.Any(a => !a.IsVisibleByDefault || a.Category != "Items und Spezialisten")) throw new Exception("Ein Item fehlt in der Standardsicht.");
    Console.WriteLine($"Filterprüfung Items: {items.Count} von {items.Count} sichtbar.");
    var production = index.Assets.Where(a => a.Template.StartsWith("Production", StringComparison.Ordinal) || a.Template is "SlotFactoryBuilding7" or "ModuleField" or "ModulePolygonField" or "ModuleMarshField" or "ModuleIrrigatedPasture").ToList();
    if (production.Any(a => !a.IsVisibleByDefault || a.Category != "Produktion und Farmmodule")) throw new Exception("Ein Betrieb oder Farmmodul fehlt in der Produktionskategorie.");
    Console.WriteLine($"Filterprüfung Betriebe, Produktionsketten und Farmmodule: {production.Count} von {production.Count} sichtbar.");
    var gabrias = index.Assets.Single(a => a.Guid == "160093");
    var gabriasRows = index.Search(gabrias.Name).Where(a => a.IsVisibleByDefault && a.Name == gabrias.Name).ToList();
    if (gabriasRows.Count != 1 || gabriasRows[0].Guid != gabrias.Guid) throw new Exception("Gabrias wird nicht als ein gemeinsamer Spieleintrag angeboten.");
    var bonusValues = index.EditingProperties(gabrias.Guid).Where(p => p.IsRecommended).ToList();
    foreach (string guid in new[] { "160094", "160095", "166612", "166614", "166468" })
        if (!bonusValues.Any(p => p.SourceGuid == guid)) throw new Exception($"Bonus fehlt bei Gabrias: {guid}");
    foreach (var property in bonusValues) Console.WriteLine($"Gabrias: {property.Role} | {property.EditingLabel} | {property.Value} | Ziel {property.SourceGuid} | weitere Nutzer {property.OtherOwnerCount}");
    var prestige = bonusValues.Single(p => p.SourceGuid == "166612" && p.Path.EndsWith("/Prestige/AmountOrPercent/Value"));
    if (new AssetSelection(gabrias, prestige).CreatePatch("3").Attribute("GUID")?.Value != "166612") throw new Exception("Bonusänderung trifft die falsche GUID.");
    foreach (var group in index.Assets.Where(a => a.Category == "Weitere Spielinhalte").GroupBy(a => a.Template)) Console.WriteLine($"Offene Fachkategorie: {group.Key} ({group.Count()})");
    return 0;
}

if (args is ["--inspect-rda", var archivePath, ..])
{
    using var archive = new RdaArchive(archivePath);
    Console.WriteLine($"{archive.Files.Count()} Dateien im Archiv.");
    foreach (string file in archive.Files.Where(p => p.Contains("assets.xml") || p.Contains("texts_german") || p.Contains("texts_english") || p.Contains("templates.xml")).Take(25)) Console.WriteLine(file);
    if (args.Length >= 4)
    {
        byte[] bytes = archive.ReadFile(args[2]) ?? throw new Exception("Datei nicht gefunden.");
        File.WriteAllBytes(args[3], bytes);
        Console.WriteLine($"{bytes.Length} Bytes gelesen: {args[2]}");
    }
    return 0;
}

Console.Error.WriteLine("Aufruf: --scan-guids <Ordner>… | --index-game <Spielordner> <Cache-Ordner> | --inspect-rda <Archiv> [<Datei im Archiv> <Zieldatei>]");
return 2;
