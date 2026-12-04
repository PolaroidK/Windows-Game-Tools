using System.ComponentModel;
using System.Runtime.InteropServices;
using System.Text;
using AoE4CheatTasten.Core;
using AoE4CheatTasten.UI;

namespace AoE4CheatTasten.UiTests;

/// <summary>
/// Echte Mausnachrichten auf einem separaten, unsichtbaren Windows-Desktop: Dort bestimmt WindowFromPoint
/// den Fensterknopf, sodass X, Minimieren, Maximieren, Titelleisten-Doppelklick, Größenränder und native
/// Verschiebe- und Größenänderungsschleifen wie mit gedrückter Maustaste durchlaufen werden.
/// </summary>
[Trait(Kategorie.Name, Kategorie.Oberflaeche)]
public sealed class FensterknopfTests
{
    [Fact(DisplayName = "Fensterknöpfe, Titelleiste, Größenränder und modales Schließen auf separatem Desktop")]
    public void AufSeparatemDesktop()
    {
        using var folder = new Pruefordner();
        var name = "AoE4-Caption-Test-" + Guid.NewGuid().ToString("N");
        var desktop = CreateDesktop(name, 0, 0, 0, 0x01ff, 0);
        if (desktop == 0) throw new Win32Exception(Marshal.GetLastWin32Error());
        try
        {
            // Eigener Prüfprozess (Program.Main dieses Testprojekts), weil ein Thread mit eigenen Fenstern den Desktop nicht wechseln kann.
            var log = Path.Combine(folder.Path, "window-checks.log");
            var startup = new StartupInfo { Size = Marshal.SizeOf<StartupInfo>(), Desktop = name };
            var executable = Path.Combine(AppContext.BaseDirectory, "AoE4-Cheat-Tasten.UiTests.exe");
            var command = new StringBuilder($"\"{executable}\" --window-checks \"{log}\"");
            if (!CreateProcess(executable, command, 0, 0, false, 0x08000000, 0, null, ref startup, out var processInfo))
                throw new Win32Exception(Marshal.GetLastWin32Error());
            CloseHandle(processInfo.Thread);
            try
            {
                var wait = WaitForSingleObject(processInfo.Process, 20000);
                if (wait == 258)
                {
                    TerminateProcess(processInfo.Process, 1);
                    WaitForSingleObject(processInfo.Process, 5000);
                    throw new TimeoutException("Die isolierte Fensterprüfung hängt. Details: " + File.ReadAllText(log));
                }
                if (wait != 0 || !GetExitCodeProcess(processInfo.Process, out var exitCode))
                    throw new Win32Exception(Marshal.GetLastWin32Error());
                var result = File.ReadAllText(log);
                if (exitCode != 0) throw new InvalidOperationException("Fensterprüfung fehlgeschlagen: " + result);
            }
            finally { CloseHandle(processInfo.Process); }
        }
        finally { CloseDesktop(desktop); }
    }

    /// <summary>Läuft im eigenen Prüfprozess auf dem separaten Desktop.</summary>
    internal static void RunOnDesktop()
    {
        ValidateMainWindow();
        using var settings = new SettingsDialog(new AppSettings(), autostart: false);
        ValidateModalClose(settings);
        using var hotkey = new HotkeyDialog(CheatCatalog.All[0], HotkeyMap.CreateDefault().Get(CheatCatalog.All[0].Id), _ => null);
        ValidateModalClose(hotkey);
    }

    private static void ValidateMainWindow()
    {
        using var form = new MainForm();
        using var tray = new TrayController(form, showIcon: false);
        Show(form);
        ValidateWindowActions(form);
        Click(form, "CaptionClose");
        if (form.Visible || form.IsDisposed) throw new InvalidOperationException("Der Mausklick auf X verbirgt das Hauptfenster nicht im Tray.");
        Show(form);
        Click(form, "CaptionMinimize");
        if (form.Visible || form.IsDisposed) throw new InvalidOperationException("Der Mausklick auf Minimieren verbirgt das Hauptfenster nicht im Tray.");
        Show(form);
        Click(form, "CaptionMaximize");
        Click(form, "CaptionMinimize");
        if (form.Visible || form.IsDisposed) throw new InvalidOperationException("Minimieren aus dem maximierten Fenster verbirgt es nicht im Tray.");
        Show(form);
        if (form.WindowState != FormWindowState.Normal)
            throw new InvalidOperationException("Öffnen aus dem Tray stellt das normale Fenster nicht wieder her.");
        Click(form, "CaptionClose");
        if (form.Visible || form.IsDisposed) throw new InvalidOperationException("X funktioniert nach Wiederherstellen aus dem Tray nicht mehr.");
        Show(form);
        SendMessage(form.Handle, 0x0112, 0xf060, 0); // Systemmenü / SC_CLOSE ohne Maus-Capture.
        if (form.Visible || form.IsDisposed) throw new InvalidOperationException("Der native Schließbefehl erhält das Tray-Verhalten nicht.");
        tray.CloseApplication();
    }

    private static void ValidateWindowActions(MainForm form)
    {
        var normal = form.Bounds;
        for (var iteration = 0; iteration < 2; iteration++)
        {
            Click(form, "CaptionMaximize");
            if (form.WindowState != FormWindowState.Maximized || form.Bounds != Screen.FromHandle(form.Handle).WorkingArea
                || form.ClientSize != form.Size)
                throw new InvalidOperationException("Maximieren füllt die Arbeitsfläche nicht korrekt aus.");
            Click(form, "CaptionMaximize");
            if (form.WindowState != FormWindowState.Normal || form.Bounds != normal || form.ClientSize != form.Size)
                throw new InvalidOperationException("Wiederherstellen erhält die ursprüngliche Fenstergröße nicht.");
        }
        var captionPoint = form.PointToScreen(new Point(100, 20));
        var captionTarget = WindowFromPoint(captionPoint);
        if (captionTarget != form.Handle || SendMessage(captionTarget, 0x0084, 0, Pack(captionPoint)) != 2)
            throw new InvalidOperationException("Windows erreicht die native Ziehfläche nicht.");
        SendMessage(captionTarget, 0x00a3, 2, Pack(captionPoint)); // WM_NCLBUTTONDBLCLK / HTCAPTION
        if (form.WindowState != FormWindowState.Maximized)
            throw new InvalidOperationException("Doppelklick auf die Titelleiste maximiert nicht.");
        captionPoint = form.PointToScreen(new Point(100, 20));
        SendMessage(form.Handle, 0x00a3, 2, Pack(captionPoint));
        if (form.WindowState != FormWindowState.Normal || form.Bounds != normal)
            throw new InvalidOperationException("Doppelklick auf die Titelleiste stellt das Fenster nicht wieder her.");
        using var other = new Form { StartPosition = FormStartPosition.Manual, Location = new Point(20, 20), Size = new Size(50, 50), ShowInTaskbar = false };
        other.Show();
        for (var iteration = 0; iteration < 3; iteration++)
        {
            SetActiveWindow(other.Handle);
            SetActiveWindow(form.Handle);
        }
        other.Hide();
        FrameChecks.Validate(form);
        foreach (var (point, hit) in new[]
        {
            (new Point(3, 100), 10), (new Point(form.Width - 3, 100), 11),
            (new Point(100, 3), 12), (new Point(100, form.Height - 3), 15),
            (new Point(3, 3), 13), (new Point(form.Width - 3, 3), 14),
            (new Point(3, form.Height - 3), 16), (new Point(form.Width - 3, form.Height - 3), 17)
        })
        {
            var screen = form.PointToScreen(point);
            var target = WindowFromPoint(screen);
            if (target != form.Handle || SendMessage(target, 0x0084, 0, Pack(screen)) != hit)
                throw new InvalidOperationException($"Der native Größenänderungsrand bei {point} wird von {Control.FromHandle(target)?.GetType().Name} abgefangen.");
        }
        ValidateNativeSizing(form, resize: false);
        var area = Screen.FromHandle(form.Handle).WorkingArea;
        form.Bounds = new Rectangle(area.Left + 8, area.Top + 8,
            Math.Max(form.MinimumSize.Width, Math.Min(1000, area.Width - 80)),
            Math.Max(form.MinimumSize.Height, Math.Min(750, area.Height - 80)));
        if (!area.Contains(form.Bounds))
            throw new InvalidOperationException("Der Prüfdesktop bietet nicht genug Platz für ein normales Fenster mit Größenänderungsrändern.");
        ValidateNativeSizing(form, resize: true);
    }

    private static void ValidateNativeSizing(Form form, bool resize)
    {
        var before = form.Bounds;
        var entered = false;
        EventHandler begin = (_, _) =>
        {
            entered = true;
        };
        form.ResizeBegin += begin;
        var mouse = resize ? new Point(before.Right + 24, before.Bottom + 24)
            : new Point(before.Left + before.Width / 2 + 24, before.Top + before.Height / 2 + 24);
        // PostMessage trägt sonst die echte Desktop-Mausposition in MSG.pt ein.
        // Nur die eigene Prüfqueue erhält reproduzierbare synthetische Koordinaten.
        HookCallback callback = (code, parameter, data) =>
        {
            if (code >= 0)
            {
                var message = Marshal.PtrToStructure<QueuedMessage>(data);
                if (message.Window == form.Handle && message.Message is 0x0200 or 0x0202)
                {
                    message.Position = mouse;
                    Marshal.StructureToPtr(message, data, false);
                }
            }
            return CallNextHookEx(0, code, parameter, data);
        };
        var hook = SetWindowsHookEx(3, callback, 0, GetCurrentThreadId()); // WH_GETMESSAGE, nur eigener Prüfthread.
        if (hook == 0) throw new Win32Exception(Marshal.GetLastWin32Error());
        var packed = Pack(form.PointToClient(mouse));
        PostMessage(form.Handle, 0x0100, 0x27, 0); // Native Tastaturaktion beginnen.
        PostMessage(form.Handle, 0x0200, 1, packed); // WM_MOUSEMOVE
        PostMessage(form.Handle, 0x0202, 0, packed); // WM_LBUTTONUP
        var handle = form.Handle;
        using var escape = new System.Threading.Timer(_ => PostMessage(handle, 0x0100, 0x1b, 0), null,
            TimeSpan.FromSeconds(3), Timeout.InfiniteTimeSpan);
        try
        {
            if (resize) SendMessage(form.Handle, 0x0112, 0xf008, 0); // SC_SIZE unten rechts.
            else SendMessage(form.Handle, 0x0112, 0xf010, 0); // SC_MOVE über den nativen Tastaturmodus.
        }
        finally
        {
            UnhookWindowsHookEx(hook);
            GC.KeepAlive(callback);
            form.ResizeBegin -= begin;
        }
        var correct = resize
            ? form.Size != before.Size && form.Location == before.Location && form.ClientSize == form.Size
            : form.Location != before.Location && form.Size == before.Size;
        if (!entered || !correct)
            throw new InvalidOperationException($"Die native Fensterschleife (Größenänderung: {resize}) verarbeitet die Eingabe nicht korrekt ({before} → {form.Bounds}).");
    }

    private static void ValidateModalClose(Form dialog)
    {
        using var owner = new Form { StartPosition = FormStartPosition.Manual, Location = new Point(20, 20), Size = new Size(50, 50), ShowInTaskbar = false };
        owner.Show();
        dialog.StartPosition = FormStartPosition.Manual;
        dialog.Location = new Point(100, 100);
        dialog.ActiveControl = Fenster.Descendants(dialog).OfType<Button>().Single(button => button.Name == "CaptionClose");
        dialog.Shown += (_, _) => dialog.BeginInvoke(() =>
        {
            var caption = dialog.PointToScreen(new Point(100, 20));
            if (WindowFromPoint(caption) != dialog.Handle)
                throw new InvalidOperationException("Die Dialog-Titelleiste erreicht das Fenster nicht.");
            SendMessage(dialog.Handle, 0x00a3, 2, Pack(caption));
            if (dialog.WindowState != FormWindowState.Normal)
                throw new InvalidOperationException("Ein fester Dialog darf per Doppelklick nicht maximiert werden.");
            ValidateNativeSizing(dialog, resize: false);
            Click(dialog, "CaptionClose");
        });
        if (dialog.ShowDialog(owner) != DialogResult.Cancel || dialog.Visible)
            throw new InvalidOperationException($"Der Mausklick auf X bricht {dialog.GetType().Name} nicht ab.");
    }

    private static void Show(Form form)
    {
        form.StartPosition = FormStartPosition.Manual;
        form.ShowInTaskbar = false;
        form.Show();
        form.WindowState = FormWindowState.Normal;
        var area = Screen.FromHandle(form.Handle).WorkingArea;
        form.Location = new Point(area.Left + 8, area.Top + 8);
        Application.DoEvents();
        form.PerformLayout();
        form.Update();
    }

    private static void Click(Form form, string name)
    {
        var button = Fenster.Descendants(form).OfType<Button>().Single(control => control.Name == name);
        var point = new Point(button.Width / 2, button.Height / 2);
        var screen = button.PointToScreen(point);
        var target = WindowFromPoint(screen);
        if (target != button.Handle)
            throw new InvalidOperationException($"Windows trifft bei {name} {Control.FromHandle(target)?.GetType().Name ?? target.ToString()} statt des Fensterknopfs (Fenster {form.Bounds}, Knopf {button.Bounds}, Punkt {screen}, Zustand {form.WindowState}, sichtbar {form.Visible}).");
        var packed = Pack(point);
        var down = 0;
        var up = 0;
        var clicked = 0;
        button.MouseDown += (_, _) => down++;
        button.MouseUp += (_, _) => up++;
        button.Click += (_, _) => clicked++;
        SendMessage(target, 0x0201, 1, packed); // WM_LBUTTONDOWN
        SendMessage(target, 0x0202, 0, packed); // WM_LBUTTONUP: vollständige Button-Klickprüfung.
        Application.DoEvents();
        if (down != 1 || up != 1 || clicked != 1)
            throw new InvalidOperationException($"Unvollständiger Mausklick auf {name}: MouseDown={down}, MouseUp={up}, Click={clicked}.");
    }

    private static nint Pack(Point point) => (nint)((point.X & 0xffff) | ((point.Y & 0xffff) << 16));

    private delegate nint HookCallback(int code, nint parameter, nint data);
    [StructLayout(LayoutKind.Sequential)]
    private struct QueuedMessage
    {
        public nint Window;
        public uint Message;
        public nuint Parameter;
        public nint Data;
        public uint Time;
        public Point Position;
        public uint Private;
    }

    [DllImport("user32.dll", SetLastError = true)]
    private static extern nint SetWindowsHookEx(int kind, HookCallback callback, nint module, uint thread);
    [DllImport("user32.dll")]
    [return: MarshalAs(UnmanagedType.Bool)]
    private static extern bool UnhookWindowsHookEx(nint hook);
    [DllImport("user32.dll")]
    private static extern nint CallNextHookEx(nint hook, int code, nint parameter, nint data);
    [DllImport("kernel32.dll")]
    private static extern uint GetCurrentThreadId();

    [DllImport("user32.dll", CharSet = CharSet.Unicode, SetLastError = true)]
    private static extern nint CreateDesktop(string name, nint device, nint mode, uint flags, uint access, nint security);
    [StructLayout(LayoutKind.Sequential, CharSet = CharSet.Unicode)]
    private struct StartupInfo
    {
        public int Size;
        public string? Reserved, Desktop, Title;
        public int X, Y, Width, Height, Columns, Rows, Fill, Flags;
        public short ShowWindow, ReservedSize;
        public nint ReservedData, Input, Output, Error;
    }
    [StructLayout(LayoutKind.Sequential)]
    private struct ProcessInfo
    {
        public nint Process, Thread;
        public int ProcessId, ThreadId;
    }
    [DllImport("kernel32.dll", CharSet = CharSet.Unicode, SetLastError = true)]
    [return: MarshalAs(UnmanagedType.Bool)]
    private static extern bool CreateProcess(string application, StringBuilder command, nint processSecurity, nint threadSecurity,
        [MarshalAs(UnmanagedType.Bool)] bool inherit, uint flags, nint environment, string? directory, ref StartupInfo startup, out ProcessInfo process);
    [DllImport("kernel32.dll")]
    [return: MarshalAs(UnmanagedType.Bool)]
    private static extern bool CloseHandle(nint handle);
    [DllImport("kernel32.dll", SetLastError = true)]
    private static extern uint WaitForSingleObject(nint handle, uint milliseconds);
    [DllImport("kernel32.dll", SetLastError = true)]
    [return: MarshalAs(UnmanagedType.Bool)]
    private static extern bool GetExitCodeProcess(nint handle, out uint code);
    [DllImport("kernel32.dll")]
    [return: MarshalAs(UnmanagedType.Bool)]
    private static extern bool TerminateProcess(nint handle, uint code);
    [DllImport("user32.dll")]
    [return: MarshalAs(UnmanagedType.Bool)]
    private static extern bool CloseDesktop(nint desktop);
    [DllImport("user32.dll")]
    private static extern nint WindowFromPoint(Point point);
    [DllImport("user32.dll")]
    private static extern nint SetActiveWindow(nint window);
    [DllImport("user32.dll")]
    [return: MarshalAs(UnmanagedType.Bool)]
    private static extern bool PostMessage(nint window, uint message, nint wParam, nint lParam);
    [DllImport("user32.dll")]
    private static extern nint SendMessage(nint window, uint message, nint wParam, nint lParam);
}
