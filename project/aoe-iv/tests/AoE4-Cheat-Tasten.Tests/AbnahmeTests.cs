using System.Diagnostics;
using System.Xml.Linq;

namespace AoE4CheatTasten.Tests;

/// <summary>
/// Stufe 4: Baut das MSI aus installer/ selbst und prüft Name, Versionsschema und die verpackte Anwendung.
/// Installation, Update und Deinstallation prüft danach die Installer-Abnahme des Bausteins windows-release.
/// </summary>
[Trait(Kategorie.Name, Kategorie.Abnahme)]
public sealed class AbnahmeTests
{
    [Fact(DisplayName = "MSI und verpackte Anwendung tragen die öffentliche Version im Schema 1.X")]
    public void MsiUndAnwendungsversion()
    {
        string repository = FindRepository(), area = Path.Combine(repository, "project", "aoe-iv");
        string version = XDocument.Load(Path.Combine(area, "Directory.Build.props")).Descendants("Version").Single().Value.Trim();
        Assert.Matches("^1\\.[0-9]+$", version);
        string delivery = Path.Combine(repository, "build", "aoe-iv", "abnahme-" + Guid.NewGuid().ToString("N"));
        try
        {
            Build(area, "installer/AoE4Cheats.Installer.wixproj", delivery);
            var msi = Directory.GetFiles(delivery, "*.msi");
            Assert.True(msi.Length == 1 && Path.GetFileName(msi[0]) == $"AoE4-Cheats-{version}.msi", $"Erwartet genau AoE4-Cheats-{version}.msi.");
            string exe = Path.Combine(repository, "build", "aoe-iv", "obj", "AoE4Cheats.Installer", "publish", "AoE4-Cheats.exe");
            Assert.Equal(version, FileVersionInfo.GetVersionInfo(exe).ProductVersion?.Trim());
        }
        finally
        {
            if (Directory.Exists(delivery)) Directory.Delete(delivery, true);
        }
    }

    /// <summary>Baut im Bereichsordner (dessen global.json legt das SDK fest) ohne MSBuild-Umgebung des Testlaufs.</summary>
    private static void Build(string area, string project, string output)
    {
        var start = new ProcessStartInfo("dotnet") { WorkingDirectory = area, UseShellExecute = false };
        foreach (var argument in new[] { "build", project, "-c", "Release", "--no-incremental", "--nologo", "-o", output }) start.ArgumentList.Add(argument);
        foreach (var key in start.Environment.Keys.Where(key => key.StartsWith("MSBuild", StringComparison.OrdinalIgnoreCase)).ToList()) start.Environment.Remove(key);
        using var process = Process.Start(start)!;
        Assert.True(process.WaitForExit(TimeSpan.FromMinutes(10)), "Der MSI-Build überschreitet das Zeitlimit.");
        Assert.True(process.ExitCode == 0, "Das MSI konnte nicht erstellt werden.");
    }

    private static string FindRepository()
    {
        for (var directory = new DirectoryInfo(AppContext.BaseDirectory); directory != null; directory = directory.Parent)
            if (File.Exists(Path.Combine(directory.FullName, "agent-rules.json"))) return directory.FullName;
        throw new InvalidOperationException("Repository-Stamm mit agent-rules.json nicht gefunden.");
    }
}
