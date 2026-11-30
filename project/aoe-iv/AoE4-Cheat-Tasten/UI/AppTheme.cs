namespace AoE4CheatTasten.UI;

public static class AppTheme
{
    public static Color Background => Color.FromArgb(16, 25, 39);
    public static Color Panel => Color.FromArgb(26, 40, 60);
    public static Color Alternate => Color.FromArgb(22, 34, 52);
    public static Color Border => Color.FromArgb(60, 79, 105);
    public static Color Accent => Color.FromArgb(238, 184, 89);
    public static Color Text => Color.FromArgb(236, 240, 247);
    public static Color Muted => Color.FromArgb(165, 181, 205);
    public static Color Error => Color.FromArgb(255, 139, 124);
    public static Color KeyBackground => Color.FromArgb(36, 44, 57);
    public static Color KeyBorder => Color.FromArgb(112, 97, 67);

    public static void Apply(Form form)
    {
        if (form is ThemedForm themed) themed.InitializeFrame();
        form.Icon = AppIcon.Instance;
        Style(form);
    }

    private static void Style(Control control)
    {
        var muted = control.ForeColor == Color.DimGray;
        var error = control.ForeColor == Color.Firebrick;
        control.BackColor = Background;
        control.ForeColor = error ? Error : muted ? Muted : Text;
        switch (control)
        {
            case Button button:
                button.FlatStyle = FlatStyle.Flat;
                button.FlatAppearance.BorderColor = Border;
                button.FlatAppearance.MouseOverBackColor = Color.FromArgb(48, 67, 94);
                button.FlatAppearance.MouseDownBackColor = Color.FromArgb(65, 83, 111);
                button.BackColor = Panel;
                if (button.Text == "Speichern")
                {
                    button.BackColor = Accent;
                    button.ForeColor = Background;
                    button.FlatAppearance.BorderColor = Accent;
                }
                break;
            case TextBoxBase text:
                text.BackColor = Panel;
                text.BorderStyle = BorderStyle.FixedSingle;
                break;
            case ComboBox combo:
                combo.BackColor = Panel;
                combo.FlatStyle = FlatStyle.Flat;
                combo.DrawMode = DrawMode.OwnerDrawFixed;
                combo.DrawItem += (_, eventArgs) =>
                {
                    using var background = new SolidBrush(Panel);
                    eventArgs.Graphics.FillRectangle(background, eventArgs.Bounds);
                    var value = eventArgs.Index >= 0 ? combo.Items[eventArgs.Index]?.ToString() : combo.Text;
                    TextRenderer.DrawText(eventArgs.Graphics, value ?? "", combo.Font, eventArgs.Bounds, Text,
                        TextFormatFlags.Left | TextFormatFlags.VerticalCenter | TextFormatFlags.NoPrefix);
                    eventArgs.DrawFocusRectangle();
                };
                break;
            case NumericUpDown number:
                number.BackColor = Panel;
                number.BorderStyle = BorderStyle.FixedSingle;
                // Der native Editor braucht keinen zweiten Rahmen innerhalb des Zahlenfelds.
                foreach (Control child in number.Controls)
                {
                    child.BackColor = Panel;
                    child.ForeColor = Text;
                    if (child is TextBoxBase editor) editor.BorderStyle = BorderStyle.None;
                }
                return;
            case DataGridView grid:
                grid.BackgroundColor = Background;
                grid.GridColor = Background;
                grid.ColumnHeadersDefaultCellStyle.BackColor = Panel;
                grid.ColumnHeadersDefaultCellStyle.ForeColor = Accent;
                grid.ColumnHeadersDefaultCellStyle.SelectionBackColor = Panel;
                grid.ColumnHeadersDefaultCellStyle.SelectionForeColor = Accent;
                grid.DefaultCellStyle.BackColor = Panel;
                grid.DefaultCellStyle.ForeColor = Text;
                grid.DefaultCellStyle.SelectionBackColor = Color.FromArgb(66, 62, 49);
                grid.DefaultCellStyle.SelectionForeColor = Text;
                grid.RowsDefaultCellStyle = new DataGridViewCellStyle
                {
                    BackColor = Panel, ForeColor = Text,
                    SelectionBackColor = Color.FromArgb(66, 62, 49), SelectionForeColor = Text
                };
                grid.AlternatingRowsDefaultCellStyle.BackColor = Alternate;
                grid.AlternatingRowsDefaultCellStyle.ForeColor = Text;
                break;
            case StatusStrip status:
                status.BackColor = Panel;
                status.ForeColor = Muted;
                break;
        }
        foreach (Control child in control.Controls) Style(child);
    }

    public static void Apply(ContextMenuStrip menu)
    {
        menu.BackColor = Panel;
        menu.ForeColor = Text;
        menu.Renderer = new ToolStripProfessionalRenderer(new Palette());
        foreach (ToolStripItem item in menu.Items) item.ForeColor = Text;
    }

    private sealed class Palette : ProfessionalColorTable
    {
        public override Color ToolStripDropDownBackground => Panel;
        public override Color ImageMarginGradientBegin => Panel;
        public override Color ImageMarginGradientMiddle => Panel;
        public override Color ImageMarginGradientEnd => Panel;
        public override Color MenuBorder => Border;
        public override Color MenuItemBorder => Accent;
        public override Color MenuItemSelected => Color.FromArgb(66, 62, 49);
        public override Color MenuItemSelectedGradientBegin => Color.FromArgb(66, 62, 49);
        public override Color MenuItemSelectedGradientEnd => Color.FromArgb(66, 62, 49);
    }
}
