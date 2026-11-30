using System.IO;
using System.Security.Cryptography;
using System.Text;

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

    public static string DataDirectory => TestRoot is { } test ? Path.Combine(test, "data") : Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData), "Anno117ModStudio");
    public static string ProjectsDirectory => TestRoot is { } test ? Path.Combine(test, "Projects") : Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.MyDocuments), "Anno 117 Mod Studio", "Projects");
    public static string ModsDirectory => TestRoot is { } test ? Path.Combine(test, "game", "mods") : Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.MyDocuments), "Anno 117 - Pax Romana", "mods");
    public static string GameDirectory => TestRoot is { } test ? Path.Combine(test, "game") : Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.ProgramFilesX86), "Steam", "steamapps", "common", "Anno 117 - Pax Romana");
    public static string InstallDirectory => TestRoot is { } test ? Path.Combine(test, "install") : Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData), "Programs", "Anno 117 Mod Studio");
    public static string ShortcutPath => TestRoot is { } test ? Path.Combine(test, "Startmenu", "Anno 117 Mod Studio.lnk") : Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.Programs), "Anno 117 Mod Studio.lnk");
    public static string UninstallKey => @"Software\Microsoft\Windows\CurrentVersion\Uninstall\Anno117ModStudio" + (TestRoot is { } test ? "-Test-" + Convert.ToHexString(SHA256.HashData(Encoding.UTF8.GetBytes(test)))[..16] : "");
}
