using AoE4CheatTasten.Core;

namespace AoE4CheatTasten.UI;

public sealed record MainViewState(string GameText, int HotkeyCount, int PendingCount, string Detail, bool HasError, bool IsActive);

public sealed class MainForm : ThemedForm
{
    private readonly DataGridView _table = new();
    private readonly ToolStripStatusLabel _game = new() { Padding = new Padding(8, 0, 16, 0) };
    private readonly ToolStripStatusLabel _hotkeys = new() { Padding = new Padding(0, 0, 16, 0) };
    private readonly ToolStripStatusLabel _queue = new();
    private readonly Label _activity = new() { Dock = DockStyle.Fill, AutoEllipsis = true, ForeColor = Color.DimGray };
    private readonly Label _usage = new() { Dock = DockStyle.Fill, ForeColor = Color.DimGray, AutoEllipsis = true };

    public MainForm()
    {
        Text = "AoE4-Cheats";
        Font = new Font("Segoe UI", 10);
        AutoScaleMode = AutoScaleMode.Dpi;
        StartPosition = FormStartPosition.CenterScreen;
        ClientSize = new Size(1120, 970);
        MinimumSize = new Size(920, 680);
        Icon = AppIcon.Instance;

        var layout = new TableLayoutPanel { Dock = DockStyle.Fill, ColumnCount = 1, RowCount = 4, Padding = new Padding(28, 24, 28, 16) };
        layout.RowStyles.Add(new RowStyle(SizeType.Absolute, 120));
        layout.RowStyles.Add(new RowStyle(SizeType.Percent, 100));
        layout.RowStyles.Add(new RowStyle(SizeType.Absolute, 48));
        layout.RowStyles.Add(new RowStyle(SizeType.Absolute, 36));
        var header = new TableLayoutPanel { Dock = DockStyle.Fill, ColumnCount = 3, RowCount = 3, Margin = Padding.Empty };
        header.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 100));
        header.ColumnStyles.Add(new ColumnStyle(SizeType.Absolute, 146));
        header.ColumnStyles.Add(new ColumnStyle(SizeType.Absolute, 132));
        header.RowStyles.Add(new RowStyle(SizeType.Absolute, 22));
        header.RowStyles.Add(new RowStyle(SizeType.Absolute, 50));
        header.RowStyles.Add(new RowStyle(SizeType.Absolute, 40));
        header.Controls.Add(new Label { Text = "AGE OF EMPIRES IV  /  TASTENHELFER", Font = new Font(Font.FontFamily, 9, FontStyle.Bold), ForeColor = Color.DimGray, AutoSize = true }, 0, 0);
        header.Controls.Add(new Label { Text = "Deine Cheat-Tasten", Font = new Font("Segoe UI", 25, FontStyle.Bold), AutoSize = true, Margin = Padding.Empty }, 0, 1);
        header.Controls.Add(_usage, 0, 2);
        header.SetColumnSpan(_usage, 3);
        var options = new Button { Text = "Einstellungen", Dock = DockStyle.Fill, Margin = new Padding(8, 4, 0, 8) };
        options.Click += (_, _) => SettingsRequested?.Invoke(this, EventArgs.Empty);
        var hide = new Button { Text = "In den Tray", Dock = DockStyle.Fill, Margin = new Padding(12, 4, 0, 8) };
        hide.Click += (_, _) => Hide();
        header.Controls.Add(options, 1, 1);
        header.Controls.Add(hide, 2, 1);
        layout.Controls.Add(header, 0, 0);

        _table.Dock = DockStyle.Fill;
        _table.Margin = Padding.Empty;
        _table.BorderStyle = BorderStyle.None;
        _table.CellBorderStyle = DataGridViewCellBorderStyle.SingleHorizontal;
        _table.ColumnHeadersBorderStyle = DataGridViewHeaderBorderStyle.None;
        _table.AllowUserToAddRows = _table.AllowUserToDeleteRows = _table.AllowUserToResizeRows = false;
        _table.RowHeadersVisible = false;
        _table.ReadOnly = true;
        _table.MultiSelect = false;
        _table.SelectionMode = DataGridViewSelectionMode.FullRowSelect;
        _table.AutoSizeColumnsMode = DataGridViewAutoSizeColumnsMode.Fill;
        _table.ColumnHeadersHeight = 42;
        _table.ColumnHeadersHeightSizeMode = DataGridViewColumnHeadersHeightSizeMode.DisableResizing;
        _table.EnableHeadersVisualStyles = false;
        _table.ColumnHeadersDefaultCellStyle = new DataGridViewCellStyle { Font = new Font(Font.FontFamily, 9, FontStyle.Bold), Padding = new Padding(14, 0, 0, 0) };
        _table.DefaultCellStyle = new DataGridViewCellStyle { Padding = new Padding(14, 0, 0, 0) };
        _table.RowTemplate.Height = 38;
        _table.Columns.Add(new DataGridViewButtonColumn { Name = "Shortcut", HeaderText = "TASTENKÜRZEL  ·  ANPASSEN", FillWeight = 28, MinimumWidth = 240, FlatStyle = FlatStyle.Flat, SortMode = DataGridViewColumnSortMode.NotSortable });
        _table.Columns.Add(new DataGridViewTextBoxColumn { Name = "Effect", HeaderText = "WIRKUNG IM SPIEL", FillWeight = 46, MinimumWidth = 320, SortMode = DataGridViewColumnSortMode.NotSortable });
        _table.Columns.Add(new DataGridViewTextBoxColumn { Name = "Cheat", HeaderText = "CHATBEFEHL", FillWeight = 26, MinimumWidth = 200, SortMode = DataGridViewColumnSortMode.NotSortable });
        _table.CellPainting += PaintShortcut;
        _table.CellContentClick += (_, eventArgs) =>
        {
            if (eventArgs.RowIndex >= 0 && eventArgs.ColumnIndex == 0 && _table.Rows[eventArgs.RowIndex].Tag is CheatDefinition cheat)
                EditHotkeyRequested?.Invoke(this, cheat);
        };
        _table.CellMouseEnter += (_, eventArgs) => _table.Cursor = eventArgs.RowIndex >= 0 && eventArgs.ColumnIndex == 0 ? Cursors.Hand : Cursors.Default;
        layout.Controls.Add(_table, 0, 1);
        layout.Controls.Add(new Label
        {
            Text = "Tastenkürzel anklicken zum Ändern. Die zweite Gruppe verwendet zusätzlich Shift.\nIm Spiel müssen Cheats für die Partie aktiviert sein. Hotkeys gelten nur im Spielfenster.",
            Dock = DockStyle.Fill, ForeColor = Color.DimGray, Padding = new Padding(0, 8, 0, 0), AutoEllipsis = true,
            Font = new Font(Font.FontFamily, 9)
        }, 0, 2);
        var footer = new TableLayoutPanel { Dock = DockStyle.Fill, ColumnCount = 2, Margin = Padding.Empty };
        footer.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 100));
        footer.ColumnStyles.Add(new ColumnStyle(SizeType.Absolute, 100));
        _activity.Padding = new Padding(0, 8, 0, 0);
        footer.Controls.Add(_activity, 0, 0);
        var exit = new Button { Text = "Beenden", Dock = DockStyle.Fill, Margin = new Padding(8, 2, 0, 0) };
        exit.Click += (_, _) => ExitRequested?.Invoke(this, EventArgs.Empty);
        footer.Controls.Add(exit, 1, 0);
        layout.Controls.Add(footer, 0, 3);
        var status = new StatusStrip { SizingGrip = false, ShowItemToolTips = true };
        status.Items.AddRange([_game, _hotkeys, _queue]);
        Controls.Add(layout);
        Controls.Add(status);
        AppTheme.Apply(this);
        _table.Columns["Shortcut"]!.DefaultCellStyle.Font = new Font(Font.FontFamily, 10, FontStyle.Bold);
        _table.Columns["Cheat"]!.DefaultCellStyle.Font = new Font("Consolas", 10);
        _table.Columns["Cheat"]!.DefaultCellStyle.ForeColor = AppTheme.Muted;
    }

    protected override void OnLoad(EventArgs eventArgs)
    {
        base.OnLoad(eventArgs);
        var area = Screen.FromControl(this).WorkingArea;
        Size = new Size(Math.Min(Width, area.Width - 32), Math.Min(Height, area.Height - 32));
        if (StartPosition == FormStartPosition.CenterScreen) CenterToScreen();
    }

    protected override void OnShown(EventArgs eventArgs)
    {
        base.OnShown(eventArgs);
        _table.CurrentCell = null;
        _table.ClearSelection();
    }

    private void PaintShortcut(object? sender, DataGridViewCellPaintingEventArgs eventArgs)
    {
        if (eventArgs.RowIndex < 0 || eventArgs.ColumnIndex != 0 || eventArgs.Graphics is not { } graphics) return;
        eventArgs.PaintBackground(eventArgs.ClipBounds, true);
        var scale = DeviceDpi / 96f;
        var bounds = eventArgs.CellBounds;
        var shortcut = eventArgs.FormattedValue?.ToString() ?? "";
        var inset = (int)(10 * scale);
        var keyBounds = new Rectangle(bounds.X + inset, bounds.Y + (int)(5 * scale), bounds.Width - inset * 2, bounds.Height - (int)(10 * scale));
        SurfaceDrawing.RoundedBox(graphics, keyBounds, 5 * scale, AppTheme.KeyBackground, AppTheme.KeyBorder);
        TextRenderer.DrawText(graphics, shortcut, eventArgs.CellStyle!.Font, keyBounds, AppTheme.Accent,
            TextFormatFlags.HorizontalCenter | TextFormatFlags.VerticalCenter | TextFormatFlags.NoPrefix);
        if ((eventArgs.State & DataGridViewElementStates.Selected) != 0 && _table.Focused)
            ControlPaint.DrawFocusRectangle(graphics, Rectangle.Inflate(keyBounds, -2, -2), AppTheme.Accent, AppTheme.KeyBackground);
        eventArgs.Handled = true;
    }

    public event EventHandler? SettingsRequested;
    public event EventHandler? ExitRequested;
    public event EventHandler<CheatDefinition>? EditHotkeyRequested;

    public SettingsDialog CreateSettingsDialog(AppSettings settings, bool autostart) => new(settings, autostart);

    public void ShowOverlaySettings(OverlaySettings settings)
    {
        var modifier = settings.Modifier == HotkeyModifiers.Control ? "Strg" : "Alt";
        _usage.Text = $"{modifier} {settings.HoldDelayMs} ms halten: Übersicht im Spiel   ·   + Shift: zweite Gruppe   ·   Loslassen: ausblenden";
    }

    public void ShowMap(HotkeyMap map)
    {
        _table.Rows.Clear();
        foreach (var cheat in CheatCatalog.All)
        {
            var index = _table.Rows.Add(map.Get(cheat.Id).DisplayName, cheat.Effect, cheat.Text);
            var row = _table.Rows[index];
            row.Tag = cheat;
            row.Cells[0].ToolTipText = "Tastenkürzel ändern";
            row.Cells[2].Style.ForeColor = AppTheme.Muted;
            if (index == CheatCatalog.PrimaryCount - 1)
            {
                row.DividerHeight = 8;
                row.Height += 8;
            }
        }
        _table.CurrentCell = null;
        _table.ClearSelection();
    }

    public void ShowState(MainViewState state)
    {
        _game.Text = (state.IsActive ? "●  " : "○  ") + state.GameText;
        _game.ForeColor = state.IsActive ? AppTheme.Accent : AppTheme.Muted;
        _hotkeys.Text = $"{state.HotkeyCount}/17 Hotkeys";
        _queue.Text = state.PendingCount > 0 ? $"Wartend: {state.PendingCount}" : "";
        _activity.Text = state.Detail;
        _activity.ForeColor = state.HasError ? AppTheme.Error : AppTheme.Muted;
    }
}
