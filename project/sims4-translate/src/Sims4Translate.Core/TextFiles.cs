using System.Text;
using System.Text.Json;
using System.ComponentModel;
using System.Runtime.CompilerServices;

namespace Sims4Translate.Core;
public sealed class TextRow : INotifyPropertyChanged
{
    public string Id { get; set; } = "";
    public string Source { get; set; } = "";

    string german = "", status = "";
    public string German
    {
        get => german;
        set
        {
            if (german == value)
                return;
            german = value;
            Changed();
            Changed(nameof(State));
            Changed(nameof(IsTranslated));
        }
    }

    public string Status
    {
        get => status;
        set
        {
            if (status == value)
                return;
            status = value;
            Changed();
            Changed(nameof(State));
            Changed(nameof(IsTranslated));
        }
    }

    public int? ResourceIndex { get; set; }
    public int? StringIndex { get; set; }
    public uint? StringKey { get; set; }
    public string FileName { get; set; } = "";
    public string Instance { get; set; } = "";
    public bool IsTranslated => German.Trim().Length > 0 && (Status is "Validiert" or "Wörterbuch (sexuelle Rolle)" || !LanguageRules.HasLetters(German) || German.Trim() != Source.Trim() || (!LanguageRules.IsTechnical(German) && LanguageRules.LooksGerman(German)));
    public string State => Status == "Validiert" ? "Validiert" : German.Trim().Length == 0 ? "Fehlend" : Status == "Wörterbuch (Teil)" ? "Teilweise" : Status == "Wörterbuch (sexuelle Rolle)" ? "Übersetzt" : !LanguageRules.HasLetters(German) ? "Übersetzt" : German.Trim() == Source.Trim() && !LanguageRules.LooksGerman(German) ? "Prüfen" : LanguageRules.PartlyEnglish(German) ? "Teilweise" : IsTranslated ? "Übersetzt" : "Fehlend";

    public TextRow Clone() => new()
    {
        Id = Id,
        Source = Source,
        German = German,
        Status = Status,
        ResourceIndex = ResourceIndex,
        StringIndex = StringIndex,
        StringKey = StringKey,
        FileName = FileName,
        Instance = Instance
    };
    public event PropertyChangedEventHandler? PropertyChanged;
    void Changed([CallerMemberName] string? name = null) => PropertyChanged?.Invoke(this, new(name));
}

public sealed record DictionaryEntry(string Id, string Source, string German, int Flags = 0);
public static class Csv
{
    public static List<string[]> Read(string text)
    {
        text = text.TrimStart('\uFEFF');
        char delimiter = Detect(text);
        var rows = new List<string[]>();
        var row = new List<string>();
        var field = new StringBuilder();
        bool quoted = false, closed = false;
        for (int i = 0; i < text.Length; i++)
        {
            char c = text[i];
            if (quoted)
            {
                if (c == '"')
                {
                    if (i + 1 < text.Length && text[i + 1] == '"')
                    {
                        field.Append('"');
                        i++;
                    }
                    else
                    {
                        quoted = false;
                        closed = true;
                    }
                }
                else
                    field.Append(c);
                continue;
            }

            if (c == '"' && field.Length == 0 && !closed)
            {
                quoted = true;
                continue;
            }

            if (c == delimiter)
            {
                row.Add(field.ToString());
                field.Clear();
                closed = false;
                continue;
            }

            if (c is '\r' or '\n')
            {
                if (c == '\r' && i + 1 < text.Length && text[i + 1] == '\n')
                    i++;
                row.Add(field.ToString());
                if (row.Any(s => s.Length > 0))
                    rows.Add(row.ToArray());
                row.Clear();
                field.Clear();
                closed = false;
                continue;
            }

            if (closed && !char.IsWhiteSpace(c))
                throw new InvalidDataException("Ungültiger CSV-Text nach einem Anführungszeichen.");
            field.Append(c);
        }

        if (quoted)
            throw new InvalidDataException("CSV-Anführungszeichen wurde nicht geschlossen.");
        if (field.Length > 0 || row.Count > 0)
        {
            row.Add(field.ToString());
            rows.Add(row.ToArray());
        }

        return rows;
    }

    static char Detect(string text)
    {
        var counts = new Dictionary<char, int>
        {
            {
                ';',
                0
            },
            {
                '\t',
                0
            },
            {
                ',',
                0
            }
        };
        bool quoted = false;
        foreach (char c in text)
        {
            if (c == '"')
                quoted = !quoted;
            else if (!quoted)
            {
                if (c is '\r' or '\n')
                    break;
                if (counts.ContainsKey(c))
                    counts[c]++;
            }
        }

        return counts.MaxBy(p => p.Value).Key;
    }

    public static byte[] Write(IEnumerable<IEnumerable<string>> rows) => new UTF8Encoding(true).GetPreamble().Concat(Encoding.UTF8.GetBytes(string.Join("\r\n", rows.Select(r => string.Join(';', r.Select(s => "\"" + s.Replace("\"", "\"\"") + "\"")))) + "\r\n")).ToArray();
    public static List<TextRow> ReadRows(string path)
    {
        var csv = Read(File.ReadAllText(path, Encoding.UTF8));
        if (csv.Count == 0)
            return[];
        int Find(params string[] names) => Array.FindIndex(csv[0], h => names.Contains(h.Trim().ToLowerInvariant()));
        int s = Find("source", "english", "en", "original", "text"), g = Find("german", "de", "target", "translation"), id = Find("id", "key", "instance"), status = Find("status");
        if (s < 0)
            throw new InvalidDataException("CSV braucht eine Spalte source/english/original/text.");
        return csv.Skip(1).Select((r, i) => new TextRow { Id = Cell(r, id, (i + 1).ToString()), Source = Cell(r, s), German = Cell(r, g), Status = Cell(r, status) }).Where(r => r.Source.Length > 0).ToList();
    }

    internal static string Cell(string[] row, int index, string fallback = "") => index >= 0 && index < row.Length ? row[index].Trim() : fallback;
    public static void SaveRows(string path, IEnumerable<TextRow> rows) => AtomicFile.Write(path, Write(new[] { new[] { "id", "source", "german", "status" } }.Concat(rows.Select(r => new[] { r.Id, r.Source, r.German, r.Status }))));
}

public static class Dictionaries
{
    public static List<DictionaryEntry> Load(string path)
    {
        if (Path.GetExtension(path).Equals(".dct", StringComparison.OrdinalIgnoreCase))
            return Read(File.ReadAllBytes(path));
        var csv = Csv.Read(File.ReadAllText(path, Encoding.UTF8));
        if (csv.Count == 0)
            return[];
        int Find(params string[] names) => Array.FindIndex(csv[0], h => names.Contains(h.Trim().ToLowerInvariant()));
        int s = Find("source", "english", "en", "original", "text"), g = Find("german", "de", "target", "translation"), id = Find("id", "key", "instance"), flags = Find("flags");
        if (s < 0 || g < 0)
            throw new InvalidDataException("Wörterbuch-CSV braucht eine Original- und eine Übersetzungsspalte.");
        return csv.Skip(1).Select(r => new DictionaryEntry(Csv.Cell(r, id, "0"), Csv.Cell(r, s), Csv.Cell(r, g), int.TryParse(Csv.Cell(r, flags), out int value) ? value : 0)).Where(e => e.Source.Length > 0 && e.German.Length > 0).ToList();
    }

    public static List<DictionaryEntry> Master()
    {
        using var stream = typeof(Dictionaries).Assembly.GetManifestResourceStream("MasterDictionary")!;
        using var ms = new MemoryStream();
        stream.CopyTo(ms);
        return Read(ms.ToArray());
    }

    public static List<DictionaryEntry> Read(byte[] bytes)
    {
        if (bytes.AsSpan().StartsWith("DCT\x02"u8))
        {
            if (bytes.Length < 9 || BitConverter.ToUInt32(bytes, 4) != (uint)(bytes.Length - 9) || bytes[8] != 1)
                throw new InvalidDataException("Ungültiger DCT-Kopf oder Datenlänge.");
            bytes = bytes[9..];
        }

        using var json = JsonDocument.Parse(CompressionTools.Inflate(bytes));
        if (json.RootElement.ValueKind != JsonValueKind.Array)
            throw new InvalidDataException("DCT erwartet eine Liste.");
        var result = new List<DictionaryEntry>();
        foreach (var row in json.RootElement.EnumerateArray())
        {
            if (row.ValueKind != JsonValueKind.Array || row.GetArrayLength() < 3)
                throw new InvalidDataException("Ungültiger DCT-Eintrag.");
            result.Add(new(row[0].ToString(), row[1].ToString(), row[2].ToString(), row.GetArrayLength() > 3 && row[3].TryGetInt32(out int flags) ? flags : 0));
        }

        return result;
    }

    public static byte[] Write(IEnumerable<DictionaryEntry> entries)
    {
        byte[] payload = CompressionTools.Deflate(JsonSerializer.SerializeToUtf8Bytes(entries.Select(e => new object[] { e.Id, e.Source, e.German, e.Flags })));
        using var ms = new MemoryStream();
        using var w = new BinaryWriter(ms);
        w.Write("DCT\x02"u8);
        w.Write((uint)payload.Length);
        w.Write((byte)1);
        w.Write(payload);
        return ms.ToArray();
    }

    public static List<DictionaryEntry> Merge(IEnumerable<DictionaryEntry> entries)
    {
        var result = new Dictionary<string, DictionaryEntry>();
        foreach (var e in entries)
        {
            if (e.Source.Trim().Length == 0 || e.German.Trim().Length == 0)
                continue;
            string key = LanguageRules.Normalize(e.Source);
            if (!result.TryGetValue(key, out var old) || Score(e).CompareTo(Score(old)) >= 0)
                result[key] = e;
        }

        return result.Values.OrderBy(e => LanguageRules.Fold(e.Source), StringComparer.Ordinal).ToList();
    }

    static (bool, bool, bool) Score(DictionaryEntry e) => (LanguageRules.Normalize(e.Source) != LanguageRules.Normalize(e.German), LanguageRules.LooksGerman(e.German), e.Source.Length <= 90 && e.Source.Split((char[]? )null, StringSplitOptions.RemoveEmptyEntries).Length <= 10);
    public static void Save(string path, IEnumerable<DictionaryEntry> entries)
    {
        var list = Merge(entries);
        if (Path.GetExtension(path).Equals(".csv", StringComparison.OrdinalIgnoreCase))
            AtomicFile.Write(path, Csv.Write(new[] { new[] { "id", "source", "german", "flags" } }.Concat(list.Select(e => new[] { e.Id, e.Source, e.German, e.Flags.ToString() }))));
        else
            AtomicFile.Write(path, Write(list));
    }
}
