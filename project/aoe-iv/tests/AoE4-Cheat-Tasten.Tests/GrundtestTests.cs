using AoE4CheatTasten.Core;

namespace AoE4CheatTasten.Tests;

/// <summary>Stufe 2: Alle Cheats laufen nacheinander vollständig durch; geänderte Einstellungen und Belegung überstehen den Neustart.</summary>
[Trait(Kategorie.Name, Kategorie.Grundtest)]
public sealed class GrundtestTests : IDisposable
{
    private static readonly AppSettings NoPauses = new()
    {
        ChatOpenDelayMs = 0, CharacterDelayMs = 0, KeyHoldDelayMs = 0, AfterSubmitDelayMs = 0
    };

    private readonly string _directory = Path.Combine(Path.GetTempPath(), "AoE4-Cheat-Tasten-Tests", Guid.NewGuid().ToString("N"));

    [Fact]
    public async Task RapidHotkeysExecuteInOrderWithoutOverlappingAndRestoreEverySession()
    {
        var game = new FakeGame();
        var entered = new TaskCompletionSource(TaskCreationOptions.RunContinuationsAsynchronously);
        var release = new TaskCompletionSource(TaskCreationOptions.RunContinuationsAsynchronously);
        var input = new FakeInput { OnCall = async (call, token) =>
        {
            if (call != "smorgasbord:begin") return;
            entered.SetResult();
            await release.Task.WaitAsync(token);
        } };
        var logger = new FakeLogger();
        await using var runner = new CheatRunner(input, game, logger);
        Assert.True(runner.Enqueue(CheatCatalog.All[0], NoPauses, FakeGame.Target));
        await entered.Task.WaitAsync(TimeSpan.FromSeconds(5));
        foreach (var cheat in CheatCatalog.All.Skip(1)) Assert.True(runner.Enqueue(cheat, NoPauses, FakeGame.Target));
        release.SetResult();
        await runner.WhenIdle;
        Assert.Equal(CheatCatalog.All.SelectMany(cheat => new[] { ":begin", ":open", ":text", ":submit", ":restore" }
            .Select(step => cheat.Id + step)), input.Calls);
        Assert.Equal(1, input.MaximumSessions);
        Assert.False(runner.State.IsRunning);
        Assert.Equal(0, runner.State.PendingCount);
        Assert.Equal(17, logger.Results.Count);
        Assert.All(logger.Results, result => { Assert.Null(result.Error); Assert.True(result.Duration >= TimeSpan.Zero); });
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

    public void Dispose()
    {
        if (Directory.Exists(_directory)) Directory.Delete(_directory, recursive: true);
    }
}
