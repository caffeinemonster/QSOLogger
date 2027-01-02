using System.Drawing.Drawing2D;

namespace QsoLogger.App;

/// <summary>
/// The one card design used for contacts, satellites, countries and pop-up alerts: header band,
/// a plot beside the key figures, a two column grid, free lines, a highlight strip and a footer.
/// </summary>
internal sealed class InfoCard
{
    public string Kicker = "", Title = "", Footer = "";
    public string? Action;                                  // button text, e.g. "Edit contact"
    public Bitmap? Flag;
    public Action<Graphics, RectangleF, Font>? Plot;
    public readonly List<(string Label, string Value)> Stats = new(), Grid = new();
    public readonly List<string> Lines = new();
    public readonly List<(string Text, Color? Colour)> Highlight = new();

    private bool TwoColumns => Lines.Count > 8;
    public int Width(Font font) => Math.Max(380, font.Height * 24) * (TwoColumns ? 2 : 1);
    private int LineRows => TwoColumns ? (Lines.Count + 1) / 2 : Lines.Count;
    private static int PlotSize(Font font) => Math.Max(132, (font.Height + 3) * 6);
    private static int HeaderHeight(Font small, Font title) => small.Height + title.Height + 12;

    public int Height(Font font, Font small, Font title)
    {
        var line = font.Height + 3;
        return HeaderHeight(small, title) + 16 + Math.Max(Plot is null ? 0 : PlotSize(font), Stats.Count * line) +
               ((Grid.Count + 1) / 2 + LineRows) * line + (Highlight.Count > 0 ? line + 6 : 0) +
               (Action is null ? 0 : line + 16) + small.Height + 10;
    }

    // Button positions, shared by drawing and clicking.
    public static Rectangle CloseBox(Rectangle card) => new(card.Right - 32, card.Y + 6, 24, 24);
    public static Rectangle PinBox(Rectangle card, Font small) =>
        new(card.Right - 40 - small.Height * 5, card.Y + 6, small.Height * 5, small.Height + 8);
    public static Rectangle ActionBox(Rectangle card, Font font, Font small) =>
        new(card.X + 12, card.Bottom - small.Height - font.Height - 24, card.Width - 24, font.Height + 10);

    public static GraphicsPath Rounded(Rectangle r, int corner)
    {
        var path = new GraphicsPath();
        path.AddArc(r.X, r.Y, corner, corner, 180, 90);
        path.AddArc(r.Right - corner, r.Y, corner, corner, 270, 90);
        path.AddArc(r.Right - corner, r.Bottom - corner, corner, corner, 0, 90);
        path.AddArc(r.X, r.Bottom - corner, corner, corner, 90, 90);
        path.CloseFigure();
        return path;
    }

    /// <summary>Draws the card. Pinned is null where there is no pin button (desktop pop-up).</summary>
    public void Draw(Graphics g, Rectangle box, Font font, Font small, Font title, bool? pinned, Point mouse)
    {
        var theme = Theme.Active;
        var line = font.Height + 3;
        g.SmoothingMode = SmoothingMode.AntiAlias;
        using var back = new SolidBrush(theme.Back);
        using var surface = new SolidBrush(theme.Surface);
        using var accent = new SolidBrush(theme.Accent);
        using var onAccent = new SolidBrush(theme.OnAccent);
        using var ink = new SolidBrush(theme.Text);
        using var edge = new Pen(theme.Accent, 2);
        using var rule = new Pen(theme.Line, 1);
        using var clip = new StringFormat { Trimming = StringTrimming.EllipsisCharacter, FormatFlags = StringFormatFlags.NoWrap };
        using var middle = new StringFormat { Alignment = StringAlignment.Center, LineAlignment = StringAlignment.Center };

        g.FillRectangle(back, box);
        var header = new Rectangle(box.X, box.Y, box.Width, HeaderHeight(small, title));
        g.FillRectangle(accent, header);
        g.DrawString(Kicker, small, onAccent, box.X + 12, box.Y + 5);
        // The flag sits in front of the name, as tall as its capital letters.
        var indent = 12;
        if (Flag is not null)
        {
            var tall = (int)(title.Height * 0.62f);
            var wide = tall * 4 / 3;
            g.DrawImage(Flag, box.X + 14, box.Y + 6 + small.Height + (title.Height - tall) / 2, wide, tall);
            indent = 14 + wide + 8;
        }
        g.DrawString(Title, title, onAccent, new RectangleF(box.X + indent, box.Y + 6 + small.Height, box.Width - indent - 16, title.Height), clip);
        g.DrawString("✕", font, onAccent, box.Right - 26, box.Y + 6);
        if (pinned is { } held)
        {
            var pin = PinBox(box, small);
            using var outline = new Pen(theme.OnAccent, 1.5f);
            if (held) g.FillRectangle(onAccent, pin);
            g.DrawRectangle(outline, pin);
            g.DrawString(held ? "Pinned" : "Pin", small, held ? accent : onAccent, pin, middle);
        }
        g.DrawRectangle(edge, box.X + 1, box.Y + 1, box.Width - 2, box.Height - 2);

        void Pair(float x, float y, float width, string label, string value)
        {
            g.DrawString(label, small, accent, x, y + 2);
            var split = g.MeasureString("Footprint", small).Width + 10;
            g.DrawString(value, font, ink, new RectangleF(x + split, y, width - split, line), clip);
        }

        var top = header.Bottom + 8f;
        var left = box.X + 12f;
        var block = Stats.Count * line;
        if (Plot is not null)
        {
            var size = PlotSize(font);
            Plot(g, new RectangleF(box.X + 14, top + 6, size - 12, size - 12), small);
            (left, block) = (box.X + size + 16, Math.Max(size, block));
        }
        for (var i = 0; i < Stats.Count; i++) Pair(left, top + i * line, box.Right - left - 8, Stats[i].Label, Stats[i].Value);
        top += block + 4;
        g.DrawLine(rule, box.X + 10, top, box.Right - 10, top);
        top += 5;

        var half = (box.Width - 24) / 2f;
        for (var i = 0; i < Grid.Count; i++)
            Pair(box.X + 12 + i % 2 * half, top + i / 2 * line, half, Grid[i].Label, Grid[i].Value);
        top += (Grid.Count + 1) / 2 * line;
        var column = TwoColumns ? (box.Width - 24) / 2f : box.Width - 24;
        for (var i = 0; i < Lines.Count; i++)
        {
            var (col, row) = TwoColumns ? (i % 2, i / 2) : (0, i);
            g.DrawString(Lines[i], font, ink, new RectangleF(box.X + 12 + col * column, top + row * line, column - 6, line), clip);
        }
        top += LineRows * line;
        if (Highlight.Count > 0)
        {
            g.FillRectangle(surface, box.X + 8, top + 2, box.Width - 16, line + 2);
            var x = box.X + 14f;
            foreach (var (text, colour) in Highlight)
            {
                using var brush = new SolidBrush(colour ?? theme.Accent);
                g.DrawString(text, font, brush, x, top + 3);
                x += g.MeasureString(text, font).Width + 10;
            }
        }
        if (Action is not null)
        {
            var button = ActionBox(box, font, small);
            var hot = button.Contains(mouse);
            using var fill = new SolidBrush(hot ? theme.Accent : theme.Surface);
            g.FillRectangle(fill, button);
            g.DrawRectangle(edge, button);
            g.DrawString(Action, font, hot ? onAccent : accent, button, middle);
        }
        g.DrawString(Footer, small, ink, new RectangleF(box.X + 12, box.Bottom - small.Height - 8, box.Width - 24, small.Height + 2), clip);
    }

    /// <summary>A compass rose: the line shows the bearing; the dot sits further out for greater distance.</summary>
    public static Action<Graphics, RectangleF, Font> Compass(double bearing, double km, Color dot) => (g, area, font) =>
    {
        var theme = Theme.Active;
        var c = new PointF(area.X + area.Width / 2, area.Y + area.Height / 2);
        var radius = area.Width / 2;
        using var face = new SolidBrush(theme.Surface);
        using var grid = new Pen(theme.Line, 1);
        using var path = new Pen(theme.Accent, 2);
        using var ink = new SolidBrush(theme.Text);
        using var mark = new SolidBrush(dot);
        g.FillEllipse(face, area);
        g.DrawEllipse(grid, area);
        for (var a = 0; a < 360; a += 30)
        {
            var (sin, cos) = ((float)Math.Sin(a * Sky.Rad), (float)Math.Cos(a * Sky.Rad));
            g.DrawLine(grid, c.X + sin * radius * 0.88f, c.Y - cos * radius * 0.88f, c.X + sin * radius, c.Y - cos * radius);
        }
        g.DrawString("N", font, ink, c.X - 5, area.Y + 4);
        // Logarithmic scale, so local contacts are still visible beside long distance ones.
        var reach = radius * 0.85f * (float)Math.Clamp(Math.Log10(1 + km / 10) / Math.Log10(2002.5), 0.2, 1);
        var end = new PointF(c.X + (float)Math.Sin(bearing * Sky.Rad) * reach, c.Y - (float)Math.Cos(bearing * Sky.Rad) * reach);
        g.DrawLine(path, c, end);
        g.FillEllipse(ink, c.X - 3, c.Y - 3, 6, 6);
        g.FillEllipse(mark, end.X - 6, end.Y - 6, 12, 12);
    };
}
