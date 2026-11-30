using System.Buffers.Binary;
using System.IO.Compression;
using System.Text;

namespace Sims4Translate.Core;
public sealed record StblString(uint Key, string Text, byte Flags = 0);
public static class Stbl
{
    static readonly UTF8Encoding Utf8 = new(false, true);
    public static List<StblString> Read(byte[] bytes)
    {
        if (bytes.Length < 21 || !bytes.AsSpan(0, 4).SequenceEqual("STBL"u8))
            throw new InvalidDataException("Keine gültige STBL-Tabelle.");
        if (BinaryPrimitives.ReadUInt16LittleEndian(bytes.AsSpan(4)) != 5 || bytes[6] != 0)
            throw new InvalidDataException("Nicht unterstützte STBL-Version oder interne STBL-Kompression.");
        ulong count = BinaryPrimitives.ReadUInt64LittleEndian(bytes.AsSpan(7));
        if (count > (ulong)((bytes.Length - 21) / 7))
            throw new InvalidDataException("Unmögliche STBL-Zeilenanzahl.");
        var result = new List<StblString>();
        int p = 21;
        for (ulong n = 0; n < count; n++)
        {
            Check(bytes, p, 7);
            uint key = BinaryPrimitives.ReadUInt32LittleEndian(bytes.AsSpan(p));
            byte flags = bytes[p + 4];
            int size = BinaryPrimitives.ReadUInt16LittleEndian(bytes.AsSpan(p + 5));
            p += 7;
            Check(bytes, p, size);
            string text = Utf8.GetString(bytes, p, size);
            p += size;
            result.Add(new(key, text, flags));
        }

        return result;
    }

    public static byte[] Write(IReadOnlyList<StblString> strings)
    {
        using var ms = new MemoryStream();
        using var writer = new BinaryWriter(ms, Utf8, true);
        writer.Write("STBL"u8);
        writer.Write((ushort)5);
        writer.Write((byte)0);
        writer.Write((ulong)strings.Count);
        writer.Write((ushort)0);
        writer.Write(checked((uint)strings.Sum(s => (long)Utf8.GetByteCount(s.Text) + 1)));
        foreach (var s in strings)
        {
            var encoded = Utf8.GetBytes(s.Text);
            if (encoded.Length > ushort.MaxValue)
                throw new InvalidDataException("Ein STBL-Text überschreitet 65.535 UTF-8-Bytes.");
            writer.Write(s.Key);
            writer.Write(s.Flags);
            writer.Write((ushort)encoded.Length);
            writer.Write(encoded);
        }

        return ms.ToArray();
    }

    internal static void Check(byte[] b, int offset, int size)
    {
        if (offset < 0 || size < 0 || offset > b.Length || size > b.Length - offset)
            throw new InvalidDataException("Dateistruktur verweist außerhalb der vorhandenen Daten.");
    }
}

public sealed record Resource(uint Type, uint Group, uint High, uint Low, ushort Compression, ushort Committed, uint Size, byte[] Raw)
{
    public const uint StblType = 0x220557DA;
    public ulong Instance => ((ulong)High << 32) | Low;
    public bool IsStbl => Type == StblType;

    public byte[] Data() => Compression switch
    {
        0 => Raw,
        0x5A42 => CompressionTools.Inflate(Raw, Size),
        0xFFFF => CompressionTools.Internal(Raw),
        _ => throw new InvalidDataException($"Nicht unterstützte Ressourcen-Kompression: 0x{Compression:X4}.")};
    public Resource Replace(byte[] data) => this with
    {
        Compression = 0,
        Committed = 1,
        Size = (uint)data.Length,
        Raw = data
    };
}

public sealed class Package
{
    public byte[] Header { get; }
    public List<Resource> Entries { get; }

    public Package(byte[] header, IEnumerable<Resource> entries)
    {
        Header = header.ToArray();
        Entries = entries.ToList();
    }

    public static Package Create(IEnumerable<Resource> entries)
    {
        var h = new byte[96];
        "DBPF"u8.CopyTo(h);
        BinaryPrimitives.WriteUInt32LittleEndian(h.AsSpan(4), 2);
        return new(h, entries);
    }

    public static Package Load(string path) => Read(File.ReadAllBytes(path));
    public static Package Read(byte[] b)
    {
        if (b.Length < 96 || !b.AsSpan(0, 4).SequenceEqual("DBPF"u8))
            throw new InvalidDataException("Keine gültige DBPF/.package-Datei.");
        uint count = BinaryPrimitives.ReadUInt32LittleEndian(b.AsSpan(36)), shortOffset = BinaryPrimitives.ReadUInt32LittleEndian(b.AsSpan(40));
        ulong offset = shortOffset != 0 ? shortOffset : BinaryPrimitives.ReadUInt64LittleEndian(b.AsSpan(64));
        if (offset < 96 || offset > (ulong)b.Length - 4)
            throw new InvalidDataException("Package-Index liegt außerhalb der Datei.");
        int p = (int)offset;
        uint Next()
        {
            Stbl.Check(b, p, 4);
            uint n = BinaryPrimitives.ReadUInt32LittleEndian(b.AsSpan(p));
            p += 4;
            return n;
        }

        uint flags = Next();
        if ((flags & ~7u) != 0)
            throw new InvalidDataException("Unbekannte Package-Indexflags.");
        uint t = (flags & 1) != 0 ? Next() : 0, g = (flags & 2) != 0 ? Next() : 0, h = (flags & 4) != 0 ? Next() : 0;
        int min = 16 + 4 * (3 - System.Numerics.BitOperations.PopCount(flags));
        if (count > (b.Length - p) / min)
            throw new InvalidDataException("Unmögliche Package-Ressourcenanzahl.");
        var entries = new List<Resource>();
        for (uint n = 0; n < count; n++)
        {
            uint type = (flags & 1) != 0 ? t : Next(), group = (flags & 2) != 0 ? g : Next(), high = (flags & 4) != 0 ? h : Next(), low = Next(), start = Next(), field = Next(), size = Next();
            ushort compression = 0, committed = 1;
            if ((field & 0x80000000) != 0)
            {
                Stbl.Check(b, p, 4);
                compression = BinaryPrimitives.ReadUInt16LittleEndian(b.AsSpan(p));
                committed = BinaryPrimitives.ReadUInt16LittleEndian(b.AsSpan(p + 2));
                p += 4;
            }

            uint rawSize = field & 0x7FFFFFFF;
            if (start > int.MaxValue || rawSize > int.MaxValue)
                throw new InvalidDataException("Ressource ist zu groß.");
            Stbl.Check(b, (int)start, (int)rawSize);
            entries.Add(new(type, group, high, low, compression, committed, size, b.AsSpan((int)start, (int)rawSize).ToArray()));
        }

        return new(b[..96], entries);
    }

    public byte[] Write()
    {
        using var ms = new MemoryStream();
        using var w = new BinaryWriter(ms);
        var header = new byte[96];
        Header.AsSpan(0, Math.Min(Header.Length, 96)).CopyTo(header);
        w.Write(header);
        var offsets = new List<uint>();
        foreach (var e in Entries)
        {
            offsets.Add(checked((uint)ms.Position));
            w.Write(e.Raw);
        }

        ulong index = (ulong)ms.Position;
        w.Write(0u);
        for (int n = 0; n < Entries.Count; n++)
        {
            var e = Entries[n];
            w.Write(e.Type);
            w.Write(e.Group);
            w.Write(e.High);
            w.Write(e.Low);
            w.Write(offsets[n]);
            w.Write(checked((uint)e.Raw.Length) | 0x80000000);
            w.Write(e.Size);
            w.Write(e.Compression);
            w.Write(e.Committed == 0 ? (ushort)1 : e.Committed);
        }

        uint indexSize = checked((uint)((ulong)ms.Position - index));
        ms.Position = 36;
        w.Write((uint)Entries.Count);
        w.Write(0u);
        w.Write(indexSize);
        ms.Position = 60;
        w.Write(3u);
        w.Write(index);
        return ms.ToArray();
    }

    public void Save(string path, bool backup = true)
    {
        byte[] output = Write();
        _ = Read(output);
        AtomicFile.Write(path, output, backup);
    }

    public Package StringsOnly(bool germanOnly = true)
    {
        var all = Entries.Where(e => e.IsStbl).ToList();
        var german = all.Where(e => (e.High >> 24) == 8).ToList();
        return new(Header, germanOnly && german.Count > 0 ? german : all);
    }

    public Package GermanCopy()
    {
        var entries = Entries.Where(e => e.IsStbl).ToList();
        var de = entries.Where(e => e.High >> 24 == 8).ToList();
        if (de.Count > 0)
            return new(Header, de);
        var en = entries.Where(e => e.High >> 24 == 0).ToList();
        if (en.Count == 0)
            throw new InvalidDataException("Keine englische oder deutsche STBL für eine deutsche Arbeitskopie vorhanden.");
        return new(Header, en.Select(e => e with { High = (e.High & 0x00FFFFFF) | 0x08000000 }));
    }
}

public static class CompressionTools
{
    public const int MaxInflated = 128 * 1024 * 1024;
    public static byte[] Inflate(byte[] data, uint? expected = null)
    {
        if (expected > MaxInflated)
            throw new InvalidDataException("Entpackte Ressource überschreitet das Größenlimit.");
        using var input = new MemoryStream(data);
        using var z = new ZLibStream(input, CompressionMode.Decompress);
        using var output = new MemoryStream();
        var buffer = new byte[8192];
        int n;
        while ((n = z.Read(buffer)) > 0)
        {
            if (output.Length + n > MaxInflated)
                throw new InvalidDataException("Komprimierte Daten überschreiten das Größenlimit.");
            output.Write(buffer, 0, n);
        }

        if (expected is uint size && output.Length != size)
            throw new InvalidDataException("Entpackte Größe stimmt nicht mit dem Package-Index überein.");
        return output.ToArray();
    }

    public static byte[] Deflate(byte[] bytes)
    {
        using var ms = new MemoryStream();
        using (var z = new ZLibStream(ms, CompressionLevel.SmallestSize, true))
            z.Write(bytes);
        return ms.ToArray();
    }

    public static byte[] Internal(byte[] data)
    {
        Stbl.Check(data, 0, 2);
        int first = BinaryPrimitives.ReadUInt16BigEndian(data);
        int p = 2, expected = first & 0xFFF;
        if ((first & 0x8000) != 0)
        {
            Stbl.Check(data, 2, 2);
            expected = BinaryPrimitives.ReadUInt16BigEndian(data.AsSpan(2));
            p = 4;
        }

        var output = new List<byte>();
        void Literals(int count)
        {
            Stbl.Check(data, p, count);
            for (int i = 0; i < count; i++)
                output.Add(data[p++]);
        }

        while (p < data.Length)
        {
            int b0 = data[p], source, count, distance;
            if ((b0 & 0x80) == 0)
            {
                Stbl.Check(data, p, 2);
                int b1 = data[p + 1];
                p += 2;
                source = b0 & 3;
                count = ((b0 >> 2) & 7) + 3;
                distance = ((((b0 >> 5) & 3) << 8) | b1) + 1;
            }
            else if ((b0 & 0xC0) == 0x80)
            {
                // Block B: Die Literalanzahl steht im zweiten, die Distanz in zwei Folgebytes.
                Stbl.Check(data, p, 3);
                int b1 = data[p + 1], b2 = data[p + 2];
                p += 3;
                source = b1 >> 6;
                count = (b0 & 0x3F) + 4;
                distance = (((b1 & 0x3F) << 8) | b2) + 1;
            }
            else if ((b0 & 0xE0) == 0xC0)
            {
                Stbl.Check(data, p, 4);
                int b1 = data[p + 1], b2 = data[p + 2], b3 = data[p + 3];
                p += 4;
                source = b0 & 3;
                count = ((((b0 >> 2) & 3) << 8) | b3) + 5;
                distance = ((((b0 >> 4) & 1) << 16) | (b1 << 8) | b2) + 1;
            }
            else
            {
                p++;
                if ((b0 & 0xFC) == 0xFC)
                {
                    Literals(b0 & 3);
                    break;
                }

                Literals(4 * ((b0 & 0x1F) + 1));
                continue;
            }

            Literals(source);
            if (distance > output.Count)
                throw new InvalidDataException("Kompression verweist vor den Ausgabestart.");
            if (output.Count + count > MaxInflated)
                throw new InvalidDataException("Kompressionslimit überschritten.");
            for (int n = 0; n < count; n++)
                output.Add(output[^distance]);
        }

        if (expected != 0 && output.Count != expected)
            throw new InvalidDataException("Interne Kompressionsgröße stimmt nicht.");
        return output.ToArray();
    }
}
