using System.Buffers.Binary;
using System.Net;
using System.Text;
using System.Text.Json;
using Sims4Translate.Core;

internal static class Program
{
    static int passed, failed;
    static string Root = "";
    static void Check(bool condition, string message = "Bedingung nicht erfüllt")
    {
        if (!condition)
            throw new Exception(message);
    }

    static void Eq<T>(T expected, T actual)
    {
        Check(EqualityComparer<T>.Default.Equals(expected, actual), $"Erwartet: {expected}; tatsächlich: {actual}");
    }

    static void Throws<T>(Action action)
        where T : Exception
    {
        try
        {
            action();
        }
        catch (T)
        {
            return;
        }

        throw new Exception("Erwartete Ausnahme: " + typeof(T).Name);
    }

    static async Task ThrowsAsync<T>(Func<Task> action)
        where T : Exception
    {
        try
        {
            await action();
        }
        catch (T)
        {
            return;
        }

        throw new Exception("Erwartete Ausnahme: " + typeof(T).Name);
    }

    static void Test(string name, Action action)
    {
        try
        {
            action();
            passed++;
        }
        catch (Exception e)
        {
            failed++;
            Console.WriteLine($"FEHLER {name}: {e.Message}");
        }
    }

    static async Task TestAsync(string name, Func<Task> action)
    {
        try
        {
            await action();
            passed++;
        }
        catch (Exception e)
        {
            failed++;
            Console.WriteLine($"FEHLER {name}: {e.Message}");
        }
    }

    static string FilePath(string name) => Path.Combine(Root, name);
    static Resource Table(uint high, string text, uint key = 42) => new Resource(Resource.StblType, 0, high, 77, 0, 1, 0, []).Replace(Stbl.Write(new[] { new StblString(key, text, 9) }));
    static Package Fixture() => Package.Create(new[] { Table(0, "Hello {0.SimFirstName}"), Table(0x08000000, "Hallo {0.SimFirstName}"), new Resource(0x12345678, 5, 12, 55, 0xFFFE, 3, 4, new byte[] { 0, 1, 2, 3 }) });
    public static async Task<int> Main()
    {
        Root = Path.Combine(Path.GetTempPath(), "Sims4Translate.Tests", Guid.NewGuid().ToString("N"));
        Directory.CreateDirectory(Root);
        try
        {
        Test("Prüfbereinigung schützt Nachbarpfade und den Arbeitsbereich selbst", () =>
        {
            string boundary = FilePath("cleanup-boundary");
            Directory.CreateDirectory(boundary);
            string neighbor = boundary + "-neighbor";
            File.WriteAllText(neighbor, "Erhalten");
            Throws<IOException>(() => WorkingFiles.Recycle(neighbor, boundary));
            Throws<IOException>(() => WorkingFiles.Recycle(boundary, boundary));
            Check(File.Exists(neighbor));
            string owned = Path.Combine(boundary, "owned.txt");
            File.WriteAllText(owned, "Eigene Arbeitsdatei");
            WorkingFiles.Recycle(owned, boundary);
            Check(!File.Exists(owned));
        });
        using (var gold = JsonDocument.Parse(typeof(Program).Assembly.GetManifestResourceStream("Golden")!))
            foreach (var c in gold.RootElement.EnumerateArray())
            {
                string f = c.GetProperty("function").GetString()!, s = c.GetProperty("source").GetString()!, t = c.GetProperty("target").GetString()!;
                var expected = c.GetProperty("expected");
                Test(f + ": " + s + " / " + t, () =>
                {
                    object value = f switch
                    {
                        "normalize_lookup_key" => LanguageRules.Normalize(s),
                        "is_technical_translation_candidate" => LanguageRules.IsTechnical(s),
                        "looks_german" => LanguageRules.LooksGerman(s),
                        "translate_compound_terms" => LanguageRules.CompoundTerms(s),
                        "looks_polishable_german" => LanguageRules.LooksPolishable(s),
                        "postprocess_pronoun_placeholders" => LanguageRules.Pronouns(s, t),
                        "polish_german_translation" => LanguageRules.Polish(s, t),
                        "repair_wicked_brand_terms" => LanguageRules.RepairBrand(s, t),
                        "is_good_dictionary_entry" => LanguageRules.GoodEntry(s, t),
                        _ => throw new Exception(f)};
                    Eq(expected.ValueKind == JsonValueKind.String ? expected.GetString() : expected.GetBoolean().ToString(), value.ToString());
                });
            }

        Test("STBL Unicode, Flags, Reihenfolge", () =>
        {
            var a = new[]
            {
                new StblString(1, "ÄÖÜäöüß 🎮\n{0.SimFirstName}", 7),
                new StblString(2, "", 255)
            };
            Check(a.SequenceEqual(Stbl.Read(Stbl.Write(a))));
        });
        Test("STBL UTF8-Limit", () => Throws<InvalidDataException>(() => Stbl.Write(new[] { new StblString(1, new string ('ä', 32768)) })));
        Test("STBL ungültiges UTF8", () =>
        {
            var b = Stbl.Write(new[] { new StblString(1, "A") });
            b[^1] = 255;
            Throws<DecoderFallbackException>(() => Stbl.Read(b));
        });
        Test("STBL unmögliche Anzahl", () =>
        {
            var b = Stbl.Write([]);
            BinaryPrimitives.WriteUInt64LittleEndian(b.AsSpan(7), ulong.MaxValue);
            Throws<InvalidDataException>(() => Stbl.Read(b));
        });
        var stbl = Stbl.Write(new[] { new StblString(1, "Längerer Text") });
        for (int n = 0; n < stbl.Length; n++)
        {
            int length = n;
            Test("STBL abgeschnitten " + n, () => Throws<InvalidDataException>(() => Stbl.Read(stbl[..length])));
        }

        Test("DBPF Ressourcen und Flags unverändert", () =>
        {
            var a = Fixture();
            var b = Package.Read(a.Write());
            Eq(3, b.Entries.Count);
            for (int i = 0; i < 3; i++)
            {
                Eq(a.Entries[i].Type, b.Entries[i].Type);
                Eq(a.Entries[i].Compression, b.Entries[i].Compression);
                Eq(a.Entries[i].Committed, b.Entries[i].Committed);
                Check(a.Entries[i].Raw.SequenceEqual(b.Entries[i].Raw));
            }
        });
        Test("DBPF Index außerhalb", () =>
        {
            var b = Fixture().Write();
            BinaryPrimitives.WriteUInt64LittleEndian(b.AsSpan(64), ulong.MaxValue);
            Throws<InvalidDataException>(() => Package.Read(b));
        });
        Test("DBPF unmögliche Einträge", () =>
        {
            var b = Fixture().Write();
            BinaryPrimitives.WriteUInt32LittleEndian(b.AsSpan(36), uint.MaxValue);
            Throws<InvalidDataException>(() => Package.Read(b));
        });
        Test("DBPF kurze Indexflags und Ressourcengrenze", () =>
        {
            var b = Fixture().Write();
            int p = (int)BinaryPrimitives.ReadUInt64LittleEndian(b.AsSpan(64));
            BinaryPrimitives.WriteUInt32LittleEndian(b.AsSpan(p + 20), uint.MaxValue);
            Throws<InvalidDataException>(() => Package.Read(b));
        });
        Test("DBPF gemeinsame Typ/Gruppe/Instanz", () =>
        {
            var source = Fixture().Write();
            var table = Fixture().Entries[0];
            using var m = new MemoryStream();
            using var w = new BinaryWriter(m);
            var h = source[..96];
            BinaryPrimitives.WriteUInt32LittleEndian(h.AsSpan(36), 1);
            BinaryPrimitives.WriteUInt64LittleEndian(h.AsSpan(64), (ulong)(96 + table.Raw.Length));
            w.Write(h);
            w.Write(table.Raw);
            w.Write(7u);
            w.Write(table.Type);
            w.Write(table.Group);
            w.Write(table.High);
            w.Write(table.Low);
            w.Write(96u);
            w.Write((uint)table.Raw.Length);
            w.Write((uint)table.Raw.Length);
            Eq(table.Instance, Package.Read(m.ToArray()).Entries[0].Instance);
        });
        Test("Zlib und Größenprüfung", () =>
        {
            byte[] text = Encoding.UTF8.GetBytes("Deutsch äöüß");
            Check(CompressionTools.Inflate(CompressionTools.Deflate(text), (uint)text.Length).SequenceEqual(text));
            Throws<InvalidDataException>(() => CompressionTools.Inflate(CompressionTools.Deflate(text), 1));
        });
        Test("Interne Kompression Literale", () => Check(Encoding.ASCII.GetString(CompressionTools.Internal(new byte[] { 0, 3, 255, 65, 66, 67 })) == "ABC"));
        Test("Interne Kompression ungültiger Rückverweis", () => Throws<InvalidDataException>(() => CompressionTools.Internal(new byte[] { 0, 3, 0, 255 })));
        Test("Interne Kompression abgeschnitten", () => Throws<InvalidDataException>(() => CompressionTools.Internal(new byte[] { 0, 3, 255, 65 })));
        Test("Interne Kompression Block A und überlappende Ausgabe", () => Eq("ABCDABC", Encoding.ASCII.GetString(CompressionTools.Internal(new byte[] { 0, 7, 0xE0, 65, 66, 67, 68, 0, 3, 0xFC }))));
        Test("Interne Kompression Block B mit drei Befehlsbytes", () => Eq("ABCDABCD", Encoding.ASCII.GetString(CompressionTools.Internal(new byte[] { 0, 8, 0xE0, 65, 66, 67, 68, 0x80, 0, 3, 0xFC }))));
        Test("Interne Kompression Block B mit Literal und Rückkopie", () => Eq("ABCDEEEEE", Encoding.ASCII.GetString(CompressionTools.Internal(new byte[] { 0, 9, 0xE0, 65, 66, 67, 68, 0x80, 0x40, 0, 69, 0xFC }))));
        Test("Interne Kompression Block C", () => Eq("ABCDABCDA", Encoding.ASCII.GetString(CompressionTools.Internal(new byte[] { 0, 9, 0xE0, 65, 66, 67, 68, 0xC0, 0, 3, 0, 0xFC }))));
        Test("Interne Kompression erweiterter Kopf", () => Eq("ABC", Encoding.ASCII.GetString(CompressionTools.Internal(new byte[] { 0x80, 0, 0, 3, 255, 65, 66, 67 }))));
        Test("DCT Master vollständig lesbar", () => Check(Dictionaries.Master().Count > 700));
        Test("Kuratierter Master ohne Dubletten und technische Reste", () =>
        {
            var master = Dictionaries.Master();
            Check(master.Count > 5000);
            Eq(master.Count, master.Select(e => LanguageRules.Normalize(e.Source)).Distinct().Count());
            Check(!master.Any(e => e.Source.StartsWith("BACKED_") || e.Source.StartsWith("careergoal_") || e.Source.StartsWith("Social_") || e.Source.StartsWith("BuffCumGlasses")));
            Eq(0, DictionaryQuality.Review(master).Count);
            Check(master.All(e => !DictionaryQuality.IsInternalReview(e.Source)));
        });
        Test("Freigegebene Wörterbuchkorrekturen und sexuelle Begriffe", () =>
        {
            var master = Dictionaries.Master().Concat(ModTextStore.Seed().Select(e => new DictionaryEntry(e.Id, e.Source, e.German))).ToDictionary(e => e.Source);
            foreach (var pair in new Dictionary<string, string>
            {
                {
                    "Alien",
                    "Außerirdischer"
                },
                {
                    "Custom",
                    "Benutzerdefiniert"
                },
                {
                    "Makeup",
                    "Make-up"
                },
                {
                    "12AM (00:00)",
                    "00:00 Uhr"
                },
                {
                    "Thighjob",
                    "Schenkelverkehr"
                },
                {
                    "Thighjob Context",
                    "Kontext für Schenkelverkehr"
                },
                {
                    "Counter",
                    "Zähler"
                },
                {
                    "Water",
                    "Wasser"
                },
                {
                    "Glasses",
                    "Gläser"
                },
                {
                    "This one is going straight to my fap folder.",
                    "Das kommt direkt in meinen Wichsordner."
                }
            }

            )
                Eq(pair.Value, master[pair.Key].German);
        });
        Test("Technische Reste werden auch nach Import nicht übernommen", () =>
        {
            var translator = new DictionaryTranslator(new[] { new DictionaryEntry("1", "BACKED_A_Sex_In_Bed_P2_BED", "Rückwärtig A-Sex-im-Bett-P2-Bett"), new DictionaryEntry("2", "Gross", "Brutto") });
            Check(translator.Translate("BACKED_A_Sex_In_Bed_P2_BED") == null);
            Check(translator.Translate("Gross") == null);
            Check(!DictionaryQuality.CanLearn("BACKED_A_Sex_In_Bed_P2_BED", "Rückwärtig A-Sex-im-Bett-P2-Bett"));
        });
        Test("Sexuelle Rollen ohne doppelte TOP-/Top-Einträge", () =>
        {
            var tr = new DictionaryTranslator(Dictionaries.Master());
            Eq("Top", tr.Translate("TOP")!.Value.Text);
            Eq("Bottom", tr.Translate("BTTM")!.Value.Text);
            Eq("Bottom", tr.Translate("Bottom")!.Value.Text);
            Eq("Top", tr.Translate("top")!.Value.Text);
            Eq("Bottom", tr.Translate("bottom")!.Value.Text);
            Check(new TextRow { Source = "Top", German = "Top", Status = "Wörterbuch (sexuelle Rolle)" }.IsTranslated);
        });
        Test("Beschädigte und erfundene Platzhalter werden nicht gelernt", () =>
        {
            Check(!DictionaryQuality.CanLearn("<b>{0.String}</b>", "<b>{0.String</b>"));
            Check(!DictionaryQuality.CanLearn("Hello {0.Name}", "Hallo"));
            Check(!DictionaryQuality.CanLearn("Hello", "Hallo {0.Name}"));
            Check(DictionaryQuality.CanLearn("Hello {0.Name}", "Hallo {0.Name}"));
        });
        Test("Korrekturmigration ist wiederholbar und erhält eigene Änderungen", () =>
        {
            var entries = new[]
            {
                new DictionaryEntry("a", "Alien", "Eigene bewusst gewählte Übersetzung", 17),
                new DictionaryEntry("b", "Custom", "Brauch", 18),
                new DictionaryEntry("c", "BACKED_A_Sex_In_Bed_P2_BED", "Rückwärtig", 19)
            };
            var fixedEntries = DictionaryQuality.CorrectKnown(entries, out int first);
            Check(first > 0);
            Eq("Eigene bewusst gewählte Übersetzung", fixedEntries.Single(e => e.Source == "Alien").German);
            Eq(18, fixedEntries.Single(e => e.Source == "Custom").Flags);
            var again = DictionaryQuality.CorrectKnown(fixedEntries, out int second);
            Eq(0, second);
            Check(fixedEntries.SequenceEqual(again));
        });
        Test("DCT Unicode/Flags und Roh-Zlib", () =>
        {
            var entries = new[]
            {
                new DictionaryEntry("17", "Hello", "Grüße", 7)
            };
            var b = Dictionaries.Write(entries);
            Check(entries.SequenceEqual(Dictionaries.Read(b)));
            Check(entries.SequenceEqual(Dictionaries.Read(b[9..])));
            b[4] ^= 1;
            Throws<InvalidDataException>(() => Dictionaries.Read(b));
        });
        Test("CSV Zeilenumbrüche/Trennzeichen/Zitate", () =>
        {
            var p = FilePath("text.csv");
            var a = new[]
            {
                new TextRow
                {
                    Id = "1",
                    Source = "Hello;\n\"World\"",
                    German = "Grüße;\nWelt",
                    Status = "Validiert"
                }
            };
            Csv.SaveRows(p, a);
            var r = Csv.ReadRows(p)[0];
            Eq(a[0].Source, r.Source);
            Eq(a[0].German, r.German);
            Eq("Validiert", r.Status);
        });
        Test("CSV englische Alias-Spalten und Tab", () =>
        {
            var p = FilePath("alias.csv");
            File.WriteAllText(p, "key\toriginal\ttranslation\n42\tHello\tHallo\n");
            Eq("Hallo", Csv.ReadRows(p)[0].German);
        });
        Test("CSV ungültige Anführungszeichen", () => Throws<InvalidDataException>(() => Csv.Read("source;german\n\"kaputt;Text")));
        Test("Wörterbuch-CSV erhält IDs und Flags bei anderer Spaltenreihenfolge", () =>
        {
            string p = FilePath("dict-order.csv");
            File.WriteAllText(p, "german;flags;original;id\nHallo;17;Hello;key42\n");
            var e = Dictionaries.Load(p).Single();
            Eq("key42", e.Id);
            Eq(17, e.Flags);
            Eq("Hallo", e.German);
        });
        Test("Wörterbuch Dubletten zusammenführen", () =>
        {
            var entries = new[]
            {
                new DictionaryEntry("1", " Hello  World ", "Hallo Welt"),
                new DictionaryEntry("2", "hello world", "hello world"),
                new DictionaryEntry("3", "HELLO\nWORLD", "Hallo, die Welt")
            };
            var merged = Dictionaries.Merge(entries);
            Eq(1, merged.Count);
            Eq("Hallo, die Welt", merged[0].German);
        });
        Test("Wörterbuch typografische Varianten/ß/Layout", () =>
        {
            var merged = Dictionaries.Merge(new[] { new DictionaryEntry("1", "Straße “Hallo” /n Welt", "Die Welt"), new DictionaryEntry("2", "STRASSE \"HALLO\"\\nWelt", "Die schöne Welt") });
            Eq(1, merged.Count);
        });
        Test("Wiederholtes Lernen bläht Wörterbuch nicht auf", () =>
        {
            var store = new UserStore(FilePath("learn"));
            var before = store.LoadMaster();
            var existing = before.First(e => LanguageRules.GoodEntry(e.Source, e.German));
            var rows = new[]
            {
                new TextRow
                {
                    Id = "NEUE-ID",
                    Source = existing.Source.ToUpperInvariant(),
                    German = existing.German,
                    Status = "Validiert"
                },
                new TextRow
                {
                    Id = "new",
                    Source = "Uniquewordqzx",
                    German = "Der eindeutige Begriff",
                    Status = "Validiert"
                }
            };
            int count = Dictionaries.Merge(before).Count;
            for (int i = 0; i < 5; i++)
                store.Learn(rows);
            var after = store.LoadMaster();
            Eq(count + 1, after.Count);
            Eq(after.Count, after.Select(e => LanguageRules.Normalize(e.Source)).Distinct().Count());
        });
        Test("Wörterbuch bestehende Übersetzung nicht mit Original ersetzen", () =>
        {
            var m = Dictionaries.Merge(new[] { new DictionaryEntry("1", "Hello", "Hallo, die Welt"), new DictionaryEntry("2", "HELLO", "hello") });
            Eq("Hallo, die Welt", m.Single().German);
        });
        Test("Dictionary schützt Tags und Platzhalter", () =>
        {
            var tr = new DictionaryTranslator(new[] { new DictionaryEntry("1", "Hello", "Hallo"), new DictionaryEntry("2", "World", "Welt") });
            Eq("Hallo {0.SimFirstName} <World> Welt", tr.Translate("Hello {0.SimFirstName} <World> World")!.Value.Text);
        });
        Test("Editor lädt EN/DE-Paar und erhält Fremdressourcen", () =>
        {
            string p = FilePath("pair.package");
            Fixture().Save(p, false);
            var bytes = File.ReadAllBytes(p);
            var session = PackageSession.Open(p);
            Eq(1, session.Rows.Count);
            Eq("Hello {0.SimFirstName}", session.Rows[0].Source);
            session.Rows[0].German = "Guten Tag {0.SimFirstName}";
            session.Save(p);
            Check(File.ReadAllBytes(p + ".bak").SequenceEqual(bytes));
            var saved = Package.Load(p);
            Check(saved.Entries[2].Raw.SequenceEqual(Fixture().Entries[2].Raw));
            Eq("Hello {0.SimFirstName}", Stbl.Read(saved.Entries[0].Data())[0].Text);
            Eq("Guten Tag {0.SimFirstName}", Stbl.Read(saved.Entries[1].Data())[0].Text);
        });
        Test("Arbeitskopie ist deutsche Locale, Original bleibt unverändert", () =>
        {
            string p = FilePath("source.package"), target = FilePath("a_Uebersetzung/source_Deutsch.package");
            var source = Package.Create(new[] { Table(0, "Hello World"), Fixture().Entries[2] });
            source.Save(p, false);
            var before = File.ReadAllBytes(p);
            var session = PackageSession.CreateWorkCopy(p, target);
            Eq((uint)8, session.Package.Entries[0].High >> 24);
            Eq(1, session.Package.Entries.Count);
            session.Rows[0].German = "Hallo Welt";
            session.Save(target);
            Check(before.SequenceEqual(File.ReadAllBytes(p)));
            Eq("Hallo Welt", Stbl.Read(Package.Load(target).Entries[0].Data())[0].Text);
        });
        Test("Fehler beim Speichern verändert Sitzung/Original nicht", () =>
        {
            string p = FilePath("transaction.package");
            Fixture().Save(p, false);
            var bytes = File.ReadAllBytes(p);
            var session = PackageSession.Open(p);
            session.Rows[0].StringKey = 17;
            session.Rows[0].German = "Änderung";
            Throws<InvalidDataException>(() => session.Save(p));
            Check(bytes.SequenceEqual(File.ReadAllBytes(p)));
            Eq("Hallo {0.SimFirstName}", Stbl.Read(session.Package.Entries[1].Data())[0].Text);
        });
        Test("STBL-Export und zweites Speichern", () =>
        {
            string p = FilePath("export-source.package"), target = FilePath("export-de.package");
            Fixture().Save(p, false);
            var s = PackageSession.Open(p);
            s.Save(target, true);
            Eq(1, Package.Load(target).Entries.Count);
            s.Rows[0].German = "Neu";
            s.Save(target);
            Eq("Neu", Stbl.Read(Package.Load(target).Entries[0].Data())[0].Text);
        });
        Test("Editor Rückgängig/Validieren/Filter", () =>
        {
            string p = FilePath("editor.csv");
            Csv.SaveRows(p, new[] { new TextRow { Id = "1", Source = "Hello", German = "" } });
            var e = new Editor(new UserStore(FilePath("editor-data")));
            e.Load(p);
            e.Change(e.Rows, _ => ("Hallo", "Manuell"));
            e.Validate(e.Rows);
            Eq("Validiert", e.Rows[0].Status);
            e.Change(e.Rows, _ => ("Grüße", "Manuell"));
            e.Undo();
            Eq("Hallo", e.Rows[0].German);
            Eq("Validiert", e.Rows[0].Status);
            Check(Editor.Matches(e.Rows[0], "HELLO", "Validiert", "Alle Instanzen"));
            e.Save(p);
            Check(!e.Dirty);
        });
        Test("Bisheriges Profil wird einmalig unter der Solvex-Kennung übernommen", () =>
        {
            string previous = FilePath(Path.Combine("profile", "Sims4Uebersetzer")), current = FilePath(Path.Combine("profile", UserStore.Identifier));
            Directory.CreateDirectory(Path.Combine(previous, "dictionary"));
            File.WriteAllText(Path.Combine(previous, "settings.ini"), "[synthetic]");
            Check(UserStore.TakeOverPreviousRoot(previous, current), "Profil wurde nicht übernommen");
            Check(!Directory.Exists(previous), "Bisheriges Profil blieb liegen");
            Eq("[synthetic]", File.ReadAllText(new UserStore(current).SettingsPath));
            Directory.CreateDirectory(previous);
            Check(!UserStore.TakeOverPreviousRoot(previous, current) && Directory.Exists(previous), "Vorhandenes neues Profil wurde ersetzt");
        });
        Test("Prüfstand und alte SHA1-Schlüssel kompatibel", () =>
        {
            var store = new UserStore(FilePath("state"));
            var r = new TextRow
            {
                Id = "0:0000002A",
                Source = "Hello",
                German = "Hallo",
                Status = "Validiert"
            };
            store.SaveState(new[] { r });
            r.Status = "";
            Eq(1, store.RestoreState(new[] { r }));
            Eq("Validiert", r.Status);
            r.Source = "  HELLO  ";
            r.Status = "";
            Eq(1, store.RestoreState(new[] { r }));
        });
        Test("Beschädigter Prüfstand wird nicht überschrieben", () =>
        {
            var store = new UserStore(FilePath("bad-state"));
            Directory.CreateDirectory(store.Root);
            string p = Path.Combine(store.Root, "package_state.json");
            File.WriteAllText(p, "kaputt");
            Throws<InvalidDataException>(() => store.SaveState(new[] { new TextRow { Status = "Validiert" } }));
            Eq("kaputt", File.ReadAllText(p));
        });
        Test("Einstellungen und altes Online-INI", () =>
        {
            string p = FilePath("settings.ini");
            File.WriteAllText(p, "[online]\nprovider=groq\nbatch_size=-2\n[ai]\nmodel=test-model\napi_key=fixture-key\n");
            var s = Settings.Load(p);
            Eq("Groq KI", s.Provider);
            Eq(1, s.BatchSize);
            s.Save(p);
            Eq(s, Settings.Load(p));
        });
        Test("Letzte Arbeit hält 20 eindeutige Pfade", () =>
        {
            var store = new UserStore(FilePath("recent"));
            for (int n = 0; n < 25; n++)
                store.Remember(FilePath(n + ".csv"), new[] { new TextRow() });
            Eq(20, store.Recent().Count);
            store.Remember(FilePath("24.csv"), []);
            Eq(20, store.Recent().Count);
        });
        Test("Atomare Dateien hinterlassen keine temporären Reste", () =>
        {
            string p = FilePath("atomic/state.json");
            AtomicFile.Text(p, "erst");
            AtomicFile.Text(p, "neu");
            Eq("neu", File.ReadAllText(p));
            Eq(1, Directory.GetFiles(Path.GetDirectoryName(p)!).Length);
        });
        Test("Mod-Sortierung erhält Inhalte und lässt Konflikte stehen", () =>
        {
            string root = FilePath("mods"), src = Path.Combine(root, "mc_tuning.package");
            Directory.CreateDirectory(root);
            Fixture().Save(src, false);
            string script = Path.Combine(root, "mc_main.ts4script");
            File.WriteAllText(script, "script-content");
            string cfg = Path.Combine(root, "Resource.cfg");
            File.WriteAllText(cfg, "Priority 500\nPackedFile *.package\n");
            var plan = ModTools.Plan(root, true);
            Eq(2, plan.Moves.Count);
            ModTools.Apply(plan);
            Eq("script-content", File.ReadAllText(Path.Combine(root, "MC Command Center/mc_main.ts4script")));
            Check(Package.Load(Path.Combine(root, "MC Command Center/mc_tuning.package")).Entries.Count == 3);
            Check(File.ReadAllText(cfg).Contains("Priority 1000"));
            Eq("Priority 500\nPackedFile *.package\n", File.ReadAllText(cfg + ".bak"));
            Eq(0, ModTools.Plan(root, true).Moves.Count);
        });
        Test("Mod-Sortierung stale Plan verändert nichts", () =>
        {
            string root = FilePath("mods-stale");
            Directory.CreateDirectory(root);
            string src = Path.Combine(root, "mc_test.ts4script");
            File.WriteAllText(src, "source");
            var plan = ModTools.Plan(root, true);
            Directory.CreateDirectory(Path.GetDirectoryName(plan.Moves[0].Target)!);
            File.WriteAllText(plan.Moves[0].Target, "existing");
            Throws<IOException>(() => ModTools.Apply(plan));
            Eq("source", File.ReadAllText(src));
            Eq("existing", File.ReadAllText(plan.Moves[0].Target));
        });
        Test("Pfadgrenzen", () =>
        {
            Check(!ModTools.Inside(FilePath("mods"), FilePath("mods-other/test")));
            Throws<InvalidDataException>(() => ModTools.SafePath(FilePath("mods"), FilePath("other/test")));
        });
        Test("Resource.cfg idempotent", () =>
        {
            string root = FilePath("cfg");
            Directory.CreateDirectory(root);
            File.WriteAllText(Path.Combine(root, "Resource.cfg"), "Priority 500\nPackedFile custom/*.package\n# Kommentar\n");
            ModTools.EnsurePriority(root);
            string first = File.ReadAllText(Path.Combine(root, "Resource.cfg"));
            ModTools.EnsurePriority(root);
            Eq(first, File.ReadAllText(Path.Combine(root, "Resource.cfg")));
            Check(first.Contains("PackedFile custom/*.package"));
        });
        Test("Resource.cfg gemischter Block erhält eigene Ladeeinträge", () =>
        {
            string root = FilePath("cfg-mixed");
            Directory.CreateDirectory(root);
            string p = Path.Combine(root, "Resource.cfg");
            File.WriteAllText(p, "Priority 700\nPackedFile custom/*.package\nPackedFile */a_Uebersetzung/*.package\n# Eigener Kommentar\n");
            ModTools.EnsurePriority(root);
            var text = File.ReadAllText(p);
            Check(text.Contains("Priority 700\nPackedFile custom/*.package"));
            Check(text.Contains("# Eigener Kommentar"));
        });
        Test("Audit erkennt Fehler und übersetzte Texte", () =>
        {
            Eq("Fehler", ModTools.Audit(FilePath("not-found.package")).Priority);
            string p = FilePath("audit.package");
            Fixture().Save(p, false);
            var a = ModTools.Audit(p);
            Eq(1, a.Total);
            Eq(0, a.Open);
        });
        Test("Platzhalteranzahl und Tags geschützt", () =>
        {
            OnlineTranslator.CheckTokens("{0.Name} <b>A</b>", "{0.Name} <b>B</b>");
            Throws<InvalidDataException>(() => OnlineTranslator.CheckTokens("{0.Name} {0.Name}", "{0.Name}"));
            Throws<InvalidDataException>(() => OnlineTranslator.CheckTokens("<b>A</b>", "A"));
        });
        await TestAsync("Google-Antwort mit Mock", async () =>
        {
            using var http = new HttpClient(new Handler(_ => new(HttpStatusCode.OK) { Content = new StringContent("[[[\"Hallo {0.Name}\",\"Hello {0.Name}\"]]]") }));
            Eq("Hallo {0.Name}", await new OnlineTranslator(http).GoogleAsync("Hello {0.Name}", default));
        });
        await TestAsync("Online-Fehler verrät keine Serverantwort oder Schlüssel", async () =>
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
        });
        await TestAsync("Groq IDs, Modell und Platzhalter", async () =>
        {
            using var http = new HttpClient(new Handler(request =>
            {
                Check(request.Content!.ReadAsStringAsync().Result.Contains("fixture-model"));
                Eq("Bearer", request.Headers.Authorization!.Scheme);
                return Groq("[{\"id\":\"1\",\"text\":\"Hallo {0.Name}\"}]");
            }));
            var result = await new OnlineTranslator(http).GroqAsync(new[] { new TranslationJob("1", "Hello {0.Name}") }, new("Groq KI", 100, "fixture-model", "fixture-key"), false, default);
            Eq("Hallo {0.Name}", result["1"]);
        });
        foreach (string payload in new[]
        {
            "[]",
            "[{\"id\":\"2\",\"text\":\"Hallo\"}]",
            "[{\"id\":\"1\",\"text\":\"Hallo\"},{\"id\":\"1\",\"text\":\"Hallo\"}]"
        }

        )
            await TestAsync("Groq unvollständige/doppelte Antwort " + payload, async () =>
            {
                using var http = new HttpClient(new Handler(_ => Groq(payload)));
                await ThrowsAsync<InvalidDataException>(() => new OnlineTranslator(http).GroqAsync(new[] { new TranslationJob("1", "Hello") }, new("Groq KI", 100, "model", "fixture-key"), false, default));
            });
        await TestAsync("Abbruch ruft Netzwerk nicht auf", async () =>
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
        });
        Test("Groq-Blöcke behalten alle IDs und Grenzen", () =>
        {
            var jobs = Enumerable.Range(0, 53).Select(n => new TranslationJob(n.ToString(), new string ('x', 900))).ToList();
            var blocks = OnlineTranslator.Blocks(jobs, 10, 4000).ToList();
            Eq(53, blocks.Sum(b => b.Count));
            Check(blocks.All(b => b.Count <= 4));
            Eq(53, blocks.SelectMany(b => b).Select(j => j.Id).Distinct().Count());
        });
        await TestAsync("Ordner-Lektorat speichert deutsche Arbeitskopien mit Sicherung", async () =>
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
        });
        await TestAsync("Ordner-Lektorat Fehler überschreibt Arbeitskopie nicht", async () =>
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
        });
        Test("Wörter und Modtexte sind zwei disjunkte Bestände", () =>
        {
            var words = Dictionaries.Master();
            var texts = ModTextStore.Seed();
            Check(words.All(e => WordLexicon.IsWord(e.Source)));
            Check(texts.All(e => !WordLexicon.IsWord(e.Source)));
            Check(!words.Select(e => LanguageRules.Normalize(e.Source)).Intersect(texts.Select(e => LanguageRules.Normalize(e.Source))).Any());
            Check(texts.Count(e => e.Approved) > 6000);
            Eq(0, texts.Count(e => !e.Approved));
            Check(texts.All(e => !DictionaryQuality.IsInternalReview(e.Source)));
        });
        Test("Technische Kennungen und reine Formatvorlagen werden ausgesondert", () =>
        {
            foreach (string text in new[]
            {
                "Hidden_Consumable_MinTime",
                "Trait_IsTop",
                "foodFingersRound_EP21GENfufu Placeholder Name",
                "<b>{0.String}</b>"
            }

            )
            {
                Check(!WordLexicon.IsWord(text));
                Check(!WordLexicon.IsModText(text));
            }

            Check(WordLexicon.IsWord("Wörterbuch"));
            Check(WordLexicon.IsWord("नमस्ते!"));
        });
        Test("Lernen trennt Wort und Modtext ohne Wachstum durch Dubletten", () =>
        {
            var store = new UserStore(FilePath("separate-learning"));
            int before = store.LoadMaster().Count;
            var rows = new[]
            {
                new TextRow
                {
                    Id = "1",
                    Source = "Uniquewordzyx",
                    German = "Der Testbegriff",
                    Status = "Validiert"
                },
                new TextRow
                {
                    Id = "2",
                    Source = "A synthetic complete mod sentence.",
                    German = "Ein vollständig übersetzter Modsatz.",
                    Status = "Validiert"
                }
            };
            for (int n = 0; n < 4; n++)
                store.Learn(rows);
            Eq(before + 1, store.LoadMaster().Count);
            var match = store.LoadModTexts().Where(e => e.Source == rows[1].Source).ToList();
            Eq(1, match.Count);
            Check(match[0].Approved);
            Check(store.LoadMaster().All(e => e.Source != rows[1].Source));
        });
        Test("Modtexte werden ausschließlich geprüft und als ganze Zeile übernommen", () =>
        {
            var store = new UserStore(FilePath("mod-application"));
            store.SaveModTexts(new[] { new ModTextEntry { Source = "Hello all people", German = "Hallo zusammen", Approved = true }, new ModTextEntry { Source = "English fragment example", German = "English Fragment Beispiel", Approved = false } });
            string path = FilePath("mod-application.csv");
            Csv.SaveRows(path, new[] { new TextRow { Source = "Hello all people" }, new TextRow { Source = "Prefix Hello all people" }, new TextRow { Source = "English fragment example" } });
            var editor = new Editor(store);
            editor.Load(path);
            editor.ApplyModTexts();
            Eq("Hallo zusammen", editor.Rows[0].German);
            Eq("", editor.Rows[1].German);
            Eq("", editor.Rows[2].German);
        });
        Test("Import vermischt Wörterbuch und ungeprüfte Modtexte nicht", () =>
        {
            var store = new UserStore(FilePath("mixed-import"));
            string input = FilePath("mixed-import.dct");
            AtomicFile.Write(input, Dictionaries.Write(new[] { new DictionaryEntry("1", "Uniquewordabc", "Der eindeutige Begriff"), new DictionaryEntry("2", "A full imported mod text", "Ein vollständig importierter Modtext") }));
            var editor = new Editor(store);
            editor.AddDictionaries(new[] { input });
            Check(editor.Dictionary.Any(e => e.Source == "Uniquewordabc"));
            Check(editor.Dictionary.All(e => e.Source != "A full imported mod text"));
            Check(!store.LoadModTexts().Single(e => e.Source == "A full imported mod text").Approved);
        });
        Test("Modtext-Änderung hebt Freigabe auf und bleibt beim Speichern gesperrt", () =>
        {
            var entry = new ModTextEntry
            {
                Source = "A complete test text",
                German = "Ein ganzer Testtext",
                Approved = true
            };
            entry.German = "Geänderter Testtext";
            Check(!entry.Approved);
            string path = FilePath("mod-edit.json");
            ModTextStore.Save(path, new[] { entry });
            Check(!ModTextStore.Read(path).Single().Approved);
        });
        Test("Bestehender geprüfter Modtext bleibt bei Migration erhalten", () =>
        {
            var old = new ModTextEntry
            {
                Source = "A full sentence",
                German = "Eigene geprüfte Fassung",
                Approved = true
            };
            var incoming = new ModTextEntry
            {
                Source = "A full sentence",
                German = "Andere Fassung",
                Approved = true
            };
            Eq(old.German, ModTextStore.Merge(new[] { old }, new[] { incoming }, false).Single().German);
            Eq(incoming.German, ModTextStore.Merge(new[] { old }, new[] { incoming }).Single().German);
        });
        Test("Geänderte Dateinamen verhindern Freigabe", () => Check(DictionaryQuality.StructuralProblem("Written to mc_systeminfo.html", "Geschrieben nach system_info.html") != null));
        Test("Defekter Modtext-Speicher wird nicht still verworfen", () =>
        {
            string path = FilePath("bad-mod-texts.json");
            File.WriteAllText(path, "kaputt");
            Throws<InvalidDataException>(() => ModTextStore.Read(path));
            Eq("kaputt", File.ReadAllText(path));
        });
        Test("Alle freigegebenen Modtexte erhalten Platzhalter, Tags und Dateinamen", () =>
        {
            var texts = ModTextStore.Seed();
            Eq(texts.Count, texts.Select(e => LanguageRules.Normalize(e.Source)).Distinct().Count());
            foreach (var entry in texts.Where(e => e.Approved))
                Check(ModTextStore.ApprovalProblem(entry) == null);
        });
        Test("Kontextkorrekturen ändern falsche Handlungen und Gegenteile", () =>
        {
            var texts = ModTextStore.Seed().ToDictionary(e => e.Source);
            Eq("Fick mich doch selbst, du Feigling!", texts["Screw me yourself, you coward!"].German);
            Eq("Diese sexuelle Begegnung war zum Bereuen und zum Vergessen.", texts["That sexual encounter was both regrettable and forgettable."].German);
            Eq("Erektionen beim Tanzen", texts["Erection Affection"].German);
            Check(!texts.ContainsKey("Glaswood Tree"));
        });
        Test("Platzhalter erzeugen keine vermeintliche technische Kennung", () =>
        {
            foreach (string source in new[]
            {
                "Promote {1.SimFirstName}",
                "{0.SimName} Statistics",
                "Buff Name:",
                "Hidden households were found and made visible!",
                "(Debug) Create Female Horse"
            }

            )
                Check(WordLexicon.IsModText(source));
        });
        Test("Leere oder beschädigte Modtexte können nicht freigegeben gespeichert werden", () =>
        {
            var entries = ModTextStore.Merge([], new[] { new ModTextEntry { Source = "A full test sentence", German = " ", Approved = true }, new ModTextEntry { Source = "Hello {0.Name}", German = "Hallo", Approved = true } });
            Eq(2, entries.Count);
            Check(entries.All(e => !e.Approved));
        });
        Test("Neu ergänzte Wörter bleiben Wörter und werden nicht doppelt gelernt", () =>
        {
            var tr = new DictionaryTranslator(Dictionaries.Master());
            Eq("Abonnenten", tr.Translate("Subscribers")!.Value.Text);
            Eq("Domina", tr.Translate("Dominatrix")!.Value.Text);
            var words = Dictionaries.Master();
            Eq(words.Count, Dictionaries.Merge(words.Concat(words)).Count);
        });
        Test("Lokalisierte Singular- und Pluralzweige erhalten Kategorie und Argumentindex",()=>{Check(DictionaryQuality.StructuralProblem("{0.Number} {S0.relationship}{P0.relationships}","{0.Number} {S0.Beziehung}{P0.Beziehungen}")==null);Check(DictionaryQuality.StructuralProblem("{1.Number} hour{P1.s}","{1.Number} Stunde{P1.n}")==null);Check(DictionaryQuality.StructuralProblem("{0.Number} {S0.relationship}{P0.relationships}","{0.Number} {S0.Beziehung}")!=null);Check(DictionaryQuality.StructuralProblem("{0.Number} {S0.relationship}{P0.relationships}","{0.Number} {S1.Beziehung}{P1.Beziehungen}")!=null);Check(DictionaryQuality.StructuralProblem("{0.SimName}","{S0.SimName}")!=null);});
        Test("Übersetzbarer Variantentext ist keine leere Formatvorlage",()=>{Check(WordLexicon.IsModText("<font color='#510061'>{F0.Belle of the Ball}{M0.Creme de la Creme}</font>"));Check(!WordLexicon.IsModText("<b>{0.String}</b>"));});
        Test("Wörterbuchhilfe ersetzt auch kurze Wörter und bleibt eine Teilübersetzung",()=>{var tr=new DictionaryTranslator(new[]{new DictionaryEntry("1","cum","Sperma"),new DictionaryEntry("2","bed","Bett")});var result=tr.Translate("There is cum beside the bed.")!.Value;Eq("There is Sperma beside the Bett.",result.Text);Eq("Wörterbuch (Teil)",result.Status);Check(tr.Translate("bedroom")==null);});
        Test("Wörterbuchhilfe erhält Dateinamen, URLs und Modnamen",()=>{var tr=new DictionaryTranslator(new[]{new DictionaryEntry("1","bed","Bett"),new DictionaryEntry("2","settings","Einstellungen"),new DictionaryEntry("3","center","Zentrum"),new DictionaryEntry("4","package","Paket")});Eq("Use Bett, settings.ini, *.package and MC Command Center at https://example.com/bed/package",tr.Translate("Use bed, settings.ini, *.package and MC Command Center at https://example.com/bed/package")!.Value.Text);Check(tr.Translate("settings.ini")==null);});
        Test("Reine Ressourcenkennungen werden durch Wörterbuchhilfe nicht zerlegt",()=>{var tr=new DictionaryTranslator(new[]{new DictionaryEntry("1","clean","sauber"),new DictionaryEntry("2","bed","Bett")});Check(tr.Translate("HiddenCleanBed")==null);Check(tr.Translate("Hidden_Clean_Bed")==null);});
        Test("Interne Kontextfälle bleiben auch nach Import und Neuladen außerhalb der Nutzerbestände", () =>
        {
            var store = new UserStore(FilePath("internal-vocabulary"));
            string input = FilePath("internal-vocabulary.dct");
            AtomicFile.Write(input, Dictionaries.Write(new[] { new DictionaryEntry("1", "Gross", "Brutto"), new DictionaryEntry("2", "Glaswood Tree", "Glaswood-Baum"), new DictionaryEntry("3", "Uniquewordxyz", "Eindeutiger Begriff") }));
            var editor = new Editor(store);
            editor.AddDictionaries(new[] { input });
            Check(editor.Dictionary.All(e => !DictionaryQuality.IsInternalReview(e.Source)));
            Check(store.LoadModTexts().All(e => !DictionaryQuality.IsInternalReview(e.Source)));
            Check(editor.Dictionary.Any(e => e.Source == "Uniquewordxyz"));
            store.SaveModTexts(new[] { new ModTextEntry { Source = "Glaswood Tree", German = "Glaswood-Baum", Approved = true } });
            Check(store.LoadModTexts().All(e => e.Source != "Glaswood Tree"));
            Check(new DictionaryTranslator(Dictionaries.Master()).Translate("Glaswood Tree") == null);
        });
        Test("Feste Begriffe haben Vorrang vor ihren mehrdeutigen Einzelwörtern", () =>
        {
            var tr = new DictionaryTranslator(Dictionaries.Master());
            foreach (var pair in new Dictionary<string, string> { ["wood"] = "Holz", ["morning wood"] = "Morgenerektion", ["baking soda"] = "Natron", ["family jewels"] = "Kronjuwelen", ["surrogate sex partner"] = "Sexualbegleiter", ["pubic hair"] = "Schamhaare" })
                Eq(pair.Value, tr.Translate(pair.Key)!.Value.Text);
            var result = tr.Translate("Some morning wood beside a wooden bed.")!.Value;
            Check(result.Text.Contains("Morgenerektion"));
            Check(result.Text.Contains("wooden"));
            Eq("Wörterbuch (Teil)", result.Status);
            var row = new TextRow { Source = "Some morning wood beside a wooden bed.", German = result.Text, Status = result.Status };
            Check(row.Status != "Validiert");
            Eq("Teilweise", row.State);
            Eq("Teilweise", new TextRow { Source = "word", German = "Wort", Status = "Wörterbuch (Teil)" }.State);
        });
        Test("Feste Begriffe bleiben auch mit Layoutumbrüchen im Wörterbuch und wachsen beim Lernen nicht", () =>
        {
            var store = new UserStore(FilePath("fixed-term-learning"));
            int before = store.LoadMaster().Count;
            var rows = new[] { new TextRow { Id = "first", Source = "PUBIC  HAIR", German = "Schamhaare", Status = "Validiert" }, new TextRow { Id = "second", Source = "pubic\\nhair", German = "Schamhaare", Status = "Validiert" } };
            foreach (var row in rows)
                Check(WordLexicon.IsWord(row.Source));
            for (int repeat = 0; repeat < 3; repeat++)
                store.Learn(rows);
            Eq(before, store.LoadMaster().Count);
            Eq(1, store.LoadMaster().Count(e => LanguageRules.Normalize(e.Source) == "pubic hair"));
            Check(!store.LoadModTexts().Any(e => LanguageRules.Normalize(e.Source) == "pubic hair"));
            var tr = new DictionaryTranslator(store.LoadMaster());
            Check(tr.Translate("A note about pubic   hair.")!.Value.Text.Contains("Schamhaare"));
        });
        Console.WriteLine($"{passed} bestanden, {failed} fehlgeschlagen. Nur künstliche Dateien/HTTP-Antworten; keine persönlichen Moddaten oder Schlüssel gelesen.");
        return failed == 0 ? 0 : 1;
        }
        finally { WorkingFiles.Recycle(Root); }
    }

    static HttpResponseMessage Groq(string content) => new(HttpStatusCode.OK)
    {
        Content = new StringContent(JsonSerializer.Serialize(new { choices = new[] { new { message = new { content } } } }))
    };
    sealed class Handler(Func<HttpRequestMessage, HttpResponseMessage> send) : HttpMessageHandler
    {
        protected override Task<HttpResponseMessage> SendAsync(HttpRequestMessage request, CancellationToken token)
        {
            token.ThrowIfCancellationRequested();
            return Task.FromResult(send(request));
        }
    }
}
