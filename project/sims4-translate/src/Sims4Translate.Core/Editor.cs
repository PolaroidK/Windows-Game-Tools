using System.ComponentModel;

namespace Sims4Translate.Core;
public sealed class Editor
{
    readonly UserStore store;
    readonly Stack<List<TextRow>> undo = [];
    bool changing;
    public string? Path { get; private set; }
    public PackageSession? Session { get; private set; }
    public List<TextRow> Rows { get; private set; } = [];
    public List<DictionaryEntry> Dictionary { get; private set; } = [];
    public int DictionaryReviewCount { get; private set; }
    public int ApprovedModTextCount { get; private set; }
    public int PendingModTextCount { get; private set; }
    public bool Dirty { get; private set; }

    public event Action? Changed;
    public Editor(UserStore store)
    {
        this.store = store;
        Dictionary = store.LoadMaster();
        DictionaryReviewCount = DictionaryQuality.Review(Dictionary).Count;
        UpdateModTextCounts();
    }

    public void Load(string path, PackageSession? session = null)
    {
        var rows = session?.Rows ?? (System.IO.Path.GetExtension(path).Equals(".csv", StringComparison.OrdinalIgnoreCase) ? Csv.ReadRows(path) : (session = PackageSession.Open(path)).Rows);
        store.RestoreState(rows);
        foreach (var r in Rows)
            r.PropertyChanged -= RowChanged;
        Rows = rows;
        Session = session;
        Path = System.IO.Path.GetFullPath(path);
        undo.Clear();
        Dirty = false;
        foreach (var r in Rows)
            r.PropertyChanged += RowChanged;
        Changed?.Invoke();
    }

    void RowChanged(object? sender, PropertyChangedEventArgs e)
    {
        if (changing || e.PropertyName != nameof(TextRow.German))
            return;
        changing = true;
        ((TextRow)sender!).Status = "Manuell";
        changing = false;
        Dirty = true;
        Changed?.Invoke();
    }

    public void Snapshot()
    {
        undo.Push(Rows.Select(r => r.Clone()).ToList());
        if (undo.Count > 30)
        {
            var kept = undo.Take(30).Reverse().ToList();
            undo.Clear();
            foreach (var item in kept)
                undo.Push(item);
        }
    }

    public void Undo()
    {
        if (undo.Count == 0)
            return;
        var old = undo.Pop();
        changing = true;
        for (int i = 0; i < Rows.Count; i++)
        {
            Rows[i].German = old[i].German;
            Rows[i].Status = old[i].Status;
        }

        changing = false;
        Dirty = true;
        Changed?.Invoke();
    }

    public int Change(IEnumerable<TextRow> rows, Func<TextRow, (string Text, string Status)> transform)
    {
        var values = rows.Select(r => (Row: r, Value: transform(r))).Where(x => x.Row.German != x.Value.Text || x.Row.Status != x.Value.Status).ToList();
        if (values.Count == 0)
            return 0;
        Snapshot();
        changing = true;
        try
        {
            foreach (var x in values)
            {
                x.Row.German = x.Value.Text;
                x.Row.Status = x.Value.Status;
            }
        }
        finally
        {
            changing = false;
        }

        Dirty = true;
        Changed?.Invoke();
        return values.Count;
    }

    public int ApplyDictionary(bool overwrite = false)
    {
        var translator = new DictionaryTranslator(Dictionary);
        return Change(Rows.Where(r => overwrite || !r.IsTranslated), r => translator.Translate(r.Source)is { } t ? (t.Text, t.Status) : (r.German, r.Status));
    }

    public void AddDictionaries(IEnumerable<string> paths)
    {
        var imported = paths.SelectMany(Dictionaries.Load).ToList();
        var split = ModTextStore.Split(DictionaryQuality.CorrectKnown(imported, out _));
        Dictionary = Dictionaries.Merge(Dictionary.Concat(split.Words));
        store.SaveModTexts(ModTextStore.Merge(store.LoadModTexts(), split.ModTexts.Select(e =>
        {
            e.Approved = false;
            e.Reason = "Importiert – noch nicht geprüft.";
            return e;
        })));
        DictionaryReviewCount = DictionaryQuality.Review(Dictionary).Count;
        UpdateModTextCounts();
        Changed?.Invoke();
    }

    public int Validate(IEnumerable<TextRow> rows)
    {
        var list = rows.Where(r => r.German.Trim().Length > 0).ToList();
        int count = Change(list, r => (r.German, "Validiert"));
        store.Learn(list);
        Dictionary = store.LoadMaster();
        DictionaryReviewCount = DictionaryQuality.Review(Dictionary).Count;
        UpdateModTextCounts();
        return count;
    }

    public void LearnValidated()
    {
        store.Learn(Rows.Where(r => WordLexicon.IsWord(r.Source)));
        Dictionary = store.LoadMaster();
        DictionaryReviewCount = DictionaryQuality.Review(Dictionary).Count;
        UpdateModTextCounts();
        Changed?.Invoke();
    }

    void UpdateModTextCounts()
    {
        var entries = store.LoadModTexts();
        ApprovedModTextCount = entries.Count(e => e.Approved);
        PendingModTextCount = entries.Count(e => !e.Approved);
    }

    public void ReloadVocabulary()
    {
        Dictionary = store.LoadMaster();
        DictionaryReviewCount = DictionaryQuality.Review(Dictionary).Count;
        UpdateModTextCounts();
        Changed?.Invoke();
    }

    public void LearnModTexts()
    {
        store.Learn(Rows.Where(r => WordLexicon.IsModText(r.Source)));
        UpdateModTextCounts();
        Changed?.Invoke();
    }

    public int ApplyModTexts()
    {
        var lookup = store.LoadModTexts().Where(e => e.Approved && DictionaryQuality.StructuralProblem(e.Source, e.German) == null).GroupBy(e => LanguageRules.Normalize(e.Source)).ToDictionary(g => g.Key, g => g.First());
        return Change(Rows.Where(r => r.Status != "Validiert"), r => lookup.TryGetValue(LanguageRules.Normalize(r.Source), out var e) && DictionaryQuality.StructuralProblem(r.Source, e.German) == null ? (e.German, "Modtext (geprüft)") : (r.German, r.Status));
    }

    public void Save(string path, bool stringsOnly = false)
    {
        if (Session != null)
            Session.Save(path, stringsOnly);
        else
            Csv.SaveRows(path, Rows);
        Path = System.IO.Path.GetFullPath(path);
        store.SaveState(Rows);
        store.Remember(path, Rows);
        Dirty = false;
        Changed?.Invoke();
    }

    public void Close()
    {
        foreach (var r in Rows)
            r.PropertyChanged -= RowChanged;
        Rows = [];
        Session = null;
        Path = null;
        undo.Clear();
        Dirty = false;
        Changed?.Invoke();
    }

    public static bool Matches(TextRow r, string query, string state, string instance)
    {
        if (state != "Alle" && r.State != state)
            return false;
        if (instance != "Alle Instanzen" && r.Instance != instance)
            return false;
        return query.Trim().Length == 0 || new[]
        {
            r.Id,
            r.Source,
            r.German,
            r.Status
        }.Any(s => s.Contains(query.Trim(), StringComparison.OrdinalIgnoreCase));
    }
}
