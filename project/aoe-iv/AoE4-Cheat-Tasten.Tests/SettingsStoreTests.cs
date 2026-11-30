using AoE4CheatTasten.Core;
using System.Text.Json;
using System.Text.Json.Serialization;

namespace AoE4CheatTasten.Tests;

public sealed class SettingsStoreTests : IDisposable
{
    private readonly string _directory = Path.Combine(Path.GetTempPath(), "AoE4-Cheat-Tasten-Tests", Guid.NewGuid().ToString("N"));

    [Fact]
    public void FirstLoadCreatesBothFilesWithDefaults()
    {
        var loaded = new SettingsStore(_directory).Load();
        Assert.Equal(new AppSettings(), loaded.Settings);
        Assert.Equal(HotkeyMap.CreateDefault().Bindings, loaded.Hotkeys.Bindings);
        Assert.Empty(loaded.Warnings);
        Assert.True(File.Exists(Path.Combine(_directory, "settings.json")));
        Assert.Contains("NumPad1", File.ReadAllText(Path.Combine(_directory, "hotkeys.json")));
    }

    [Fact]
    public void ModifiedSettingsAndHotkeysSurviveReload()
    {
        var store = new SettingsStore(_directory);
        var settings = new AppSettings { ChatOpenDelayMs = 80, CharacterDelayMs = 15, KeyHoldDelayMs = 12 };
        var defaults = HotkeyMap.CreateDefault();
        var hotkeys = defaults.WithBinding(defaults.Bindings[0] with { Key = HotkeyKey.F8, Modifiers = HotkeyModifiers.Control });
        store.SaveSettings(settings);
        store.SaveHotkeys(hotkeys);
        var loaded = new SettingsStore(_directory).Load();
        Assert.Equal(settings, loaded.Settings);
        Assert.Equal(hotkeys.Bindings, loaded.Hotkeys.Bindings);
        Assert.Empty(loaded.Warnings);
        Assert.Empty(Directory.GetFiles(_directory, "*.tmp"));
        Assert.DoesNotContain("displayName", File.ReadAllText(Path.Combine(_directory, "hotkeys.json")));
    }

    [Theory]
    [InlineData("{kaputt")]
    [InlineData("null")]
    [InlineData("{\"keyHoldDelayMs\":-1}")]
    [InlineData("{\"chatOpenDelayMs\":-1}")]
    [InlineData("{\"overlay\":null}")]
    [InlineData("{\"overlay\":{\"holdDelayMs\":-1}}")]
    [InlineData("{\"overlay\":{\"modifier\":\"Shift\"}}")]
    [InlineData("{\"version\":99}")]
    public void InvalidSettingsAreBackedUpBeforeDefaultsAreWritten(string invalid)
    {
        Directory.CreateDirectory(_directory);
        File.WriteAllText(Path.Combine(_directory, "settings.json"), invalid);
        var loaded = new SettingsStore(_directory).Load();
        Assert.Single(loaded.Warnings);
        Assert.Equal(new AppSettings(), loaded.Settings);
        var backup = Assert.Single(Directory.GetFiles(_directory, "settings.json.*.bak"));
        Assert.Equal(invalid, File.ReadAllText(backup));
    }

    [Theory]
    [InlineData("{\"version\":2,\"bindings\":[]}")]
    [InlineData("{\"version\":99,\"bindings\":[]}")]
    [InlineData("{\"version\":1,\"bindings\":[]}")]
    [InlineData("{\"version\":1,\"bindings\":null}")]
    [InlineData("null")]
    public void InvalidHotkeysAreBackedUpAndNeverPartiallyActivated(string invalid)
    {
        Directory.CreateDirectory(_directory);
        File.WriteAllText(Path.Combine(_directory, "hotkeys.json"), invalid);
        var loaded = new SettingsStore(_directory).Load();
        Assert.Single(loaded.Warnings);
        Assert.Equal(HotkeyMap.CreateDefault().Bindings, loaded.Hotkeys.Bindings);
        Assert.Equal(invalid, File.ReadAllText(Assert.Single(Directory.GetFiles(_directory, "hotkeys.json.*.bak"))));
    }

    [Fact]
    public void InvalidSaveDoesNotReplaceExistingSettings()
    {
        var store = new SettingsStore(_directory);
        store.Load();
        var before = File.ReadAllText(Path.Combine(_directory, "settings.json"));
        Assert.Throws<ArgumentException>(() => store.SaveSettings(new AppSettings { ChatOpenDelayMs = -5 }));
        Assert.Equal(before, File.ReadAllText(Path.Combine(_directory, "settings.json")));
    }

    [Fact]
    public void FileAccessErrorsAreNotMisreportedAsInvalidJson()
    {
        Directory.CreateDirectory(Path.Combine(_directory, "hotkeys.json"));
        var error = Record.Exception(() => new SettingsStore(_directory).Load());
        Assert.True(error is IOException or UnauthorizedAccessException);
        Assert.Empty(Directory.GetFiles(_directory, "*.bak"));
        Assert.True(Directory.Exists(Path.Combine(_directory, "hotkeys.json")));
    }

    [Fact]
    public void OverlaySettingsAndAltBindingsRoundTripTogether()
    {
        var store = new SettingsStore(_directory);
        var settings = new AppSettings
        {
            Overlay = new OverlaySettings
            {
                Modifier = HotkeyModifiers.Alt, HoldDelayMs = 400, Position = OverlayCorner.BottomLeft,
                SizePercent = 125, OpacityPercent = 65, FontSizePoints = 13.5f
            }
        };
        var defaults = HotkeyMap.CreateDefault(HotkeyModifiers.Alt);
        var custom = defaults.WithBinding(defaults.Get("zeleport") with { Key = HotkeyKey.F8 });
        store.SaveSettings(settings);
        store.SaveHotkeys(custom, HotkeyModifiers.Alt);
        var loaded = store.Load();
        Assert.Equal(settings, loaded.Settings);
        Assert.Equal(custom.Bindings, loaded.Hotkeys.Bindings);
        Assert.Empty(loaded.Warnings);
        Assert.Empty(Directory.GetFiles(_directory, "*.bak"));
    }

    [Fact]
    public void SettingsWithoutOverlayReceiveDefaultsWithoutLosingInputPauses()
    {
        Directory.CreateDirectory(_directory);
        File.WriteAllText(Path.Combine(_directory, "settings.json"), "{\"chatOpenDelayMs\":75,\"characterDelayMs\":20}");
        var loaded = new SettingsStore(_directory).Load();
        Assert.Equal(new OverlaySettings(), loaded.Settings.Overlay);
        Assert.Equal(75, loaded.Settings.ChatOpenDelayMs);
        Assert.Equal(20, loaded.Settings.CharacterDelayMs);
        Assert.Empty(loaded.Warnings);
    }

    [Theory]
    [InlineData(1)]
    [InlineData(2)]
    public void OldCatalogOrderIsBackedUpAndMigratedOnce(int version)
    {
        Directory.CreateDirectory(_directory);
        string[] ids = ["smorgasbord", "inna-jiffy", "age-me-up-scotty", "it-was-known", "it-is-known", "anti-poke",
            "king-size-beds", "at-the-core", "one-of-us", "zeleport", "full-meal-deal", "i-have-an-app-idea",
            "take-it-for-granite", "knock-on-wood", "photon-man", "big-bad-sheep", "minimally-minimal"];
        var bindings = ids.Select((id, index) => new HotkeyBinding(id,
            (HotkeyKey)((int)HotkeyKey.NumPad0 + (index < 10 ? (index + 1) % 10 : index - 9)),
            (version == 1 ? HotkeyModifiers.None : HotkeyModifiers.Control) | (index < 10 ? 0 : HotkeyModifiers.Shift))).ToArray();
        var options = new JsonSerializerOptions { PropertyNamingPolicy = JsonNamingPolicy.CamelCase };
        options.Converters.Add(new JsonStringEnumConverter());
        var old = JsonSerializer.Serialize(new { version, modifier = HotkeyModifiers.Control, bindings }, options);
        var path = Path.Combine(_directory, "hotkeys.json");
        File.WriteAllText(path, old);
        var store = new SettingsStore(_directory);
        var loaded = store.Load();
        Assert.Equal(HotkeyMap.CreateDefault().Bindings, loaded.Hotkeys.Bindings);
        Assert.Equal("Strg+Numpad 3", loaded.Hotkeys.Get("zeleport").DisplayName);
        Assert.Equal("Strg+Shift+Numpad 3", loaded.Hotkeys.Get("age-me-up-scotty").DisplayName);
        Assert.Equal(old, File.ReadAllText(Assert.Single(Directory.GetFiles(_directory, "hotkeys.json.*.bak"))));
        using var current = JsonDocument.Parse(File.ReadAllText(path));
        Assert.Equal(3, current.RootElement.GetProperty("version").GetInt32());
        Assert.Equal(loaded.Hotkeys.Bindings, store.Load().Hotkeys.Bindings);
        Assert.Single(Directory.GetFiles(_directory, "hotkeys.json.*.bak"));
    }

    [Fact]
    public void ChangingTheModifierInSettingsPreservesCurrentCustomKeys()
    {
        var store = new SettingsStore(_directory);
        var defaults = store.Load().Hotkeys;
        var map = defaults.WithBinding(defaults.Get("zeleport") with { Key = HotkeyKey.F8 });
        store.SaveHotkeys(map);
        store.SaveSettings(new AppSettings { Overlay = new OverlaySettings { Modifier = HotkeyModifiers.Alt } });
        var loaded = store.Load();
        Assert.Equal("Alt+F8", loaded.Hotkeys.Get("zeleport").DisplayName);
        Assert.Equal("Alt+Shift+Numpad 7", loaded.Hotkeys.Get("minimally-minimal").DisplayName);
        Assert.Single(Directory.GetFiles(_directory, "hotkeys.json.*.bak"));
    }

    [Fact]
    public void InvalidOverlaySaveDoesNotReplaceExistingSettings()
    {
        var store = new SettingsStore(_directory);
        store.Load();
        var path = Path.Combine(_directory, "settings.json");
        var before = File.ReadAllText(path);
        Assert.Throws<ArgumentException>(() => store.SaveSettings(new AppSettings { Overlay = new OverlaySettings { SizePercent = 0 } }));
        Assert.Equal(before, File.ReadAllText(path));
    }

    [Fact]
    public async Task OldClipboardOptionsAreRemovedWhileTimingAndOverlaySettingsArePreserved()
    {
        Directory.CreateDirectory(_directory);
        const string original = """
            {"inputMethod":"Clipboard","chatOpenDelayMs":75,"characterDelayMs":20,"keyHoldDelayMs":12,
             "overlay":{"modifier":"Alt","holdDelayMs":400}}
            """;
        File.WriteAllText(Path.Combine(_directory, "settings.json"), original);
        var store = new SettingsStore(_directory);
        var loaded = store.Load();
        Assert.Equal(1, loaded.Settings.Version);
        Assert.Equal(75, loaded.Settings.ChatOpenDelayMs);
        Assert.Equal(20, loaded.Settings.CharacterDelayMs);
        Assert.Equal(12, loaded.Settings.KeyHoldDelayMs);
        Assert.Equal(HotkeyModifiers.Alt, loaded.Settings.Overlay.Modifier);
        Assert.Equal(400, loaded.Settings.Overlay.HoldDelayMs);
        Assert.Equal(original, File.ReadAllText(Assert.Single(Directory.GetFiles(_directory, "settings.json.*.bak"))));
        Assert.Empty(loaded.Warnings);
        AssertNoLegacyInputOptions();

        var typing = new FakeInput();
        var logger = new FakeLogger();
        await using var runner = new CheatRunner(typing, new FakeGame(), logger);
        runner.Enqueue(CheatCatalog.Get("inna-jiffy"), loaded.Settings with
        {
            ChatOpenDelayMs = 0, AfterSubmitDelayMs = 0
        }, FakeGame.Target);
        await runner.WhenIdle;
        Assert.Equal(new[] { "inna-jiffy:begin", "inna-jiffy:open", "inna-jiffy:text", "inna-jiffy:submit", "inna-jiffy:restore" }, typing.Calls);
        Assert.Null(Assert.Single(logger.Results).Error);

        var nextStart = store.Load();
        Assert.Equal(loaded.Settings, nextStart.Settings);
        Assert.Empty(nextStart.Warnings);
        Assert.Single(Directory.GetFiles(_directory, "settings.json.*.bak"));
    }

    [Fact]
    public void VersionedSettingsAlsoDiscardTheRemovedPasteOptions()
    {
        Directory.CreateDirectory(_directory);
        File.WriteAllText(Path.Combine(_directory, "settings.json"),
            "{\"version\":1,\"inputMethod\":\"Clipboard\",\"pasteDelayMs\":500,\"characterDelayMs\":23}");
        var store = new SettingsStore(_directory);
        var loaded = store.Load();
        Assert.Equal(23, loaded.Settings.CharacterDelayMs);
        Assert.Empty(loaded.Warnings);
        AssertNoLegacyInputOptions();
        Assert.Equal(loaded.Settings, store.Load().Settings);
        Assert.Single(Directory.GetFiles(_directory, "settings.json.*.bak"));
    }

    [Fact]
    public void ExistingTypingConfigurationRetainsItsPausesAndIsStampedOnlyOnce()
    {
        Directory.CreateDirectory(_directory);
        File.WriteAllText(Path.Combine(_directory, "settings.json"), "{\"inputMethod\":\"Scancode\",\"characterDelayMs\":35}");
        var store = new SettingsStore(_directory);
        var loaded = store.Load();
        Assert.Equal(35, loaded.Settings.CharacterDelayMs);
        Assert.Empty(loaded.Warnings);
        AssertNoLegacyInputOptions();
        store.Load();
        Assert.Single(Directory.GetFiles(_directory, "settings.json.*.bak"));
    }

    [Fact]
    public void RemovedInputOptionsAreRecognizedCaseInsensitively()
    {
        Directory.CreateDirectory(_directory);
        File.WriteAllText(Path.Combine(_directory, "settings.json"),
            "{\"Version\":1,\"INPUTMETHOD\":\"UnknownLegacyValue\",\"PasteDelayMs\":9999,\"CharacterDelayMs\":25}");
        var loaded = new SettingsStore(_directory).Load();
        Assert.Equal(25, loaded.Settings.CharacterDelayMs);
        Assert.Empty(loaded.Warnings);
        AssertNoLegacyInputOptions();
        Assert.Single(Directory.GetFiles(_directory, "settings.json.*.bak"));
    }

    private void AssertNoLegacyInputOptions()
    {
        using var saved = JsonDocument.Parse(File.ReadAllText(Path.Combine(_directory, "settings.json")));
        Assert.False(saved.RootElement.TryGetProperty("inputMethod", out _));
        Assert.False(saved.RootElement.TryGetProperty("pasteDelayMs", out _));
    }

    public void Dispose()
    {
        if (Directory.Exists(_directory)) Directory.Delete(_directory, recursive: true);
    }
}
