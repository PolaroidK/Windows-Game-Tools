namespace Sims4Translate.Core;
public sealed record BatchResult(string Path, int Candidates, int Changed, string Error);
public static class BatchTools
{
    public static async Task<List<BatchResult>> PolishFolderAsync(string root, UserStore store, Settings settings, OnlineTranslator online, CancellationToken token, IProgress<(int Done, int Total)>? progress = null)
    {
        var paths = ModTools.Files(root).Where(p => System.IO.Path.GetExtension(p).Equals(".package", StringComparison.OrdinalIgnoreCase) && ModTools.IsWork(p)).ToList();
        var results = new List<BatchResult>();
        for (int n = 0; n < paths.Count; n++)
        {
            token.ThrowIfCancellationRequested();
            string path = paths[n];
            ModTools.SafePath(root, path);
            try
            {
                string? original = ModTools.FindSource(path, root);
                var session = PackageSession.Open(path, original != null ? Package.Load(original) : null);
                store.RestoreState(session.Rows);
                var candidates = session.Rows.Where(ModTools.PolishCandidate).ToList();
                var jobs = candidates.Select((r, i) => new TranslationJob(i.ToString(), r.Source, r.German)).ToList();
                var translated = new Dictionary<string, string>();
                foreach (var block in OnlineTranslator.Blocks(jobs, Math.Min(settings.BatchSize, 1000)))
                {
                    token.ThrowIfCancellationRequested();
                    foreach (var item in await online.GroqAsync(block, settings, true, token))
                        translated.Add(item.Key, item.Value);
                }

                token.ThrowIfCancellationRequested();
                int changed = 0;
                for (int i = 0; i < candidates.Count; i++)
                {
                    var row = candidates[i];
                    string text = LanguageRules.Polish(row.Source, translated[i.ToString()]);
                    if (row.German != text)
                    {
                        row.German = text;
                        row.Status = "KI-Lektorat";
                        changed++;
                    }
                }

                if (changed > 0)
                {
                    session.Save(path, true, true);
                    store.SaveState(session.Rows);
                    store.Remember(path, session.Rows);
                }

                results.Add(new(path, candidates.Count, changed, ""));
            }
            catch (Exception e)when (e is InvalidDataException or System.Text.Json.JsonException or IOException or UnauthorizedAccessException)
            {
                results.Add(new(path, 0, 0, e.Message));
            }

            progress?.Report((n + 1, paths.Count));
        }

        return results;
    }

    public static void SaveReport(string path, IEnumerable<BatchResult> results) => AtomicFile.Write(path, Csv.Write(new[] { new[] { "Package", "Kandidaten", "Geändert", "Fehler" } }.Concat(results.Select(r => new[] { r.Path, r.Candidates.ToString(), r.Changed.ToString(), r.Error }))));
}
