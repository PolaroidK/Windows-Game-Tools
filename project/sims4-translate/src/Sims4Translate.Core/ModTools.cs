using System.Text;
using System.Text.RegularExpressions;

namespace Sims4Translate.Core;
public sealed record AuditItem(string Path, int Total, int Open, int Pronouns, int Score, string Priority, string Examples, string Error = "");
public sealed record ModMove(string Source, string Target, string Reason);
public sealed record ModPlan(string Root, IReadOnlyList<ModMove> Moves, IReadOnlyList<string> Conflicts, IReadOnlyList<string> Skipped);
public static class ModTools
{
    public const string TranslationFolder = "a_Uebersetzung";
    static readonly HashSet<string> TranslationFolders = new(new[] { "a_Uebersetzung", "_übersetzung", "_uebersetzung", "übersetzung", "uebersetzung", "übersetzte mods" }, StringComparer.OrdinalIgnoreCase);
    public static string DefaultRoot => System.IO.Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.MyDocuments), "Electronic Arts", "Die Sims 4", "Mods");

    public static bool IsWork(string path) => TranslationFolders.Contains(System.IO.Path.GetFileName(System.IO.Path.GetDirectoryName(path)) ?? "") || LanguageRules.Rx(@"(?:_Deutsch|_GER_DE| deutsch)$", true).IsMatch(System.IO.Path.GetFileNameWithoutExtension(path));
    public static string Stem(string path) => LanguageRules.Rx(@"(?:_Deutsch|_GER_DE| deutsch)$", true).Replace(LanguageRules.Rx(@"^(?:zzz+_|zz+_|z_)+", true).Replace(System.IO.Path.GetFileNameWithoutExtension(path), ""), "");
    public static string WorkTarget(string path) => System.IO.Path.Combine(System.IO.Path.GetDirectoryName(path)!, TranslationFolder, Stem(path) + "_Deutsch.package");
    static string Group(string path) => LanguageRules.Rx(@"[^a-z0-9]").Replace(LanguageRules.Rx(@"(?:_tuning|_script|_main)$", true).Replace(LanguageRules.Rx(@"^(?:turbodriver_|ww_|wickedwhims_)", true).Replace(Stem(path), ""), "").ToLowerInvariant(), "");
    public static bool Inside(string root, string path)
    {
        root = System.IO.Path.TrimEndingDirectorySeparator(System.IO.Path.GetFullPath(root));
        path = System.IO.Path.GetFullPath(path);
        return path.StartsWith(root + System.IO.Path.DirectorySeparatorChar, StringComparison.OrdinalIgnoreCase);
    }

    public static void SafePath(string root, string path)
    {
        root = System.IO.Path.GetFullPath(root);
        path = System.IO.Path.GetFullPath(path);
        if (!Inside(root, path))
            throw new InvalidDataException("Pfad liegt außerhalb des gewählten Mods-Ordners.");
        string? cursor = System.IO.Path.GetDirectoryName(path);
        while (cursor != null)
        {
            if (Directory.Exists(cursor) && (File.GetAttributes(cursor) & FileAttributes.ReparsePoint) != 0)
                throw new InvalidDataException("Verknüpfte Ordner werden nicht verändert.");
            if (cursor.Equals(root, StringComparison.OrdinalIgnoreCase))
                break;
            cursor = System.IO.Path.GetDirectoryName(cursor);
        }

        if (File.Exists(path) && (File.GetAttributes(path) & FileAttributes.ReparsePoint) != 0)
            throw new InvalidDataException("Verknüpfte Dateien werden nicht verändert.");
    }

    public static IEnumerable<string> Files(string root)
    {
        if (!Directory.Exists(root))
            throw new DirectoryNotFoundException("Mods-Ordner wurde nicht gefunden.");
        if ((File.GetAttributes(root) & FileAttributes.ReparsePoint) != 0)
            throw new InvalidDataException("Verknüpfter Mods-Ordner wird nicht verarbeitet.");
        return Directory.EnumerateFiles(root, "*", new EnumerationOptions { RecurseSubdirectories = true, AttributesToSkip = FileAttributes.ReparsePoint, IgnoreInaccessible = false }).Order(StringComparer.OrdinalIgnoreCase);
    }

    public static string? FindSource(string path, string root) => Files(root).Where(f => System.IO.Path.GetExtension(f).Equals(".package", StringComparison.OrdinalIgnoreCase) && !IsWork(f) && Group(f) == Group(path)).OrderByDescending(f => Stem(f).Equals(Stem(path), StringComparison.OrdinalIgnoreCase)).ThenByDescending(File.GetLastWriteTimeUtc).FirstOrDefault();
    public static string? FindExistingWork(string source, string root) => Files(root).Where(f => System.IO.Path.GetExtension(f).Equals(".package", StringComparison.OrdinalIgnoreCase) && IsWork(f) && Group(f) == Group(source)).OrderByDescending(f => Stem(f).Equals(Stem(source), StringComparison.OrdinalIgnoreCase)).ThenByDescending(File.GetLastWriteTimeUtc).FirstOrDefault();
    public static bool NeedsTranslation(string text)
    {
        text = LanguageRules.Rx(@"\{[^{}]*\}").Replace(text, "");
        if (text.Length < 4 || LanguageRules.LooksGerman(text))
            return false;
        if (LanguageRules.IsTechnical(text) || LanguageRules.Rx("[А-Яа-я]").IsMatch(text))
            return true;
        return LanguageRules.Rx(@"\b(the|your|you|with|from|settings|select|enable|disable|interaction|skill|mood|this|that|and|for|of|to|relationship|menu|cette|vous|pour|avec|esta|para|questo|della)\b", true).IsMatch(text);
    }

    public static bool PolishCandidate(TextRow row) => row.Status != "Validiert" && row.German.Trim().Length > 0 && (LanguageRules.LooksPolishable(row.German) || row.State is "Teilweise" or "Prüfen" || NeedsTranslation(row.German) || row.German != row.Source);
    public static AuditItem Audit(string path, UserStore? store = null)
    {
        try
        {
            var session = PackageSession.Open(path);
            store?.RestoreState(session.Rows);
            int total = session.Rows.Count, open = session.Rows.Count(r => r.Status != "Validiert" && (!r.IsTranslated || NeedsTranslation(r.German))), pronouns = session.Rows.Count(r => r.Status != "Validiert" && LanguageRules.Rx(@"\{[MF]\d+\.(?:his|her|he|she|him|himself|herself)\}", true).IsMatch(r.German));
            double ratio = (double)open / Math.Max(1, total);
            return new(path, total, open, pronouns, open * 10 + pronouns * 3 + (int)(ratio * 100), ratio >= .25 || open >= 100 ? "Hoch" : open >= 20 || pronouns >= 20 ? "Mittel" : "Niedrig", string.Join(" | ", session.Rows.Where(r => NeedsTranslation(r.German)).Take(5).Select(r => r.German[..Math.Min(180, r.German.Length)].Replace('\n', ' '))), session.SkippedTables > 0 ? $"{session.SkippedTables} beschädigte Tabellen" : "");
        }
        catch (Exception e)when (e is InvalidDataException or IOException or UnauthorizedAccessException or System.Text.DecoderFallbackException)
        {
            return new(path, 0, 0, 0, 0, "Fehler", "", e.Message);
        }
    }

    public static async Task<List<AuditItem>> AuditFolderAsync(string root, UserStore? store, CancellationToken token, IProgress<(int Done, int Total)>? progress = null)
    {
        var paths = Files(root).Where(p => System.IO.Path.GetExtension(p).Equals(".package", StringComparison.OrdinalIgnoreCase)).ToList();
        return await Task.Run(() =>
        {
            var result = new List<AuditItem>();
            for (int n = 0; n < paths.Count; n++)
            {
                token.ThrowIfCancellationRequested();
                result.Add(Audit(paths[n], store));
                progress?.Report((n + 1, paths.Count));
            }

            return result.OrderByDescending(x => x.Score).ToList();
        }, token);
    }

    public static void SaveAudit(string path, IEnumerable<AuditItem> items) => AtomicFile.Write(path, Csv.Write(new[] { new[] { "Priorität", "Offen", "Gesamt", "Pronomen", "Pfad", "Beispiele", "Fehler" } }.Concat(items.Select(x => new[] { x.Priority, x.Open.ToString(), x.Total.ToString(), x.Pronouns.ToString(), x.Path, x.Examples, x.Error }))));
    static string Folder(string path, string root)
    {
        string name = Stem(path).ToLowerInvariant();
        foreach (var(prefix, folder)in new[]
        {
            ("lupobianco", "lupobianco"),
            ("lupobiancoriginals", "lupobianco"),
            ("errantred_", "ErrantRed"),
            ("ksuihuh_", "ksuihuh"),
            ("mc_", "MC Command Center"),
            ("simdulgence_", "simdulgence"),
            ("yrsa_", "Yrsa"),
            ("tyjokr_", "tyokr"),
            ("littlemssam_", "LittleMsSam"),
            ("ui_cheats_extension", "UI Cheats Extension"),
            ("js- toiletstall", "JS ToiletStall"),
            ("adakasay_ww", "WW Animationen"),
            ("ww_", "WW Animationen"),
            ("cumshine", "Cumshine"),
            ("cum queen", "Cumshine"),
            ("spent_cum", "Cumshine"),
            ("spent_", "Spent")
        }

        )
            if (name.StartsWith(prefix))
                return folder;
        if (name.Contains("wickedwhims"))
            return "WickedWhims";
        if (name is "lychee" or "matcha" or "taro")
            return "Einzelpakete";
        return System.IO.Path.GetDirectoryName(path)!.Equals(System.IO.Path.GetFullPath(root), StringComparison.OrdinalIgnoreCase) ? "Einzelpakete" : System.IO.Path.GetFileName(System.IO.Path.GetDirectoryName(path)) ?? "Einzelpakete";
    }

    public static ModPlan Plan(string root, bool full)
    {
        root = System.IO.Path.GetFullPath(root);
        var files = Files(root).ToList();
        var moves = new List<ModMove>();
        var conflicts = new List<string>();
        var skipped = new List<string>();
        var targets = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
        foreach (string source in files)
        {
            if (new[]
            {
                "Resource.cfg",
                "desktop.ini"
            }.Contains(System.IO.Path.GetFileName(source), StringComparer.OrdinalIgnoreCase))
                continue;
            string ext = System.IO.Path.GetExtension(source).ToLowerInvariant();
            bool work = ext == ".package" && IsWork(source);
            if (!new[]
            {
                ".package",
                ".ts4script",
                ".cfg",
                ".log",
                ".html"
            }.Contains(ext) || (!full && !work))
            {
                skipped.Add(source);
                continue;
            }

            string target;
            if (work)
            {
                string? original = files.Where(f => System.IO.Path.GetExtension(f).Equals(".package", StringComparison.OrdinalIgnoreCase) && !IsWork(f) && Group(f) == Group(source)).OrderByDescending(File.GetLastWriteTimeUtc).FirstOrDefault();
                if (original == null)
                {
                    skipped.Add(source);
                    continue;
                }

                if (full)
                    original = System.IO.Path.Combine(root, Folder(original, root), System.IO.Path.GetFileName(original));
                target = WorkTarget(original);
            }
            else
                target = System.IO.Path.Combine(root, Folder(source, root), System.IO.Path.GetFileName(source));
            if (source.Equals(target, StringComparison.OrdinalIgnoreCase))
                continue;
            SafePath(root, source);
            SafePath(root, target);
            if (File.Exists(target) || !targets.Add(target))
            {
                conflicts.Add(source + " → " + target);
                continue;
            }

            moves.Add(new(source, target, work ? "Übersetzung" : "Mod/Script/Begleitdatei"));
        }

        return new(root, moves, conflicts, skipped);
    }

    public static void Apply(ModPlan plan)
    {
        var completed = new List<ModMove>();
        string cfg = System.IO.Path.Combine(plan.Root, "Resource.cfg");
        byte[]? oldCfg = File.Exists(cfg) ? File.ReadAllBytes(cfg) : null;
        foreach (var move in plan.Moves)
        {
            SafePath(plan.Root, move.Source);
            SafePath(plan.Root, move.Target);
            if (!File.Exists(move.Source) || File.Exists(move.Target))
                throw new IOException("Ein Sortierziel hat sich verändert. Bitte neu prüfen.");
        }

        try
        {
            foreach (var move in plan.Moves)
            {
                Directory.CreateDirectory(System.IO.Path.GetDirectoryName(move.Target)!);
                File.Move(move.Source, move.Target);
                completed.Add(move);
            }

            EnsurePriority(plan.Root);
        }
        catch
        {
            var errors = new List<Exception>();
            foreach (var move in completed.AsEnumerable().Reverse())
                try
                {
                    Directory.CreateDirectory(System.IO.Path.GetDirectoryName(move.Source)!);
                    File.Move(move.Target, move.Source);
                }
                catch (Exception e)
                {
                    errors.Add(e);
                }

            try
            {
                if (oldCfg != null)
                    AtomicFile.Write(cfg, oldCfg);
                else if (File.Exists(cfg))
                    File.Delete(cfg);
            }
            catch (Exception e)
            {
                errors.Add(e);
            }

            if (errors.Count > 0)
                throw new AggregateException("Sortierung fehlgeschlagen; Rücknahme unvollständig. Die Dateipfade müssen geprüft werden.", errors);
            throw;
        }
    }

    public static void EnsurePriority(string root)
    {
        string path = System.IO.Path.Combine(root, "Resource.cfg");
        SafePath(root, path);
        string text = File.Exists(path) ? File.ReadAllText(path) : "Priority 500\nPackedFile *.package\nPackedFile */*.package\nPackedFile */*/*.package\nPackedFile */*/*/*.package\nPackedFile */*/*/*/*.package\n";
        var kept = new List<string>();
        var block = new List<string>();
        void Flush()
        {
            if (block.Count == 0)
                return;
            bool translation = block.Any(s => TranslationFolders.Any(name => s.Contains(name, StringComparison.OrdinalIgnoreCase)));
            var cleaned = block.Where(s => !TranslationFolders.Any(name => s.Contains(name, StringComparison.OrdinalIgnoreCase))).ToList();
            bool hasPacked = cleaned.Any(s => LanguageRules.Rx(@"^\s*PackedFile\s+", true).IsMatch(s));
            if (translation && !hasPacked)
                cleaned = cleaned.Where(s => !LanguageRules.Rx(@"^\s*Priority\s+", true).IsMatch(s)).ToList();
            kept.AddRange(cleaned);
            block.Clear();
        }

        foreach (string line in text.Replace("\r\n", "\n").Split('\n'))
        {
            if (LanguageRules.Rx(@"^\s*Priority\s+", true).IsMatch(line))
                Flush();
            block.Add(line);
        }

        Flush();
        // Nach regulären Prioritätsblöcken, damit eine eigene Priority 500 sie nicht wieder übersteuert.
        string result = string.Join('\n', kept).TrimEnd() + "\n\nPriority 1000\nPackedFile */a_Uebersetzung/*.package\nPackedFile */a_Uebersetzung/*/*.package\nPackedFile a_Uebersetzung/*.package\n";
        if (result != text)
            AtomicFile.Text(path, result, true);
    }
}
