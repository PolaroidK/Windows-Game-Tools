using System.IO.Compression;
using Anno117ModStudio.Core;

namespace Anno117ModStudio.Tests;

/// <summary>Kategorien der Teststufen nach dem Baustein dotnet-tests.</summary>
internal static class Kategorie
{
    public const string Name = "Category";
    public const string Grundlagen = "Grundlagen";
    public const string Grundtest = "Grundtest";
    public const string ModProjekte = "Funktion:mod-projekte";
    public const string Spieldaten = "Funktion:spieldaten";
    public const string GuidVergabe = "Funktion:guid-vergabe";
}

/// <summary>
/// Eigene Prüfordner unter build/anno117-mod-tool/tests/. Jeder Testlauf erhält einen Ordner, der am Ende
/// gelöscht wird; Reste abgebrochener Läufe entfernt der nächste Lauf.
/// </summary>
internal static class Testordner
{
    public static readonly string Basis = Path.Combine(FindRepository(), "build", "anno117-mod-tool", "tests");
    private static readonly Lazy<string> lauf = new(() =>
    {
        if (Directory.Exists(Basis))
            foreach (string stale in Directory.GetDirectories(Basis, "Lauf-*")) Directory.Delete(stale, true);
        string root = Path.Combine(Basis, "Lauf-" + Guid.NewGuid().ToString("N"));
        Directory.CreateDirectory(root);
        AppDomain.CurrentDomain.ProcessExit += (_, _) => { if (Directory.Exists(root)) Directory.Delete(root, true); };
        return root;
    });

    public static string Neu()
    {
        string folder = Path.Combine(lauf.Value, Guid.NewGuid().ToString("N"));
        Directory.CreateDirectory(folder);
        return folder;
    }

    private static string FindRepository()
    {
        for (var directory = new DirectoryInfo(AppContext.BaseDirectory); directory != null; directory = directory.Parent)
            if (File.Exists(Path.Combine(directory.FullName, "agent-rules.json"))) return directory.FullName;
        throw new InvalidOperationException("Repository-Stamm mit agent-rules.json nicht gefunden.");
    }
}

/// <summary>Gemeinsame Annahmen der Fachtests.</summary>
internal static class Pruefung
{
    public static NewModOptions Optionen => new("Mühlen & Äcker", "test-mod-alex", "Alex", "1.0", "Gameplay", "easier", "Größere Höfe", false, false, true, true);

    /// <summary>Eine ungültige Aktion muss mit einer Daten-, Datei- oder XML-Ausnahme abgelehnt werden.</summary>
    public static void Reject(Action action)
    {
        try { action(); }
        catch (Exception e) when (e is InvalidDataException or IOException or UnauthorizedAccessException or System.Xml.XmlException) { return; }
        Assert.Fail("Ungültige Aktion wurde akzeptiert.");
    }
}

/// <summary>Synthetische RDA-Archive (Version 2.2) mit Kompression, Kodierung und Speicherblock.</summary>
internal static class Rda
{
    private static byte[] Encode(byte[] input, uint flags)
    {
        byte[] data = input.ToArray();
        if ((flags & 1) != 0)
        {
            using var buffer = new MemoryStream();
            using (var zip = new ZLibStream(buffer, CompressionLevel.Optimal, true)) zip.Write(data);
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

    public static void Write(string path, Dictionary<string, string> content, uint flags = 0)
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
            byte[] packed = memory ? plain : Encode(plain, flags);
            if (memory) resident.Write(plain); else output.Write(packed);
            byte[] name = new byte[520];
            System.Text.Encoding.Unicode.GetBytes(item.Key).CopyTo(name, 0);
            names.Write(name); names.Write(offset); names.Write((ulong)packed.Length); names.Write((ulong)plain.Length); names.Write(0UL); names.Write(0UL);
        }
        byte[] bulk = Encode(resident.ToArray(), flags);
        if ((flags & 4) != 0) output.Write(bulk);
        byte[] packedNames = Encode(directory.ToArray(), flags);
        output.Write(packedNames);
        if ((flags & 4) != 0) { output.Write((ulong)bulk.Length); output.Write((ulong)resident.Length); }
        ulong block = (ulong)file.Position;
        output.Write(flags); output.Write((uint)content.Count); output.Write((ulong)packedNames.Length); output.Write((ulong)directory.Length); output.Write(ulong.MaxValue);
        file.Position = 0; output.Write(System.Text.Encoding.ASCII.GetBytes("Resource File V2.2"));
        file.Position = 784; output.Write(block);
        File.WriteAllBytes(path, file.ToArray());
    }
}

/// <summary>Synthetischer Spielordner mit Basisarchiv und erster Patchfassung sowie eigenem Cache.</summary>
internal sealed class Spielordner
{
    public const string Assets = "<AssetList><Groups><Group><Assets><Asset><Template>Warehouse</Template><Values><Standard><GUID>123</GUID><Name>Warehouse Roman</Name></Standard><Text><OasisId>-1</OasisId></Text><Storage><Capacity>100</Capacity></Storage></Values></Asset></Assets></Group></Groups></AssetList>";
    private const string Texts = "<TextExport><Texts><Text><LineId>-1</LineId><Text>Lagerhaus</Text></Text></Texts></TextExport>";
    private const string Templates = "<Templates><Template><Name>Warehouse</Name><Properties><Building/><Warehouse/></Properties></Template><Template><Name>TemplateOnlyFactory</Name><Properties><Factory7/><FactoryBase/></Properties></Template></Templates>";

    public string Game { get; }
    public string Cache { get; }

    public Spielordner()
    {
        string root = Testordner.Neu();
        Game = Path.Combine(root, "game");
        Cache = Path.Combine(root, "cache");
        Rda.Write(Path.Combine(Game, "maindata", "config.rda"), new() { [ModService.AssetsPath] = Assets, ["data/base/config/gui/texts_german.xml"] = Texts, ["data/base/config/export/templates.xml"] = Templates }, 3);
        Rda.Write(Path.Combine(Game, "maindata", "zz_patchfiles_300.rda"), new() { [ModService.AssetsPath] = Assets.Replace("<Capacity>100</Capacity>", "<Capacity>200</Capacity>") }, 7);
    }

    /// <summary>Legt eine neuere Patchfassung an, deren assets.xml die Basisdaten um weitere Assets ergänzt.</summary>
    public void Patch(int number, string extraAssets = "", string capacity = "100") =>
        Rda.Write(Path.Combine(Game, "maindata", $"zz_patchfiles_{number}.rda"), new() { [ModService.AssetsPath] = Assets.Replace("<Capacity>100</Capacity>", $"<Capacity>{capacity}</Capacity>").Replace("</Assets>", extraAssets + "</Assets>") });

    public GameAssetIndex Load() => GameAssetIndex.LoadCurrent(Game, Cache);
}
