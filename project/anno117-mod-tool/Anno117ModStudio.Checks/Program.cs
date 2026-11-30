using Anno117ModStudio.Core;
using System.IO.Compression;
using System.Text.Json.Nodes;
using System.Xml.Linq;

if (args is ["--scan-guids", .. var folders])
{
    Console.WriteLine(GuidAllocation.Scan(GuidRange.Personal, folders));
    return;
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
    return;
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
    return;
}

string testRoot = Path.Combine(Path.GetTempPath(), "Anno117ModStudio-Checks-" + Guid.NewGuid().ToString("N"));
Directory.CreateDirectory(testRoot);
int passed = 0;
void Check(string name, Action test)
{
    try { test(); passed++; Console.WriteLine("OK  " + name); }
    catch (Exception e) { Console.Error.WriteLine("FEHLER  " + name + ": " + e.Message); Environment.ExitCode = 1; }
}
void Require(bool condition, string message) { if (!condition) throw new Exception(message); }
void Reject(Action action) { try { action(); } catch (Exception e) when (e is InvalidDataException or IOException or UnauthorizedAccessException or System.Xml.XmlException) { return; } throw new Exception("Ungültige Aktion wurde akzeptiert."); }
var options = new NewModOptions("Mühlen & Äcker", "test-mod-alex", "Alex", "1.0", "Gameplay", "easier", "Größere Höfe", false, false, true, true);
string project = ModService.CreateProject(Path.Combine(testRoot, "Projects"), options);
Check("Anlegen und Anno-117-Metadaten", () => { var meta = ModService.ReadMetadata(Path.Combine(project, "modinfo.json")); Require(meta["Anno"]?.ToString() == "8" && meta["ModID"]?.ToString() == options.Id && ModService.Localized(meta["ModName"]) == options.Name, "Metadaten weichen ab."); });
Check("Keine Strukturfehler im neuen Projekt", () => Require(!ModService.Validate(project).Any(i => i.IsError), "Unerwarteter Strukturfehler."));
Check("Bestehendes Projekt wird nicht überschrieben", () => Reject(() => ModService.CreateProject(Path.Combine(testRoot, "Projects"), options)));
Check("Pfad außerhalb des Projekts wird abgelehnt", () => Reject(() => ModService.WriteText(project, "../outside.xml", "bad")));
Check("Absolute Pfade werden abgelehnt", () => Reject(() => ModService.ResolveChild(project, Path.GetFullPath("outside.xml"))));
Check("XML-Werte werden sicher maskiert", () => { var op = ModService.CreateModOp("replace", "19691", "/Values/Standard/Name", "Name", "Äcker & <Wasser>"); var parsed = XElement.Parse(op.ToString()); Require(parsed.Element("Name")?.Value == "Äcker & <Wasser>", "XML-Wert ging verloren."); });
Check("Ungültige GUID wird abgelehnt", () => Reject(() => ModService.CreateModOp("merge", "not-a-guid", "/Values/Standard", "Name", "Test")));
Check("Remove erzeugt keinen neuen Inhalt", () => Require(!ModService.CreateModOp("remove", "123", "/Values/Standard/Name", "", "").Elements().Any(), "Remove hat unerwarteten Inhalt."));
Check("ModOps ergänzen erhält XML-Kommentare", () => { ModService.AppendModOp(project, ModService.CreateModOp("replace", "19691", "/Values/Standard/Name", "Name", "Mein Name")); var doc = XDocument.Load(Path.Combine(project, ModService.AssetsPath)); Require(doc.DescendantNodes().OfType<XComment>().Any() && doc.Descendants("ModOp").Count() == 1, "Kommentar oder ModOp fehlt."); });
Check("JSONC-Kommentare und nachgestellte Kommas", () => { string file = Path.Combine(testRoot, "modinfo.jsonc"); File.WriteAllText(file, "{ // Kommentar\n\"Anno\":8,\"ModID\":\"https://example.org\",}"); Require(ModService.ReadMetadata(file)["ModID"]?.ToString() == "https://example.org", "JSONC oder URL falsch gelesen."); });
Check("Ungültiges XML wird gemeldet", () => { ModService.WriteText(project, "broken.xml", "<ModOps>"); Require(ModService.Validate(project).Any(i => i.IsError && i.File == "broken.xml"), "XML-Fehler wurde nicht erkannt."); File.Delete(Path.Combine(project, "broken.xml")); });
Check("ZIP hat einen Mod-Hauptordner und keine Builddateien", () => { ModService.WriteText(project, "bin/unused.txt", "ignore"); string zipPath = Path.Combine(testRoot, "mod.zip"); ModService.Package(project, zipPath); using var zip = ZipFile.OpenRead(zipPath); Require(zip.Entries.Any(e => e.FullName == options.Id + "/modinfo.json") && !zip.Entries.Any(e => e.FullName.Contains("/bin/")), "Paketstruktur falsch."); });
Check("ZIP im Quellprojekt wird abgelehnt", () => Reject(() => ModService.Package(project, Path.Combine(project, "recursive.zip"))));
string mods = Path.Combine(testRoot, "mods");
Check("Installation und Aktualisierung mit Sicherung", () => { var first = ModService.Deploy(project, mods, false); string before = File.ReadAllText(Path.Combine(first.Target, "modinfo.json")); ModService.WriteText(project, "custom.txt", "neue Version"); var update = ModService.Deploy(project, mods, true); Require(update.Backup != null && File.ReadAllText(Path.Combine(update.Backup, "modinfo.json")) == before && File.Exists(Path.Combine(update.Target, "custom.txt")), "Sicherung oder Aktualisierung fehlt."); });
Check("Selbstinstallation wird abgelehnt", () => Reject(() => ModService.Deploy(project, Path.GetDirectoryName(project)!, true)));
Check("Profilstatus und verschachtelte Sammlung", () => { string collection = Path.Combine(mods, "Sammlung"); ModService.CloneProject(project, collection, "ZweiteMod"); File.WriteAllText(Path.Combine(mods, "active-profile.txt"), "EnableNewMods\n# test-mod-alex\n"); var catalog = ModCatalog.Scan(mods); Require(catalog.Count == 2 && catalog.All(m => m.Activation == "Deaktiviert" && m.Health == "Doppelte ModID"), "Profil oder Sammlung falsch erkannt."); });
Check("Neues Profil über profile.txt", () => { Directory.CreateDirectory(Path.Combine(mods, "profiles")); File.WriteAllText(Path.Combine(mods, "profiles", "test.txt"), "test-mod-alex\n"); File.WriteAllText(Path.Combine(mods, "profile.txt"), "profiles/test.txt"); Require(ModCatalog.Scan(mods).All(m => m.Activation == "Aktiv laut Profil"), "Profilzeiger wurde nicht berücksichtigt."); });
Check("Zweiteilige Mod-Versionen bleiben kompatibel", () => { var m = ModService.ReadMetadata(Path.Combine(project, "modinfo.json")); m["Version"] = "1.7"; ModService.WriteText(project, "modinfo.json", m.ToJsonString()); Require(!ModService.Validate(project).Any(i => i.IsError), "Vorhandene Mod mit älterem Versionsschema wurde blockiert."); });

byte[] EncodeRda(byte[] input, uint flags)
{
    byte[] data = input.ToArray();
    if ((flags & 1) != 0)
    {
        using var buffer = new MemoryStream();
        using (var zip = new System.IO.Compression.ZLibStream(buffer, CompressionLevel.Optimal, true)) zip.Write(data);
        data = buffer.ToArray();
    }
    if ((flags & 2) != 0)
    {
        uint seed = 0x71C71C71;
        for (int i = 0; i + 1 < data.Length; i += 2)
        {
            seed = unchecked(seed * 214013 + 2531011);
            ushort word = System.Buffers.Binary.BinaryPrimitives.ReadUInt16LittleEndian(data.AsSpan(i, 2));
            System.Buffers.Binary.BinaryPrimitives.WriteUInt16LittleEndian(data.AsSpan(i, 2), (ushort)(word ^ ((seed >> 16) & 0x7FFF)));
        }
    }
    return data;
}
void WriteArchive(string path, Dictionary<string, string> content, uint flags = 0)
{
    Directory.CreateDirectory(Path.GetDirectoryName(path)!);
    using var file = new MemoryStream();
    using var output = new BinaryWriter(file, System.Text.Encoding.UTF8, true);
    output.Write(new byte[792]);
    using var directory = new MemoryStream();
    using var names = new BinaryWriter(directory, System.Text.Encoding.UTF8, true);
    using var resident = new MemoryStream();
    foreach (var item in content)
    {
        byte[] plain = System.Text.Encoding.UTF8.GetBytes(item.Value);
        bool memory = (flags & 4) != 0;
        ulong offset = (ulong)(memory ? resident.Position : file.Position);
        byte[] packed = memory ? plain : EncodeRda(plain, flags);
        if (memory) resident.Write(plain); else output.Write(packed);
        byte[] name = new byte[520];
        System.Text.Encoding.Unicode.GetBytes(item.Key).CopyTo(name, 0);
        names.Write(name); names.Write(offset); names.Write((ulong)packed.Length); names.Write((ulong)plain.Length); names.Write(0UL); names.Write(0UL);
    }
    byte[] bulk = EncodeRda(resident.ToArray(), flags);
    if ((flags & 4) != 0) output.Write(bulk);
    byte[] packedNames = EncodeRda(directory.ToArray(), flags);
    output.Write(packedNames);
    if ((flags & 4) != 0) { output.Write((ulong)bulk.Length); output.Write((ulong)resident.Length); }
    ulong block = (ulong)file.Position;
    output.Write(flags); output.Write((uint)content.Count); output.Write((ulong)packedNames.Length); output.Write((ulong)directory.Length); output.Write(ulong.MaxValue);
    file.Position = 0; output.Write(System.Text.Encoding.ASCII.GetBytes("Resource File V2.2"));
    file.Position = 784; output.Write(block);
    File.WriteAllBytes(path, file.ToArray());
}

foreach (uint flags in new uint[] { 0, 3, 5, 7 })
    Check($"RDA lesen: Flags {flags} (Kompression, Kodierung, Speicherblock)", () =>
    {
        string file = Path.Combine(testRoot, $"fixture-{flags}.rda");
        WriteArchive(file, new() { ["data/test.xml"] = "<Text>Äcker &amp; Mühlen</Text>" }, flags);
        using var archive = new RdaArchive(file);
        Require(System.Text.Encoding.UTF8.GetString(archive.ReadFile("data/test.xml")!) == "<Text>Äcker &amp; Mühlen</Text>", "Archivinhalt falsch.");
    });
Check("Unbekannte Archivformate werden abgelehnt", () => { string file = Path.Combine(testRoot, "invalid.rda"); File.WriteAllText(file, "not a supported RDA file"); Reject(() => { using var archive = new RdaArchive(file); }); });
string fixtureGame = Path.Combine(testRoot, "game"), fixtureCache = Path.Combine(testRoot, "cache");
string fixtureAssets = "<AssetList><Groups><Group><Assets><Asset><Template>Warehouse</Template><Values><Standard><GUID>123</GUID><Name>Warehouse Roman</Name></Standard><Text><OasisId>-1</OasisId></Text><Storage><Capacity>100</Capacity></Storage></Values></Asset></Assets></Group></Groups></AssetList>";
string fixtureTexts = "<TextExport><Texts><Text><LineId>-1</LineId><Text>Lagerhaus</Text></Text></Texts></TextExport>";
string fixtureTemplates = "<Templates><Template><Name>Warehouse</Name><Properties><Building/><Warehouse/></Properties></Template><Template><Name>TemplateOnlyFactory</Name><Properties><Factory7/><FactoryBase/></Properties></Template></Templates>";
WriteArchive(Path.Combine(fixtureGame, "maindata", "config.rda"), new() { [ModService.AssetsPath] = fixtureAssets, ["data/base/config/gui/texts_german.xml"] = fixtureTexts, ["data/base/config/export/templates.xml"] = fixtureTemplates }, 3);
WriteArchive(Path.Combine(fixtureGame, "maindata", "zz_patchfiles_300.rda"), new() { [ModService.AssetsPath] = fixtureAssets.Replace("<Capacity>100</Capacity>", "<Capacity>200</Capacity>") }, 7);
Check("Neueste Patchfassung, deutscher Name und Pfadübernahme", () =>
{
    var index = GameAssetIndex.LoadCurrent(fixtureGame, fixtureCache);
    Require(index.Search("lagerhaus").Single().Guid == "123" && index.Properties("123").Single(p => p.Element == "Capacity").Value == "200" && index.Manifest.Sources[ModService.AssetsPath] == "zz_patchfiles_300.rda", "Patchvorrang oder deutsche Benennung fehlt.");
});
Check("Unveränderte Archive verwenden den aktuellen Cache", () =>
{
    var first = GameAssetIndex.LoadCache(fixtureCache)!;
    var current = GameAssetIndex.LoadCurrent(fixtureGame, fixtureCache);
    Require(first.Manifest.IndexedAt == current.Manifest.IndexedAt, "Cache wurde unnötig neu erstellt.");
});
Check("Neue Archive werden automatisch berücksichtigt", () =>
{
    WriteArchive(Path.Combine(fixtureGame, "maindata", "zz_patchfiles_310.rda"), new() { [ModService.AssetsPath] = fixtureAssets.Replace("<Capacity>100</Capacity>", "<Capacity>300</Capacity>") });
    var current = GameAssetIndex.LoadCurrent(fixtureGame, fixtureCache);
    Require(current.Properties("123").Single(p => p.Element == "Capacity").Value == "300", "Neues Archiv wurde nicht eingelesen.");
});
Check("Bearbeitung speichert ModOps und lässt Spielarchive unverändert", () =>
{
    string before = GameAssetIndex.Fingerprint(fixtureGame);
    ModService.AppendModOp(project, ModService.CreateModOp("replace", "123", "/Values/Storage/Capacity", "Capacity", "600"));
    Require(GameAssetIndex.Fingerprint(fixtureGame) == before && XDocument.Load(Path.Combine(project, ModService.AssetsPath)).Descendants("ModOp").Any(op => op.Attribute("GUID")?.Value == "123"), "Spielarchiv wurde verändert oder Mod-Patch fehlt.");
});
Check("Deutsche Feldbezeichnungen und technische Übersetzung", () => Require(AssetLanguage.PropertyLabel("/Values/AqueductProducer/WaterVolumeSupply") == "Wasserversorgung" && AssetLanguage.TechnicalName("Roman Warehouse") == "Römisch Lagerhaus", "Bezeichnung fehlt."));
Check("Grenzen des Modding- und Privatbereichs", () => Require(GuidPolicy.IsModdingGuid(1337471142) && GuidPolicy.IsModdingGuid(2147483647) && !GuidPolicy.IsModdingGuid(1337471141) && GuidPolicy.IsPersonalGuid(2001000000) && !GuidPolicy.IsPersonalGuid(2001010000), "GUID-Grenzen stimmen nicht."));
Check("Spiel-GUID als Patchziel bleibt erlaubt", () => Require(ModService.CreateModOp("replace", "19691", "/Values/AqueductProducer/WaterVolumeSupply", "WaterVolumeSupply", "200").Attribute("GUID")?.Value == "19691", "Vorhandenes Spielasset wurde fälschlich blockiert."));
Check("Erzeugte Modinfo enthält Deutsch und Spielschlüssel", () => { var metadata = ModService.ReadMetadata(Path.Combine(project, "modinfo.json")); Require(metadata["Category"]?["German"]?.ToString() == "Spielablauf" && metadata["ModName"]?["German"]?.ToString() == options.Name && metadata["Difficulty"]?.ToString() == "easier", "Deutsche Beschriftung oder Spielschlüssel fehlt."); });
Check("Falscher Spielordner wird als Installationsziel abgelehnt", () => Reject(() => ModService.Deploy(project, fixtureGame, false)));
Check("Geerbte und unbenannte Assets haben lesbare Namen", () =>
{
    string extra = "<Asset><BaseAssetGUID>123</BaseAssetGUID><Values><Standard><GUID>124</GUID></Standard></Values></Asset><Asset><Template>Decision</Template><Values><Standard><GUID>125</GUID></Standard></Values></Asset>" +
        "<Asset><Template>Item</Template><Values><Standard><GUID>126</GUID><Name>Specialist</Name></Standard><Item><Rarity>Rare</Rarity></Item></Values></Asset>" +
        "<Asset><Template>TemplateOnlyFactory</Template><Values><Standard><GUID>127</GUID></Standard></Values></Asset>" +
        "<Asset><BaseAssetGUID>127</BaseAssetGUID><Values><Standard><GUID>128</GUID></Standard></Values></Asset>" +
        "<Asset><Template>FutureUnknownContent</Template><Values><Standard><GUID>129</GUID></Standard></Values></Asset>" +
        "<Asset><BaseAssetGUID>131</BaseAssetGUID><Values><Standard><GUID>130</GUID></Standard></Values></Asset><Asset><BaseAssetGUID>130</BaseAssetGUID><Values><Standard><GUID>131</GUID></Standard></Values></Asset>";
    WriteArchive(Path.Combine(fixtureGame, "maindata", "zz_patchfiles_320.rda"), new() { [ModService.AssetsPath] = fixtureAssets.Replace("</Assets>", extra + "</Assets>") });
    var index = GameAssetIndex.LoadCurrent(fixtureGame, fixtureCache);
    var inherited = index.Assets.Single(a => a.Guid == "124");
    Require(inherited.Name == "Lagerhaus" && inherited.InternalName == "Warehouse Roman" && index.Assets.All(a => !string.IsNullOrWhiteSpace(a.Name) && !string.IsNullOrWhiteSpace(a.InternalName)), "Geerbter Name oder gekennzeichneter Ersatz fehlt.");
});
Check("Filter erkennt Spielwerte statt Kennungen", () => Require(AssetRelevance.IsRecommended("/Values/Storage/Capacity", "100") && !AssetRelevance.IsRecommended("/Values/Standard/GUID", "123") && !AssetRelevance.IsRecommended("/Values/Quest/Value", "100"), "Technischer Wert wurde als Spielwert eingeordnet."));
Check("Relevanzfilter trennt Lagergebäude und Hilfsasset", () =>
{
    var index = GameAssetIndex.LoadCurrent(fixtureGame, fixtureCache);
    Require(index.Assets.Single(a => a.Guid == "123").IsVisibleByDefault && !index.Assets.Single(a => a.Guid == "125").IsVisibleByDefault, "Hilfsasset wurde in die Standardsicht aufgenommen.");
});
Check("Geerbte Spielinhalte bleiben ohne eigene Zahlenfelder sichtbar", () =>
{
    var index = GameAssetIndex.LoadCurrent(fixtureGame, fixtureCache);
    var child = index.Assets.Single(a => a.Guid == "124");
    Require(child.IsVisibleByDefault && child.Category == "Lager und Logistik" && child.EditableValueCount == 0, "Geerbtes Lagergebäude wurde ausgeblendet.");
});
Check("Items und reine Vorlagenkomponenten brauchen keine Zahlenfelder", () =>
{
    var index = GameAssetIndex.LoadCurrent(fixtureGame, fixtureCache);
    Require(index.Assets.Single(a => a.Guid == "126") is { IsVisibleByDefault: true, Category: "Items und Spezialisten", EditableValueCount: 0 } &&
        new[] { "127", "128" }.All(id => index.Assets.Single(a => a.Guid == id) is { IsVisibleByDefault: true, Category: "Produktion und Farmmodule" }), "Item oder Vorlagenvererbung wurde übersehen.");
});
Check("Neue Vorlagen und Vererbungszyklen werden nicht still ausgeblendet", () =>
{
    var index = GameAssetIndex.LoadCurrent(fixtureGame, fixtureCache);
    Require(new[] { "129", "130", "131" }.All(id => index.Assets.Single(a => a.Guid == id).IsVisibleByDefault), "Unbekannter Spielinhalt wurde ausgeblendet oder Vererbung nicht beendet.");
});
Check("Ablaufvorlage mit zusätzlicher Produktionskomponente bleibt sichtbar", () => Require(!AssetRelevance.Classify("Sequence", ["Standard", "Sequence", "Factory7"]).IsTechnicalHelper, "Spielkomponente wurde vom Ablaufnamen verdrängt."));
Check("Itemfilter und Fabrikboni werden nicht mit Items und Betrieben verwechselt", () => Require(AssetRelevance.Classify("ItemFilter", ["ItemFilter"]).Category == "Oberfläche und Baumenüs" && AssetRelevance.Classify("BuildingBuff", ["Buff", "FactoryUpgrade"]).Category == "Boni und Effekte", "Teilzeichenfolge führte zu einer falschen Kategorie."));
Check("Auftragsziele, Dialoge und Funktionen bleiben bearbeitbar", () => Require(new[] { ("Objective", "QuestComponent"), ("SequenceCharNotif", "Sequence"), ("Function", "Function") }.All(p => !AssetRelevance.Classify(p.Item1, [p.Item2]).IsTechnicalHelper), "Auftragsinhalt wurde ausgeblendet."));
Check("Effektverknüpfungen folgen keinen Waren, Symbolen oder Zielgebäuden", () => Require(AssetEffects.LinkRole("/Values/Effect/Buffs/Item[2]/GUID") == "Grundbonus" && AssetEffects.LinkRole("/Values/Effect/Targets/Item/GUID") == null && AssetEffects.LinkRole("/Values/FactoryBase/FactoryOutputs/Item/Product") == null && AssetEffects.LinkRole("/Values/Standard/IconFilename") == null, "Fremdes Asset wurde als Teilbonus eingeordnet."));
Check("Verknüpfte Boni bleiben nach Rolle getrennt und Zyklen enden", () =>
{
    var effects = AssetEffects.Traverse("1", new Dictionary<string, RelatedEffect[]> { ["1"] = [new("2", "Grundbonus"), new("3", "Verstärkter Bonus")], ["2"] = [new("4", "Grundbonus")], ["3"] = [new("4", "Grundbonus")], ["4"] = [new("1", "Grundbonus")] });
    Require(effects.Count == 3 && effects.Single(e => e.Guid == "4").Role.Contains("Grundbonus") && effects.Single(e => e.Guid == "4").Role.Contains("Verstärkter Bonus"), "Rolle fehlt oder Effektzyklus wurde nicht beendet.");
});
Check("Bonuswerte werden auf ihrer Quell-GUID gepatcht", () =>
{
    var root = new AssetRecord("123", "Spezialist", "Specialist", "Item", "", "");
    var property = new AssetProperty("/Values/FactoryUpgrade/AdditionalOutput/Item/Amount", "Amount", "1") { SourceGuid = "456", Role = "Grundbonus" };
    var selection = new AssetSelection(root, property);
    Require(selection.CreatePatch("2").Attribute("GUID")?.Value == "456" && selection.CreatePatch("2").Element("Amount")?.Value == "2", "Patch wurde auf das Item statt auf seinen Bonus geschrieben.");
    Reject(() => new AssetSelection(root, new("/Values/Standard/GUID", "GUID", "123")).CreatePatch("999"));
});
Check("Zusatzproduktion und Attributboni werden erkannt, Referenzen nicht", () => Require(AssetRelevance.IsRecommended("/Values/FactoryUpgrade/AdditionalOutput/Item/Amount", "1") && AssetRelevance.IsRecommended("/Values/BuildingUpgrade/AdditionalAttributes/Prestige/AmountOrPercent/Value", "2") && !AssetRelevance.IsRecommended("/Values/FactoryUpgrade/AdditionalOutput/Item/Product", "31698"), "Bonus oder Referenz falsch eingeordnet."));
Check("Relevanzfilter erkennt typische Werte der installierten Mods", () => Require(AssetRelevance.IsRecommended("/Values/Movement/BaseSpeed", "4.77") && AssetRelevance.IsRecommended("/Values/Warehouse/WarehouseStorage/StorageMax", "100") && AssetRelevance.IsRecommended("/Values/ModuleOwner/ModuleLimits/Main/Limit", "40") && AssetRelevance.IsRecommended("/Values/FactoryBase/FactoryOutputs/Item/Amount", "2"), "Eine typische Mod-Einstellung fehlt im Filter."));
string effectAssets = """
<Asset><Template>ItemWithBoost</Template><Values><Standard><GUID>133</GUID><Name>Specialist One</Name></Standard><Text><OasisId>-1</OasisId></Text><Item/><Effect><Buffs><Item><GUID>135</GUID></Item></Buffs><Targets><Item><GUID>136</GUID></Item></Targets></Effect><ItemWithBoost><BoostBuffs><Item><GUID>137</GUID></Item></BoostBuffs></ItemWithBoost></Values></Asset>
<Asset><Template>Item</Template><Values><Standard><GUID>134</GUID><Name>Specialist Two</Name></Standard><Text><OasisId>-1</OasisId></Text><Item/><Effect><Buffs><Item><GUID>135</GUID></Item></Buffs></Effect></Values></Asset>
<Asset><Template>BuildingBuff</Template><Values><Standard><GUID>135</GUID><Name>Shared Buff</Name></Standard><Buff/><BuildingUpgrade><AdditionalAttributes><Prestige><AmountOrPercent><Value>2</Value><Percental>1</Percental></AmountOrPercent></Prestige></AdditionalAttributes></BuildingUpgrade></Values></Asset>
<Asset><Template>Production</Template><Values><Standard><GUID>136</GUID><Name>Target Factory</Name></Standard><FactoryBase><CycleTime>30</CycleTime></FactoryBase></Values></Asset>
<Asset><Template>BuildingBuff</Template><Values><Standard><GUID>137</GUID><Name>Boosted Buff</Name></Standard><Buff/><BuildingUpgrade><AdditionalAttributes><Prestige><AmountOrPercent><Value>4</Value><Percental>0</Percental></AmountOrPercent></Prestige></AdditionalAttributes></BuildingUpgrade></Values></Asset>
""";
WriteArchive(Path.Combine(fixtureGame, "maindata", "zz_patchfiles_330.rda"), new() { [ModService.AssetsPath] = fixtureAssets.Replace("</Assets>", effectAssets + "</Assets>") });
var relationIndex = GameAssetIndex.LoadCurrent(fixtureGame, fixtureCache);
Check("Gleichnamige Spezialisten bleiben eigenständig, verknüpfte Boni werden zugeordnet", () => Require(relationIndex.Assets.Single(a => a.Guid == "133").IsVisibleByDefault && relationIndex.Assets.Single(a => a.Guid == "134").IsVisibleByDefault && !relationIndex.Assets.Single(a => a.Guid == "135").IsVisibleByDefault && relationIndex.RelatedEffects("133").All(e => e.Guid != "136"), "Namensgleichheit oder Zielreferenz führte zur falschen Zusammenfassung."));
Check("Gemeinsam verwendete Boni und Prozentwerte werden gekennzeichnet", () =>
{
    var values = relationIndex.EditingProperties("133").Where(p => p.IsRecommended).ToList();
    var shared = values.Single(p => p.SourceGuid == "135");
    var boosted = values.Single(p => p.SourceGuid == "137");
    Require(shared.OtherOwnerCount == 1 && shared.DisplayValue == "2 %" && boosted.OtherOwnerCount == 0 && boosted.DisplayValue == "4" && boosted.Role.Contains("Verstärkter Bonus"), "Gemeinsame Wirkung, Prozentangabe oder Bonusvariante fehlt.");
});
Check("Verknüpfte Bonus-GUID findet den zuständigen Spieleintrag", () => Require(relationIndex.Search("135").Any(a => a.Guid == "133" && a.IsVisibleByDefault), "Suche nach Bonus-GUID verliert den zugehörigen Spezialisten."));
Check("Waldflächen, Schiffsslots und Händlerkosten sind geführt verfügbar", () => Require(AssetRelevance.IsRecommended("/Values/FreeAreaProductivity/NeededArea", "40") && AssetRelevance.IsRecommended("/Values/ItemContainer/SlotCount", "11") && AssetRelevance.IsRecommended("/Values/Trader/TraderDefaultItemRerollCosts", "-1000"), "Ein tatsächlich verwendetes Mod-Feld wird übersehen."));
string allocationRoot = Path.Combine(testRoot, "GuidAllocation");
string allocationProject = ModService.CreateProject(Path.Combine(allocationRoot, "Projects"), options);
string allocationMods = Path.Combine(allocationRoot, "mods");
Directory.CreateDirectory(Path.Combine(allocationMods, "Sammlung", "-Deaktiviert"));
string occupiedMod = Path.Combine(allocationMods, "Sammlung", "-Deaktiviert", "assets.include.xml");
File.WriteAllText(occupiedMod, "<ModOps><Asset><Values><Standard><GUID>2001000000</GUID></Standard></Values></Asset><ModOp GUID='2001000002-2001000004' Type='remove'/></ModOps>");
string[] allocationFolders = [allocationMods, Path.Combine(allocationRoot, "Projects")];
Check("Veröffentlichung findet nur den eigenen registrierten Block", () =>
{
    var ranges = GuidRangeCatalog.Parse("| Name | Start ID | End ID |\n| Alex/Alternativ | 1.800.000.000 | 1.800.000.999 |\n| *Personal use* | 2.001.000.000 | 2.001.009.999 |\n| reserved for special cases | 2.147.480.000 | 2.147.483.647 |");
    Require(GuidRangeCatalog.ForOwner(ranges, "alternativ").Single().Start == 1800000000 && GuidRangeCatalog.ForOwner(ranges, "NichtRegistriert").Count == 0 && GuidRangeCatalog.ForOwner(ranges, "Personal use").Count == 0 && GuidRangeCatalog.ForOwner(ranges, "reserved for special cases").Count == 0, "Fremder, privater oder besonderer Bereich wurde angeboten.");
});
Check("GUID-Vorschau überspringt deaktivierte Mods und Bereichsselektoren", () =>
{
    var preview = GuidAllocation.Scan(GuidRange.Personal, allocationFolders, [2001000001]);
    Require(preview.NextGuid == 2001000005 && preview.FileCount >= 3, "Belegte GUID oder Bereich nicht erkannt.");
});
Check("GUID-Vorschau verändert und reserviert nichts", () =>
{
    string before = File.ReadAllText(Path.Combine(allocationProject, ModService.AssetsPath));
    var first = GuidAllocation.Scan(GuidRange.Personal, allocationFolders);
    var second = GuidAllocation.Scan(GuidRange.Personal, allocationFolders);
    Require(first.NextGuid == second.NextGuid && before == File.ReadAllText(Path.Combine(allocationProject, ModService.AssetsPath)), "Eine Vorschau hat eine GUID verbraucht.");
});
Check("Neues Asset bekommt erst beim Speichern GUID und beide Sprachdateien", () =>
{
    long allocated = AssetCreation.Save(allocationProject, "123", "Äcker & Höfe", "Fields", GuidRange.Personal, allocationFolders, [123]);
    var xml = XDocument.Load(Path.Combine(allocationProject, ModService.AssetsPath));
    var asset = xml.Descendants("Asset").Single();
    Require(allocated == 2001000001 && asset.Element("BaseAssetGUID")?.Value == "123" && asset.Element("Values")?.Element("Standard")?.Element("GUID")?.Value == allocated.ToString() && asset.Element("Values")?.Element("Text")?.Element("OasisId")?.Value == allocated.ToString(), "GUID, Ableitung oder Textverknüpfung fehlt.");
    foreach (var language in new[] { (AssetCreation.GermanTextsPath, "Äcker & Höfe"), (AssetCreation.EnglishTextsPath, "Fields") })
    {
        var text = XDocument.Load(Path.Combine(allocationProject, language.Item1)).Descendants("LineId").Single();
        Require(text.Value == allocated.ToString() && text.Parent?.Element("Text")?.Value == language.Item2, "Sprachname oder LineID fehlt.");
    }
});
Check("Speichern prüft neue Kollisionen nach der Vorschau erneut", () =>
{
    long preview = GuidAllocation.Scan(GuidRange.Personal, allocationFolders).NextGuid;
    File.WriteAllText(Path.Combine(allocationMods, "late.xml"), $"<ModOps><LineId>{preview}</LineId></ModOps>");
    long allocated = AssetCreation.Save(allocationProject, "123", "Neue Variante", "", GuidRange.Personal, allocationFolders, [123]);
    Require(allocated == preview + 1 && XDocument.Load(Path.Combine(allocationProject, AssetCreation.EnglishTextsPath)).Descendants("LineId").Last().Parent?.Element("Text")?.Value == "Neue Variante", "Späte Kollision oder deutscher Ersatzname wurde nicht berücksichtigt.");
});
Check("Nicht reguläres Mod-XML wird vollständig auf IDs geprüft", () =>
{
    string bad = Path.Combine(allocationMods, "broken.xml");
    long next = GuidAllocation.Scan(GuidRange.Personal, allocationFolders).NextGuid;
    File.WriteAllText(bad, $"<ModOps><GUID>{next}</GUID>");
    var result = GuidAllocation.Scan(GuidRange.Personal, allocationFolders);
    Require(result.NextGuid == next + 1 && result.TextFallbackCount == 1, "Kennung aus nicht regulärem XML übersehen."); File.Delete(bad);
});
Check("Fehlgeschlagenes Speichern stellt Dateien wieder her und verbraucht keine GUID", () =>
{
    string failedProject = ModService.CreateProject(Path.Combine(allocationRoot, "Failure"), options);
    string before = File.ReadAllText(Path.Combine(failedProject, ModService.AssetsPath));
    Directory.CreateDirectory(Path.Combine(failedProject, AssetCreation.EnglishTextsPath));
    long next = GuidAllocation.Scan(GuidRange.Personal, allocationFolders.Append(failedProject)).NextGuid;
    Reject(() => AssetCreation.Save(failedProject, "123", "Fehlversuch", "", GuidRange.Personal, allocationFolders, [123]));
    Require(File.ReadAllText(Path.Combine(failedProject, ModService.AssetsPath)) == before && !File.Exists(Path.Combine(failedProject, AssetCreation.GermanTextsPath)) && GuidAllocation.Scan(GuidRange.Personal, allocationFolders.Append(failedProject)).NextGuid == next, "Teiländerung oder verbrauchte GUID nach Fehler.");
});
Check("Zwei gleichzeitige Speichervorgänge erhalten verschiedene GUIDs", () =>
{
    var tasks = Enumerable.Range(1, 2).Select(n => Task.Run(() => AssetCreation.Save(allocationProject, "123", "Parallel " + n, "", GuidRange.Personal, allocationFolders, [123]))).ToArray();
    Task.WaitAll(tasks);
    Require(tasks.Select(t => t.Result).Distinct().Count() == 2, "Parallele Vergabe kollidiert.");
});
Check("Öffentlicher Block und erschöpfter Bereich bleiben begrenzt", () =>
{
    var tiny = new GuidRange(1800000000, 1800000001, "Prüfung");
    Require(GuidAllocation.Scan(tiny, [], [1800000000]).NextGuid == 1800000001, "Eigener Block wird nicht verwendet.");
    Reject(() => GuidAllocation.Scan(tiny, [], [1800000000, 1800000001]));
    Reject(() => GuidAllocation.Scan(new(2000999999, 2001000001, "Falsch"), []));
});
Check("Vorhandene Mods bleiben bei der GUID-Vergabe unverändert", () => Require(File.ReadAllText(occupiedMod).Contains("<GUID>2001000000</GUID>") && !File.ReadAllText(occupiedMod).Contains("Äcker"), "Vorhandene Mod wurde verändert."));
Check("Papierkorbbereinigung schützt Wurzel und Nachbarpfade", () =>
{
    Reject(() => WorkingFiles.Recycle(testRoot, testRoot));
    Reject(() => WorkingFiles.Recycle(testRoot + "-fremd", testRoot));
});
Check("Gewöhnliche Prüfdateien werden wiederherstellbar bereinigt", () =>
{
    string folder = Path.Combine(testRoot, "Papierkorb mit Umlauten äöü"); Directory.CreateDirectory(folder);
    string file = Path.Combine(folder, "synthetisch.txt"); File.WriteAllText(file, "synthetisch");
    WorkingFiles.Recycle(file, testRoot); Require(!File.Exists(file), "Prüfdatei blieb zurück.");
    WorkingFiles.Recycle(folder, testRoot); Require(!Directory.Exists(folder), "Prüfordner blieb zurück.");
});
Console.WriteLine($"{passed} Prüfungen bestanden. Temporäre Daten: {testRoot}");
// Nur das eigens angelegte Verzeichnis wird nach erfolgreichem Durchlauf entfernt.
WorkingFiles.Recycle(testRoot);
