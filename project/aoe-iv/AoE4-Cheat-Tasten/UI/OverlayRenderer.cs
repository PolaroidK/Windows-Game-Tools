using AoE4CheatTasten.Core;
using System.Drawing.Text;

namespace AoE4CheatTasten.UI;

public sealed record OverlayRow(string CheatId, string Shortcut, string Effect, Rectangle Bounds, Rectangle KeyBounds, Rectangle EffectBounds);
public sealed record OverlayLayout(Size Size, float Scale, float FontPixels, string Heading, string Subtitle, string Footer, IReadOnlyList<OverlayRow> Rows);

public sealed class OverlayRenderer
{
    public OverlayLayout CreateLayout(OverlaySettings settings, HotkeyMap map, bool secondary, uint dpi, Size available)
    {
        var scale = Math.Min(settings.SizePercent / 100f * dpi / 96f, available.Width / 620f);
        var layout = Measure(settings, map, secondary, Math.Max(0.1f, scale));
        for (var attempt = 0; attempt < 4 && layout.Size.Height > available.Height; attempt++)
        {
            scale = layout.Scale * available.Height / layout.Size.Height * 0.98f;
            layout = Measure(settings, map, secondary, Math.Max(0.05f, scale));
        }
        return layout;
    }

    private static OverlayLayout Measure(OverlaySettings settings, HotkeyMap map, bool secondary, float scale)
    {
        var cheats = CheatCatalog.GetGroup(secondary);
        var pixels = settings.FontSizePoints * 96 / 72 * scale;
        using var font = new Font("Segoe UI", pixels, FontStyle.Regular, GraphicsUnit.Pixel);
        using var bold = new Font("Segoe UI", pixels, FontStyle.Bold, GraphicsUnit.Pixel);
        using var bitmap = new Bitmap(1, 1);
        using var graphics = Graphics.FromImage(bitmap);
        graphics.TextRenderingHint = TextRenderingHint.AntiAliasGridFit;
        using var singleLine = CreateFormat(singleLine: true);
        using var wrapped = CreateFormat(singleLine: false);
        var padding = Math.Max(2, (int)Math.Ceiling(16 * scale));
        var width = Math.Max(60, (int)Math.Ceiling(620 * scale));
        var keyWidth = (int)Math.Ceiling(cheats.Max(cheat => graphics.MeasureString(map.Get(cheat.Id).DisplayName,
            bold, PointF.Empty, singleLine).Width)) + padding;
        var effectX = padding * 3 + keyWidth;
        var effectWidth = Math.Max(12, width - effectX - padding * 2);
        var top = padding * 3 + (int)Math.Ceiling(font.Height * 3.4f);
        var rows = new List<OverlayRow>();
        foreach (var cheat in cheats)
        {
            var textSize = graphics.MeasureString(cheat.Effect, font, new SizeF(effectWidth, 10000), wrapped);
            var height = Math.Max(font.Height, (int)Math.Ceiling(textSize.Height) + 2) + padding;
            var bounds = new Rectangle(padding, top, width - padding * 2, height);
            rows.Add(new OverlayRow(cheat.Id, map.Get(cheat.Id).DisplayName, cheat.Effect, bounds,
                new Rectangle(padding * 2, top + padding / 2, keyWidth, height - padding),
                new Rectangle(effectX, top + padding / 2, effectWidth, height - padding)));
            top += height + Math.Max(2, (int)(6 * scale));
        }
        var modifier = settings.Modifier == HotkeyModifiers.Control ? "Strg" : "Alt";
        var subtitle = $"GRUPPE {(secondary ? 2 : 1)} / 2   ·   {cheats.Count} CHEATS";
        var footer = secondary ? $"Shift loslassen: Gruppe 1   ·   {modifier} loslassen: schließen"
            : $"Shift halten: Gruppe 2   ·   {modifier} loslassen: schließen";
        return new OverlayLayout(new Size(width, top + padding * 2 + font.Height), scale, pixels,
            "Cheat-Tasten", subtitle, footer, rows.AsReadOnly());
    }

    public void Paint(Graphics graphics, OverlayLayout layout, string? highlightedCheatId)
    {
        graphics.Clear(AppTheme.Background);
        // Graustufen-Kantenglättung vermeidet Farbsäume im halbtransparenten Fenster.
        graphics.TextRenderingHint = TextRenderingHint.AntiAliasGridFit;
        graphics.TextContrast = 4;
        using var font = new Font("Segoe UI", layout.FontPixels, FontStyle.Regular, GraphicsUnit.Pixel);
        using var bold = new Font("Segoe UI", layout.FontPixels, FontStyle.Bold, GraphicsUnit.Pixel);
        using var title = new Font("Segoe UI", layout.FontPixels * 1.45f, FontStyle.Bold, GraphicsUnit.Pixel);
        using var small = new Font("Segoe UI", layout.FontPixels * 0.85f, FontStyle.Regular, GraphicsUnit.Pixel);
        using var border = new Pen(AppTheme.Border);
        using var text = new SolidBrush(AppTheme.Text);
        using var accent = new SolidBrush(AppTheme.Accent);
        using var muted = new SolidBrush(AppTheme.Muted);
        using var selectedText = new SolidBrush(AppTheme.Background);
        using var singleLine = CreateFormat(singleLine: true);
        using var wrapped = CreateFormat(singleLine: false);
        using var centered = CreateFormat(singleLine: true);
        centered.Alignment = StringAlignment.Center;
        centered.LineAlignment = StringAlignment.Center;
        var padding = Math.Max(2, (int)Math.Ceiling(16 * layout.Scale));
        var iconSize = Math.Max(10, (int)(42 * layout.Scale));
        graphics.DrawIcon(AppIcon.Instance, new Rectangle(padding, padding, iconSize, iconSize));
        var titleX = padding * 2 + iconSize;
        graphics.DrawString(layout.Heading, title, text,
            new RectangleF(titleX, padding, layout.Size.Width - titleX - padding, title.Height + 3), singleLine);
        graphics.DrawString(layout.Subtitle, small, muted,
            new RectangleF(titleX, padding + title.Height + 3, layout.Size.Width - titleX - padding, small.Height + 3), singleLine);
        var labelY = layout.Rows[0].Bounds.Y - small.Height - padding / 2;
        graphics.DrawString("TASTEN", small, muted, new PointF(padding * 2, labelY));
        graphics.DrawString("WIRKUNG", small, muted, new PointF(layout.Rows[0].EffectBounds.X, labelY));
        foreach (var row in layout.Rows)
        {
            var selected = row.CheatId == highlightedCheatId;
            SurfaceDrawing.RoundedBox(graphics, row.Bounds, 7 * layout.Scale,
                selected ? Color.FromArgb(54, 48, 36) : AppTheme.Alternate,
                selected ? AppTheme.KeyBorder : AppTheme.Panel);
            SurfaceDrawing.RoundedBox(graphics, row.KeyBounds, 5 * layout.Scale,
                selected ? AppTheme.Accent : AppTheme.KeyBackground,
                selected ? AppTheme.Accent : AppTheme.KeyBorder);
            graphics.DrawString(row.Shortcut, bold, selected ? selectedText : accent, row.KeyBounds, centered);
            graphics.DrawString(row.Effect, font, text, row.EffectBounds, wrapped);
        }
        var footerY = layout.Rows[^1].Bounds.Bottom + padding;
        graphics.DrawString(layout.Footer, small, muted,
            new RectangleF(padding, footerY, layout.Size.Width - padding * 2, small.Height + 3), singleLine);
        graphics.DrawLine(border, padding, footerY - padding / 2, layout.Size.Width - padding, footerY - padding / 2);
        graphics.DrawRectangle(border, 0, 0, layout.Size.Width - 1, layout.Size.Height - 1);
    }

    private static StringFormat CreateFormat(bool singleLine) => new(StringFormat.GenericTypographic)
    {
        FormatFlags = singleLine ? StringFormatFlags.NoWrap : StringFormatFlags.LineLimit,
        Trimming = StringTrimming.None
    };
}
