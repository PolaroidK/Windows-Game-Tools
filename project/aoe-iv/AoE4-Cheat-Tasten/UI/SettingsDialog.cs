using AoE4CheatTasten.Core;

namespace AoE4CheatTasten.UI;

public sealed class SettingsDialog : ThemedForm
{
    private readonly CheckBox _autostart = new() { Text = "Mit Windows im Infobereich starten", AutoSize = true, Name = "WindowsAutostart" };
    private readonly NumericUpDown _chat, _character, _hold, _after;
    private readonly ComboBox _overlayModifier = new() { DropDownStyle = ComboBoxStyle.DropDownList, Dock = DockStyle.Fill };
    private readonly ComboBox _overlayPosition = new() { DropDownStyle = ComboBoxStyle.DropDownList, Dock = DockStyle.Fill };
    private readonly NumericUpDown _overlayDelay, _overlaySize, _overlayTransparency, _overlayFont;

    public bool AutostartEnabled => _autostart.Checked;
    public AppSettings Settings => new()
    {
        ChatOpenDelayMs = (int)_chat.Value,
        CharacterDelayMs = (int)_character.Value, KeyHoldDelayMs = (int)_hold.Value,
        AfterSubmitDelayMs = (int)_after.Value,
        Overlay = new OverlaySettings
        {
            Modifier = _overlayModifier.SelectedIndex == 0 ? HotkeyModifiers.Control : HotkeyModifiers.Alt,
            HoldDelayMs = (int)_overlayDelay.Value,
            Position = (OverlayCorner)_overlayPosition.SelectedIndex,
            SizePercent = (int)_overlaySize.Value,
            OpacityPercent = 100 - (int)_overlayTransparency.Value,
            FontSizePoints = (float)_overlayFont.Value
        }
    };

    public SettingsDialog(AppSettings settings, bool autostart)
    {
        Text = "AoE4-Cheats – Einstellungen";
        Font = new Font("Segoe UI", 10);
        AutoScaleMode = AutoScaleMode.Dpi;
        ClientSize = new Size(680, 555);
        Resizable = false;
        MaximizeBox = MinimizeBox = false;
        ShowInTaskbar = false;
        StartPosition = FormStartPosition.CenterParent;
        var root = new TableLayoutPanel { Dock = DockStyle.Fill, Padding = new Padding(16), ColumnCount = 1, RowCount = 2 };
        root.RowStyles.Add(new RowStyle(SizeType.Percent, 100));
        root.RowStyles.Add(new RowStyle(SizeType.Absolute, 48));
        var tabs = new SettingsPages { Dock = DockStyle.Fill };
        var inputTab = new Panel { AutoScroll = true };
        var overlayTab = new Panel { AutoScroll = true };
        tabs.AddPage("Eingabe und Autostart", inputTab);
        tabs.AddPage("Overlay und Hotkeys", overlayTab);
        root.Controls.Add(tabs, 0, 0);
        var layout = new TableLayoutPanel { Dock = DockStyle.Top, AutoSize = true, AutoSizeMode = AutoSizeMode.GrowAndShrink, Padding = new Padding(20), ColumnCount = 2, RowCount = 6 };
        layout.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 57));
        layout.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 43));
        for (var row = 0; row < 5; row++) layout.RowStyles.Add(new RowStyle(SizeType.Absolute, 42));
        layout.RowStyles.Add(new RowStyle(SizeType.AutoSize));
        inputTab.Controls.Add(layout);
        _chat = CreateNumber(settings.ChatOpenDelayMs);
        _character = CreateNumber(settings.CharacterDelayMs);
        _hold = CreateNumber(settings.KeyHoldDelayMs);
        _after = CreateNumber(settings.AfterSubmitDelayMs);
        AddRow(layout, 0, "Nach Chat öffnen (ms)", _chat);
        AddRow(layout, 1, "Zwischen Zeichen beim Tippen (ms)", _character);
        AddRow(layout, 2, "Taste gedrückt halten (ms)", _hold);
        AddRow(layout, 3, "Nach Absenden (ms)", _after);
        _autostart.Checked = autostart;
        layout.Controls.Add(_autostart, 0, 4);
        layout.SetColumnSpan(_autostart, 2);
        var hint = new Label { Text = "Autostart ist standardmäßig aus und kann hier jederzeit geändert werden.\n\nDie App tippt jeden Buchstaben einzeln und sendet mit Enter ab.\nBei ausgelassenen Zeichen oder Enter-Tasten die Pausen erhöhen.", AutoSize = true, Dock = DockStyle.Fill, ForeColor = Color.DimGray, Padding = new Padding(0, 6, 0, 0) };
        layout.Controls.Add(hint, 0, 5);
        layout.SetColumnSpan(hint, 2);
        var overlay = settings.Overlay;
        var overlayLayout = new TableLayoutPanel { Dock = DockStyle.Top, AutoSize = true, AutoSizeMode = AutoSizeMode.GrowAndShrink, Padding = new Padding(20), ColumnCount = 2, RowCount = 7 };
        overlayLayout.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 57));
        overlayLayout.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 43));
        for (var row = 0; row < 6; row++) overlayLayout.RowStyles.Add(new RowStyle(SizeType.Absolute, 42));
        overlayLayout.RowStyles.Add(new RowStyle(SizeType.AutoSize));
        _overlayModifier.Items.AddRange(["Strg", "Alt"]);
        _overlayModifier.SelectedIndex = overlay.Modifier == HotkeyModifiers.Control ? 0 : 1;
        _overlayPosition.Items.AddRange(["Oben links", "Oben rechts", "Unten links", "Unten rechts"]);
        _overlayPosition.SelectedIndex = (int)overlay.Position;
        _overlayDelay = CreateNumber(overlay.HoldDelayMs, 3000);
        _overlaySize = new NumericUpDown { Minimum = 50, Maximum = 200, Increment = 5, Value = overlay.SizePercent, Dock = DockStyle.Fill };
        _overlayTransparency = new NumericUpDown { Minimum = 0, Maximum = 80, Increment = 5, Value = 100 - overlay.OpacityPercent, Dock = DockStyle.Fill };
        _overlayFont = new NumericUpDown { Minimum = 8, Maximum = 24, DecimalPlaces = 1, Increment = 0.5m, Value = (decimal)overlay.FontSizePoints, Dock = DockStyle.Fill };
        AddRow(overlayLayout, 0, "Modifier für Overlay und Hotkeys", _overlayModifier);
        AddRow(overlayLayout, 1, "Haltezeit vor dem Anzeigen (ms)", _overlayDelay);
        AddRow(overlayLayout, 2, "Position im Spielfenster", _overlayPosition);
        AddRow(overlayLayout, 3, "Größe (%)", _overlaySize);
        AddRow(overlayLayout, 4, "Transparenz (%)", _overlayTransparency);
        AddRow(overlayLayout, 5, "Schriftgröße (pt)", _overlayFont);
        var overlayHint = new Label
        {
            Text = "Modifier halten: 10 Cheats. Zusätzlich Shift halten: 7 weitere Cheats.\nNach dem Senden leuchtet der Eintrag für 1,5 Sekunden auf.\n\nIm exklusiven Vollbild kann das Overlay verdeckt werden.\nDann im Spiel „Randloses Fenster“ wählen.",
            AutoSize = true, Dock = DockStyle.Fill, ForeColor = Color.DimGray, Padding = new Padding(0, 10, 0, 0)
        };
        overlayLayout.Controls.Add(overlayHint, 0, 6);
        overlayLayout.SetColumnSpan(overlayHint, 2);
        overlayTab.Controls.Add(overlayLayout);
        var buttons = new FlowLayoutPanel { Dock = DockStyle.Fill, FlowDirection = FlowDirection.RightToLeft, Padding = new Padding(0, 8, 0, 0) };
        var cancel = new Button { Text = "Abbrechen", DialogResult = DialogResult.Cancel, AutoSize = true };
        var save = new Button { Text = "Speichern", DialogResult = DialogResult.OK, AutoSize = true };
        buttons.Controls.AddRange([cancel, save]);
        root.Controls.Add(buttons, 0, 1);
        Controls.Add(root);
        AcceptButton = save;
        CancelButton = cancel;
        AppTheme.Apply(this);
    }

    private static NumericUpDown CreateNumber(int value, int maximum = 2000) => new() { Minimum = 0, Maximum = maximum, Value = value, Increment = 5, Dock = DockStyle.Fill };
    private static void AddRow(TableLayoutPanel layout, int row, string label, Control control)
    {
        layout.Controls.Add(new Label { Text = label, AutoSize = true, Margin = new Padding(0, 6, 6, 0) }, 0, row);
        layout.Controls.Add(control, 1, row);
    }
}
