using System.Buffers.Binary;
using System.IO.Compression;
using System.Text;

namespace Anno117ModStudio.Core;

// Lesender RDA-2.2-Zugriff nach dem von RDAExplorer dokumentierten Format.
// Herkunft und BSD-Lizenz: project/anno117-mod-tool/THIRD_PARTY_NOTICES.md.
public sealed class RdaArchive : IDisposable
{
    private readonly FileStream stream;
    private readonly BinaryReader reader;
    private const int Limit = 768 * 1024 * 1024;
    private sealed record Entry(string Name, ulong Offset, ulong Packed, ulong Size, uint Flags, ulong Block, ulong DirectorySize);
    private readonly Dictionary<string, Entry> entries = new(StringComparer.OrdinalIgnoreCase);
    public IEnumerable<string> Files => entries.Keys;

    public RdaArchive(string path)
    {
        stream = File.Open(path, FileMode.Open, FileAccess.Read, FileShare.ReadWrite);
        reader = new BinaryReader(stream);
        try { ReadDirectory(); }
        catch { reader.Dispose(); throw; }
    }

    private void ReadDirectory()
    {
        if (Encoding.ASCII.GetString(reader.ReadBytes(18)) != "Resource File V2.2")
            throw new InvalidDataException("Dieses Archiv verwendet kein unterstütztes RDA-2.2-Format.");
        stream.Position = 784;
        ulong offset = reader.ReadUInt64();
        var visited = new HashSet<ulong>();
        while (offset < (ulong)stream.Length)
        {
            if (!visited.Add(offset) || offset > (ulong)stream.Length - 32) throw new InvalidDataException("Ungültige RDA-Blockkette.");
            stream.Position = (long)offset;
            uint flags = reader.ReadUInt32(), count = reader.ReadUInt32();
            ulong packedDirectory = reader.ReadUInt64(), unpackedDirectory = reader.ReadUInt64(), next = reader.ReadUInt64();
            if ((flags & 8) == 0)
            {
                ulong trailer = (flags & 4) != 0 ? 16UL : 0UL;
                if (count > 500000 || unpackedDirectory != (ulong)count * 560 || packedDirectory + trailer > offset)
                    throw new InvalidDataException("Ungültiges RDA-Dateiverzeichnis.");
                byte[] directory = Decode(ReadBytes(offset - packedDirectory - trailer, packedDirectory), flags, unpackedDirectory);
                using var names = new BinaryReader(new MemoryStream(directory));
                for (uint i = 0; i < count; i++)
                {
                    string name = Encoding.Unicode.GetString(names.ReadBytes(520)).TrimEnd('\0').Replace('\\', '/');
                    ulong fileOffset = names.ReadUInt64(), packedSize = names.ReadUInt64(), size = names.ReadUInt64();
                    names.ReadUInt64(); names.ReadUInt64();
                    entries[name] = new(name, fileOffset, packedSize, size, flags, offset, packedDirectory);
                }
            }
            offset = next;
        }
    }

    public byte[]? ReadFile(string name)
    {
        if (!entries.TryGetValue(name.Replace('\\', '/'), out var entry)) return null;
        if ((entry.Flags & 4) == 0) return Decode(ReadBytes(entry.Offset, entry.Packed), entry.Flags, entry.Size);
        stream.Position = checked((long)(entry.Block - 16));
        ulong packed = reader.ReadUInt64(), size = reader.ReadUInt64();
        if (packed + entry.DirectorySize + 16 > entry.Block) throw new InvalidDataException("Ungültiger RDA-Speicherblock.");
        byte[] block = Decode(ReadBytes(entry.Block - 16 - entry.DirectorySize - packed, packed), entry.Flags, size);
        if (entry.Offset + entry.Size > (ulong)block.Length) throw new InvalidDataException("RDA-Datei liegt außerhalb des Speicherblocks.");
        return block.AsSpan(checked((int)entry.Offset), checked((int)entry.Size)).ToArray();
    }

    private byte[] ReadBytes(ulong offset, ulong count)
    {
        if (count > Limit || offset > (ulong)stream.Length || count > (ulong)stream.Length - offset)
            throw new InvalidDataException("RDA-Datenbereich ist ungültig oder zu groß.");
        stream.Position = (long)offset;
        byte[] data = reader.ReadBytes((int)count);
        if ((ulong)data.Length != count) throw new EndOfStreamException();
        return data;
    }

    private static byte[] Decode(byte[] data, uint flags, ulong expected)
    {
        if (expected > Limit) throw new InvalidDataException("Der RDA-Datenblock ist zu groß.");
        if ((flags & 2) != 0)
        {
            uint state = 0x71C71C71;
            for (int index = 0; index + 1 < data.Length; index += 2)
            {
                state = unchecked(state * 214013 + 2531011);
                ushort word = BinaryPrimitives.ReadUInt16LittleEndian(data.AsSpan(index, 2));
                BinaryPrimitives.WriteUInt16LittleEndian(data.AsSpan(index, 2), (ushort)(word ^ ((state >> 16) & 0x7FFF)));
            }
        }
        if ((flags & 1) == 0)
        {
            if ((ulong)data.Length != expected) throw new InvalidDataException("RDA-Dateigröße stimmt nicht überein.");
            return data;
        }
        using var compressed = new ZLibStream(new MemoryStream(data), CompressionMode.Decompress);
        byte[] unpacked = new byte[checked((int)expected)];
        compressed.ReadExactly(unpacked);
        if (compressed.ReadByte() != -1) throw new InvalidDataException("RDA-Block ist größer als angegeben.");
        return unpacked;
    }

    public void Dispose() => reader.Dispose();
}
