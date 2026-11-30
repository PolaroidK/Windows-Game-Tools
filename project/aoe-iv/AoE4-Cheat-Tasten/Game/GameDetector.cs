using System.ComponentModel;
using System.Diagnostics;
using System.Runtime.InteropServices;
using System.Security.Principal;
using AoE4CheatTasten.Core;
using AoE4CheatTasten.Input;

namespace AoE4CheatTasten.Game;

public sealed class GameDetector : IGameDetector
{
    private static readonly string[] ProcessNames = ["RelicCardinal", "RelicCardinal_ws"];
    private readonly IAppLogger _logger;
    private readonly System.Windows.Forms.Timer _timer = new() { Interval = 1000 };
    private readonly NativeMethods.WinEventProc _callback;
    private readonly bool _isAppElevated;
    private nint _hook;
    private bool _started;
    private GameSession? _cachedSession;

    public GameDetector(IAppLogger logger)
    {
        _logger = logger;
        using var identity = WindowsIdentity.GetCurrent();
        _isAppElevated = new WindowsPrincipal(identity).IsInRole(WindowsBuiltInRole.Administrator);
        State = new GameState(false, null, _isAppElevated);
        _callback = (_, _, _, _, _, _, _) => Refresh(false);
        _timer.Tick += (_, _) => Refresh(true);
    }

    public event EventHandler<GameState>? StateChanged;
    public GameState State { get; private set; }

    public void Start()
    {
        if (_started) return;
        _started = true;
        // Kein SKIPOWNPROCESS: Auch der Wechsel zurück zur eigenen Oberfläche zählt.
        _hook = NativeMethods.SetWinEventHook(3, 3, 0, _callback, 0, 0, 0);
        if (_hook == 0) _logger.Write("Fokus-Hook nicht verfügbar; die regelmäßige Fokusprüfung bleibt aktiv.", new Win32Exception(Marshal.GetLastWin32Error()));
        Refresh(true);
        _timer.Start();
    }

    public bool IsForeground(GameSession session)
    {
        if (NativeMethods.GetForegroundWindow() != session.WindowHandle) return false;
        NativeMethods.GetWindowThreadProcessId(session.WindowHandle, out var processId);
        return processId == session.ProcessId;
    }

    private void Refresh(bool pollRunning)
    {
        var foreground = FindForegroundGame(pollRunning);
        var running = foreground is not null || (pollRunning ? IsAnyGameRunning() : State.IsRunning);
        var warning = foreground is { IsElevated: true } && !_isAppElevated
            ? "UIPI: Das Spiel läuft als Administrator. Starte die App ebenfalls als Administrator."
            : foreground is { IsElevated: null } ? "Administratorrechte des Spiels konnten nicht geprüft werden." : null;
        if (_hook == 0 && _started) warning ??= "Fokusüberwachung eingeschränkt: Prüfung im Sekundentakt.";
        var next = new GameState(running, foreground, _isAppElevated, warning);
        if (next == State) return;
        State = next;
        StateChanged?.Invoke(this, next);
    }

    private GameSession? FindForegroundGame(bool refreshToken)
    {
        var window = NativeMethods.GetForegroundWindow();
        if (window == 0) return null;
        NativeMethods.GetWindowThreadProcessId(window, out var processId);
        if (!refreshToken && _cachedSession is { } cached && cached.WindowHandle == window && cached.ProcessId == processId)
            return cached;
        try
        {
            using var process = Process.GetProcessById((int)processId);
            if (!ProcessNames.Contains(process.ProcessName, StringComparer.OrdinalIgnoreCase)) return null;
            _cachedSession = new GameSession(window, (int)processId, process.ProcessName, IsElevated(processId));
            return _cachedSession;
        }
        catch (Exception exception) when (exception is ArgumentException or InvalidOperationException or Win32Exception) { return null; }
    }

    private static bool IsAnyGameRunning()
    {
        foreach (var name in ProcessNames)
        {
            var processes = Process.GetProcessesByName(name);
            try { if (processes.Length > 0) return true; }
            finally { foreach (var process in processes) process.Dispose(); }
        }
        return false;
    }

    private static bool? IsElevated(uint processId)
    {
        using var process = NativeMethods.OpenProcess(0x1000, false, processId);
        if (process.IsInvalid || !NativeMethods.OpenProcessToken(process, 0x0008, out var token)) return null;
        using (token)
            return NativeMethods.GetTokenInformation(token, 20, out var elevated, sizeof(int), out _) ? elevated != 0 : null;
    }

    public void Dispose()
    {
        _timer.Dispose();
        if (_hook != 0) NativeMethods.UnhookWinEvent(_hook);
        _hook = 0;
        GC.KeepAlive(_callback);
    }
}
