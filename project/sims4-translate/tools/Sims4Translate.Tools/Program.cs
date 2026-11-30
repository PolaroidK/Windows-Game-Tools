using Sims4Translate.Core;

try
{
    if (args.Length == 0)
    {
        Console.WriteLine("Sims4-Translate 1.0 · C#-Werkzeuge\ndct-export <DCT> <CSV>\ndct-build <CSV> <DCT> [--raw]\ndct-merge <DCT> <Eingabe>... [--raw]\naudit <Mods-Ordner> <Bericht.csv>\npolish-folder <Mods-Ordner> <Benutzerprofil> <Bericht.csv> --apply");
        return 0;
    }

    using var cancel = new CancellationTokenSource();
    Console.CancelKeyPress += (_, e) =>
    {
        e.Cancel = true;
        cancel.Cancel();
    };
    switch (args[0])
    {
        case "split-vocabulary" when args.Length == 4:
            var split = ModTextStore.Split(Dictionaries.Load(args[1]));
            AtomicFile.Write(args[2], Dictionaries.Write(split.Words));
            ModTextStore.Save(args[3], split.ModTexts);
            Console.WriteLine($"Wörterbuch: {split.Words.Count}; Modtexte: {split.ModTexts.Count(e => e.Approved)} geprüft, {split.ModTexts.Count(e => !e.Approved)} ungeprüft; technische/Layout-Reste ausgesondert: {split.Rejected.Count}.");
            break;
        case "migrate-vocabulary" when args.Length == 2:
            var vocabularyStore = new UserStore(args[1]);
            var words = vocabularyStore.LoadMaster();
            var texts = vocabularyStore.LoadModTexts();
            Console.WriteLine($"Wörterbuch: {words.Count}; Modtexte: {texts.Count(e => e.Approved)} geprüft, {texts.Count(e => !e.Approved)} ungeprüft.");
            break;
        case "curate-dictionary" when args.Length == 3:
            var current = Dictionaries.Load(args[1]);
            var corrected = DictionaryQuality.CorrectKnown(current, out int changes);
            AtomicFile.Write(args[2], Dictionaries.Write(Dictionaries.Merge(corrected)), Path.GetFullPath(args[1]).Equals(Path.GetFullPath(args[2]), StringComparison.OrdinalIgnoreCase));
            Console.WriteLine($"{current.Count} → {corrected.Count} Einträge; {changes} Korrektur-/Entfernungs-/Ergänzungsschritte; {DictionaryQuality.Review(corrected).Count} zur Prüfung gesperrt.");
            break;
        case "dct-export" when args.Length == 3:
            Dictionaries.Save(args[2], Dictionaries.Load(args[1]));
            break;
        case "dct-build" when args.Length is 3 or 4:
            WriteDictionary(args[2], Dictionaries.Load(args[1]), args.Contains("--raw"));
            break;
        case "dct-merge" when args.Length >= 3:
            WriteDictionary(args[1], args.Skip(2).Where(a => a != "--raw").SelectMany(Dictionaries.Load), args.Contains("--raw"));
            break;
        case "audit" when args.Length == 3:
            ModTools.SaveAudit(args[2], await ModTools.AuditFolderAsync(args[1], null, cancel.Token));
            break;
        case "polish-folder" when args.Length == 5 && args[4] == "--apply":
            var store = new UserStore(args[2]);
            var settings = Settings.Load(store.SettingsPath);
            settings = settings with
            {
                ApiKey = Environment.GetEnvironmentVariable("GROQ_API_KEY") ?? settings.ApiKey
            };
            using (var http = new HttpClient
            {
                Timeout = TimeSpan.FromSeconds(90)
            }

            )
            {
                var results = await BatchTools.PolishFolderAsync(args[1], store, settings, new(http), cancel.Token);
                BatchTools.SaveReport(args[3], results);
                if (results.Any(r => r.Error.Length > 0))
                    return 2;
            }

            break;
        default:
            throw new ArgumentException("Unbekannter Befehl oder ungültige Argumente. Ohne Argumente wird die Hilfe angezeigt.");
    }

    return 0;
}
catch (OperationCanceledException)
{
    Console.Error.WriteLine("Abgebrochen. Bereits vollständig gespeicherte Packages und ihre Sicherungen bleiben erhalten.");
    return 3;
}
catch (Exception e)
{
    Console.Error.WriteLine(e.Message);
    return 1;
}

static void WriteDictionary(string path, IEnumerable<DictionaryEntry> entries, bool raw)
{
    byte[] bytes = Dictionaries.Write(Dictionaries.Merge(entries));
    AtomicFile.Write(path, raw ? bytes[9..] : bytes);
}
