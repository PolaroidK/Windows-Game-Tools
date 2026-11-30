using System.ComponentModel;
using System.Runtime.InteropServices;
using AoE4CheatTasten.Core;
using AoE4CheatTasten.Game;
using AoE4CheatTasten.Input;

namespace AoE4CheatTasten.UI;

public sealed class OverlayForm : Form
{
    private readonly OverlayRenderer _renderer;
    private OverlayLayout? _layout;
    private OverlaySettings? _settings;
    private HotkeyMap? _map;
    private bool _secondary;
    private uint _dpi;
    private Size _available;
    private string? _highlight;
    private string? _monitorName;

    public OverlayForm(OverlayRenderer renderer)
    {
        _renderer = renderer;
        Text = "AoE4-Cheats – Overlay";
        Icon = AppIcon.Instance;
        AutoScaleMode = AutoScaleMode.None;
        FormBorderStyle = FormBorderStyle.None;
        StartPosition = FormStartPosition.Manual;
        ShowInTaskbar = false;
        TopMost = true;
        BackColor = AppTheme.Background;
        DoubleBuffered = true;
        SetStyle(ControlStyles.Selectable, false);
    }

    protected override bool ShowWithoutActivation => true;
    protected override CreateParams CreateParams
    {
        get
        {
            var parameters = base.CreateParams;
            parameters.ExStyle |= NativeMethods.WsExLayered | NativeMethods.WsExTransparent
                | NativeMethods.WsExToolWindow | NativeMethods.WsExNoActivate;
            return parameters;
        }
    }

    public void UpdateOverlay(GameSession target, OverlaySettings settings, HotkeyMap map, OverlayDisplay display)
    {
        if (!display.IsVisible || NativeMethods.GetForegroundWindow() != target.WindowHandle
            || !NativeMethods.GetClientRect(target.WindowHandle, out var client))
        { Hide(); return; }
        var origin = new NativeMethods.Point();
        if (!NativeMethods.ClientToScreen(target.WindowHandle, ref origin)) { Hide(); return; }
        var monitor = Screen.FromHandle(target.WindowHandle);
        var area = Rectangle.Intersect(new Rectangle(origin.X, origin.Y, client.Right - client.Left, client.Bottom - client.Top), monitor.WorkingArea);
        if (area.Width < 100 || area.Height < 100) { Hide(); return; }

        // Erst auf den Zielmonitor verschieben, dann die DPI des eigenen PMv2-Fensters lesen.
        // So sind auch Spiele mit anderer DPI-Awareness und negative Monitorkoordinaten abgedeckt.
        if (_monitorName != monitor.DeviceName)
        {
            MoveWithoutActivation(new Rectangle(area.Location, Size), NativeMethods.SwpNoSize);
            _monitorName = monitor.DeviceName;
        }
        var dpi = NativeMethods.GetDpiForWindow(Handle);
        if (dpi == 0) dpi = 96;
        var margin = Math.Min((int)(20 * dpi / 96), Math.Min(area.Width, area.Height) / 8);
        var available = new Size(area.Width - margin * 2, area.Height - margin * 2);
        var dirty = _layout is null || _settings != settings || !ReferenceEquals(_map, map)
            || _secondary != display.SecondaryGroup || _dpi != dpi || _available != available;
        if (dirty)
        {
            _layout = _renderer.CreateLayout(settings, map, display.SecondaryGroup, dpi, available);
            _settings = settings;
            _map = map;
            _secondary = display.SecondaryGroup;
            _dpi = dpi;
            _available = available;
            Opacity = settings.OpacityPercent / 100d;
        }
        var size = _layout!.Size;
        var right = settings.Position is OverlayCorner.TopRight or OverlayCorner.BottomRight;
        var bottom = settings.Position is OverlayCorner.BottomLeft or OverlayCorner.BottomRight;
        var bounds = new Rectangle(right ? area.Right - margin - size.Width : area.Left + margin,
            bottom ? area.Bottom - margin - size.Height : area.Top + margin, size.Width, size.Height);
        if (Bounds != bounds) MoveWithoutActivation(bounds);
        if (_highlight != display.HighlightedCheatId || dirty)
        {
            _highlight = display.HighlightedCheatId;
            Invalidate();
        }
        // ShowWithoutActivation und WS_EX_NOACTIVATE verhindern jeden Fokuswechsel.
        if (!Visible) Show();
    }

    private void MoveWithoutActivation(Rectangle bounds, uint extraFlags = 0)
    {
        if (!NativeMethods.SetWindowPos(Handle, new nint(-1), bounds.X, bounds.Y, bounds.Width, bounds.Height,
            NativeMethods.SwpNoActivate | NativeMethods.SwpNoOwnerZOrder | extraFlags))
            throw new Win32Exception(Marshal.GetLastWin32Error(), "Overlay konnte nicht positioniert werden.");
    }

    protected override void OnPaint(PaintEventArgs eventArgs)
    {
        if (_layout is not null) _renderer.Paint(eventArgs.Graphics, _layout, _highlight);
    }

    protected override void OnDpiChanged(DpiChangedEventArgs eventArgs)
    {
        base.OnDpiChanged(eventArgs);
        _layout = null;
    }

    protected override void WndProc(ref Message message)
    {
        if (message.Msg == 0x0021) { message.Result = 3; return; } // MA_NOACTIVATE
        if (message.Msg == 0x0084) { message.Result = -1; return; } // HTTRANSPARENT
        base.WndProc(ref message);
    }
}
