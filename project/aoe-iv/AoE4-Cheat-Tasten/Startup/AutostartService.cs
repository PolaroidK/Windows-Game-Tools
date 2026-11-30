using Microsoft.Win32;

namespace AoE4CheatTasten.Startup;

public sealed class AutostartService
{
    private const string KeyPath = @"Software\Microsoft\Windows\CurrentVersion\Run";
    private const string ValueName = "AoE4-Cheats";
    private readonly RegistryKey _registryRoot;
    private readonly string _executablePath;

    public AutostartService() : this(Registry.CurrentUser,
        Environment.ProcessPath ?? throw new InvalidOperationException("Der Programmpfad ist nicht verfügbar.")) { }

    // Der übergebene Schlüssel bleibt im Besitz des Aufrufers; Tests nutzen einen isolierten Stamm.
    public AutostartService(RegistryKey registryRoot, string executablePath)
    {
        _registryRoot = registryRoot;
        _executablePath = executablePath;
    }

    public bool ConfigureFromArguments(string[] args)
    {
        if (args.Length != 1 || !args[0].Equals("--configure-autostart", StringComparison.OrdinalIgnoreCase)) return false;
        SetEnabled(true);
        return true;
    }

    public void RefreshEnabledEntry()
    {
        if (IsEnabled()) SetEnabled(true);
    }

    public bool IsEnabled()
    {
        using var key = _registryRoot.OpenSubKey(KeyPath);
        return key?.GetValue(ValueName) is string || key?.GetValue("AoE4-Cheat-Tasten") is string;
    }

    public void SetEnabled(bool enabled)
    {
        using var key = _registryRoot.CreateSubKey(KeyPath);
        if (enabled)
        {
            key.SetValue(ValueName, $"\"{_executablePath}\" --minimized", RegistryValueKind.String);
        }
        else key.DeleteValue(ValueName, throwOnMissingValue: false);
        key.DeleteValue("AoE4-Cheat-Tasten", throwOnMissingValue: false);
    }
}
