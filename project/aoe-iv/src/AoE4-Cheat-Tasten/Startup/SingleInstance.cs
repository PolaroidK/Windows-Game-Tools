namespace AoE4CheatTasten.Startup;

public sealed class SingleInstance : IDisposable
{
    private readonly Mutex _mutex;
    private readonly EventWaitHandle _activation;
    private readonly System.Windows.Forms.Timer _timer = new() { Interval = 150 };
    public bool IsPrimary { get; }
    public event EventHandler? Activated;

    public SingleInstance()
    {
        _mutex = new Mutex(true, @"Local\de.solvex.aoe4cheats", out var isPrimary);
        IsPrimary = isPrimary;
        _activation = new EventWaitHandle(false, EventResetMode.AutoReset, @"Local\de.solvex.aoe4cheats.show");
        _timer.Tick += (_, _) => { if (_activation.WaitOne(0)) Activated?.Invoke(this, EventArgs.Empty); };
    }

    public void NotifyPrimary() => _activation.Set();
    public void StartWatching() => _timer.Start();

    public void Dispose()
    {
        _timer.Dispose();
        _activation.Dispose();
        if (IsPrimary) _mutex.ReleaseMutex();
        _mutex.Dispose();
    }
}
