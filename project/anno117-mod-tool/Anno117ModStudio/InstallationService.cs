using Anno117ModStudio.Core;
using Microsoft.Win32;
using System.IO;
using System.Reflection;
using System.Runtime.InteropServices;
using System.Text;

namespace Anno117ModStudio;

public static class InstallationService
{
    public static string Notices()
    {
        var text = new StringBuilder();
        foreach (string name in new[] { "ThirdPartyNotices", "RuntimeLicense", "RuntimeThirdPartyNotices", "DesktopLicense" })
        {
            using Stream resource = typeof(InstallationService).Assembly.GetManifestResourceStream("Anno117ModStudio." + name)
                ?? throw new InvalidDataException("Ein notwendiger Lizenztext fehlt: " + name);
            using var reader = new StreamReader(resource);
            text.AppendLine(reader.ReadToEnd());
            text.AppendLine();
        }
        return text.ToString();
    }

    public static string? Install(string source)
    {
        if (AppPaths.TestRoot == null && System.Diagnostics.Process.GetProcessesByName("Anno117ModStudio").Length > 0)
            throw new InvalidOperationException("Schließe zuerst das laufende Anno 117 Mod Studio und starte die Installation erneut.");
        string target = AppPaths.InstallDirectory;
        string parent = Path.GetDirectoryName(target)!;
        string stage = target + ".installing-" + Guid.NewGuid().ToString("N");
        string previous = target + ".previous-" + Guid.NewGuid().ToString("N");
        Directory.CreateDirectory(parent);
        foreach (string path in new[] { target, stage, previous, AppPaths.ShortcutPath })
            if (Path.Exists(path) && File.GetAttributes(path).HasFlag(FileAttributes.ReparsePoint)) throw new IOException("Verknüpfte Installationsziele werden nicht verändert.");
        byte[]? oldShortcut = File.Exists(AppPaths.ShortcutPath) ? File.ReadAllBytes(AppPaths.ShortcutPath) : null;
        Dictionary<string, (object Value, RegistryValueKind Kind)>? oldRegistry = null;
        using (RegistryKey? old = Registry.CurrentUser.OpenSubKey(AppPaths.UninstallKey))
            if (old != null) oldRegistry = old.GetValueNames().ToDictionary(name => name, name => (old.GetValue(name, null, RegistryValueOptions.DoNotExpandEnvironmentNames)!, old.GetValueKind(name)));
        bool promoted = false, movedPrevious = false, registrationsStarted = false;
        try
        {
            Directory.CreateDirectory(stage);
            File.Copy(source, Path.Combine(stage, "Anno117ModStudio.exe"));
            File.WriteAllText(Path.Combine(stage, "THIRD_PARTY_NOTICES.txt"), Notices(), new UTF8Encoding(false));
            FailForTest("after-copy");
            if (Directory.Exists(target)) { MoveDirectory(target, previous); movedPrevious = true; }
            MoveDirectory(stage, target); promoted = true;
            FailForTest("after-promotion");
            string executable = Path.Combine(target, "Anno117ModStudio.exe");
            registrationsStarted = true;
            CreateShortcut(executable);
            FailForTest("after-shortcut");
            using (RegistryKey key = Registry.CurrentUser.CreateSubKey(AppPaths.UninstallKey, writable: true)
                ?? throw new IOException("Der Deinstallationseintrag konnte nicht angelegt werden."))
            {
                key.SetValue("DisplayName", "Anno 117 Mod Studio"); key.SetValue("DisplayVersion", "1.0");
                key.SetValue("Publisher", "BerlinAlexK93"); key.SetValue("InstallLocation", target);
                key.SetValue("DisplayIcon", executable); key.SetValue("UninstallString", $"\"{executable}\" --uninstall");
                key.SetValue("NoModify", 1, RegistryValueKind.DWord); key.SetValue("NoRepair", 1, RegistryValueKind.DWord);
            }
            FailForTest("after-registry");
        }
        catch (Exception installError)
        {
            try
            {
                if (promoted && Directory.Exists(target)) Directory.Delete(target, true);
                if (movedPrevious && Directory.Exists(previous)) MoveDirectory(previous, target);
                if (registrationsStarted)
                {
                    if (oldShortcut == null) { if (File.Exists(AppPaths.ShortcutPath)) File.Delete(AppPaths.ShortcutPath); }
                    else { Directory.CreateDirectory(Path.GetDirectoryName(AppPaths.ShortcutPath)!); File.WriteAllBytes(AppPaths.ShortcutPath, oldShortcut); }
                    Registry.CurrentUser.DeleteSubKeyTree(AppPaths.UninstallKey, false);
                    if (oldRegistry != null)
                    {
                        using RegistryKey restored = Registry.CurrentUser.CreateSubKey(AppPaths.UninstallKey);
                        foreach (var entry in oldRegistry) restored.SetValue(entry.Key, entry.Value.Value, entry.Value.Kind);
                    }
                }
            }
            catch (Exception rollbackError)
            {
                throw new AggregateException("Installation und Rücksicherung sind fehlgeschlagen.", installError, rollbackError);
            }
            throw;
        }
        finally { if (Directory.Exists(stage)) WorkingFiles.Recycle(stage, parent); }
        // Ab hier ist die neue Installation vollständig. Eine misslungene
        // Bereinigung darf den bereits bestätigten Stand nicht zurückrollen.
        if (Directory.Exists(previous))
        {
            try { WorkingFiles.Recycle(previous, parent); }
            catch (Exception error) when (error is IOException or UnauthorizedAccessException or OperationCanceledException)
            { return "Installation abgeschlossen. Der vorherige Programmstand konnte noch nicht aufgeräumt werden: " + previous; }
        }
        return null;
    }

    // Sicherheitssoftware kann eine frisch kopierte EXE kurzzeitig geöffnet
    // halten und dadurch das atomare Umbenennen des Ordners verhindern.
    private static void MoveDirectory(string source, string destination)
    {
        const int attempts = 40;
        for (int attempt = 0; ; attempt++)
        {
            try { Directory.Move(source, destination); return; }
            catch (Exception error) when (attempt < attempts - 1 &&
                (error is IOException || error is UnauthorizedAccessException) &&
                (error.HResult & 0xFFFF) is 5 or 32 or 33 &&
                Directory.Exists(source) && !Path.Exists(destination))
            {
                Thread.Sleep(250);
            }
        }
    }

    private static void FailForTest(string phase)
    {
        if (AppPaths.TestRoot != null && Environment.GetEnvironmentVariable("ANNO117_MOD_STUDIO_TEST_FAIL_AT") == phase)
            throw new IOException("Synthetischer Installationsfehler bei " + phase);
    }

    private static void CreateShortcut(string executable)
    {
        Directory.CreateDirectory(Path.GetDirectoryName(AppPaths.ShortcutPath)!);
        Type shellType = Type.GetTypeFromProgID("WScript.Shell") ?? throw new IOException("Windows konnte den Startmenüeintrag nicht erstellen.");
        object shell = Activator.CreateInstance(shellType)!;
        object? shortcut = null;
        try
        {
            shortcut = shellType.InvokeMember("CreateShortcut", BindingFlags.InvokeMethod, null, shell, [AppPaths.ShortcutPath])!;
            Type type = shortcut.GetType();
            foreach (var (name, value) in new[] { ("TargetPath", executable), ("WorkingDirectory", Path.GetDirectoryName(executable)!), ("IconLocation", executable + ",0"), ("Description", "Anno 117 Mod Studio") })
                type.InvokeMember(name, BindingFlags.SetProperty, null, shortcut, [value]);
            type.InvokeMember("Save", BindingFlags.InvokeMethod, null, shortcut, null);
        }
        finally
        {
            if (shortcut != null && Marshal.IsComObject(shortcut)) Marshal.FinalReleaseComObject(shortcut);
            if (Marshal.IsComObject(shell)) Marshal.FinalReleaseComObject(shell);
        }
    }
}
