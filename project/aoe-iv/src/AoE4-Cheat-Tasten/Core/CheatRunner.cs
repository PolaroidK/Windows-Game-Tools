using System.Diagnostics;
using AoE4CheatTasten.Game;
using AoE4CheatTasten.Input;

namespace AoE4CheatTasten.Core;

public sealed record RunnerState(bool IsRunning, int PendingCount, string? LastMessage);

// Auf einem SynchronizationContext verwenden: im Desktop-Programm ist das der STA-UI-Thread.
// Die asynchrone Pumpe wartet ohne Blockieren und bleibt auf diesem Kontext.
public sealed class CheatRunner(IInputSender input, IGameDetector game, IAppLogger logger) : IAsyncDisposable
{
    private readonly Queue<WorkItem> _queue = new();
    private CancellationTokenSource? _activeCancellation;
    private Task _pump = Task.CompletedTask;
    private bool _running;
    private bool _disposed;
    private string? _lastMessage;

    public event EventHandler<RunnerState>? StateChanged;
    public event EventHandler<CheatDefinition>? CheatSent;
    public RunnerState State => new(_running, _queue.Count, _lastMessage);
    public Task WhenIdle => _pump;

    public bool Enqueue(CheatDefinition cheat, AppSettings settings, GameSession target)
    {
        ObjectDisposedException.ThrowIf(_disposed, this);
        settings.Validate();
        if (!game.IsForeground(target)) return false;
        _queue.Enqueue(new WorkItem(cheat, settings, target));
        if (!_running)
        {
            _running = true;
            Publish(); // Reservierungen vor dem ersten synthetischen Tastendruck lösen.
            _pump = PumpAsync();
        }
        else Publish();
        return true;
    }

    public void CancelPending(string reason)
    {
        while (_queue.TryDequeue(out var pending)) logger.CheatCompleted(pending.Cheat, TimeSpan.Zero, reason);
        _activeCancellation?.Cancel();
        _lastMessage = reason;
        Publish();
    }

    private async Task PumpAsync()
    {
        // Auch bei synchronen Test-Sendern ist WhenIdle bereits gesetzt, bevor Arbeit beginnt.
        await Task.Yield();
        try
        {
            while (_queue.TryDequeue(out var item))
            {
                using var cancellation = new CancellationTokenSource();
                _activeCancellation = cancellation;
                var watch = Stopwatch.StartNew();
                string? error = null;
                try
                {
                    EnsureForeground(item.Target, cancellation.Token);
                    await using (var session = await input.BeginAsync(item.Cheat, item.Settings, item.Target, cancellation.Token))
                    {
                        EnsureForeground(item.Target, cancellation.Token);
                        await session.OpenChatAsync(cancellation.Token);
                        await PauseAsync(item.Settings.ChatOpenDelayMs, item.Target, cancellation.Token);
                        await session.TypeTextAsync(cancellation.Token);
                        EnsureForeground(item.Target, cancellation.Token);
                        await session.SubmitAsync(cancellation.Token);
                        await PauseAsync(item.Settings.AfterSubmitDelayMs, item.Target, cancellation.Token);
                    }
                    _lastMessage = $"Gesendet: {item.Cheat.Text} ({watch.Elapsed.TotalMilliseconds:F0} ms)";
                    CheatSent?.Invoke(this, item.Cheat);
                }
                catch (OperationCanceledException)
                {
                    error = "Abgebrochen: Das Spiel ist nicht mehr im Vordergrund oder die App wird beendet.";
                    _lastMessage = error;
                    while (_queue.TryDequeue(out var pending)) logger.CheatCompleted(pending.Cheat, TimeSpan.Zero, error);
                }
                catch (Exception exception)
                {
                    error = exception.Message;
                    _lastMessage = $"Fehler: {error}";
                    logger.Write("Eingabe fehlgeschlagen.", exception);
                    // Nach einem unvollständigen Chat-Ablauf ist dessen Zustand unbekannt.
                    while (_queue.TryDequeue(out var pending))
                        logger.CheatCompleted(pending.Cheat, TimeSpan.Zero, "Nach Eingabefehler verworfen.");
                }
                finally
                {
                    _activeCancellation = null;
                    logger.CheatCompleted(item.Cheat, watch.Elapsed, error);
                    Publish();
                }
            }
        }
        finally { _running = false; Publish(); }
    }

    private async Task PauseAsync(int milliseconds, GameSession target, CancellationToken cancellationToken)
    {
        if (milliseconds > 0) await Task.Delay(milliseconds, cancellationToken);
        EnsureForeground(target, cancellationToken);
    }

    private void EnsureForeground(GameSession target, CancellationToken cancellationToken)
    {
        cancellationToken.ThrowIfCancellationRequested();
        if (!game.IsForeground(target)) throw new OperationCanceledException("Fokus verloren.");
    }

    private void Publish() => StateChanged?.Invoke(this, State);

    public async ValueTask DisposeAsync()
    {
        if (_disposed) return;
        _disposed = true;
        CancelPending("App wird beendet.");
        await _pump;
    }

    private sealed record WorkItem(CheatDefinition Cheat, AppSettings Settings, GameSession Target);
}
