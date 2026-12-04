using System.Net;
using System.Text.Json;
using Sims4Translate.Core;

namespace Sims4Translate.Tests;

/// <summary>Kategorien der Teststufen nach dem Baustein dotnet-tests.</summary>
internal static class Kategorie
{
    public const string Name = "Category";
    public const string Grundlagen = "Grundlagen";
    public const string Grundtest = "Grundtest";
    public const string Formate = "Funktion:formate";
    public const string Sprachregeln = "Funktion:sprachregeln";
    public const string Woerterbuch = "Funktion:woerterbuch";
    public const string Modtexte = "Funktion:modtexte";
    public const string Pakete = "Funktion:pakete";
    public const string Speicher = "Funktion:speicher";
    public const string ModOrdner = "Funktion:mod-ordner";
    public const string Online = "Funktion:online";
    public const string Abnahme = "Abnahme";
}

/// <summary>
/// Gemeinsame Prüfhelfer: künstliche Package-Dateien, nachgebildetes HTTP und ein eigener Prüfordner je Test
/// unter build/sims4-translate/tests/. Persönliche Moddaten, Profile und Schlüssel werden nie gelesen.
/// </summary>
public abstract class Testbasis : IDisposable
{
    private string? root;

    protected string Root => root ??= Testordner.Neu();

    protected string FilePath(string name) => Path.Combine(Root, name);

    public void Dispose()
    {
        if (root != null && Directory.Exists(root)) Directory.Delete(root, true);
        GC.SuppressFinalize(this);
    }

    protected static void Check(bool condition, string message = "Bedingung nicht erfüllt") => Assert.True(condition, message);

    protected static void Eq<T>(T expected, T actual) => Assert.Equal(expected, actual);

    protected static void Throws<T>(Action action) where T : Exception => Assert.ThrowsAny<T>(action);

    protected static Task ThrowsAsync<T>(Func<Task> action) where T : Exception => Assert.ThrowsAnyAsync<T>(action);

    protected static Resource Table(uint high, string text, uint key = 42) => new Resource(Resource.StblType, 0, high, 77, 0, 1, 0, []).Replace(Stbl.Write(new[] { new StblString(key, text, 9) }));

    protected static Package Fixture() => Package.Create(new[] { Table(0, "Hello {0.SimFirstName}"), Table(0x08000000, "Hallo {0.SimFirstName}"), new Resource(0x12345678, 5, 12, 55, 0xFFFE, 3, 4, new byte[] { 0, 1, 2, 3 }) });

    protected static HttpResponseMessage Groq(string content) => new(HttpStatusCode.OK)
    {
        Content = new StringContent(JsonSerializer.Serialize(new { choices = new[] { new { message = new { content } } } }))
    };

    protected sealed class Handler(Func<HttpRequestMessage, HttpResponseMessage> send) : HttpMessageHandler
    {
        protected override Task<HttpResponseMessage> SendAsync(HttpRequestMessage request, CancellationToken token)
        {
            token.ThrowIfCancellationRequested();
            return Task.FromResult(send(request));
        }
    }
}

/// <summary>Prüfordner unter build/sims4-translate/tests/; Reste abgebrochener Läufe entfernt der nächste Lauf.</summary>
internal static class Testordner
{
    private static readonly Lazy<string> lauf = new(() =>
    {
        string basis = Path.Combine(FindRepository(), "build", "sims4-translate", "tests");
        if (Directory.Exists(basis))
            foreach (string stale in Directory.GetDirectories(basis, "Lauf-*")) Directory.Delete(stale, true);
        string root = Path.Combine(basis, "Lauf-" + Guid.NewGuid().ToString("N"));
        Directory.CreateDirectory(root);
        AppDomain.CurrentDomain.ProcessExit += (_, _) => { if (Directory.Exists(root)) Directory.Delete(root, true); };
        return root;
    });

    public static string Repository { get; } = FindRepository();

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
