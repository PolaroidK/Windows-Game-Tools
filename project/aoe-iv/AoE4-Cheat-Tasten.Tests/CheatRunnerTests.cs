using AoE4CheatTasten.Core;

namespace AoE4CheatTasten.Tests;

public sealed class CheatRunnerTests
{
    private static readonly AppSettings NoPauses = new()
    {
        ChatOpenDelayMs = 0, CharacterDelayMs = 0, KeyHoldDelayMs = 0, AfterSubmitDelayMs = 0
    };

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
    public async Task HotkeysArrivingDuringAnInputAreQueued()
    {
        var entered = new TaskCompletionSource(TaskCreationOptions.RunContinuationsAsynchronously);
        var release = new TaskCompletionSource(TaskCreationOptions.RunContinuationsAsynchronously);
        var input = new FakeInput { OnCall = async (call, token) =>
        {
            if (call != "smorgasbord:text") return;
            entered.SetResult();
            await release.Task.WaitAsync(token);
        } };
        var logger = new FakeLogger();
        await using var runner = new CheatRunner(input, new FakeGame(), logger);
        runner.Enqueue(CheatCatalog.All[0], NoPauses, FakeGame.Target);
        await entered.Task.WaitAsync(TimeSpan.FromSeconds(5));
        runner.Enqueue(CheatCatalog.All[1], NoPauses, FakeGame.Target);
        runner.Enqueue(CheatCatalog.All[2], NoPauses, FakeGame.Target);
        Assert.Equal(2, runner.State.PendingCount);
        release.SetResult();
        await runner.WhenIdle;
        Assert.Equal(CheatCatalog.All.Take(3), logger.Results.Select(result => result.Cheat));
        Assert.Equal(1, input.MaximumSessions);
    }

    [Fact]
    public async Task NoInputIsSentOutsideTheGame()
    {
        var game = new FakeGame();
        game.LoseFocus();
        var input = new FakeInput();
        await using var runner = new CheatRunner(input, game, new FakeLogger());
        Assert.False(runner.Enqueue(CheatCatalog.All[0], NoPauses, FakeGame.Target));
        await runner.WhenIdle;
        Assert.Empty(input.Calls);
    }

    [Fact]
    public async Task LosingFocusBetweenOpeningChatAndTextRestoresAndDropsTheQueue()
    {
        var game = new FakeGame();
        var entered = new TaskCompletionSource(TaskCreationOptions.RunContinuationsAsynchronously);
        var release = new TaskCompletionSource(TaskCreationOptions.RunContinuationsAsynchronously);
        var input = new FakeInput { OnCall = async (call, token) =>
        {
            if (!call.EndsWith(":open", StringComparison.Ordinal)) return;
            entered.SetResult();
            await release.Task.WaitAsync(token);
            game.LoseFocus();
        } };
        var logger = new FakeLogger();
        await using var runner = new CheatRunner(input, game, logger);
        Assert.True(runner.Enqueue(CheatCatalog.All[0], NoPauses, FakeGame.Target));
        await entered.Task.WaitAsync(TimeSpan.FromSeconds(5));
        Assert.True(runner.Enqueue(CheatCatalog.All[1], NoPauses, FakeGame.Target));
        Assert.Equal(1, runner.State.PendingCount);
        release.SetResult();
        await runner.WhenIdle;
        Assert.Equal(new[] { "smorgasbord:begin", "smorgasbord:open", "smorgasbord:restore" }, input.Calls);
        Assert.Equal(2, logger.Results.Count);
        Assert.All(logger.Results, result => Assert.NotNull(result.Error));
    }

    [Fact]
    public async Task CancellationInterruptsAnActiveSenderAndDisposesItsSession()
    {
        var entered = new TaskCompletionSource(TaskCreationOptions.RunContinuationsAsynchronously);
        var input = new FakeInput { OnCall = async (call, token) =>
        {
            if (!call.EndsWith(":text", StringComparison.Ordinal)) return;
            entered.SetResult();
            await Task.Delay(Timeout.Infinite, token);
        } };
        var logger = new FakeLogger();
        await using var runner = new CheatRunner(input, new FakeGame(), logger);
        runner.Enqueue(CheatCatalog.All[0], NoPauses, FakeGame.Target);
        await entered.Task.WaitAsync(TimeSpan.FromSeconds(5));
        runner.Enqueue(CheatCatalog.All[1], NoPauses, FakeGame.Target);
        runner.CancelPending("Fokuswechsel");
        await runner.WhenIdle;
        Assert.Contains("smorgasbord:restore", input.Calls);
        Assert.DoesNotContain("smorgasbord:submit", input.Calls);
        Assert.DoesNotContain("inna-jiffy:begin", input.Calls);
        Assert.Equal(2, logger.Results.Count);
        Assert.All(logger.Results, result => Assert.NotNull(result.Error));
    }

    [Fact]
    public async Task InputErrorDropsPendingCheatsAndRunnerCanBeUsedAgain()
    {
        var entered = new TaskCompletionSource(TaskCreationOptions.RunContinuationsAsynchronously);
        var release = new TaskCompletionSource(TaskCreationOptions.RunContinuationsAsynchronously);
        var input = new FakeInput { OnCall = async (call, token) =>
        {
            if (!call.EndsWith(":text", StringComparison.Ordinal)) return;
            entered.SetResult();
            await release.Task.WaitAsync(token);
            throw new InvalidOperationException("Testfehler");
        } };
        var logger = new FakeLogger();
        await using var runner = new CheatRunner(input, new FakeGame(), logger);
        Assert.True(runner.Enqueue(CheatCatalog.All[0], NoPauses, FakeGame.Target));
        await entered.Task.WaitAsync(TimeSpan.FromSeconds(5));
        Assert.True(runner.Enqueue(CheatCatalog.All[1], NoPauses, FakeGame.Target));
        Assert.Equal(1, runner.State.PendingCount);
        release.SetResult();
        await runner.WhenIdle;
        Assert.Contains("Fehler: Testfehler", runner.State.LastMessage);
        Assert.Equal(0, input.ActiveSessions);
        Assert.DoesNotContain("inna-jiffy:begin", input.Calls);
        input.OnCall = null;
        runner.Enqueue(CheatCatalog.All[2], NoPauses, FakeGame.Target);
        await runner.WhenIdle;
        Assert.Null(logger.Results[^1].Error);
    }

    [Fact]
    public async Task TypingSettingsArePassedToTheSenderAsASnapshot()
    {
        var input = new FakeInput();
        await using var runner = new CheatRunner(input, new FakeGame(), new FakeLogger());
        var settings = NoPauses with { CharacterDelayMs = 25 };
        runner.Enqueue(CheatCatalog.All[0], settings, FakeGame.Target);
        await runner.WhenIdle;
        Assert.Same(settings, input.ReceivedSettings);
    }

    [Fact]
    public async Task BusyNotificationArrivesBeforeInputAndEndsAfterRestoration()
    {
        var input = new FakeInput();
        await using var runner = new CheatRunner(input, new FakeGame(), new FakeLogger());
        var notifications = new List<bool>();
        runner.StateChanged += (_, state) =>
        {
            notifications.Add(state.IsRunning);
            if (!state.IsRunning) Assert.Equal(0, input.ActiveSessions);
        };
        input.OnCall = (_, _) => { Assert.True(notifications[0]); return Task.CompletedTask; };
        runner.Enqueue(CheatCatalog.All[0], NoPauses, FakeGame.Target);
        await runner.WhenIdle;
        Assert.True(notifications[0]);
        Assert.False(notifications[^1]);
    }

    [Fact]
    public async Task DisposedRunnerRejectsNewWork()
    {
        var runner = new CheatRunner(new FakeInput(), new FakeGame(), new FakeLogger());
        await runner.DisposeAsync();
        Assert.Throws<ObjectDisposedException>(() => runner.Enqueue(CheatCatalog.All[0], NoPauses, FakeGame.Target));
    }

    [Fact]
    public async Task LosingFocusDuringTypingNeverSubmitsTheCheat()
    {
        var game = new FakeGame();
        var entered = new TaskCompletionSource(TaskCreationOptions.RunContinuationsAsynchronously);
        var release = new TaskCompletionSource(TaskCreationOptions.RunContinuationsAsynchronously);
        var input = new FakeInput { OnCall = async (call, token) =>
        {
            if (!call.EndsWith(":text", StringComparison.Ordinal)) return;
            entered.SetResult();
            await release.Task.WaitAsync(token);
            game.LoseFocus();
        } };
        var logger = new FakeLogger();
        await using var runner = new CheatRunner(input, game, logger);
        Assert.True(runner.Enqueue(CheatCatalog.All[0], NoPauses, FakeGame.Target));
        await entered.Task.WaitAsync(TimeSpan.FromSeconds(5));
        Assert.True(runner.Enqueue(CheatCatalog.All[1], NoPauses, FakeGame.Target));
        Assert.Equal(1, runner.State.PendingCount);
        release.SetResult();
        await runner.WhenIdle;
        Assert.Contains("smorgasbord:text", input.Calls);
        Assert.DoesNotContain("smorgasbord:submit", input.Calls);
        Assert.DoesNotContain("inna-jiffy:begin", input.Calls);
        Assert.Equal(0, input.ActiveSessions);
        Assert.All(logger.Results, result => Assert.NotNull(result.Error));
    }

    [Fact]
    public async Task OverlayNotificationOccursOnlyAfterSuccessfulInputAndRestoration()
    {
        var input = new FakeInput();
        await using var runner = new CheatRunner(input, new FakeGame(), new FakeLogger());
        var sent = new List<CheatDefinition>();
        runner.CheatSent += (_, cheat) =>
        {
            Assert.Equal(0, input.ActiveSessions);
            Assert.Equal(cheat.Id + ":restore", input.Calls[^1]);
            sent.Add(cheat);
        };
        runner.Enqueue(CheatCatalog.Get("zeleport"), NoPauses, FakeGame.Target);
        await runner.WhenIdle;
        Assert.Equal("zeleport", Assert.Single(sent).Id);
        input.OnCall = (_, _) => Task.FromException(new InvalidOperationException("Testfehler"));
        runner.Enqueue(CheatCatalog.All[0], NoPauses, FakeGame.Target);
        await runner.WhenIdle;
        Assert.Single(sent);
    }
}
