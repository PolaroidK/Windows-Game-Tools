namespace AoE4CheatTasten.Core;

// Programmdateien bleiben unter Programme; persönliche Daten benötigen keine erhöhten Rechte.
public sealed class UserDataDirectory
{
    private static readonly string[] FilesToMigrate = ["settings.json", "hotkeys.json", "AoE4-Cheats.log", "AoE4-Cheats.log.1"];
    private readonly string[] _legacyDirectories;
    public string DirectoryPath { get; }

    public UserDataDirectory(string localAppDataDirectory, string installationDirectory)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(localAppDataDirectory);
        ArgumentException.ThrowIfNullOrWhiteSpace(installationDirectory);
        var local = Path.GetFullPath(localAppDataDirectory);
        DirectoryPath = Path.Combine(local, "AoE4-Cheats");
        _legacyDirectories =
        [
            Path.GetFullPath(installationDirectory),
            Path.Combine(local, "Programs", "AoE4-Cheats"),
            Path.Combine(local, "Programs", "AoE4-Cheat-Tasten")
        ];
    }

    public void Prepare()
    {
        Directory.CreateDirectory(DirectoryPath);
        foreach (var filename in FilesToMigrate)
        {
            var destination = Path.Combine(DirectoryPath, filename);
            if (File.Exists(destination)) continue;
            foreach (var directory in _legacyDirectories.Distinct(StringComparer.OrdinalIgnoreCase))
            {
                var source = Path.Combine(directory, filename);
                if (!File.Exists(source)) continue;
                // Kopieren statt Verschieben: Die bisherige Installation bleibt als Sicherung erhalten.
                File.Copy(source, destination, overwrite: false);
                break;
            }
        }
    }
}
