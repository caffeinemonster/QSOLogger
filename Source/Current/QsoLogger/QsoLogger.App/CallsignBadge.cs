using System.Drawing.Drawing2D;

namespace QsoLogger.App;

/// <summary>The logo with your callsign to its right, sized together to fit the button column.</summary>
internal sealed class CallsignBadge : Control
{
    private const int Gap = 8;
    private string _callsign = "", _country = "";

    /// <summary>Your country; shown with its flag under the callsign when set.</summary>
    public string Country
    {
        set
        {
            _country = value;
            Height = value == "" ? 80 : 112;
            Invalidate();
        }
    }

    public CallsignBadge()
    {
        SetStyle(ControlStyles.OptimizedDoubleBuffer | ControlStyles.AllPaintingInWmPaint |
                 ControlStyles.UserPaint | ControlStyles.ResizeRedraw, true);
        Size = new Size(205, 80);
    }

    public string Callsign
    {
        set { _callsign = value; Invalidate(); }
    }

    protected override void OnPaint(PaintEventArgs e)
    {
        var g = e.Graphics;
        g.Clear(BackColor);
        g.SmoothingMode = SmoothingMode.AntiAlias;

        // Take the largest font where the logo (as tall as the text) and the text both fit.
        Font font = UiFont.App(0, FontStyle.Bold);
        var text = Size.Empty;
        var logo = 0;
        for (var extra = 13; extra >= 0; extra--)
        {
            font = UiFont.App(extra, FontStyle.Bold);
            text = TextRenderer.MeasureText(g, _callsign, font);
            logo = Math.Clamp(text.Height, 36, 64);
            if (logo + Gap + text.Width <= Width) break;
        }

        var top = _country == "" ? Height : 80;   // the callsign keeps the upper part
        var left = Math.Max(0, (Width - logo - Gap - text.Width) / 2);
        GlobeForm.DrawLogo(g, new RectangleF(left, (top - logo) / 2f, logo, logo));
        TextRenderer.DrawText(g, _callsign, font, new Rectangle(left + logo + Gap, 0, Width - left - logo - Gap, top),
            Theme.Active.Accent, TextFormatFlags.Left | TextFormatFlags.VerticalCenter);
        if (_country != "") DrawCountry(g, top);
    }

    // Flag to the left of the name, as tall as its lettering (the same proportion as the cards).
    private void DrawCountry(Graphics g, int top)
    {
        var flag = Countries.Flag(_country);
        var font = UiFont.App(1, FontStyle.Bold);
        var (tall, wide, text) = (0, 0, 0);
        for (var extra = 1; extra >= -2; extra--)   // shrink long names before cutting them off
        {
            font = UiFont.App(extra, FontStyle.Bold);
            tall = (int)(font.Height * 0.72f);
            wide = flag is null ? 0 : tall * 4 / 3 + 6;
            text = TextRenderer.MeasureText(g, _country, font).Width;
            if (wide + text <= Width) break;
        }
        var left = Math.Max(0, (Width - wide - text) / 2);
        var middle = top + (Height - top) / 2;
        if (flag is not null) g.DrawImage(flag, left, middle - tall / 2, wide - 6, tall);
        TextRenderer.DrawText(g, _country, font, new Rectangle(left + wide, top, Width - left - wide, Height - top),
            Theme.Active.Text, TextFormatFlags.Left | TextFormatFlags.VerticalCenter | TextFormatFlags.EndEllipsis);
    }
}
