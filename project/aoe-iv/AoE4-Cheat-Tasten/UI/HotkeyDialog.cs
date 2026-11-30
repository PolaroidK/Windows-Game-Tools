using AoE4CheatTasten.Core;

namespace AoE4CheatTasten.UI;

public sealed class HotkeyDialog : ThemedForm
{
    public HotkeyBinding Binding { get; private set; }

    public HotkeyDialog(CheatDefinition cheat, HotkeyBinding binding, Func<HotkeyBinding, string?> validate)
    {
        Binding = binding;
        Text = "AoE4-Cheats – Tastenkürzel ändern";
        Font = new Font("Segoe UI", 10);
        AutoScaleMode = AutoScaleMode.Dpi;
        ClientSize = new Size(580, 285);
        Resizable = false;
        MaximizeBox = MinimizeBox = false;
        ShowInTaskbar = false;
        StartPosition = FormStartPosition.CenterParent;
        var layout = new TableLayoutPanel { Dock = DockStyle.Fill, Padding = new Padding(20), RowCount = 5, ColumnCount = 1 };
        layout.RowStyles.Add(new RowStyle(SizeType.Absolute, 48));
        layout.RowStyles.Add(new RowStyle(SizeType.Absolute, 38));
        layout.RowStyles.Add(new RowStyle(SizeType.Absolute, 60));
        layout.RowStyles.Add(new RowStyle(SizeType.Percent, 100));
        layout.RowStyles.Add(new RowStyle(SizeType.Absolute, 40));
        layout.Controls.Add(new Label { Text = cheat.Effect + "\n" + cheat.Text, AutoSize = true }, 0, 0);
        var current = new Label { Text = "Aktuell: " + binding.DisplayName, AutoSize = true };
        layout.Controls.Add(current, 0, 1);
        var capture = new HotkeyCaptureControl { Dock = DockStyle.Fill };
        layout.Controls.Add(capture, 0, 2);
        var error = new Label { ForeColor = Color.Firebrick, Dock = DockStyle.Fill, AutoEllipsis = true, Padding = new Padding(0, 6, 0, 0) };
        layout.Controls.Add(error, 0, 3);
        var buttons = new FlowLayoutPanel { FlowDirection = FlowDirection.RightToLeft, Dock = DockStyle.Fill };
        var cancel = new Button { Text = "Abbrechen", DialogResult = DialogResult.Cancel, AutoSize = true };
        var save = new Button { Text = "Speichern", DialogResult = DialogResult.OK, AutoSize = true };
        buttons.Controls.AddRange([cancel, save]);
        layout.Controls.Add(buttons, 0, 4);
        capture.Captured += (_, gesture) =>
        {
            var candidate = binding with { Key = gesture.Key, Modifiers = gesture.Modifiers };
            var conflict = validate(candidate);
            error.Text = conflict ?? "";
            save.Enabled = conflict is null;
            capture.Text = candidate.DisplayName;
            if (conflict is null) Binding = candidate;
        };
        capture.CaptureError += (_, message) => { error.Text = message; save.Enabled = false; };
        Controls.Add(layout);
        AcceptButton = save;
        CancelButton = cancel;
        AppTheme.Apply(this);
    }
}
