using System.IO;
using System.Net;
using System.Net.Http;
using System.Text.Json;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Threading;
using Sims4Translate;
using Sims4Translate.Core;

[assembly: CollectionBehavior(DisableTestParallelization = true)]

namespace Sims4Translate.UiTests;

/// <summary>Kategorien der Teststufen nach dem Baustein dotnet-tests.</summary>
internal static class Kategorie
{
    public const string Name = "Category";
    public const string Grundtest = "Grundtest";
    public const string Oberflaeche = "Funktion:oberflaeche";
}

/// <summary>
/// Eine einzige WPF-Anwendung mit den echten Designressourcen auf einem eigenen STA-Thread für alle
/// Oberflächentests. Der produktive App-Start wird bewusst nicht ausgeführt, damit beim Pumpen des
/// Dispatchers kein zweites Fenster und kein Nutzerprofil geöffnet wird. Ein gesetzter GROQ_API_KEY
/// wird für den Testprozess geleert.
/// </summary>
internal static class WpfHost
{
    private static readonly Lazy<Dispatcher> dispatcher = new(Start);

    public static void Run(Action action) => dispatcher.Value.Invoke(action);

    private static Dispatcher Start()
    {
        Environment.SetEnvironmentVariable("GROQ_API_KEY", null);
        var ready = new TaskCompletionSource<Dispatcher>();
        var thread = new Thread(() =>
        {
            try
            {
                var app = new Application { ShutdownMode = ShutdownMode.OnExplicitShutdown };
                foreach (string resource in new[] { "DesignSystem.xaml", "EditorStyles.xaml" })
                    app.Resources.MergedDictionaries.Add(new ResourceDictionary
                    {
                        Source = new Uri($"pack://application:,,,/Sims4-Translate;component/Design/{resource}")
                    });
                SynchronizationContext.SetSynchronizationContext(new DispatcherSynchronizationContext(Dispatcher.CurrentDispatcher));
                ready.SetResult(Dispatcher.CurrentDispatcher);
            }
            catch (Exception error) { ready.SetException(error); return; }
            Dispatcher.Run();
        }) { IsBackground = true, Name = "WPF-Testhost" };
        thread.SetApartmentState(ApartmentState.STA);
        thread.Start();
        return ready.Task.GetAwaiter().GetResult();
    }
}

/// <summary>
/// Grundlage jedes Oberflächentests: ein eigenes Hauptfenster mit isoliertem Profil unter
/// build/sims4-translate/tests/, nachgebildeten Dialogen und nachgebildetem HTTP.
/// </summary>
public abstract class Oberflaechentest
{
    protected string root = "";
    protected MainWindow window = null!;
    private protected Dialogs dialogs = null!;

    /// <summary>Führt einen Test auf dem WPF-Thread mit frischem Fenster und Profil aus und räumt danach auf.</summary>
    protected void Run(Action action) => WpfHost.Run(() =>
    {
        root = Testordner.Neu();
        dialogs = new();
        window = new(new UserStore(PathFor("data")), dialogs, new HttpClient(new Handler()));
        try { action(); }
        finally
        {
            window.Editor.Close();
            window.Close();
            if (Directory.Exists(root)) Directory.Delete(root, true);
        }
    });

    protected static void Check(bool condition, string message = "Bedingung nicht erfüllt") => Assert.True(condition, message);

    protected static void Equal<T>(T expected, T actual) => Assert.Equal(expected, actual);

    /// <summary>Wartet auf einen WPF-Vorgang, während der Dispatcher weiterläuft (höchstens 30 Sekunden).</summary>
    protected static void Await(Task task)
    {
        var frame = new DispatcherFrame();
        var deadline = System.Diagnostics.Stopwatch.StartNew();
        var timer = new DispatcherTimer { Interval = TimeSpan.FromMilliseconds(10) };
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

    protected Button Button(string name) => (Button)window.FindName(name);

    protected T Control<T>(string name) where T : class => (T)window.FindName(name);

    protected void Click(string name) => Button(name).RaiseEvent(new RoutedEventArgs(System.Windows.Controls.Primitives.ButtonBase.ClickEvent));

    protected string PathFor(string path) => Path.Combine(root, path);

    protected void LoadCsv(string source = "Hello World", string german = "")
    {
        string p = PathFor(Guid.NewGuid() + ".csv");
        Csv.SaveRows(p, new[] { new TextRow { Id = "1", Source = source, German = german }, new TextRow { Id = "2", Source = "Other phrase", German = "" } });
        Await(window.OpenPathAsync(p));
    }

    /// <summary>Übersetzt die erste Zeile über die Detailbearbeitung mit „Hallo Welt“.</summary>
    protected void Bearbeiten()
    {
        Control<DataGrid>("RowsGrid").SelectedIndex = 0;
        Control<TextBox>("GermanEditor").Text = "Hallo Welt";
        Click("ApplyEditButton");
    }

    /// <summary>Ordner für die Dateiauswahl mit einer CSV-Datei, einer fremden Datei und einem Unterordner.</summary>
    protected void PickerOrdner()
    {
        string dir = PathFor("picker");
        Directory.CreateDirectory(Path.Combine(dir, "Unterordner"));
        File.WriteAllText(Path.Combine(dir, "Text.csv"), "source;german");
        File.WriteAllText(Path.Combine(dir, "Andere.txt"), "test");
    }

    /// <summary>Online-Dienst ohne Netz: WAIT wartet bis zum Abbruch, INVALID liefert eine ungültige Übersetzung.</summary>
    private sealed class Handler : HttpMessageHandler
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

    /// <summary>Dialoge ohne Benutzer: Bestätigungen und Eingaben kommen aus dem Test, Meldungen werden gesammelt.</summary>
    private protected sealed class Dialogs : IUserInteraction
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

/// <summary>Prüfordner unter build/sims4-translate/tests/; Reste abgebrochener Läufe entfernt der nächste Lauf.</summary>
internal static class Testordner
{
    private static readonly Lazy<string> lauf = new(() =>
    {
        string basis = Path.Combine(FindRepository(), "build", "sims4-translate", "tests");
        if (Directory.Exists(basis))
            foreach (string stale in Directory.GetDirectories(basis, "UiLauf-*")) Directory.Delete(stale, true);
        string root = Path.Combine(basis, "UiLauf-" + Guid.NewGuid().ToString("N"));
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
