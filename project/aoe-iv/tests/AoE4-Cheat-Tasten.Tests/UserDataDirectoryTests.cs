using AoE4CheatTasten.Core;

namespace AoE4CheatTasten.Tests;

[Trait(Kategorie.Name, Kategorie.Grundlagen)]
public sealed class UserDataDirectoryTests : IDisposable
{
    private readonly string _root = Path.Combine(Path.GetTempPath(), "AoE4-Cheats-DataTests", Guid.NewGuid().ToString("N"));
    private string Local => Path.Combine(_root, "LocalAppData");
    private string Installation => Path.Combine(_root, "Program Files", "AoE4-Cheats");

    [Fact]
    public void NewInstallationWritesOnlyToTheUserDirectory()
    {
        var directory = new UserDataDirectory(Local, Installation);
        directory.Prepare();
        var store = new SettingsStore(directory.DirectoryPath);
        store.Load();
        store.SaveSettings(new AppSettings { ChatOpenDelayMs = 75 });
        Assert.Equal(Path.Combine(Local, "de.solvex.aoe4cheats"), directory.DirectoryPath);
        Assert.True(File.Exists(Path.Combine(directory.DirectoryPath, "settings.json")));
        Assert.True(File.Exists(Path.Combine(directory.DirectoryPath, "hotkeys.json")));
        Assert.False(Directory.Exists(Installation));
    }

    [Fact]
    public void FilesNextToTheExeAreCopiedWithoutChangingTheOriginals()
    {
        Directory.CreateDirectory(Installation);
        var originalSettings = "{\"chatOpenDelayMs\":123}";
        File.WriteAllText(Path.Combine(Installation, "settings.json"), originalSettings);
        File.WriteAllText(Path.Combine(Installation, "AoE4-Cheats.log"), "Bisheriger Verlauf");
        File.WriteAllText(Path.Combine(Installation, "AoE4-Cheats.exe"), "Keine zu übernehmenden Benutzerdaten");
        var directory = new UserDataDirectory(Local, Installation);
        directory.Prepare();
        var loaded = new SettingsStore(directory.DirectoryPath).Load();
        Assert.Equal(123, loaded.Settings.ChatOpenDelayMs);
        Assert.Equal(originalSettings, File.ReadAllText(Path.Combine(Installation, "settings.json")));
        Assert.Equal("Bisheriger Verlauf", File.ReadAllText(Path.Combine(directory.DirectoryPath, "AoE4-Cheats.log")));
        Assert.False(File.Exists(Path.Combine(directory.DirectoryPath, "AoE4-Cheats.exe")));
    }

    [Theory]
    [InlineData("AoE4-Cheats")]
    [InlineData("AoE4-Cheat-Tasten")]
    public void PreviousUserInstallationsPreserveCustomBindings(string oldAppName)
    {
        var oldDirectory = Path.Combine(Local, "Programs", oldAppName);
        var oldStore = new SettingsStore(oldDirectory);
        var settings = new AppSettings { Overlay = new OverlaySettings { Modifier = HotkeyModifiers.Alt, HoldDelayMs = 400 } };
        var map = HotkeyMap.CreateDefault(HotkeyModifiers.Alt);
        map = map.WithBinding(map.Get("zeleport") with { Key = HotkeyKey.F8 });
        oldStore.SaveSettings(settings);
        oldStore.SaveHotkeys(map, HotkeyModifiers.Alt);

        var directory = new UserDataDirectory(Local, Installation);
        directory.Prepare();
        var loaded = new SettingsStore(directory.DirectoryPath).Load();
        Assert.Equal(settings, loaded.Settings);
        Assert.Equal("Alt+F8", loaded.Hotkeys.Get("zeleport").DisplayName);
        Assert.True(File.Exists(Path.Combine(oldDirectory, "settings.json")));
    }

    [Fact]
    public void ExistingUserFilesAreNeverOverwrittenOnUpdatesOrRepeatedStarts()
    {
        var directory = new UserDataDirectory(Local, Installation);
        Directory.CreateDirectory(directory.DirectoryPath);
        Directory.CreateDirectory(Installation);
        var path = Path.Combine(directory.DirectoryPath, "settings.json");
        File.WriteAllText(path, "{\"chatOpenDelayMs\":150}");
        File.WriteAllText(Path.Combine(Installation, "settings.json"), "{\"chatOpenDelayMs\":25}");
        File.WriteAllText(Path.Combine(Installation, "AoE4-Cheats.log"), "Alter Verlauf");
        directory.Prepare();
        var log = Path.Combine(directory.DirectoryPath, "AoE4-Cheats.log");
        File.AppendAllText(log, " und neuer Verlauf");
        directory.Prepare();
        Assert.Equal(150, new SettingsStore(directory.DirectoryPath).Load().Settings.ChatOpenDelayMs);
        Assert.Equal("Alter Verlauf und neuer Verlauf", File.ReadAllText(log));
    }

    [Fact]
    public void PreviousDataDirectoryIsTakenOverAndRemovedOnFirstStart()
    {
        var previous = Path.Combine(Local, "AoE4-Cheats");
        new SettingsStore(previous).SaveSettings(new AppSettings { ChatOpenDelayMs = 140 });
        File.WriteAllText(Path.Combine(previous, "AoE4-Cheats.log"), "Bisheriger Verlauf");
        var directory = new UserDataDirectory(Local, Installation);
        directory.Prepare();
        Assert.False(Directory.Exists(previous));
        Assert.Equal(140, new SettingsStore(directory.DirectoryPath).Load().Settings.ChatOpenDelayMs);
        Assert.Equal("Bisheriger Verlauf", File.ReadAllText(Path.Combine(directory.DirectoryPath, "AoE4-Cheats.log")));
    }

    [Fact]
    public void ExistingNewDataDirectoryIsNotReplacedByThePreviousOne()
    {
        var previous = Path.Combine(Local, "AoE4-Cheats");
        new SettingsStore(previous).SaveSettings(new AppSettings { ChatOpenDelayMs = 200 });
        var directory = new UserDataDirectory(Local, Installation);
        new SettingsStore(directory.DirectoryPath).SaveSettings(new AppSettings { ChatOpenDelayMs = 60 });
        directory.Prepare();
        Assert.Equal(60, new SettingsStore(directory.DirectoryPath).Load().Settings.ChatOpenDelayMs);
        Assert.True(Directory.Exists(previous));
    }

    [Fact]
    public void CurrentInstallationTakesPriorityOverOlderUserInstallations()
    {
        Directory.CreateDirectory(Installation);
        var old = Path.Combine(Local, "Programs", "AoE4-Cheats");
        Directory.CreateDirectory(old);
        File.WriteAllText(Path.Combine(Installation, "settings.json"), "{\"chatOpenDelayMs\":90}");
        File.WriteAllText(Path.Combine(old, "settings.json"), "{\"chatOpenDelayMs\":200}");
        var directory = new UserDataDirectory(Local, Installation);
        directory.Prepare();
        Assert.Equal(90, new SettingsStore(directory.DirectoryPath).Load().Settings.ChatOpenDelayMs);
    }

    public void Dispose()
    {
        var resolved = Path.GetFullPath(_root);
        var expectedParent = Path.GetFullPath(Path.Combine(Path.GetTempPath(), "AoE4-Cheats-DataTests")) + Path.DirectorySeparatorChar;
        if (!resolved.StartsWith(expectedParent, StringComparison.OrdinalIgnoreCase)) throw new InvalidOperationException("Ungültiger Testordner.");
        if (Directory.Exists(resolved)) Directory.Delete(resolved, recursive: true);
    }
}
