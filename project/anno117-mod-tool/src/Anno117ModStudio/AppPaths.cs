using System.IO;

namespace Anno117ModStudio;

public static class AppPaths
{
    public static string? TestRoot
    {
        get
        {
            string? value = Environment.GetEnvironmentVariable("ANNO117_MOD_STUDIO_TEST_ROOT");
            if (string.IsNullOrEmpty(value)) return null;
            string root = Path.GetFullPath(value);
            string temp = Path.GetFullPath(Path.GetTempPath());
            if (!Path.IsPathFullyQualified(value) || !root.StartsWith(Path.TrimEndingDirectorySeparator(temp) + Path.DirectorySeparatorChar, StringComparison.OrdinalIgnoreCase) ||
                !Path.GetFileName(root).StartsWith("Anno117ModStudio-", StringComparison.Ordinal))
                throw new InvalidOperationException("Der isolierte Prüfpfad muss ein eigener Anno117ModStudio-Ordner im temporären Arbeitsbereich sein.");
            for (string? current = root; current != null && !current.Equals(Path.TrimEndingDirectorySeparator(temp), StringComparison.OrdinalIgnoreCase); current = Path.GetDirectoryName(current))
                if (Path.Exists(current) && File.GetAttributes(current).HasFlag(FileAttributes.ReparsePoint)) throw new IOException("Der Prüfpfad darf keine Verknüpfungen enthalten.");
            return root;
        }
    }

    // Kennung der Solvex-Identität; bis Version 1.0 hieß der Datenordner wie das Programm.
    public const string Identifier = "de.solvex.anno117modstudio";
    public static string DataDirectory => TestRoot is { } test ? Path.Combine(test, "data") : Path.Combine(LocalAppData, Identifier);
    private static string PreviousDataDirectory => Path.Combine(LocalAppData, "Anno117ModStudio");
    private static string LocalAppData => Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData);
    public static string ProjectsDirectory => TestRoot is { } test ? Path.Combine(test, "Projects") : Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.MyDocuments), "Anno 117 Mod Studio", "Projects");
    public static string ModsDirectory => TestRoot is { } test ? Path.Combine(test, "game", "mods") : Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.MyDocuments), "Anno 117 - Pax Romana", "mods");
    public static string GameDirectory => TestRoot is { } test ? Path.Combine(test, "game") : Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.ProgramFilesX86), "Steam", "steamapps", "common", "Anno 117 - Pax Romana");

    /// <summary>Übernimmt beim ersten Start den bisherigen Datenordner; isolierte Prüfungen berühren das Profil nicht.</summary>
    public static void TakeOverPreviousDataDirectory()
    {
        if (TestRoot is null) TakeOverDirectory(PreviousDataDirectory, DataDirectory);
    }

    /// <summary>Verschiebt den bisherigen Ordner an den neuen Ort, solange dort noch nichts liegt.</summary>
    public static bool TakeOverDirectory(string previous, string current)
    {
        if (Directory.Exists(current) || !Directory.Exists(previous)) return false;
        Directory.CreateDirectory(Path.GetDirectoryName(Path.GetFullPath(current))!);
        Directory.Move(previous, current);
        return true;
    }
}
