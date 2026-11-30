using System.Text.Encodings.Web;
using System.Text.Json;
using System.Text.Json.Serialization;

namespace AoE4CheatTasten.Core;

public sealed record LoadedSettings(AppSettings Settings, HotkeyMap Hotkeys, IReadOnlyList<string> Warnings);

public sealed class SettingsStore(string directory)
{
    public string DirectoryPath { get; } = Path.GetFullPath(directory);
    private static readonly JsonSerializerOptions JsonOptions = new()
    {
        WriteIndented = true,
        PropertyNamingPolicy = JsonNamingPolicy.CamelCase,
        PropertyNameCaseInsensitive = true,
        Encoder = JavaScriptEncoder.UnsafeRelaxedJsonEscaping,
        Converters = { new JsonStringEnumConverter(allowIntegerValues: false) }
    };

    public LoadedSettings Load()
    {
        Directory.CreateDirectory(DirectoryPath);
        var warnings = new List<string>();
        var settings = LoadOrCreate("settings.json", () => new AppSettings(), value => value.Validate(), warnings);
        settings = MigrateInputSettings(settings);
        var document = LoadOrCreate("hotkeys.json", () => new HotkeyDocument(3,
            HotkeyMap.CreateDefault(settings.Overlay.Modifier).Bindings.ToArray(), settings.Overlay.Modifier), value =>
        {
            if (value.Version is < 1 or > 3) throw new ArgumentException("Unbekannte Version der Hotkey-Datei.");
            if (value.Version >= 2) OverlaySettings.ValidateModifier(value.Modifier);
            _ = new HotkeyMap(value.Bindings ?? throw new ArgumentException("Die Belegung fehlt."));
        }, warnings);
        var map = new HotkeyMap(document.Bindings);
        if (document.Version < 3 || document.Modifier != settings.Overlay.Modifier)
        {
            var path = Path.Combine(DirectoryPath, "hotkeys.json");
            File.Copy(path, $"{path}.vor-umstellung-{Guid.NewGuid():N}.bak");
            try
            {
                map = document.Version < 3 ? HotkeyMap.CreateDefault(settings.Overlay.Modifier) : map.WithModifier(settings.Overlay.Modifier);
            }
            catch (ArgumentException exception)
            {
                map = HotkeyMap.CreateDefault(settings.Overlay.Modifier);
                warnings.Add($"Die Modifier-Umstellung erzeugte einen Tastenkonflikt. Die bisherige Belegung wurde gesichert; Standardwerte sind aktiv. {exception.Message}");
            }
            SaveHotkeys(map, settings.Overlay.Modifier);
        }
        return new LoadedSettings(settings, map, warnings.AsReadOnly());
    }

    public void SaveSettings(AppSettings settings)
    {
        settings.Validate();
        WriteAtomic("settings.json", settings);
    }

    public void SaveHotkeys(HotkeyMap hotkeys, HotkeyModifiers modifier = HotkeyModifiers.Control)
    {
        OverlaySettings.ValidateModifier(modifier);
        WriteAtomic("hotkeys.json", new HotkeyDocument(3, hotkeys.Bindings.ToArray(), modifier));
    }

    private AppSettings MigrateInputSettings(AppSettings settings)
    {
        var path = Path.Combine(DirectoryPath, "settings.json");
        using var document = JsonDocument.Parse(File.ReadAllText(path));
        var fields = document.RootElement.EnumerateObject().Select(property => property.Name).ToHashSet(StringComparer.OrdinalIgnoreCase);
        if (fields.Contains("version") && !fields.Contains("inputMethod") && !fields.Contains("pasteDelayMs"))
            return settings;

        File.Copy(path, $"{path}.vor-tippmodus-{Guid.NewGuid():N}.bak", overwrite: false);
        SaveSettings(settings);
        return settings;
    }

    private T LoadOrCreate<T>(string filename, Func<T> createDefault, Action<T> validate, List<string> warnings) where T : class
    {
        var path = Path.Combine(DirectoryPath, filename);
        if (File.Exists(path))
        {
            try
            {
                var value = JsonSerializer.Deserialize<T>(File.ReadAllText(path), JsonOptions)
                    ?? throw new JsonException("Die Datei enthält keinen Wert.");
                validate(value);
                return value;
            }
            catch (Exception exception) when (exception is JsonException or ArgumentException or NotSupportedException)
            {
                var backup = $"{path}.ungueltig-{DateTime.Now:yyyyMMdd-HHmmss}-{Guid.NewGuid():N}.bak";
                File.Copy(path, backup, overwrite: false);
                warnings.Add($"{filename} war ungültig und wurde gesichert. Standardwerte sind aktiv. {exception.Message}");
            }
        }
        var result = createDefault();
        WriteAtomic(filename, result);
        return result;
    }

    private void WriteAtomic<T>(string filename, T value)
    {
        Directory.CreateDirectory(DirectoryPath);
        var path = Path.Combine(DirectoryPath, filename);
        var temporary = $"{path}.{Guid.NewGuid():N}.tmp";
        try
        {
            File.WriteAllText(temporary, JsonSerializer.Serialize(value, JsonOptions) + Environment.NewLine);
            File.Move(temporary, path, overwrite: true);
        }
        finally { if (File.Exists(temporary)) File.Delete(temporary); }
    }

    private sealed record HotkeyDocument(int Version, HotkeyBinding[] Bindings, HotkeyModifiers Modifier = HotkeyModifiers.Control);
}
