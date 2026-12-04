using System.ComponentModel;
using System.Runtime.InteropServices;

namespace AoE4CheatTasten.UI;

public class ThemedForm : Form
{
    private CaptionBar? _caption;
    [DefaultValue(true)]
    public bool Resizable { get; set; } = true;

    public ThemedForm()
    {
        FormBorderStyle = FormBorderStyle.None;
        DoubleBuffered = true;
    }

    internal void InitializeFrame()
    {
        if (_caption is not null) return;
        var content = new Panel { Dock = DockStyle.Fill, Margin = Padding.Empty };
        var children = Controls.Cast<Control>().ToArray();
        Controls.Clear();
        content.Controls.AddRange(children);
        _caption = new CaptionBar(this) { Dock = DockStyle.Fill, Margin = Padding.Empty };
        var frame = new TableLayoutPanel
        {
            Dock = DockStyle.Fill, ColumnCount = 1, RowCount = 2,
            Padding = new Padding(1), Margin = Padding.Empty
        };
        frame.RowStyles.Add(new RowStyle(SizeType.Absolute, 40));
        frame.RowStyles.Add(new RowStyle(SizeType.Percent, 100));
        frame.Controls.Add(_caption, 0, 0);
        frame.Controls.Add(content, 0, 1);
        frame.Paint += (_, args) =>
        {
            using var border = new Pen(AppTheme.Border);
            args.Graphics.DrawRectangle(border, 0, 0, frame.Width - 1, frame.Height - 1);
        };
        ClientSize = new Size(ClientSize.Width + 2, ClientSize.Height + 42);
        Controls.Add(frame);
        RouteFrameInput(frame);
    }

    protected override CreateParams CreateParams
    {
        get
        {
            var parameters = base.CreateParams;
            parameters.Style |= 0x80000; // WS_SYSMENU: Alt+Leertaste und Systembefehle erhalten.
            if (Resizable) parameters.Style |= 0x40000; // WS_THICKFRAME: Größenänderung und Andocken.
            if (MinimizeBox) parameters.Style |= 0x20000;
            if (MaximizeBox) parameters.Style |= 0x10000;
            return parameters;
        }
    }

    protected override void SetClientSizeCore(int width, int height)
    {
        base.SetClientSizeCore(width, height);
        if (!IsHandleCreated) return;
        // WinForms rechnet mit dem nativen Größenrahmen, den WM_NCCALCSIZE entfernt.
        // Beim expliziten Ändern der ClientSize muss die Außenfläche gleich groß sein.
        if (Size != new Size(width, height)) Size = new Size(width, height);
        UpdateBounds();
    }

    protected override void WndProc(ref Message message)
    {
        if (message.Msg == 0x00a3 && message.WParam == 2 && !MaximizeBox) // WM_NCLBUTTONDBLCLK / HTCAPTION
        {
            message.Result = 0; // Feste Dialoge dürfen durch Titelleisten-Doppelklick ihre Größe nicht ändern.
            return;
        }
        if (message.Msg == 0x0083) // WM_NCCALCSIZE: beide Aufrufformen ohne nativen Rahmen behandeln.
        {
            message.Result = 0;
            return;
        }
        if (message.Msg == 0x0085) // WM_NCPAINT: die eigene Titelleiste liegt vollständig im Clientbereich.
        {
            message.Result = 0;
            return;
        }
        if (message.Msg == 0x0086 && WindowState != FormWindowState.Minimized) // WM_NCACTIVATE
        {
            // Aktivierung weiterhin von Windows verarbeiten lassen, aber ohne natives Überzeichnen.
            message.LParam = -1;
            base.WndProc(ref message);
            _caption?.Invalidate(true);
            return;
        }
        base.WndProc(ref message);
        if (message.Msg == 0x0024 && Resizable) // WM_GETMINMAXINFO: Taskleiste beim Maximieren freihalten.
        {
            var info = Marshal.PtrToStructure<MinMaxInfo>(message.LParam);
            var screen = Screen.FromHandle(Handle);
            info.MaxPosition = new Point(screen.WorkingArea.Left - screen.Bounds.Left, screen.WorkingArea.Top - screen.Bounds.Top);
            info.MaxSize = new Point(screen.WorkingArea.Width, screen.WorkingArea.Height);
            Marshal.StructureToPtr(info, message.LParam, false);
        }
        if (message.Msg != 0x0084 || message.Result != 1) return; // WM_NCHITTEST / HTCLIENT
        message.Result = HitTestFrame(ScreenPoint(message.LParam));
    }

    private static Point ScreenPoint(nint packed) => new((short)(packed.ToInt64() & 0xffff), (short)((packed.ToInt64() >> 16) & 0xffff));

    private int HitTestFrame(Point screenPoint)
    {
        var point = PointToClient(screenPoint);
        var edge = Math.Max(5, (int)(6 * DeviceDpi / 96f));
        if (Resizable && WindowState == FormWindowState.Normal)
        {
            var left = point.X < edge;
            var right = point.X >= ClientSize.Width - edge;
            var top = point.Y < edge;
            var bottom = point.Y >= ClientSize.Height - edge;
            var hit = top ? left ? 13 : right ? 14 : 12
                : bottom ? left ? 16 : right ? 17 : 15
                : left ? 10 : right ? 11 : 0;
            if (hit != 0) return hit;
        }
        if (_caption is not null && _caption.RectangleToScreen(_caption.ClientRectangle).Contains(screenPoint)
            && !_caption.IsButtonAt(screenPoint))
            return 2; // HTCAPTION: Verschieben, Doppelklick und Systemmenü über Windows.
        return 1; // HTCLIENT
    }

    private void RouteFrameInput(Control control)
    {
        var router = new FrameInputRouter(this);
        control.HandleCreated += (_, _) => router.AssignHandle(control.Handle);
        if (control.IsHandleCreated) router.AssignHandle(control.Handle);
        control.ControlAdded += (_, args) => { if (args.Control is { } child) RouteFrameInput(child); };
        foreach (Control child in control.Controls) RouteFrameInput(child);
    }

    private sealed class FrameInputRouter(ThemedForm form) : NativeWindow
    {
        protected override void WndProc(ref Message message)
        {
            if (message.Msg == 0x0084 && form.HitTestFrame(ScreenPoint(message.LParam)) != 1)
            {
                // Alle untergeordneten HWNDs müssen die nativen Zieh- und Größenänderungs-
                // flächen durchlassen, auch über Dock-Panels, Tabellen und Fensterknöpfen.
                message.Result = -1; // HTTRANSPARENT
                return;
            }
            base.WndProc(ref message);
        }
    }

    protected override void OnResize(EventArgs args)
    {
        base.OnResize(args);
        _caption?.RefreshState();
    }

    [StructLayout(LayoutKind.Sequential)]
    private struct MinMaxInfo
    {
        public Point Reserved, MaxSize, MaxPosition, MinTrackSize, MaxTrackSize;
    }

    private sealed class CaptionBar : Control
    {
        private readonly ThemedForm _form;
        private readonly CaptionButton? _maximize;

        public CaptionBar(ThemedForm form)
        {
            _form = form;
            SetStyle(ControlStyles.UserPaint | ControlStyles.AllPaintingInWmPaint | ControlStyles.OptimizedDoubleBuffer, true);
            if (form.MinimizeBox) AddButton("Minimieren", CaptionAction.Minimize, () => form.WindowState = FormWindowState.Minimized);
            if (form.MaximizeBox)
                _maximize = AddButton("Maximieren", CaptionAction.Maximize, () => form.WindowState =
                    form.WindowState == FormWindowState.Maximized ? FormWindowState.Normal : FormWindowState.Maximized);
            // Button.Click läuft noch mit Maus-Capture. SC_CLOSE kann dabei wirkungslos
            // bleiben; Close löst zuverlässig FormClosing einschließlich Tray-Verhalten aus.
            AddButton("Schließen", CaptionAction.Close, form.Close);
            form.TextChanged += (_, _) => Invalidate();
        }

        private CaptionButton AddButton(string name, CaptionAction action, Action click)
        {
            var button = new CaptionButton(_form, action)
            {
                Name = "Caption" + action, AccessibleName = name, AccessibleRole = AccessibleRole.PushButton,
                Dock = DockStyle.Right, Width = 46, TabStop = true
            };
            button.Click += (_, _) => click();
            Controls.Add(button);
            return button;
        }

        public void RefreshState()
        {
            if (_maximize is null) return;
            _maximize.AccessibleName = _form.WindowState == FormWindowState.Maximized ? "Wiederherstellen" : "Maximieren";
            _maximize.Invalidate();
        }

        public bool IsButtonAt(Point screenPoint) => Controls.Cast<Control>()
            .Any(button => button.RectangleToScreen(button.ClientRectangle).Contains(screenPoint));

        protected override void OnPaint(PaintEventArgs args)
        {
            args.Graphics.Clear(AppTheme.Panel);
            var unit = Height / 40f;
            var iconSize = (int)(22 * unit);
            args.Graphics.DrawIcon(AppIcon.Instance, new Rectangle((int)(12 * unit), (Height - iconSize) / 2, iconSize, iconSize));
            var left = (int)(44 * unit);
            var available = Controls.Count > 0 ? Controls.Cast<Control>().Min(control => control.Left) : Width;
            TextRenderer.DrawText(args.Graphics, _form.Text, Font, new Rectangle(left, 0, Math.Max(0, available - left - 8), Height),
                AppTheme.Text, TextFormatFlags.Left | TextFormatFlags.VerticalCenter | TextFormatFlags.EndEllipsis | TextFormatFlags.NoPrefix);
        }
    }

    private enum CaptionAction { Minimize, Maximize, Close }

    private sealed class CaptionButton(ThemedForm form, CaptionAction action) : Button
    {
        private bool _hover;
        protected override void OnMouseEnter(EventArgs args) { base.OnMouseEnter(args); _hover = true; Invalidate(); }
        protected override void OnMouseLeave(EventArgs args) { base.OnMouseLeave(args); _hover = false; Invalidate(); }

        protected override void OnPaint(PaintEventArgs args)
        {
            args.Graphics.Clear(_hover ? action == CaptionAction.Close ? Color.FromArgb(153, 49, 49) : AppTheme.Border : AppTheme.Panel);
            var unit = Height / 40f;
            using var pen = new Pen(_hover ? AppTheme.Text : AppTheme.Accent, Math.Max(1, unit));
            var size = (int)(10 * unit);
            var x = (Width - size) / 2;
            var y = (Height - size) / 2;
            if (action == CaptionAction.Close)
            {
                args.Graphics.DrawLine(pen, x, y, x + size, y + size);
                args.Graphics.DrawLine(pen, x + size, y, x, y + size);
            }
            else if (action == CaptionAction.Minimize) args.Graphics.DrawLine(pen, x, y + size, x + size, y + size);
            else if (form.WindowState == FormWindowState.Maximized)
            {
                args.Graphics.DrawRectangle(pen, x + 3, y, size - 3, size - 3);
                using var fill = new SolidBrush(_hover ? AppTheme.Border : AppTheme.Panel);
                args.Graphics.FillRectangle(fill, x, y + 3, size - 3, size - 3);
                args.Graphics.DrawRectangle(pen, x, y + 3, size - 3, size - 3);
            }
            else args.Graphics.DrawRectangle(pen, x, y, size, size);
            if (Focused && ShowFocusCues)
                ControlPaint.DrawFocusRectangle(args.Graphics, Rectangle.Inflate(ClientRectangle, -5, -5), AppTheme.Text, AppTheme.Panel);
        }
    }

}
