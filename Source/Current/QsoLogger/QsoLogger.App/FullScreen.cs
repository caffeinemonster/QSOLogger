using System.Drawing.Drawing2D;

namespace QsoLogger.App;

// Full screen for the World view window: Alt+Enter to toggle, Esc to leave.
public sealed partial class GlobeForm
{
    private const double HintSeconds = 4;
    private ToolStrip? _bar;
    private Control? _canvas;
    private readonly Button _floatingAdd = new() { Text = "+ Add contact", AutoSize = true, Tag = "primary", Visible = false, TabStop = false };

    private void AddContact()
    {
        CloseCard();
        using var form = new ContactForm(_store);
        if (form.ShowDialog(TopLevelControl as Form ?? this) != DialogResult.OK) return;
        LoadContacts();
        ShowHint("Contact saved");
    }
    private bool _fullScreen, _barInFullScreen;
    private FormWindowState _windowedState;
    private string _hint = "";
    private double _hintUntil;

    private void ShowHint(string text)
    {
        _hint = text;
        _hintUntil = Seconds + HintSeconds;
    }

    private void SetFullScreen(bool on)
    {
        if (on == _fullScreen) return;
        _fullScreen = on;
        CloseCard();
        SuspendLayout();
        if (on)
        {
            _windowedState = WindowState;
            WindowState = FormWindowState.Normal;   // so maximising covers the taskbar
            FormBorderStyle = FormBorderStyle.None;
            WindowState = FormWindowState.Maximized;
        }
        else
        {
            WindowState = FormWindowState.Normal;
            FormBorderStyle = FormBorderStyle.Sizable;
            WindowState = _windowedState;
        }
        if (_bar is not null) _bar.Visible = !on || _barInFullScreen;
        _floatingAdd.Visible = on && !_barInFullScreen;
        ResumeLayout();
        ShowHint(on ? "Press Esc to exit full screen" : "Press Alt + Enter for full screen");
        Invalidate(true);
    }

    protected override bool ProcessCmdKey(ref Message msg, Keys keyData)
    {
        if (TopLevel)   // not the fixed globe on the main menu
        {
            if (keyData == (Keys.Control | Keys.S) && _canvas is not null)   // works with the toolbar hidden
            {
                TakeScreenshot(_canvas);
                return true;
            }
            if (keyData == (Keys.Control | Keys.Shift | Keys.A))   // preview the satellite card here
            {
                if (SatelliteWatch.Preview(_store) is { } why) ShowHint(why);
                return true;
            }
            if (keyData == (Keys.Control | Keys.N))
            {
                AddContact();
                return true;
            }
            if (keyData == (Keys.Alt | Keys.Enter))
            {
                SetFullScreen(!_fullScreen);
                return true;
            }
            // Esc backs out one step: full screen first, then the window. An open list closes itself.
            if (keyData == Keys.Escape && _bar?.Items.OfType<ToolStripComboBox>().Any(c => c.DroppedDown) != true)
            {
                if (_fullScreen) SetFullScreen(false);
                else Close();
                return true;
            }
        }
        return base.ProcessCmdKey(ref msg, keyData);
    }

    // Faint, bottom right: there is no title bar to carry it in full screen.
    private static void DrawVersion(Graphics g, Size size)
    {
        var font = UiFont.World(-3);
        var text = g.MeasureString(AppVersion.Short, font);
        using var ink = new SolidBrush(Color.FromArgb(110, 200, 215, 230));
        g.DrawString(AppVersion.Short, font, ink, size.Width - text.Width - 6, size.Height - text.Height - 2);
    }

    private string _barTip = "";

    // Pop-up tooltips would cover the toolbar buttons, so show their text on the globe instead.
    private void QuietTips(ToolStrip bar, Control canvas)
    {
        bar.ShowItemToolTips = false;
        foreach (ToolStripItem item in bar.Items)
        {
            item.MouseEnter += (_, _) => { _barTip = Describe(item); canvas.Invalidate(); };
            item.Click += (_, _) => { if (_barTip != "") _barTip = Describe(item); canvas.Invalidate(); };   // on/off changed
            item.MouseLeave += (_, _) => { _barTip = ""; canvas.Invalidate(); };
        }
    }

    // Small text just above the toolbar, clear of the buttons themselves.
    private void DrawBarTip(Graphics g, Size size)
    {
        if (_barTip == "") return;
        var font = UiFont.World(-1);
        var text = g.MeasureString(_barTip, font);
        var y = size.Height - text.Height - 12;
        var box = new RectangleF((size.Width - text.Width) / 2 - 8, y, text.Width + 16, text.Height + 6);
        using var fill = new SolidBrush(Color.FromArgb(190, _theme.Back));
        using var ink = new SolidBrush(_theme.Text);
        g.FillRectangle(fill, box);
        g.DrawString(_barTip, font, ink, box.X + 8, box.Y + 3);
    }

    // A pill near the top of the globe that fades out over its last second.
    private void DrawHint(Graphics g, Size size)
    {
        var left = _hintUntil - Seconds;
        if (left <= 0) return;
        var fade = Math.Min(1, left);
        var font = UiFont.World(2);
        var text = g.MeasureString(_hint, font);
        var box = new Rectangle((int)(size.Width - text.Width) / 2 - 16, 24, (int)text.Width + 32, (int)text.Height + 16);
        using var shape = Rounded(box, box.Height);
        using var fill = new SolidBrush(Color.FromArgb((int)(230 * fade), _theme.Back));
        using var edge = new Pen(Color.FromArgb((int)(255 * fade), _theme.Accent), 1.5f);
        using var ink = new SolidBrush(Color.FromArgb((int)(255 * fade), _theme.Text));
        g.SmoothingMode = SmoothingMode.AntiAlias;
        g.FillPath(fill, shape);
        g.DrawPath(edge, shape);
        g.DrawString(_hint, font, ink, box.X + 16, box.Y + 8);
    }
}
