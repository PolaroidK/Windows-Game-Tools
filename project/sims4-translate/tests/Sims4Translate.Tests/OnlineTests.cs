using System.Net;
using Sims4Translate.Core;

namespace Sims4Translate.Tests;

/// <summary>Online-Übersetzung mit nachgebildetem HTTP und Ordner-Lektorat.</summary>
[Trait(Kategorie.Name, Kategorie.Online)]
public sealed class OnlineTests : Testbasis
{
    [Fact(DisplayName = "Platzhalteranzahl und Tags geschützt")]
    public void PlatzhalteranzahlUndTagsGeschuetzt()
    {
        OnlineTranslator.CheckTokens("{0.Name} <b>A</b>", "{0.Name} <b>B</b>");
        Throws<InvalidDataException>(() => OnlineTranslator.CheckTokens("{0.Name} {0.Name}", "{0.Name}"));
        Throws<InvalidDataException>(() => OnlineTranslator.CheckTokens("<b>A</b>", "A"));
    }

    [Fact(DisplayName = "Google-Antwort mit Mock")]
    public async Task GoogleAntwortMitMock()
    {
        using var http = new HttpClient(new Handler(_ => new(HttpStatusCode.OK) { Content = new StringContent("[[[\"Hallo {0.Name}\",\"Hello {0.Name}\"]]]") }));
        Eq("Hallo {0.Name}", await new OnlineTranslator(http).GoogleAsync("Hello {0.Name}", default));
    }

    [Fact(DisplayName = "Online-Fehler verrät keine Serverantwort oder Schlüssel")]
    public async Task OnlineFehlerVerraetKeineServerantwortOderSchluessel()
    {
        using var http = new HttpClient(new Handler(_ => new(HttpStatusCode.Unauthorized) { Content = new StringContent("private-key secret text") }));
        try
        {
            await new OnlineTranslator(http).GoogleAsync("Hello", default);
            throw new Exception("Fehler fehlt");
        }
        catch (HttpRequestException e)
        {
            Check(!e.Message.Contains("private-key"));
        }
    }

    [Fact(DisplayName = "Groq IDs, Modell und Platzhalter")]
    public async Task GroqIDsModellUndPlatzhalter()
    {
        using var http = new HttpClient(new Handler(request =>
        {
            Check(request.Content!.ReadAsStringAsync().Result.Contains("fixture-model"));
            Eq("Bearer", request.Headers.Authorization!.Scheme);
            return Groq("[{\"id\":\"1\",\"text\":\"Hallo {0.Name}\"}]");
        }));
        var result = await new OnlineTranslator(http).GroqAsync(new[] { new TranslationJob("1", "Hello {0.Name}") }, new("Groq KI", 100, "fixture-model", "fixture-key"), false, default);
        Eq("Hallo {0.Name}", result["1"]);
    }

    [Fact(DisplayName = "Abbruch ruft Netzwerk nicht auf")]
    public async Task AbbruchRuftNetzwerkNichtAuf()
    {
        int called = 0;
        using var http = new HttpClient(new Handler(_ =>
        {
            called++;
            return new(HttpStatusCode.OK);
        }));
        using var cancel = new CancellationTokenSource();
        cancel.Cancel();
        await ThrowsAsync<OperationCanceledException>(() => new OnlineTranslator(http).GroqAsync(new[] { new TranslationJob("1", "Hello") }, new("Groq KI", 10, "model", "fixture-key"), false, cancel.Token));
        Eq(0, called);
    }

    [Fact(DisplayName = "Groq-Blöcke behalten alle IDs und Grenzen")]
    public void GroqBloeckeBehaltenAlleIDsUndGrenzen()
    {
        var jobs = Enumerable.Range(0, 53).Select(n => new TranslationJob(n.ToString(), new string ('x', 900))).ToList();
        var blocks = OnlineTranslator.Blocks(jobs, 10, 4000).ToList();
        Eq(53, blocks.Sum(b => b.Count));
        Check(blocks.All(b => b.Count <= 4));
        Eq(53, blocks.SelectMany(b => b).Select(j => j.Id).Distinct().Count());
    }

    [Fact(DisplayName = "Ordner-Lektorat speichert deutsche Arbeitskopien mit Sicherung")]
    public async Task OrdnerLektoratSpeichertDeutscheArbeitskopienMitSicherung()
    {
        string root = FilePath("batch"), source = Path.Combine(root, "mod.package"), target = Path.Combine(root, "a_Uebersetzung/mod_Deutsch.package");
        Directory.CreateDirectory(root);
        Fixture().Save(source, false);
        PackageSession.CreateWorkCopy(source, target);
        byte[] before = File.ReadAllBytes(target), original = File.ReadAllBytes(source);
        using var http = new HttpClient(new Handler(_ => Groq("[{\"id\":\"0\",\"text\":\"Grüße {0.SimFirstName}\"}]")));
        var results = await BatchTools.PolishFolderAsync(root, new UserStore(FilePath("batch-data")), new("Groq KI", 10, "model", "fixture-key"), new(http), default);
        Eq(1, results.Count);
        Eq(1, results[0].Changed);
        Check(before.SequenceEqual(File.ReadAllBytes(target + ".bak")));
        Check(original.SequenceEqual(File.ReadAllBytes(source)));
        Eq("Grüße {0.SimFirstName}", Stbl.Read(Package.Load(target).Entries[0].Data())[0].Text);
    }

    [Fact(DisplayName = "Ordner-Lektorat Fehler überschreibt Arbeitskopie nicht")]
    public async Task OrdnerLektoratFehlerUeberschreibtArbeitskopieNicht()
    {
        string root = FilePath("batch-invalid"), source = Path.Combine(root, "mod.package"), target = Path.Combine(root, "a_Uebersetzung/mod_Deutsch.package");
        Directory.CreateDirectory(root);
        Fixture().Save(source, false);
        PackageSession.CreateWorkCopy(source, target);
        byte[] before = File.ReadAllBytes(target);
        using var http = new HttpClient(new Handler(_ => Groq("[]")));
        var results = await BatchTools.PolishFolderAsync(root, new UserStore(FilePath("batch-invalid-data")), new("Groq KI", 10, "model", "fixture-key"), new(http), default);
        Check(results[0].Error.Length > 0);
        Check(before.SequenceEqual(File.ReadAllBytes(target)));
        Check(!File.Exists(target + ".bak"));
    }

    [Theory(DisplayName = "Groq unvollständige/doppelte Antwort")]
    [InlineData("[]")]
    [InlineData("[{\"id\":\"2\",\"text\":\"Hallo\"}]")]
    [InlineData("[{\"id\":\"1\",\"text\":\"Hallo\"},{\"id\":\"1\",\"text\":\"Hallo\"}]")]
    public async Task GroqUnvollstaendigeAntwort(string payload)
    {
        using var http = new HttpClient(new Handler(_ => Groq(payload)));
        await ThrowsAsync<InvalidDataException>(() => new OnlineTranslator(http).GroqAsync(new[] { new TranslationJob("1", "Hello") }, new("Groq KI", 100, "model", "fixture-key"), false, default));
    }
}
