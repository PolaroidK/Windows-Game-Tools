using System.IO;
using System.Net;
using System.Net.Http;
using System.Text.Json;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Media;
using System.Windows.Media.Imaging;
using System.Windows.Threading;
using Sims4Translate;
using Sims4Translate.Core;

static class Program
{
    static int passed, failed;
    static string root = "";
    static MainWindow window = null!;
    static Dialogs dialogs = null!;
    static void Check(bool condition, string message = "Bedingung nicht erfüllt")
    {
        if (!condition)
            throw new Exception(message);
    }

    static void Equal<T>(T expected, T actual) => Check(EqualityComparer<T>.Default.Equals(expected, actual), $"{expected} != {actual}");
    static void Test(string name, Action action)
    {
        Console.WriteLine($"START {name}");
        try
        {
            action();
            passed++;
            Console.WriteLine($"OK {name}");
        }
        catch (Exception e)
        {
            failed++;
            Console.WriteLine($"FEHLER {name}: {e}");
        }
    }

    static void Await(Task task)
    {
        var frame = new DispatcherFrame();
        var deadline = System.Diagnostics.Stopwatch.StartNew();
        var timer = new DispatcherTimer
        {
            Interval = TimeSpan.FromMilliseconds(10)
        };
        timer.Tick += (_, _) =>
        {
            if (task.IsCompleted || deadline.Elapsed > TimeSpan.FromSeconds(30))
                frame.Continue = false;
        };
        timer.Start();
        Dispatcher.PushFrame(frame);
        timer.Stop();
        if (!task.IsCompleted)
            throw new TimeoutException("Der WPF-Vorgang wurde innerhalb von 30 Sekunden nicht abgeschlossen.");
        task.GetAwaiter().GetResult();
    }

    static Button Button(string name) => (Button)window.FindName(name);
    static T Control<T>(string name)
        where T : class => (T)window.FindName(name);
    static void Click(string name) => Button(name).RaiseEvent(new RoutedEventArgs(System.Windows.Controls.Primitives.ButtonBase.ClickEvent));
    static string PathFor(string path) => Path.Combine(root, path);
    static void LoadCsv(string source = "Hello World", string german = "")
    {
        string p = PathFor(Guid.NewGuid() + ".csv");
        Csv.SaveRows(p, new[] { new TextRow { Id = "1", Source = source, German = german }, new TextRow { Id = "2", Source = "Other phrase", German = "" } });
        Await(window.OpenPathAsync(p));
    }

    [STAThread]
    public static int Main(string[] args)
    {
        if (args.Length != 0 && (args.Length != 2 || args[0] != "--capture"))
            throw new ArgumentException("Aufruf ohne Argumente oder mit --capture <PNG-Datei>.");
        root = Path.Combine(Path.GetTempPath(), "Sims4Translate.UiTests", Guid.NewGuid().ToString("N"));
        Directory.CreateDirectory(root);
        string? originalKey = Environment.GetEnvironmentVariable("GROQ_API_KEY");
        Environment.SetEnvironmentVariable("GROQ_API_KEY", null);
        try
        {
        // Nur die echten Designressourcen laden. Der produktive App-Start darf
        // beim Pumpen des Dispatchers kein zweites Fenster oder Nutzerprofil öffnen.
        var app = new Application
        {
            ShutdownMode = ShutdownMode.OnExplicitShutdown
        };
        foreach (string resource in new[] { "DesignSystem.xaml", "EditorStyles.xaml" })
            app.Resources.MergedDictionaries.Add(new ResourceDictionary
            {
                Source = new Uri($"pack://application:,,,/Sims4-Translate;component/Design/{resource}")
            });
        SynchronizationContext.SetSynchronizationContext(new DispatcherSynchronizationContext(Dispatcher.CurrentDispatcher));
        dialogs = new();
        window = new(new UserStore(PathFor("data")), dialogs, new HttpClient(new Handler()));
        if (args.Length == 2)
        {
            Capture(Path.GetFullPath(args[1]));
            window.Editor.Close();
            window.Close();
            app.Shutdown();
            return 0;
        }
        Test("WPF-Oberfläche/Styles/Logo lassen sich vollständig aufbauen", () =>
        {
            window.ApplyTemplate();
            window.Measure(new Size(1300, 900));
            window.Arrange(new Rect(0, 0, 1300, 900));
            window.UpdateLayout();
            Check(window.Icon != null);
            Equal(Color.FromRgb(0x10, 0x1B, 0x2C), ((SolidColorBrush)window.FindResource("Canvas")).Color);
            Check(window.FindResource(typeof(DataGrid)) is Style);
            Check(window.FindResource(typeof(ContextMenu)) is Style);
            Check(window.FindResource(typeof(ComboBox)) is Style);
        });
        Test("Leere Oberfläche sperrt Speichern", () => Check(!Button("SaveButton").IsEnabled));
        Test("Eigene Fensterleisten minimieren/maximieren/wiederherstellen", () =>
        {
            var w = new Sims4Translate.Design.BrandedWindow
            {
                Content = new TextBlock
                {
                    Text = "Test"
                }
            };
            w.ApplyTemplate();
            w.Measure(new Size(700, 400));
            w.Arrange(new Rect(0, 0, 700, 400));
            Button Part(string name) => (Button)w.Template.FindName(name, w);
            Part("PART_Maximize").RaiseEvent(new RoutedEventArgs(System.Windows.Controls.Primitives.ButtonBase.ClickEvent));
            Equal(WindowState.Maximized, w.WindowState);
            Part("PART_Maximize").RaiseEvent(new RoutedEventArgs(System.Windows.Controls.Primitives.ButtonBase.ClickEvent));
            Equal(WindowState.Normal, w.WindowState);
            Part("PART_Minimize").RaiseEvent(new RoutedEventArgs(System.Windows.Controls.Primitives.ButtonBase.ClickEvent));
            Equal(WindowState.Minimized, w.WindowState);
            w.WindowState = WindowState.Normal;
            Equal(WindowStyle.None, w.WindowStyle);
            w.Close();
        });
        Test("Dateiauswahl listet nur passenden Typ und Ordner", () =>
        {
            string dir = PathFor("picker");
            Directory.CreateDirectory(Path.Combine(dir, "Unterordner"));
            File.WriteAllText(Path.Combine(dir, "Text.csv"), "source;german");
            File.WriteAllText(Path.Combine(dir, "Andere.txt"), "test");
            var picker = new FilePickerWindow(PickerMode.Open, "CSV|*.csv", dir, "", false, dialogs);
            picker.ApplyTemplate();
            Equal(2, picker.EntriesGrid.Items.Count);
            picker.FileNameBox.Text = "Text.csv";
            Check(picker.TryAccept());
            Equal(Path.Combine(dir, "Text.csv"), picker.SelectedPaths.Single());
            picker.Close();
        });
        Test("Dateiauswahl navigiert mit vollständigem Pfad", () =>
        {
            string dir = PathFor("picker");
            var picker = new FilePickerWindow(PickerMode.Folder, "Ordner|*", dir, "", false, dialogs);
            Check(picker.Browse(Path.Combine(dir, "Unterordner")));
            Check(picker.TryAccept());
            Equal(Path.Combine(dir, "Unterordner"), picker.SelectedPaths.Single());
            Check(!picker.Browse(PathFor("existiert-nicht")));
            Check(picker.ErrorLabel.Text.Length > 0);
            picker.Close();
        });
        Test("Dateiauswahl prüft Dateityp und Existenz", () =>
        {
            var picker = new FilePickerWindow(PickerMode.Open, "CSV|*.csv", PathFor("picker"), "", false, dialogs);
            picker.FileNameBox.Text = "Andere.txt";
            Check(!picker.TryAccept());
            picker.FileNameBox.Text = "Fehlt.csv";
            Check(!picker.TryAccept());
            picker.Close();
        });
        Test("Speicherauswahl ergänzt Endung und respektiert Ablehnung", () =>
        {
            var picker = new FilePickerWindow(PickerMode.Save, "CSV|*.csv", PathFor("picker"), "Neu", false, dialogs);
            Check(picker.TryAccept());
            Check(picker.SelectedPaths.Single().EndsWith("Neu.csv", StringComparison.Ordinal));
            picker.FileNameBox.Text = "Text.csv";
            dialogs.ConfirmValue = false;
            Check(!picker.TryAccept());
            dialogs.ConfirmValue = true;
            Check(picker.TryAccept());
            Check(!File.Exists(PathFor("picker/Neu.csv")));
            picker.Close();
        });
        Test("Mehrfachauswahl erhält alle ausgewählten Dateien", () =>
        {
            string dir = PathFor("picker-multi");
            Directory.CreateDirectory(dir);
            File.WriteAllText(Path.Combine(dir, "a.dct"), "a");
            File.WriteAllText(Path.Combine(dir, "b.dct"), "b");
            var picker = new FilePickerWindow(PickerMode.Open, "DCT|*.dct", dir, "", true, dialogs);
            picker.EntriesGrid.SelectAll();
            Check(picker.TryAccept());
            Equal(2, picker.SelectedPaths.Length);
            picker.Close();
        });
        Test("Wörterbuchfenster durchsucht Begriffe und zeigt keine internen Kontextfälle", () =>
        {
            var review = new DictionaryWindow(window.Editor.Dictionary.Concat(new[] { new DictionaryEntry("internal", "Gross", "Brutto") }).ToList());
            review.ApplyTemplate();
            review.Measure(new Size(1000, 600));
            review.Arrange(new Rect(0, 0, 1000, 600));
            Equal(WindowStyle.None, review.WindowStyle);
            var panel = (Grid)review.Content;
            var search = panel.Children.OfType<TextBox>().Single();
            var entries = panel.Children.OfType<DataGrid>().Single();
            Equal(window.Editor.Dictionary.Count, entries.Items.Count);
            Check(entries.Columns.All(c => c.Header as string is "Englisch" or "Deutsch"));
            search.Text = "Schenkelverkehr";
            Check(entries.Items.Cast<DictionaryEntry>().Any(e => e.Source == "Thighjob"));
            Check(entries.Items.Cast<DictionaryEntry>().All(e => e.Source.Contains(search.Text, StringComparison.OrdinalIgnoreCase) || e.German.Contains(search.Text, StringComparison.OrdinalIgnoreCase)));
            search.Text = "unfindbar-xyz";
            Equal(0, entries.Items.Count);
            search.Clear();
            Equal(window.Editor.Dictionary.Count, entries.Items.Count);
            review.Close();
        });
        Test("CSV laden zeigt echte Datenzeilen", () =>
        {
            LoadCsv();
            Equal(2, window.Editor.Rows.Count);
            Equal(2, Control<DataGrid>("RowsGrid").Items.Count);
            Check(Button("SaveButton").IsEnabled);
        });
        Test("Detailbearbeitung über echten Button", () =>
        {
            Control<DataGrid>("RowsGrid").SelectedIndex = 0;
            Control<TextBox>("GermanEditor").Text = "Hallo Welt";
            Click("ApplyEditButton");
            Equal("Hallo Welt", window.Editor.Rows[0].German);
            Equal("Manuell", window.Editor.Rows[0].Status);
            Check(window.Editor.Dirty);
        });
        Test("Validieren und mehrfaches Lernen ohne Dubletten", () =>
        {
            Click("ValidateButton");
            Equal("Validiert", window.Editor.Rows[0].Status);
            int n = window.Store.LoadMaster().Count;
            Click("ValidateButton");
            Click("ValidateButton");
            Equal(n, window.Store.LoadMaster().Count);
        });
        Test("Ändern hebt Validierung auf, Undo stellt sie wieder her", () =>
        {
            Control<TextBox>("GermanEditor").Text = "Neue Übersetzung";
            Click("ApplyEditButton");
            Equal("Manuell", window.Editor.Rows[0].Status);
            Click("UndoButton");
            Equal("Hallo Welt", window.Editor.Rows[0].German);
            Equal("Validiert", window.Editor.Rows[0].Status);
            Equal("Hallo Welt", Control<TextBox>("GermanEditor").Text);
        });
        Test("Speichern-Button schreibt CSV und Prüfstand", () =>
        {
            Click("SaveButton");
            Check(!window.Editor.Dirty);
            Equal("Hallo Welt", Csv.ReadRows(window.Editor.Path!)[0].German);
            Check(File.Exists(Path.Combine(window.Store.Root, "package_state.json")));
        });
        Test("Suchfilter und Statusfilter", () =>
        {
            Control<TextBox>("SearchBox").Text = "Other";
            Equal(1, Control<DataGrid>("RowsGrid").Items.Count);
            Control<TextBox>("SearchBox").Text = "";
            Control<ComboBox>("StateFilter").SelectedItem = "Validiert";
            Equal(1, Control<DataGrid>("RowsGrid").Items.Count);
            Control<ComboBox>("StateFilter").SelectedItem = "Alle";
            Equal(2, Control<DataGrid>("RowsGrid").Items.Count);
        });
        Test("Wörterbuch anwenden und Rückgängig", () =>
        {
            LoadCsv("Hello");
            string p = PathFor("custom.dct");
            Dictionaries.Save(p, new[] { new DictionaryEntry("1", "Hello", "Hallo zusammen") });
            window.Editor.AddDictionaries(new[] { p });
            window.ApplyDictionary();
            Check(window.Editor.Rows[0].German.StartsWith("Hallo"));
            Click("UndoButton");
            Equal("", window.Editor.Rows[0].German);
        });
        Test("Suchen/Ersetzen und Undo", () =>
        {
            LoadCsv("Hello", "Hallo Welt");
            dialogs.Prompts.Enqueue("Welt");
            dialogs.Prompts.Enqueue("zusammen");
            window.SearchReplace();
            Equal("Hallo zusammen", window.Editor.Rows[0].German);
            Click("UndoButton");
            Equal("Hallo Welt", window.Editor.Rows[0].German);
        });
        Test("Pronomenreparatur bewahrt validierte Zeilen", () =>
        {
            LoadCsv("Original", "mit {0.SimPronounObjective}");
            window.Repair("pronouns");
            Equal("mit {M0.ihm}{F0.ihr}", window.Editor.Rows[0].German);
            window.Editor.Validate(new[] { window.Editor.Rows[0] });
            window.Repair("pronouns");
            Equal("Validiert", window.Editor.Rows[0].Status);
        });
        Test("Wicked-Begriffe und Offline-Glättung", () =>
        {
            LoadCsv("WickedWhims", "Böse Launen");
            window.Repair("brand");
            Equal("WickedWhims", window.Editor.Rows[0].German);
        });
        Test("Package öffnen/editieren/speichern erhält Originalquelle", () =>
        {
            string path = PathFor("source.package"), target = PathFor("translation.package");
            var stbl = Stbl.Write(new[] { new StblString(42, "Hello {0.Name}", 7) });
            Package.Create(new[] { new Resource(Resource.StblType, 0, 0, 77, 0, 1, (uint)stbl.Length, stbl), new Resource(7, 8, 9, 10, 0, 1, 4, new byte[] { 1, 2, 3, 4 }) }).Save(path, false);
            var before = File.ReadAllBytes(path);
            Await(window.OpenPathAsync(path, true, target));
            Control<DataGrid>("RowsGrid").SelectedIndex = 0;
            Control<TextBox>("GermanEditor").Text = "Hallo {0.Name}";
            Click("ApplyEditButton");
            Click("SaveButton");
            Check(before.SequenceEqual(File.ReadAllBytes(path)));
            Equal("Hallo {0.Name}", Stbl.Read(Package.Load(target).Entries[0].Data())[0].Text);
            Equal(1, Package.Load(target).Entries.Count);
            Equal((uint)8, Package.Load(target).Entries[0].High >> 24);
        });
        Test("Fehlende Texte exportieren", () =>
        {
            LoadCsv();
            string path = PathFor("missing.csv");
            window.ExportMissing(path);
            Equal(2, Csv.ReadRows(path).Count);
        });
        Test("Online-Übersetzung mit nachgebildetem HTTP", () =>
        {
            LoadCsv("Hello {0.Name}");
            Await(window.TranslateAsync(new[] { window.Editor.Rows[0] }));
            Equal("Hallo {0.Name}", window.Editor.Rows[0].German);
            Check(!window.Busy);
            Check(Control<TextBox>("GermanEditor").IsEnabled);
        });
        Test("Online verändert validierte Zeilen nicht", () =>
        {
            window.Editor.Validate(new[] { window.Editor.Rows[0] });
            string before = window.Editor.Rows[0].German;
            Await(window.TranslateAsync(new[] { window.Editor.Rows[0] }));
            Equal(before, window.Editor.Rows[0].German);
            Equal("Validiert", window.Editor.Rows[0].Status);
        });
        Test("Fehlerhafte Online-Antwort übernimmt keine Teilresultate", () =>
        {
            LoadCsv("Hello {0.Name}");
            window.Editor.Rows.Add(new TextRow { Id = "bad", Source = "INVALID {0.Name}" });
            try
            {
                Await(window.TranslateAsync(window.Editor.Rows));
                throw new Exception("Fehler fehlt");
            }
            catch (InvalidDataException)
            {
                Equal("", window.Editor.Rows[0].German);
                Equal("", window.Editor.Rows[^1].German);
                Check(!window.Busy);
            }
        });
        Test("Abbruch sperrt Bearbeitung und übernimmt nichts", () =>
        {
            LoadCsv("WAIT");
            var task = window.TranslateAsync(new[] { window.Editor.Rows[0] });
            Check(window.Busy);
            Check(!Control<TextBox>("GermanEditor").IsEnabled);
            Click("CancelButton");
            Await(task);
            Check(!window.Busy);
            Equal("", window.Editor.Rows[0].German);
        });
        Test("Abgelehnte Online-Bestätigung sendet nichts", () =>
        {
            LoadCsv();
            dialogs.ConfirmValue = false;
            Await(window.TranslateAsync(window.Editor.Rows));
            Equal("", window.Editor.Rows[0].German);
            dialogs.ConfirmValue = true;
        });
        Test("Mod-Prüfung schreibt Bericht ausschließlich in Testprofil", () =>
        {
            string mods = PathFor("mods");
            Directory.CreateDirectory(mods);
            Package.Create(new[] { new Resource(Resource.StblType, 0, 0, 1, 0, 1, 0, []).Replace(Stbl.Write(new[] { new StblString(1, "Enable your settings") })) }).Save(Path.Combine(mods, "test.package"), false);
            Await(window.AuditAsync(mods));
            Check(File.Exists(Path.Combine(window.Store.Root, "last_package_audit.csv")));
        });
        Test("Geschützte Daten bleiben außerhalb des Testprofils unberührt", () =>
        {
            Check(window.Store.Root.StartsWith(root, StringComparison.OrdinalIgnoreCase));
            Check(!window.Store.Root.Equals(UserStore.DefaultRoot, StringComparison.OrdinalIgnoreCase));
            Equal(0, dialogs.Errors.Count);
        });
        Test("Getrennter Modtext-Bereich mit eigenem Fenster", () =>
        {
            var modWindow = new ModTextsWindow(window.Store, dialogs);
            modWindow.ApplyTemplate();
            modWindow.Measure(new Size(1200, 780));
            modWindow.Arrange(new Rect(0, 0, 1200, 780));
            Equal(WindowStyle.None, modWindow.WindowStyle);
            Check(window.Store.LoadMaster().All(e => WordLexicon.IsWord(e.Source)));
            modWindow.Close();
        });
        Test("Modtext-Aktion übernimmt geprüfte Fassung in echte Tabelle", () =>
        {
            LoadCsv("A synthetic whole text");
            window.Store.SaveModTexts(ModTextStore.Merge(window.Store.LoadModTexts(), new[] { new ModTextEntry { Source = "A synthetic whole text", German = "Ein sinnvoll übersetzter ganzer Text", Approved = true } }));
            window.Editor.ApplyModTexts();
            Equal("Ein sinnvoll übersetzter ganzer Text", window.Editor.Rows[0].German);
            window.Editor.ReloadVocabulary();
            Check(Control<TextBlock>("StatsLabel").Text.Contains("Modtexte:"));
            Check(Control<TextBlock>("StatsLabel").Text.Contains($"{window.Editor.Dictionary.Count} Wörter"));
            Check(!Control<TextBlock>("StatsLabel").Text.Contains("gesperrt"));
        });
        window.Editor.Close();
        window.Close();
        app.Shutdown();
        Console.WriteLine($"{passed} WPF-Funktionstests bestanden, {failed} fehlgeschlagen. Echte Controls und Ereignisse, isoliertes Profil, HTTP nachgebildet.");
        return failed == 0 ? 0 : 1;
        }
        finally
        {
            Environment.SetEnvironmentVariable("GROQ_API_KEY", originalKey);
            WorkingFiles.Recycle(root);
        }
    }

    static void Capture(string destination)
    {
        if (!destination.EndsWith(".png", StringComparison.OrdinalIgnoreCase) || File.Exists(destination))
            throw new IOException("Für die Vorschau eine neue PNG-Datei wählen; bestehende Bilder zuerst prüfen.");
        string source = PathFor("Beispielprojekt.csv");
        Csv.SaveRows(source, new[]
        {
            new TextRow { Id = "00000001", Source = "Hello {0.SimFirstName}!", German = "Hallo {0.SimFirstName}!", Status = "Validiert" },
            new TextRow { Id = "00000002", Source = "A peaceful evening in the garden.", German = "Ein ruhiger Abend im Garten.", Status = "Übersetzt" },
            new TextRow { Id = "00000003", Source = "Invite a friend", German = "" },
            new TextRow { Id = "00000004", Source = "The little house by the lake", German = "Das kleine Haus am See", Status = "Prüfen" }
        });
        Await(window.OpenPathAsync(source));
        window.Width = 1340;
        window.Height = 900;
        window.WindowStartupLocation = WindowStartupLocation.Manual;
        window.Left = -32000;
        window.Top = -32000;
        window.ShowActivated = false;
        window.ShowInTaskbar = false;
        window.Show();
        window.ApplyTemplate();
        window.Measure(new Size(1340, 900));
        window.Arrange(new Rect(0, 0, 1340, 900));
        Control<DataGrid>("RowsGrid").SelectedIndex = 0;
        Click("ValidateButton");
        window.UpdateLayout();
        Await(Dispatcher.CurrentDispatcher.InvokeAsync(() => { }, DispatcherPriority.ApplicationIdle).Task);
        // Rendern des echten WPF-Fensters außerhalb der Arbeitsfläche, ohne Desktopaufnahme.
        var bitmap = new RenderTargetBitmap(1340, 900, 96, 96, PixelFormats.Pbgra32);
        bitmap.Render(window);
        var encoder = new PngBitmapEncoder();
        encoder.Frames.Add(BitmapFrame.Create(bitmap));
        Directory.CreateDirectory(Path.GetDirectoryName(destination)!);
        using var output = new FileStream(destination, FileMode.CreateNew);
        encoder.Save(output);
        Console.WriteLine("WPF-Vorschau aus synthetischen Daten und isoliertem Profil erzeugt.");
    }

    sealed class Handler : HttpMessageHandler
    {
        protected override async Task<HttpResponseMessage> SendAsync(HttpRequestMessage request, CancellationToken token)
        {
            string query = Uri.UnescapeDataString(request.RequestUri!.Query);
            if (query.Contains("WAIT"))
                await Task.Delay(Timeout.Infinite, token);
            string text = query.Contains("INVALID") ? "Ungültig" : "Hallo {0.Name}";
            return new(HttpStatusCode.OK)
            {
                Content = new StringContent(JsonSerializer.Serialize(new[] { new[] { new[] { text, "source" } } }))
            };
        }
    }

    sealed class Dialogs : IUserInteraction
    {
        public Queue<string> Prompts { get; } = [];
        public List<string> Errors { get; } = [];

        public bool ConfirmValue = true;
        public string? Open(string filter) => null;
        public string[] OpenMany(string filter) => [];
        public string? Save(string filter, string name) => null;
        public string? Folder(string initial) => null;
        public bool Confirm(string title, string message) => ConfirmValue;
        public void Inform(string title, string message) => Errors.Add(title + ": " + message);
        public string? Prompt(string title, string label, string value = "") => Prompts.Count > 0 ? Prompts.Dequeue() : null;
        public string? Select(string title, IReadOnlyList<string> items) => null;
        public (string Provider, int Batch, string Model, string Key)? Settings(string provider, int batch, string model, string key) => null;
    }
}
