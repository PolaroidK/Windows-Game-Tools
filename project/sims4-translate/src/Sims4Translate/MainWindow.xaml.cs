using System.ComponentModel;
using System.IO;
using System.Net.Http;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Data;
using System.Windows.Input;
using Sims4Translate.Core;
using Sims4Translate.Design;

namespace Sims4Translate;
public partial class MainWindow : BrandedWindow
{
    public Editor Editor { get; }
    public IUserInteraction Dialogs { get; }
    public UserStore Store { get; }
    public Settings Configuration { get; private set; }
    public bool Busy => operation != null;

    CancellationTokenSource? operation;
    readonly HttpClient client;
    ICollectionView? view;
    bool updating, detailDirty;
    TextRow? selected;
    const string Packages = "Sims-4-Package (*.package)|*.package";
    const string TextCsv = "Text-CSV (*.csv)|*.csv";
    const string DictionaryFiles = "Wörterbuch (*.dct;*.csv)|*.dct;*.csv";
    public MainWindow(UserStore store, IUserInteraction dialogs, HttpClient? client = null)
    {
        Store = store;
        Dialogs = dialogs;
        this.client = client ?? new HttpClient
        {
            Timeout = TimeSpan.FromSeconds(90)
        };
        Configuration = Settings.Load(store.SettingsPath);
        Editor = new(store);
        InitializeComponent();
        // Die erste Fenstergröße muss auch auf kleineren Arbeitsflächen passen.
        Width = Math.Min(Width, SystemParameters.WorkArea.Width);
        Height = Math.Min(Height, SystemParameters.WorkArea.Height);
        SourceInitialized += (_, _) => WindowTheme.Apply(this);
        StateFilter.ItemsSource = new[]
        {
            "Alle",
            "Fehlend",
            "Übersetzt",
            "Validiert",
            "Teilweise",
            "Prüfen"
        };
        StateFilter.SelectedIndex = 0;
        InstanceFilter.ItemsSource = new[]
        {
            "Alle Instanzen"
        };
        InstanceFilter.SelectedIndex = 0;
        Editor.Changed += Refresh;
        GermanEditor.TextChanged += (_, _) =>
        {
            if (!updating)
                detailDirty = true;
        };
        Closing += OnClosing;
        Closed += (_, _) =>
        {
            operation?.Cancel();
            this.client.Dispose();
        };
        Shortcut(Key.O, ModifierKeys.Control, async () => await OpenDialogAsync());
        Shortcut(Key.S, ModifierKeys.Control, () =>
        {
            SaveCurrent();
            return Task.CompletedTask;
        });
        Shortcut(Key.S, ModifierKeys.Control | ModifierKeys.Shift, () =>
        {
            SaveAs();
            return Task.CompletedTask;
        });
        Shortcut(Key.Z, ModifierKeys.Control, () =>
        {
            if (!Busy)
                Editor.Undo();
            return Task.CompletedTask;
        });
        Shortcut(Key.F5, ModifierKeys.None, () =>
        {
            ApplyDictionary();
            return Task.CompletedTask;
        });
        Shortcut(Key.F9, ModifierKeys.None, async () => await TranslateAsync(SelectedRows()));
        Shortcut(Key.F1, ModifierKeys.None, () =>
        {
            ValidateSelection();
            return Task.CompletedTask;
        });
        Shortcut(Key.R, ModifierKeys.Control, () =>
        {
            SearchReplace();
            return Task.CompletedTask;
        });
        Refresh();
    }

    void Shortcut(Key key, ModifierKeys modifiers, Func<Task> action)
    {
        var binding = new KeyBinding(new AsyncCommand(() => Run(action)), key, modifiers);
        InputBindings.Add(binding);
    }

    async void Run(Func<Task> action)
    {
        try
        {
            await action();
        }
        catch (Exception ex)
        {
            Error(ex);
        }
    }

    void Run(Action action)
    {
        try
        {
            action();
        }
        catch (Exception ex)
        {
            Error(ex);
        }
    }

    void Error(Exception ex)
    {
        StatusLabel.Text = "Vorgang fehlgeschlagen";
        Dialogs.Inform("Vorgang nicht abgeschlossen", ex is AggregateException ? ex.Message + "\n" + string.Join('\n', ((AggregateException)ex).InnerExceptions.Select(e => e.Message)) : ex.Message);
    }

    public void Refresh()
    {
        if (!IsInitialized)
            return;
        updating = true;
        try
        {
            if (view == null || !ReferenceEquals(RowsGrid.Tag, Editor.Rows))
            {
                view = CollectionViewSource.GetDefaultView(Editor.Rows);
                RowsGrid.Tag = Editor.Rows;
                RowsGrid.ItemsSource = view;
                InstanceFilter.ItemsSource = new[]
                {
                    "Alle Instanzen"
                }.Concat(Editor.Rows.Select(r => r.Instance).Where(s => s.Length > 0).Distinct()).ToArray();
                InstanceFilter.SelectedIndex = 0;
            }

            view.Filter = item => item is TextRow r && Editor.Matches(r, SearchBox.Text, (string? )StateFilter.SelectedItem ?? "Alle", (string? )InstanceFilter.SelectedItem ?? "Alle Instanzen");
            if (!view.IsEditingItem())
                view.Refresh();
            EmptyState.Visibility = Editor.Rows.Count == 0 ? Visibility.Visible : Visibility.Collapsed;
            StatsLabel.Text = $"{Editor.Rows.Count} Texte · {Editor.Rows.Count(r => !r.IsTranslated)} offen · {Editor.Rows.Count(r => r.Status == "Validiert")} validiert · {Editor.Dictionary.Count} Wörter · Modtexte: {Editor.ApprovedModTextCount}";
            Title = $"Sims4-Translate · 1.0{(Editor.Path != null ? " · " + Path.GetFileName(Editor.Path) : "")}{(Editor.Dirty ? " *" : "")}";
            SaveButton.IsEnabled = !Busy && Editor.Path != null;
            UndoButton.IsEnabled = !Busy && Editor.Rows.Count > 0;
            RowsGrid.IsEnabled = !Busy;
            GermanEditor.IsEnabled = !Busy;
            ApplyEditButton.IsEnabled = !Busy && RowsGrid.SelectedItem != null;
            TranslateButton.IsEnabled = !Busy && Editor.Rows.Count > 0;
            ValidateButton.IsEnabled = !Busy && Editor.Rows.Count > 0;
        }
        finally
        {
            updating = false;
        }
    }

    public bool CommitDetail()
    {
        if (!detailDirty || selected == null)
            return false;
        var row = selected;
        string text = GermanEditor.Text;
        Editor.Change(new[] { row }, _ => (text, "Manuell"));
        detailDirty = false;
        return true;
    }

    void ShowDetail(TextRow? row)
    {
        updating = true;
        selected = row;
        SourceEditor.Text = row?.Source ?? "";
        GermanEditor.Text = row?.German ?? "";
        detailDirty = false;
        updating = false;
    }

    void RowSelected(object sender, SelectionChangedEventArgs e)
    {
        if (updating)
            return;
        CommitDetail();
        ShowDetail(RowsGrid.SelectedItem as TextRow);
        Refresh();
    }

    void FilterChanged(object sender, TextChangedEventArgs e)
    {
        if (!updating && IsInitialized)
            Refresh();
    }

    void FilterSelectionChanged(object sender, SelectionChangedEventArgs e)
    {
        if (!updating && IsInitialized)
            Refresh();
    }

    void BeginCellEdit(object? sender, DataGridBeginningEditEventArgs e)
    {
        if (Busy)
        {
            e.Cancel = true;
            return;
        }

        Editor.Snapshot();
    }

    public List<TextRow> SelectedRows()
    {
        RowsGrid.CommitEdit(DataGridEditingUnit.Cell, true);
        RowsGrid.CommitEdit(DataGridEditingUnit.Row, true);
        CommitDetail();
        return RowsGrid.SelectedItems.Cast<TextRow>().ToList();
    }

    bool AllowReplace()
    {
        CommitDetail();
        return !Busy && (!Editor.Dirty || Dialogs.Confirm("Ungespeicherte Texte", "Ungespeicherte Änderungen verwerfen?"));
    }

    public async Task OpenPathAsync(string path, bool createCopy = false, string? copyTarget = null, string? sourcePath = null)
    {
        if (!AllowReplace())
            return;
        await WorkAsync(async token =>
        {
            var result = await Task.Run(() =>
            {
                token.ThrowIfCancellationRequested();
                if (Path.GetExtension(path).Equals(".csv", StringComparison.OrdinalIgnoreCase))
                    return (Session: (PackageSession? )null, Path: path);
                PackageSession session = createCopy ? PackageSession.CreateWorkCopy(path, copyTarget ?? ModTools.WorkTarget(path)) : PackageSession.Open(path, sourcePath != null ? Package.Load(sourcePath) : null);
                return (Session: session, Path: session.Path);
            }, token);
            Editor.Load(result.Path, result.Session);
            if (result.Session?.SkippedTables > 0)
                Dialogs.Inform("Beschädigte Tabellen", $"{result.Session.SkippedTables} STBL-Tabellen konnten nicht gelesen werden.");
            StatusLabel.Text = $"Geladen: {result.Path}";
        });
        if (Editor.Rows.Count > 0)
        {
            RowsGrid.SelectedIndex = 0;
            ShowDetail(Editor.Rows[0]);
        }
    }

    async Task OpenDialogAsync()
    {
        if (Busy)
            return;
        string? path = Dialogs.Open(Packages);
        if (path == null)
            return;
        if (ModTools.IsWork(path))
        {
            string root = ModTools.Inside(ModTools.DefaultRoot, path) ? ModTools.DefaultRoot : Path.GetDirectoryName(Path.GetDirectoryName(path))!;
            await OpenPathAsync(path, sourcePath: ModTools.FindSource(path, root));
            return;
        }

        string? mode = Dialogs.Select("Package öffnen", new[] { "Deutsche Arbeitskopie", "Original bearbeiten" });
        if (mode == null)
            return;
        bool copy = mode.StartsWith("Deutsche", StringComparison.Ordinal);
        if (copy)
        {
            string? target = Dialogs.Save(Packages, ModTools.WorkTarget(path));
            if (target == null)
                return;
            if (Path.GetFullPath(target).Equals(Path.GetFullPath(path), StringComparison.OrdinalIgnoreCase))
            {
                Dialogs.Inform("Arbeitskopie", "Die Arbeitskopie braucht einen anderen Pfad als das Original.");
                return;
            }

            await OpenPathAsync(path, true, target);
            if (ModTools.Inside(ModTools.DefaultRoot, target))
                ModTools.EnsurePriority(ModTools.DefaultRoot);
        }
        else
            await OpenPathAsync(path);
    }

    public void SaveCurrent(string? target = null, bool stringsOnly = false)
    {
        if (Busy || Editor.Path == null)
            return;
        CommitDetail();
        RowsGrid.CommitEdit();
        Editor.Save(target ?? Editor.Path, stringsOnly);
        StatusLabel.Text = "Gespeichert";
        ShowDetail(RowsGrid.SelectedItem as TextRow);
        Refresh();
    }

    void SaveAs(bool stringsOnly = false)
    {
        if (Editor.Path == null || Busy)
            return;
        string? path = Dialogs.Save(Editor.Session != null ? Packages : TextCsv, Path.GetFileName(Editor.Path));
        if (path != null)
            SaveCurrent(path, stringsOnly);
    }

    public void ApplyDictionary()
    {
        if (Busy)
            return;
        CommitDetail();
        int n = Editor.ApplyDictionary();
        StatusLabel.Text = $"{n} Texte aus dem Wörterbuch ergänzt";
        ShowDetail(RowsGrid.SelectedItem as TextRow);
        Refresh();
    }

    public void ValidateSelection()
    {
        if (Busy)
            return;
        int n = Editor.Validate(SelectedRows());
        StatusLabel.Text = $"{n} Texte validiert";
        Refresh();
    }

    public void Repair(string kind, bool allCandidates = false)
    {
        if (Busy)
            return;
        var rows = SelectedRows();
        if (rows.Count == 0 || allCandidates)
            rows = Editor.Rows.Where(ModTools.PolishCandidate).ToList();
        rows = rows.Where(r => r.Status != "Validiert").ToList();
        int n = Editor.Change(rows, r => (kind switch
        {
            "brand" => LanguageRules.RepairBrand(r.Source, r.German),
            "pronouns" => LanguageRules.Pronouns(r.Source, r.German),
            _ => LanguageRules.Polish(r.Source, r.German)}, "Nachbearbeitet"));
        StatusLabel.Text = $"{n} Texte nachbearbeitet";
        ShowDetail(RowsGrid.SelectedItem as TextRow);
        Refresh();
    }

    public void SearchReplace()
    {
        if (Busy || Editor.Rows.Count == 0)
            return;
        string? find = Dialogs.Prompt("Suchen und ersetzen", "In deutschen Texten suchen:");
        if (string.IsNullOrEmpty(find))
            return;
        string? replacement = Dialogs.Prompt("Suchen und ersetzen", "Ersetzen durch:");
        if (replacement == null)
            return;
        var selectedRows = SelectedRows();
        var rows = selectedRows.Count > 1 ? selectedRows : Editor.Rows;
        int n = Editor.Change(rows.Where(r => r.German.Contains(find, StringComparison.Ordinal)), r => (r.German.Replace(find, replacement, StringComparison.Ordinal), "Ersetzt"));
        StatusLabel.Text = $"{n} Texte geändert";
        ShowDetail(RowsGrid.SelectedItem as TextRow);
        Refresh();
    }

    public async Task TranslateAsync(IReadOnlyList<TextRow> rows, bool polish = false)
    {
        if (Busy || rows.Count == 0)
            return;
        rows = rows.Where(r => r.Status != "Validiert").ToList();
        if (rows.Count == 0)
            return;
        if (!Dialogs.Confirm(polish ? "Groq-Lektorat" : "Online-Übersetzung", $"{rows.Count} Texte an {(polish ? "Groq" : Configuration.Provider)} senden?"))
            return;
        await WorkAsync(async token =>
        {
            var online = new OnlineTranslator(client);
            var jobs = rows.Select((r, i) => new TranslationJob(i.ToString(), r.Source, r.German)).ToList();
            int done = 0;
            var results = new Dictionary<string, string>();
            var settings = Configuration;
            if (settings.ApiKey.Length == 0)
                settings = settings with
                {
                    ApiKey = Environment.GetEnvironmentVariable("GROQ_API_KEY") ?? ""
                };
            foreach (var block in OnlineTranslator.Blocks(jobs, Math.Min(Configuration.BatchSize, 1000)))
            {
                token.ThrowIfCancellationRequested();
                Dictionary<string, string> translated;
                if (polish || Configuration.Provider == "Groq KI")
                    translated = await online.GroqAsync(block, settings, polish, token);
                else
                {
                    translated = [];
                    foreach (var job in block)
                    {
                        token.ThrowIfCancellationRequested();
                        translated[job.Id] = await online.GoogleAsync(job.Source, token);
                    }
                }

                token.ThrowIfCancellationRequested();
                foreach (var item in translated)
                    results.Add(item.Key, item.Value);
                done += block.Count;
                StatusLabel.Text = $"Online: {done}/{jobs.Count}";
            }

            token.ThrowIfCancellationRequested();
            Editor.Change(rows, r =>
            {
                int i = rows.IndexOfReference(r);
                string text = results[i.ToString()];
                return (LanguageRules.Polish(r.Source, text), polish ? "KI-Lektorat" : Configuration.Provider);
            });
            StatusLabel.Text = $"{done} Texte übernommen";
            ShowDetail(RowsGrid.SelectedItem as TextRow);
        });
    }

    public async Task AuditAsync(string root)
    {
        if (Busy)
            return;
        await WorkAsync(async token =>
        {
            var progress = new Progress<(int Done, int Total)>(p => StatusLabel.Text = $"Mods-Prüfung: {p.Done}/{p.Total}");
            var results = await ModTools.AuditFolderAsync(root, Store, token, progress);
            string report = Path.Combine(Store.Root, "last_package_audit.csv");
            ModTools.SaveAudit(report, results);
            var relevant = results.Where(r => r.Open > 0 || r.Pronouns > 0 || r.Error.Length > 0).ToList();
            StatusLabel.Text = $"{results.Count} Packages geprüft · {relevant.Count} auffällig";
            string? selected = Dialogs.Select("Übersetzungsbedarf", relevant.Select(r => $"{r.Priority} · {r.Open}/{r.Total} offen · {r.Pronouns} Pronomen · {r.Path}{(r.Error.Length > 0 ? " · " + r.Error : "")}").ToList());
            if (selected != null)
            {
                int index = relevant.FindIndex(r => selected.Contains(r.Path, StringComparison.Ordinal));
                if (index >= 0)
                    pendingOpen = relevant[index].Path;
            }
        });
        if (pendingOpen != null)
        {
            string path = pendingOpen;
            pendingOpen = null;
            await OpenPathAsync(path);
        }
    }

    string? pendingOpen;
    public async Task PolishFolderAsync(string root)
    {
        if (Busy || !AllowReplace() || !Dialogs.Confirm("Ordner mit Groq lektorieren", "Auffällige Texte der Arbeitskopien an Groq senden und speichern? Sicherungen werden angelegt. Bei Abbruch bleiben fertige Dateien gespeichert."))
            return;
        Editor.Close();
        ShowDetail(null);
        await WorkAsync(async token =>
        {
            var settings = Configuration with
            {
                ApiKey = Configuration.ApiKey.Length > 0 ? Configuration.ApiKey : Environment.GetEnvironmentVariable("GROQ_API_KEY") ?? ""
            };
            var progress = new Progress<(int Done, int Total)>(p => StatusLabel.Text = $"Ordner-Lektorat: {p.Done}/{p.Total}");
            var results = await BatchTools.PolishFolderAsync(root, Store, settings, new OnlineTranslator(client), token, progress);
            BatchTools.SaveReport(Path.Combine(Store.Root, "reports", "ai_polish_all_packages.csv"), results);
            StatusLabel.Text = $"{results.Count} Arbeitskopien geprüft · {results.Sum(r => r.Changed)} Texte geändert · {results.Count(r => r.Error.Length > 0)} Fehler";
        });
    }

    public void Organize(string root, bool full)
    {
        if (Busy || !AllowReplace())
            return;
        var plan = ModTools.Plan(root, full);
        string preview = string.Join('\n', plan.Moves.Take(40).Select(m => $"{Path.GetRelativePath(root, m.Source)} → {Path.GetRelativePath(root, m.Target)}"));
        if (plan.Moves.Count == 0)
        {
            Dialogs.Inform("Sortierung", "Keine verschiebbaren Dateien gefunden. Konflikte: " + plan.Conflicts.Count);
            return;
        }

        if (Dialogs.Confirm("Sortierplan prüfen", $"{plan.Moves.Count} Verschiebungen · {plan.Conflicts.Count} Konflikte · {plan.Skipped.Count} ausgelassen\n\n{preview}\n\nDateien verschieben und Resource.cfg aktualisieren? Konflikte werden übersprungen."))
        {
            Editor.Close();
            ShowDetail(null);
            ModTools.Apply(plan);
            StatusLabel.Text = $"{plan.Moves.Count} Dateien sortiert";
        }
    }

    public void ExportMissing(string path) => Csv.SaveRows(path, Editor.Rows.Where(r => !r.IsTranslated));
    public async Task WorkAsync(Func<CancellationToken, Task> action)
    {
        if (Busy)
            return;
        operation = new();
        CancelButton.Visibility = Visibility.Visible;
        OpenButton.IsEnabled = false;
        Refresh();
        try
        {
            await action(operation.Token);
        }
        catch (OperationCanceledException)
        {
            StatusLabel.Text = "Vorgang abgebrochen";
        }
        finally
        {
            operation.Dispose();
            operation = null;
            CancelButton.Visibility = Visibility.Collapsed;
            OpenButton.IsEnabled = true;
            Refresh();
        }
    }

    void OnClosing(object? sender, CancelEventArgs e)
    {
        if (Busy)
        {
            operation?.Cancel();
            e.Cancel = true;
            StatusLabel.Text = "Abbruch läuft …";
            return;
        }

        CommitDetail();
        if (Editor.Dirty && !Dialogs.Confirm("Ungespeicherte Texte", "Bearbeitung ohne Speichern beenden?"))
            e.Cancel = true;
    }

    void ShowMenu(Button anchor, params (string Label, Action Action)[] items)
    {
        var menu = new ContextMenu
        {
            PlacementTarget = anchor
        };
        foreach (var item in items)
        {
            var entry = new MenuItem
            {
                Header = item.Label,
                IsEnabled = !Busy
            };
            entry.Click += (_, _) => Run(item.Action);
            menu.Items.Add(entry);
        }

        menu.IsOpen = true;
    }

    void FileMenuClick(object sender, RoutedEventArgs e) => ShowMenu(FileMenuButton, ("CSV importieren …", () =>
    {
        string? p = Dialogs.Open(TextCsv);
        if (p != null)
            Run(() => OpenPathAsync(p));
    }), ("Unfertige Arbeit fortsetzen …", () =>
    {
        var recent = Store.UnfinishedRecent();
        string? s = Dialogs.Select("Unfertige Arbeit", recent.Select(r => $"{r.name} · {r.open} offen · {r.review} prüfen · {r.path}").ToList());
        if (s != null)
            Run(() => OpenPathAsync(recent.First(r => s.EndsWith(r.path, StringComparison.Ordinal)).path));
    }), ("Speichern als …", () => SaveAs()), ("STBL-Übersetzung exportieren …", () => SaveAs(true)), ("Fehlende Texte als CSV …", () =>
    {
        string? p = Dialogs.Save(TextCsv, "Fehlende-Texte.csv");
        if (p != null)
            ExportMissing(p);
    }), ("Datei schließen", () =>
    {
        if (AllowReplace())
        {
            Editor.Close();
            ShowDetail(null);
        }
    }));
    void TranslateMenuClick(object sender, RoutedEventArgs e) => ShowMenu(TranslateMenuButton, ("Aus Wörterbüchern übersetzen", ApplyDictionary), ("Auswahl online übersetzen", () => Run(() => TranslateAsync(SelectedRows()))), ("Fehlende Texte online übersetzen", () => Run(() => TranslateAsync(Editor.Rows.Where(r => !r.IsTranslated).ToList()))), ("Alle auffälligen Texte online neu übersetzen", () => Run(() => TranslateAsync(Editor.Rows.Where(ModTools.PolishCandidate).ToList()))), ("Offline glätten", () => Repair("polish")), ("KI-Lektorat für Auswahl", () => Run(() => TranslateAsync(SelectedRows(), true))), ("KI-Lektorat für alle auffälligen Texte", () => Run(() => TranslateAsync(Editor.Rows.Where(ModTools.PolishCandidate).ToList(), true))), ("Pronomen reparieren", () => Repair("pronouns")), ("Wicked-Begriffe reparieren", () => Repair("brand")), ("Auswahl validieren", ValidateSelection), ("Alle vorhandenen Übersetzungen validieren", () =>
    {
        if (Dialogs.Confirm("Alle validieren", "Alle ausgefüllten Texte als geprüft markieren?"))
            Editor.Validate(Editor.Rows);
    }), ("Alle Übersetzungen zurücksetzen", () =>
    {
        if (Dialogs.Confirm("Übersetzungen leeren", "Alle deutschen Felder leeren? Rückgängig ist bis zum Schließen möglich."))
            Editor.Change(Editor.Rows, _ => ("", "Zurückgesetzt"));
    }), ("Suchen und ersetzen", SearchReplace));
    void DictionaryMenuClick(object sender, RoutedEventArgs e) => ShowMenu(DictionaryMenuButton, ("Wörterbuch anzeigen …", () => new DictionaryWindow(Editor.Dictionary).ShowDialog()), ("DCT-/CSV-Wörterbücher laden …", () =>
    {
        var paths = Dialogs.OpenMany(DictionaryFiles);
        if (paths.Length > 0)
            Editor.AddDictionaries(paths);
    }), ("Geprüfte Begriffe lernen", Editor.LearnValidated), ("Wörterbuch speichern …", () =>
    {
        string? p = Dialogs.Save(DictionaryFiles, "Deutsch_Master.dct");
        if (p != null)
            Dictionaries.Save(p, Editor.Dictionary);
    }), ("Begriffe exportieren …", () =>
    {
        string? p = Dialogs.Save(DictionaryFiles, "Gelernte-Begriffe.dct");
        if (p != null)
            Dictionaries.Save(p, Editor.Rows.Where(r => WordLexicon.IsWord(r.Source) && DictionaryQuality.CanLearn(r.Source, r.German)).Select(r => new DictionaryEntry(r.Id, r.Source, r.German)));
    }));
    void ModTextsMenuClick(object sender, RoutedEventArgs e) => ShowMenu(ModTextsMenuButton, ("Geprüfte Modtexte anwenden", () =>
    {
        CommitDetail();
        int n = Editor.ApplyModTexts();
        StatusLabel.Text = $"{n} Modtexte übernommen";
        ShowDetail(RowsGrid.SelectedItem as TextRow);
    }), ("Modtexte verwalten …", () =>
    {
        new ModTextsWindow(Store, Dialogs).ShowDialog();
        Editor.ReloadVocabulary();
    }), ("Validierte Modtexte lernen", Editor.LearnModTexts));
    void ModsMenuClick(object sender, RoutedEventArgs e) => ShowMenu(ModsMenuButton, ("Standard-Mods-Ordner prüfen", () => Run(() => AuditAsync(ModTools.DefaultRoot))), ("Ordner auf Übersetzungsbedarf prüfen …", () =>
    {
        string? root = Dialogs.Folder(ModTools.DefaultRoot);
        if (root != null)
            Run(() => AuditAsync(root));
    }), ("Übersetzungen sortieren …", () =>
    {
        string? root = Dialogs.Folder(ModTools.DefaultRoot);
        if (root != null)
            Organize(root, false);
    }), ("Mods und Scripts strukturieren …", () =>
    {
        string? root = Dialogs.Folder(ModTools.DefaultRoot);
        if (root != null)
            Organize(root, true);
    }), ("Übersetzungspriorität einrichten …", () =>
    {
        string? root = Dialogs.Folder(ModTools.DefaultRoot);
        if (root != null && Dialogs.Confirm("Resource.cfg", "Übersetzungen im gewählten Ordner mit hoher Priorität laden? Die vorhandene Konfiguration wird gesichert."))
            ModTools.EnsurePriority(root);
    }), ("Übersetzungsordner mit Groq lektorieren …", () =>
    {
        string? root = Dialogs.Folder(ModTools.DefaultRoot);
        if (root != null)
            Run(() => PolishFolderAsync(root));
    }));
    void OpenClick(object sender, RoutedEventArgs e) => Run(OpenDialogAsync);
    void SaveClick(object sender, RoutedEventArgs e) => Run(() => SaveCurrent());
    void UndoClick(object sender, RoutedEventArgs e) => Run(() =>
    {
        if (!Busy)
            Editor.Undo();
        ShowDetail(RowsGrid.SelectedItem as TextRow);
    });
    void ApplyEditClick(object sender, RoutedEventArgs e) => Run(() =>
    {
        CommitDetail();
        Refresh();
    });
    void TranslateClick(object sender, RoutedEventArgs e) => Run(() => TranslateAsync(SelectedRows()));
    void ValidateClick(object sender, RoutedEventArgs e) => Run(ValidateSelection);
    void CancelClick(object sender, RoutedEventArgs e) => operation?.Cancel();
    void SettingsClick(object sender, RoutedEventArgs e) => Run(() =>
    {
        if (Busy)
            return;
        var s = Dialogs.Settings(Configuration.Provider, Configuration.BatchSize, Configuration.Model, Configuration.ApiKey);
        if (s.HasValue)
        {
            Configuration = new(s.Value.Provider, s.Value.Batch, s.Value.Model, s.Value.Key);
            Configuration.Save(Store.SettingsPath);
            StatusLabel.Text = "Einstellungen gespeichert";
        }
    });
    void HelpClick(object sender, RoutedEventArgs e) => Dialogs.Inform("Sims4-Translate · Bedienhilfe", "1. Package öffnen oder Datei → CSV importieren. Eine deutsche STBL-Arbeitskopie schützt das Original.\n2. Zeile auswählen, Übersetzung unten bearbeiten und übernehmen oder direkt die Deutsch-Spalte ändern.\n3. Wörterbuch anwenden (F5), Pronomen reparieren oder offline glätten.\n4. Ergebnis prüfen und Auswahl validieren (F1). Geeignete Begriffe werden ohne doppelte Ausgangsbegriffe gelernt.\n5. Speichern (Strg+S) oder Speichern als (Strg+Umschalt+S). Vorhandene Ziele werden als .bak gesichert.\n\nOnline ist optional: Einstellungen prüfen, Zeilen auswählen, F9. Validierte Zeilen werden ausgelassen. Abbrechen übernimmt keine Teilergebnisse.\n\nFarben: Rot = fehlt · Blau = prüfen · Gelb = teilweise · Grün = validiert.\n\nMods-Prüfung verändert keine Packages. Sortieren zeigt vorher einen Plan und überspringt Konflikte.\n\nRückgängig: Strg+Z · Suchen und ersetzen: Strg+R.\n\nVerantwortlich: BerlinAlexK93. Unabhängiges Projekt, nicht von EA/Maxis. Eigene Projektlizenz noch nicht festgelegt.");
}

static class ViewExtensions
{
    public static bool IsEditingItem(this ICollectionView view) => view is IEditableCollectionView e && (e.IsEditingItem || e.IsAddingNew);
    public static int IndexOfReference<T>(this IReadOnlyList<T> rows, T value)
    {
        for (int i = 0; i < rows.Count; i++)
            if (ReferenceEquals(rows[i], value))
                return i;
        throw new InvalidOperationException("Zeile wurde während der Verarbeitung ersetzt.");
    }
}

sealed class AsyncCommand(Action action) : ICommand
{
    public bool CanExecute(object? parameter) => true;
    public void Execute(object? parameter) => action();
    public event EventHandler? CanExecuteChanged
    {
        add
        {
        }

        remove
        {
        }
    }
}
