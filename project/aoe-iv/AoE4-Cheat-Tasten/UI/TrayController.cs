namespace AoE4CheatTasten.UI;

public sealed class TrayController : IDisposable
{
    private readonly Form _form;
    private readonly NotifyIcon _icon;
    private readonly ContextMenuStrip _menu = new();
    private bool _allowClose, _hintShown;

    public TrayController(Form form, bool showIcon = true)
    {
        _form = form;
        _menu.Items.Add("Öffnen", null, (_, _) => ShowWindow());
        _menu.Items.Add("Einstellungen", null, (_, _) => { ShowWindow(); SettingsRequested?.Invoke(this, EventArgs.Empty); });
        _menu.Items.Add(new ToolStripSeparator());
        _menu.Items.Add("Beenden", null, (_, _) => ExitRequested?.Invoke(this, EventArgs.Empty));
        AppTheme.Apply(_menu);
        _icon = new NotifyIcon { Icon = AppIcon.Instance, Text = "AoE4-Cheats", ContextMenuStrip = _menu, Visible = showIcon };
        _icon.DoubleClick += (_, _) => ShowWindow();
        _form.FormClosing += OnFormClosing;
        _form.Resize += OnResize;
    }

    public event EventHandler? ExitRequested;
    public event EventHandler? SettingsRequested;

    public void ShowWindow()
    {
        _form.Show();
        _form.WindowState = FormWindowState.Normal;
        _form.Activate();
    }

    public void SetStatus(string text) => _icon.Text = text.Length <= 63 ? text : text[..63];

    public void CloseApplication()
    {
        _allowClose = true;
        _icon.Visible = false;
        _form.Close();
    }

    private void OnResize(object? sender, EventArgs eventArgs)
    {
        if (_form.WindowState == FormWindowState.Minimized) _form.Hide();
    }

    private void OnFormClosing(object? sender, FormClosingEventArgs eventArgs)
    {
        if (_allowClose || eventArgs.CloseReason != CloseReason.UserClosing) return;
        eventArgs.Cancel = true;
        _form.Hide();
        if (_hintShown) return;
        _hintShown = true;
        _icon.ShowBalloonTip(2500, "AoE4-Cheats läuft weiter", "Über das Symbol im Infobereich öffnen oder beenden.", ToolTipIcon.Info);
    }

    public void Dispose()
    {
        _form.FormClosing -= OnFormClosing;
        _form.Resize -= OnResize;
        _icon.Visible = false;
        _icon.Dispose();
        _menu.Dispose();
    }
}
