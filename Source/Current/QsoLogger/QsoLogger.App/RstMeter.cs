using System.Diagnostics.CodeAnalysis;
using System.Drawing.Drawing2D;

namespace QsoLogger.App;

/// <summary>
/// A radio-style signal meter that is also the RST input. Click or drag on a row to set it,
/// right-click to clear. Keyboard: left/right = strength, up/down = readability.
/// </summary>
internal sealed class RstMeter : Control
{
    private const int Left0 = 20, Right0 = 52;   // room for the row letter and the big value
    private string _value = "";
    private bool _tone;

    public RstMeter()
    {
        SetStyle(ControlStyles.Selectable | ControlStyles.OptimizedDoubleBuffer | ControlStyles.AllPaintingInWmPaint |
                 ControlStyles.UserPaint | ControlStyles.ResizeRedraw, true);
        TabStop = true;
        Height = Analogue ? 116 : 72;   // room for the dial
        Cursor = Cursors.Hand;
    }

    public const string Automatic = "Match theme", Bars = "Bar graph", Needle = "Needle dial", Dots = "LED dots";
    public static readonly string[] Styles = { Automatic, Bars, Needle, Dots };
    private string _style = Automatic;

    private bool Analogue => _style == Needle || (_style == Automatic && Theme.Active.Name == "Technical colours");

    /// <summary>How the meter is drawn; the value and clicking work the same in every style.</summary>
    public string Style
    {
        get => _style;
        set
        {
            _style = Styles.Contains(value) ? value : Automatic;
            Height = Analogue ? 116 : 72;
            Invalidate();
        }
    }

    /// <summary>The report as stored, e.g. "59" or "599". Other text is kept until you click.</summary>
    [AllowNull]
    public override string Text
    {
        get => _value;
        set { _value = value ?? ""; Invalidate(); }
    }

    /// <summary>Shows the third (tone) row, used for CW.</summary>
    public bool ShowTone
    {
        get => _tone;
        set { _tone = value; Invalidate(); }
    }

    private void Set(int r, int s, int t)
    {
        r = Math.Clamp(r, 1, 5);
        s = Math.Clamp(s, 1, 9);
        Text = _tone ? $"{r}{s}{Math.Clamp(t, 1, 9)}" : $"{r}{s}";
    }

    // A first click starts from a full report, then changes the row that was clicked.
    private (int R, int S, int T) Current()
    {
        var (r, s, t) = Rst.Parse(_value);
        return r == 0 ? (5, 9, 9) : (r, s, t == 0 ? 9 : t);
    }

    private void Pick(Point at)
    {
        var (r, s, t) = Current();
        var cells = at.Y < 24 ? 5 : 9;
        var n = 1 + (int)((at.X - Left0) / ((Width - Left0 - Right0) / (double)cells));
        if (at.Y < 24) r = n;
        else if (at.Y < (Analogue ? 94 : 50) || !_tone) s = n;
        else t = n;
        Set(r, s, t);
    }

    protected override void OnMouseDown(MouseEventArgs e)
    {
        Focus();
        if (e.Button == MouseButtons.Right) Text = "";
        else if (e.Button == MouseButtons.Left) Pick(e.Location);
        base.OnMouseDown(e);
    }

    protected override void OnMouseMove(MouseEventArgs e)
    {
        if (e.Button == MouseButtons.Left) Pick(e.Location);
        base.OnMouseMove(e);
    }

    protected override bool IsInputKey(Keys key) =>
        key is Keys.Left or Keys.Right or Keys.Up or Keys.Down || base.IsInputKey(key);

    protected override void OnKeyDown(KeyEventArgs e)
    {
        var (r, s, t) = Current();
        if (e.KeyCode == Keys.Left) Set(r, s - 1, t);
        else if (e.KeyCode == Keys.Right) Set(r, s + 1, t);
        else if (e.KeyCode == Keys.Up) Set(r + 1, s, t);
        else if (e.KeyCode == Keys.Down) Set(r - 1, s, t);
        base.OnKeyDown(e);
    }

    protected override void OnGotFocus(EventArgs e) { Invalidate(); base.OnGotFocus(e); }
    protected override void OnLostFocus(EventArgs e) { Invalidate(); base.OnLostFocus(e); }

    // A moving-needle S-meter: ivory face, black scale, coloured zones. Clicks map left to right.
    private void Dial(Graphics g, int strength, Font font)
    {
        var face = new Rectangle(Left0 - 4, 24, Width - Left0 - Right0 + 6, 68);
        using var ivory = new SolidBrush(Color.FromArgb(232, 224, 198));
        g.FillRectangle(ivory, face);
        var step = (Width - Left0 - Right0) / 9f;
        float X(int n) => Left0 + (n - 0.5f) * step;
        float Y(float x)
        {
            var off = (x - face.X - face.Width / 2f) / (face.Width / 2f);
            return 41 + 12 * off * off;   // the scale arcs down towards each end
        }
        for (var n = 1; n <= 9; n++)
        {
            var x = X(n);
            using var zone = new Pen(n <= 3 ? Color.FromArgb(190, 40, 30) : n <= 6 ? Color.FromArgb(200, 135, 0) : Color.FromArgb(30, 130, 60), 4);
            g.DrawLine(zone, x - step / 2, Y(x - step / 2) + 6, x + step / 2, Y(x + step / 2) + 6);
            g.DrawLine(Pens.Black, x, Y(x) - 2, x, Y(x) + 4);
            g.DrawString(n.ToString(), font, Brushes.Black, x - 4, Y(x) - 16);
        }
        g.DrawString("S", font, Brushes.Black, face.X + 3, face.Bottom - 15);
        var pivot = new PointF(face.X + face.Width / 2f, face.Bottom - 4);
        var target = strength == 0 ? face.X + 4f : X(strength);   // rests at the left stop
        using var needle = new Pen(Color.FromArgb(170, 20, 20), 2);
        g.SmoothingMode = SmoothingMode.AntiAlias;
        g.DrawLine(needle, pivot, new PointF(target, Y(target) + 1));
        g.FillEllipse(Brushes.Black, pivot.X - 5, pivot.Y - 5, 10, 10);
        g.SmoothingMode = SmoothingMode.Default;
    }

    protected override void OnPaint(PaintEventArgs e)
    {
        var g = e.Graphics;
        g.Clear(Theme.Active.Surface);
        var (r, s, t) = Rst.Parse(_value);
        var colour = Rst.OnSurface(Rst.Colour(_value));
        using var lit = new SolidBrush(colour);
        using var off = new SolidBrush(Theme.Active.Line);
        using var small = new Font("Consolas", 8);
        using var big = new Font("Consolas", _value.Length > 3 ? 11 : 16, FontStyle.Bold);

        void Row(string letter, int value, int cells, int y, int height, bool rising)
        {
            using var ink = new SolidBrush(Theme.Active.Text);
            g.DrawString(letter, small, ink, 5, y + height - 13);
            var step = (Width - Left0 - Right0) / (float)cells;
            for (var i = 0; i < cells; i++)
            {
                // The strength bars grow taller to the right, like an S-meter.
                var h = rising ? height * (0.35f + 0.65f * (i + 1) / cells) : height;
                // Technical theme: a printed scale behind the strength bar, like a real S-meter.
                if (i >= value && rising && Theme.Active.Name == "Technical colours")
                {
                    var zone = i < 3 ? Rst.Bad : i < 6 ? Rst.Fair : Rst.Good;
                    using var scale = new SolidBrush(Rst.Mix(Theme.Active.Surface, zone, 0.28));
                    g.FillRectangle(scale, Left0 + i * step, y + height - h, step - 2, h);
                }
                else if (_style == Dots)
                {
                    var d = Math.Min(step - 4, height);
                    g.SmoothingMode = SmoothingMode.AntiAlias;
                    g.FillEllipse(i < value ? lit : off, Left0 + i * step + (step - d) / 2, y + (height - d) / 2, d, d);
                    g.SmoothingMode = SmoothingMode.Default;
                }
                else g.FillRectangle(i < value ? lit : off, Left0 + i * step, y + height - h, step - 2, h);
            }
        }
        Row("R", r, 5, 6, 14, false);
        if (Analogue) Dial(g, s, small);
        else Row("S", s, 9, 24, 22, true);
        if (_tone) Row("T", t, 9, Analogue ? 98 : 54, 12, false);

        TextRenderer.DrawText(g, _value == "" ? "--" : _value, big, new Rectangle(Width - Right0, 0, Right0, Height),
            colour, TextFormatFlags.HorizontalCenter | TextFormatFlags.VerticalCenter);
        using var border = new Pen(Focused ? Theme.Active.Accent : Theme.Active.Line);
        g.DrawRectangle(border, 0, 0, Width - 1, Height - 1);
    }
}
