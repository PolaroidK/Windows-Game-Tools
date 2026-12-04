using System.Buffers.Binary;
using System.Text;
using Sims4Translate.Core;

namespace Sims4Translate.Tests;

/// <summary>STBL, DBPF und die Kompressionsarten der Package-Dateien.</summary>
[Trait(Kategorie.Name, Kategorie.Formate)]
public sealed class FormateTests : Testbasis
{
    [Fact(DisplayName = "STBL Unicode, Flags, Reihenfolge")]
    public void STBLUnicodeFlagsReihenfolge()
    {
        var a = new[]
        {
            new StblString(1, "ÄÖÜäöüß 🎮\n{0.SimFirstName}", 7),
            new StblString(2, "", 255)
        };
        Check(a.SequenceEqual(Stbl.Read(Stbl.Write(a))));
    }

    [Fact(DisplayName = "STBL UTF8-Limit")]
    public void STBLUTF8Limit() => Throws<InvalidDataException>(() => Stbl.Write(new[] { new StblString(1, new string ('ä', 32768)) }));

    [Fact(DisplayName = "STBL ungültiges UTF8")]
    public void STBLUngueltigesUTF8()
    {
        var b = Stbl.Write(new[] { new StblString(1, "A") });
        b[^1] = 255;
        Throws<DecoderFallbackException>(() => Stbl.Read(b));
    }

    [Fact(DisplayName = "STBL unmögliche Anzahl")]
    public void STBLUnmoeglicheAnzahl()
    {
        var b = Stbl.Write([]);
        BinaryPrimitives.WriteUInt64LittleEndian(b.AsSpan(7), ulong.MaxValue);
        Throws<InvalidDataException>(() => Stbl.Read(b));
    }

    [Fact(DisplayName = "DBPF Ressourcen und Flags unverändert")]
    public void DBPFRessourcenUndFlagsUnveraendert()
    {
        var a = Fixture();
        var b = Package.Read(a.Write());
        Eq(3, b.Entries.Count);
        for (int i = 0; i < 3; i++)
        {
            Eq(a.Entries[i].Type, b.Entries[i].Type);
            Eq(a.Entries[i].Compression, b.Entries[i].Compression);
            Eq(a.Entries[i].Committed, b.Entries[i].Committed);
            Check(a.Entries[i].Raw.SequenceEqual(b.Entries[i].Raw));
        }
    }

    [Fact(DisplayName = "DBPF Index außerhalb")]
    public void DBPFIndexAusserhalb()
    {
        var b = Fixture().Write();
        BinaryPrimitives.WriteUInt64LittleEndian(b.AsSpan(64), ulong.MaxValue);
        Throws<InvalidDataException>(() => Package.Read(b));
    }

    [Fact(DisplayName = "DBPF unmögliche Einträge")]
    public void DBPFUnmoeglicheEintraege()
    {
        var b = Fixture().Write();
        BinaryPrimitives.WriteUInt32LittleEndian(b.AsSpan(36), uint.MaxValue);
        Throws<InvalidDataException>(() => Package.Read(b));
    }

    [Fact(DisplayName = "DBPF kurze Indexflags und Ressourcengrenze")]
    public void DBPFKurzeIndexflagsUndRessourcengrenze()
    {
        var b = Fixture().Write();
        int p = (int)BinaryPrimitives.ReadUInt64LittleEndian(b.AsSpan(64));
        BinaryPrimitives.WriteUInt32LittleEndian(b.AsSpan(p + 20), uint.MaxValue);
        Throws<InvalidDataException>(() => Package.Read(b));
    }

    [Fact(DisplayName = "DBPF gemeinsame Typ/Gruppe/Instanz")]
    public void DBPFGemeinsameTypGruppeInstanz()
    {
        var source = Fixture().Write();
        var table = Fixture().Entries[0];
        using var m = new MemoryStream();
        using var w = new BinaryWriter(m);
        var h = source[..96];
        BinaryPrimitives.WriteUInt32LittleEndian(h.AsSpan(36), 1);
        BinaryPrimitives.WriteUInt64LittleEndian(h.AsSpan(64), (ulong)(96 + table.Raw.Length));
        w.Write(h);
        w.Write(table.Raw);
        w.Write(7u);
        w.Write(table.Type);
        w.Write(table.Group);
        w.Write(table.High);
        w.Write(table.Low);
        w.Write(96u);
        w.Write((uint)table.Raw.Length);
        w.Write((uint)table.Raw.Length);
        Eq(table.Instance, Package.Read(m.ToArray()).Entries[0].Instance);
    }

    [Fact(DisplayName = "Zlib und Größenprüfung")]
    public void ZlibUndGroessenpruefung()
    {
        byte[] text = Encoding.UTF8.GetBytes("Deutsch äöüß");
        Check(CompressionTools.Inflate(CompressionTools.Deflate(text), (uint)text.Length).SequenceEqual(text));
        Throws<InvalidDataException>(() => CompressionTools.Inflate(CompressionTools.Deflate(text), 1));
    }

    [Fact(DisplayName = "Interne Kompression Literale")]
    public void InterneKompressionLiterale() => Check(Encoding.ASCII.GetString(CompressionTools.Internal(new byte[] { 0, 3, 255, 65, 66, 67 })) == "ABC");

    [Fact(DisplayName = "Interne Kompression ungültiger Rückverweis")]
    public void InterneKompressionUngueltigerRueckverweis() => Throws<InvalidDataException>(() => CompressionTools.Internal(new byte[] { 0, 3, 0, 255 }));

    [Fact(DisplayName = "Interne Kompression abgeschnitten")]
    public void InterneKompressionAbgeschnitten() => Throws<InvalidDataException>(() => CompressionTools.Internal(new byte[] { 0, 3, 255, 65 }));

    [Fact(DisplayName = "Interne Kompression Block A und überlappende Ausgabe")]
    public void InterneKompressionBlockAUndUeberlappendeAusgabe() => Eq("ABCDABC", Encoding.ASCII.GetString(CompressionTools.Internal(new byte[] { 0, 7, 0xE0, 65, 66, 67, 68, 0, 3, 0xFC })));

    [Fact(DisplayName = "Interne Kompression Block B mit drei Befehlsbytes")]
    public void InterneKompressionBlockBMitDreiBefehlsbytes() => Eq("ABCDABCD", Encoding.ASCII.GetString(CompressionTools.Internal(new byte[] { 0, 8, 0xE0, 65, 66, 67, 68, 0x80, 0, 3, 0xFC })));

    [Fact(DisplayName = "Interne Kompression Block B mit Literal und Rückkopie")]
    public void InterneKompressionBlockBMitLiteralUndRueckkopie() => Eq("ABCDEEEEE", Encoding.ASCII.GetString(CompressionTools.Internal(new byte[] { 0, 9, 0xE0, 65, 66, 67, 68, 0x80, 0x40, 0, 69, 0xFC })));

    [Fact(DisplayName = "Interne Kompression Block C")]
    public void InterneKompressionBlockC() => Eq("ABCDABCDA", Encoding.ASCII.GetString(CompressionTools.Internal(new byte[] { 0, 9, 0xE0, 65, 66, 67, 68, 0xC0, 0, 3, 0, 0xFC })));

    [Fact(DisplayName = "Interne Kompression erweiterter Kopf")]
    public void InterneKompressionErweiterterKopf() => Eq("ABC", Encoding.ASCII.GetString(CompressionTools.Internal(new byte[] { 0x80, 0, 0, 3, 255, 65, 66, 67 })));

    public static IEnumerable<object[]> Laengen()
    {
        int length = Stbl.Write(new[] { new StblString(1, "Längerer Text") }).Length;
        for (int n = 0; n < length; n++) yield return [n];
    }

    [Theory(DisplayName = "STBL abgeschnitten")]
    [MemberData(nameof(Laengen))]
    public void STBLAbgeschnitten(int length)
    {
        var stbl = Stbl.Write(new[] { new StblString(1, "Längerer Text") });
        Throws<InvalidDataException>(() => Stbl.Read(stbl[..length]));
    }
}
