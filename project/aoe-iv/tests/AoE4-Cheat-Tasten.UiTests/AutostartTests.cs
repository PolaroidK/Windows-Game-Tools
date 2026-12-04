using AoE4CheatTasten.Startup;
using Microsoft.Win32;

namespace AoE4CheatTasten.UiTests;

/// <summary>Windows-Autostart ausschließlich in einem zufällig benannten Schlüssel unter HKCU\Software\AoE4-Cheats-Tests.</summary>
[Trait(Kategorie.Name, Kategorie.Start)]
public sealed class AutostartTests
{
    [Fact(DisplayName = "Autostart: Standard aus, Ein- und Ausschalten, Neustart und Alt-Einträge")]
    public void Autostart()
    {
        var testPath = @"Software\AoE4-Cheats-Tests\" + Guid.NewGuid().ToString("N");
        try
        {
            using var root = Registry.CurrentUser.CreateSubKey(testPath);
            const string executable = @"C:\Synthetic Apps\AoE4-Cheats.exe";
            var service = new AutostartService(root, executable);
            const string runPath = @"Software\Microsoft\Windows\CurrentVersion\Run";
            if (service.IsEnabled()) throw new InvalidOperationException("Autostart ist standardmäßig aktiv.");
            service.RefreshEnabledEntry();
            if (service.IsEnabled()) throw new InvalidOperationException("Ein normaler Start hat Autostart aktiviert.");
            service.SetEnabled(true);
            using (var run = root.OpenSubKey(runPath))
                if (!service.IsEnabled() || (string?)run?.GetValue("de.solvex.aoe4cheats") != $"\"{executable}\" --minimized")
                    throw new InvalidOperationException("Autostart wurde nicht korrekt eingeschaltet.");
            service.SetEnabled(false);
            service.RefreshEnabledEntry();
            if (service.IsEnabled()) throw new InvalidOperationException("Ausgeschalteter Autostart wurde wieder aktiviert.");
            using (var run = root.CreateSubKey(runPath)) run.SetValue("AoE4-Cheats", "synthetic-legacy.exe");
            if (!service.IsEnabled()) throw new InvalidOperationException("Alter Autostart wurde nicht erkannt.");
            service.RefreshEnabledEntry();
            using (var run = root.OpenSubKey(runPath))
                if (run?.GetValue("AoE4-Cheats") is not null || (string?)run?.GetValue("de.solvex.aoe4cheats") != $"\"{executable}\" --minimized")
                    throw new InvalidOperationException("Alter Autostart wurde nicht auf die neue Kennung übernommen.");
            using (var run = root.CreateSubKey(runPath)) run.SetValue("AoE4-Cheat-Tasten", "synthetic-legacy.exe");
            if (!service.IsEnabled()) throw new InvalidOperationException("Ältester Autostart wurde nicht erkannt.");
            service.SetEnabled(false);
            if (service.IsEnabled()) throw new InvalidOperationException("Alter Autostart wurde nicht abgeschaltet.");
            service.ConfigureFromArguments(["--configure-autostart"]);
            service.SetEnabled(false);
            if (service.IsEnabled()) throw new InvalidOperationException("Setup-Autostart bleibt dauerhaft aktiv.");
        }
        finally
        {
            Registry.CurrentUser.DeleteSubKeyTree(testPath, throwOnMissingSubKey: false);
        }
    }
}
