using System.Diagnostics;
using System.Xml.Linq;

namespace Sims4Translate.Tests;

/// <summary>
/// Stufe 4: Baut das MSI aus installer/ selbst und prüft Name, Version und die gepackte Anwendung mit ihrer
/// Package-, Wörterbuch- und Icon-Prüfung (--smoke-test). Installiert wird nichts; Installation, Update und
/// Deinstallation prüft danach die Installer-Abnahme des Bausteins windows-release.
/// </summary>
[Trait(Kategorie.Name, Kategorie.Abnahme)]
public sealed class AbnahmeTests
{
    [Fact(DisplayName = "MSI und gepackte Anwendung bestehen die Abnahme")]
    public void MsiUndGepackteAnwendung()
    {
        string repository = Testordner.Repository, area = Path.Combine(repository, "project", "sims4-translate");
        string version = XDocument.Load(Path.Combine(area, "Directory.Build.props")).Descendants("Version").First().Value.Trim();
        Assert.Matches("^[0-9]+\\.[0-9]+$", version);
        string delivery = Path.Combine(repository, "build", "sims4-translate", "abnahme-" + Guid.NewGuid().ToString("N"));
        string smoke = Path.Combine(repository, "build", "sims4-translate", "packaged-smoke-" + Guid.NewGuid().ToString("N"));
        try
        {
            Build(area, "installer/Sims4Translate.Installer.wixproj", delivery);
            var msi = Directory.GetFiles(delivery, "*.msi");
            Assert.True(msi.Length == 1 && Path.GetFileName(msi[0]) == $"Sims4-Translate-{version}.msi", $"Erwartet genau Sims4-Translate-{version}.msi.");
            string exe = Path.Combine(repository, "build", "sims4-translate", "obj", "Sims4Translate.Installer", "publish", "Sims4-Translate.exe");
            var meta = FileVersionInfo.GetVersionInfo(exe);
            Assert.True(meta.ProductName == "Sims4-Translate" && meta.ProductVersion?.Trim() == version, "Produktname oder Version der verpackten Anwendung stimmt nicht.");
            var start = new ProcessStartInfo(exe) { UseShellExecute = false, CreateNoWindow = true };
            start.ArgumentList.Add("--smoke-test");
            start.ArgumentList.Add(smoke);
            using var process = Process.Start(start)!;
            if (!process.WaitForExit(TimeSpan.FromSeconds(60)))
            {
                process.Kill(true);
                process.WaitForExit();
                Assert.Fail("Zeitlimit der gepackten Funktionsprüfung überschritten.");
            }
            Assert.True(process.ExitCode == 0 && File.Exists(Path.Combine(smoke, "result.json")), "Gepackte Anwendung besteht die Package-/Wörterbuch-/Icon-Prüfung nicht.");
        }
        finally
        {
            if (Directory.Exists(delivery)) Directory.Delete(delivery, true);
            if (Directory.Exists(smoke)) Directory.Delete(smoke, true);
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
}
