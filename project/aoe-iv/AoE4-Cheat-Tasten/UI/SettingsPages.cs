using System.ComponentModel;

namespace AoE4CheatTasten.UI;

// Verwaltete Seitenauswahl vermeidet die hellen nativen Ränder des TabControl.
public sealed class SettingsPages : UserControl
{
    private readonly FlowLayoutPanel _navigation = new()
    {
        Dock = DockStyle.Fill, AutoSize = true, WrapContents = false, Margin = Padding.Empty
    };
    private readonly Panel _content = new() { Dock = DockStyle.Fill, Margin = Padding.Empty, Padding = new Padding(1) };
    private readonly List<(RadioButton Button, Control Page)> _pages = [];

    [DefaultValue(0)]
    public int SelectedIndex
    {
        get => _pages.FindIndex(page => page.Button.Checked);
        set => _pages[value].Button.Checked = true;
    }

    public SettingsPages()
    {
        var layout = new TableLayoutPanel { Dock = DockStyle.Fill, ColumnCount = 1, RowCount = 2, Margin = Padding.Empty };
        layout.RowStyles.Add(new RowStyle(SizeType.AutoSize));
        layout.RowStyles.Add(new RowStyle(SizeType.Percent, 100));
        layout.Controls.Add(_navigation, 0, 0);
        layout.Controls.Add(_content, 0, 1);
        Controls.Add(layout);
        _content.Paint += (_, args) =>
        {
            using var border = new Pen(AppTheme.Border);
            args.Graphics.DrawRectangle(border, 0, 0, _content.Width - 1, _content.Height - 1);
        };
    }

    public void AddPage(string title, Control page)
    {
        var button = new PageButton
        {
            Text = title, AccessibleName = title, Appearance = Appearance.Button,
            AutoSize = true, Padding = new Padding(14, 9, 14, 9),
            Margin = new Padding(0, 0, 6, 8), UseVisualStyleBackColor = false
        };
        page.Dock = DockStyle.Fill;
        page.Visible = false;
        page.AccessibleName = title;
        _pages.Add((button, page));
        _navigation.Controls.Add(button);
        _content.Controls.Add(page);
        button.CheckedChanged += (_, _) =>
        {
            page.Visible = button.Checked;
            if (button.Checked) page.BringToFront();
        };
        if (_pages.Count == 1) button.Checked = true;
    }

    private sealed class PageButton : RadioButton
    {
        public PageButton()
        {
            SetStyle(ControlStyles.UserPaint | ControlStyles.AllPaintingInWmPaint | ControlStyles.OptimizedDoubleBuffer, true);
        }

        protected override void OnPaint(PaintEventArgs args)
        {
            args.Graphics.Clear(Checked ? AppTheme.Panel : AppTheme.Background);
            using var border = new Pen(Checked ? AppTheme.Accent : AppTheme.Border);
            args.Graphics.DrawRectangle(border, 0, 0, Width - 1, Height - 1);
            TextRenderer.DrawText(args.Graphics, Text, Font, ClientRectangle,
                Checked ? AppTheme.Accent : AppTheme.Muted,
                TextFormatFlags.HorizontalCenter | TextFormatFlags.VerticalCenter);
            if (Focused && ShowFocusCues)
                ControlPaint.DrawFocusRectangle(args.Graphics, Rectangle.Inflate(ClientRectangle, -4, -4), AppTheme.Text, AppTheme.Panel);
        }
    }
}
