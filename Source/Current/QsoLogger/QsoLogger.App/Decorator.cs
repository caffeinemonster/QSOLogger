using System.Runtime.InteropServices;
using QsoLogger.Core;

namespace QsoLogger.App;

// The one place that dresses windows. New forms only need: Theme.Decorate(this, store);
public sealed partial record Theme
{
    /// <summary>The theme last applied, for controls that paint themselves.</summary>
    private static Theme? _active;
    public static Theme Active { get => _active ?? All[0]; private set => _active = value; }

    public bool Dark => Name != "Windows" && Back.GetBrightness() < 0.5f;

    /// <summary>Colours, fonts, title bar and tooltips for a whole form.</summary>
    public static void Decorate(Form form, LogStore store)
    {
        Apply(form, Current(store));
        Tips.Apply(form);
    }

    [DllImport("uxtheme.dll", CharSet = CharSet.Unicode)]
    private static extern int SetWindowTheme(IntPtr window, string? app, string? ids);

    // Windows' own dark style for scroll bars and drop-down lists (Windows 10 1809 or later).
    private static void Native(Control c, Theme t)
    {
        void Set() => SetWindowTheme(c.Handle, t.Dark ? (c is ComboBox ? "DarkMode_CFD" : "DarkMode_Explorer") : null, null);
        if (c.IsHandleCreated) Set();
        else c.HandleCreated += (_, _) => Set();
    }

    private static readonly System.Runtime.CompilerServices.ConditionalWeakTable<ComboBox, ComboPainter> Painters = new();

    // Standard combo boxes keep a light border and arrow, so paint over them.
    private sealed class ComboPainter : NativeWindow
    {
        private readonly ComboBox _box;

        public ComboPainter(ComboBox box)
        {
            _box = box;
            box.HandleCreated += (_, _) => AssignHandle(box.Handle);
            box.HandleDestroyed += (_, _) => ReleaseHandle();
            if (box.IsHandleCreated) AssignHandle(box.Handle);
        }

        protected override void WndProc(ref Message m)
        {
            base.WndProc(ref m);
            const int WmPaint = 0x000F;
            if (m.Msg != WmPaint || Active.Name == "Windows") return;
            using var g = Graphics.FromHwnd(Handle);
            var button = new Rectangle(_box.Width - 20, 1, 19, _box.Height - 2);
            using var fill = new SolidBrush(Active.Surface);
            using var line = new Pen(_box.Focused ? Active.Accent : Active.Line);
            using var arrow = new SolidBrush(Active.Accent);
            g.FillRectangle(fill, button);
            float x = button.X + 9, y = button.Y + button.Height / 2f;
            g.FillPolygon(arrow, new[] { new PointF(x - 4, y - 2), new PointF(x + 4, y - 2), new PointF(x, y + 3) });
            g.DrawRectangle(line, 0, 0, _box.Width - 1, _box.Height - 1);
        }
    }

    private static void Tip(ToolTip tip)
    {
        tip.OwnerDraw = true;
        tip.Draw += (_, e) =>
        {
            using var fill = new SolidBrush(Active.Surface);
            using var edge = new Pen(Active.Accent);
            e.Graphics.FillRectangle(fill, e.Bounds);
            e.Graphics.DrawRectangle(edge, 0, 0, e.Bounds.Width - 1, e.Bounds.Height - 1);
            TextRenderer.DrawText(e.Graphics, e.ToolTipText, e.Font, e.Bounds, Active.Text,
                TextFormatFlags.HorizontalCenter | TextFormatFlags.VerticalCenter);
        };
    }

    public static void Style(ToolTip tip) => Tip(tip);

    public static void PlainStyle(Control c) => SetWindowTheme(c.Handle, "", "");
}

/// <summary>Tabs that follow the theme, including the strip behind the headers.</summary>
internal sealed class ThemedTabs : TabControl
{
    public ThemedTabs()
    {
        SetStyle(ControlStyles.UserPaint | ControlStyles.AllPaintingInWmPaint |
                 ControlStyles.OptimizedDoubleBuffer | ControlStyles.ResizeRedraw, true);
        Padding = new Point(12, 5);
    }

    protected override void OnSelectedIndexChanged(EventArgs e)
    {
        base.OnSelectedIndexChanged(e);
        Invalidate();
    }

    protected override void OnPaint(PaintEventArgs e)
    {
        var t = Theme.Active;
        e.Graphics.Clear(t.Back);
        using var fill = new SolidBrush(t.Surface);
        using var accent = new SolidBrush(t.Accent);
        for (var i = 0; i < TabCount; i++)
        {
            var box = GetTabRect(i);
            var on = i == SelectedIndex;
            if (on)
            {
                e.Graphics.FillRectangle(fill, box);
                e.Graphics.FillRectangle(accent, box.X, box.Bottom - 3, box.Width, 3);
            }
            TextRenderer.DrawText(e.Graphics, TabPages[i].Text, Font, box, on ? t.Accent : t.Text,
                TextFormatFlags.HorizontalCenter | TextFormatFlags.VerticalCenter);
        }
    }
}

/// <summary>A titled box with a themed border.</summary>
internal sealed class ThemedGroup : GroupBox
{
    protected override void OnPaint(PaintEventArgs e)
    {
        var t = Theme.Active;
        e.Graphics.Clear(BackColor);
        var title = TextRenderer.MeasureText(Text, Font);
        var mid = title.Height / 2;
        using var line = new Pen(t.Line);
        e.Graphics.DrawRectangle(line, 0, mid, Width - 1, Height - mid - 1);
        TextRenderer.DrawText(e.Graphics, Text, Font, new Point(10, 0), t.Accent, BackColor);
    }
}

/// <summary>A themed stand-in for MessageBox with the same arguments.</summary>
internal static class Dialog
{
    public static DialogResult Show(Form owner, string text, string title = "QSO Logger",
        MessageBoxButtons buttons = MessageBoxButtons.OK, MessageBoxIcon icon = MessageBoxIcon.None,
        MessageBoxDefaultButton first = MessageBoxDefaultButton.Button1)
    {
        using var form = new Form
        {
            Text = title, ClientSize = new Size(440, 180), StartPosition = FormStartPosition.CenterParent,
            FormBorderStyle = FormBorderStyle.FixedDialog, MinimizeBox = false, MaximizeBox = false
        };
        var message = new Label { Text = text, Dock = DockStyle.Fill, Padding = new Padding(16), TextAlign = ContentAlignment.MiddleCenter };
        var bar = new FlowLayoutPanel { Dock = DockStyle.Bottom, Height = 52, FlowDirection = FlowDirection.RightToLeft, Padding = new Padding(8) };
        Button Add(string caption, DialogResult result)
        {
            var button = new Button { Text = caption, DialogResult = result, MinimumSize = new Size(90, 30) };
            bar.Controls.Add(button);
            return button;
        }
        if (buttons == MessageBoxButtons.YesNo)
        {
            var no = Add("No", DialogResult.No);
            var yes = Add("Yes", DialogResult.Yes);
            form.AcceptButton = first == MessageBoxDefaultButton.Button2 ? no : yes;
            form.CancelButton = no;
            form.Shown += (_, _) => (first == MessageBoxDefaultButton.Button2 ? no : yes).Focus();
        }
        else form.AcceptButton = form.CancelButton = Add("OK", DialogResult.OK);
        form.Controls.Add(message);
        form.Controls.Add(bar);
        Theme.Apply(form, Theme.Active);
        return form.ShowDialog(owner);
    }
}

/// <summary>A main menu button: icon in a fixed left column, text lined up beside it.</summary>
internal sealed class MenuButton : Button
{
    protected override void OnPaint(PaintEventArgs e)
    {
        var t = Theme.Active;
        var hover = ClientRectangle.Contains(PointToClient(MousePosition));
        e.Graphics.Clear(hover ? Rst.Mix(t.Surface, t.Accent, 0.25) : t.Surface);
        using var edge = new Pen(Focused ? t.Accent : t.Line);
        if (t.Name == "Cyberpunk neon")   // cut two corners and add an accent bar
        {
            using var back = new SolidBrush(Parent?.BackColor ?? t.Back);
            e.Graphics.FillPolygon(back, new[] { new Point(Width - 14, 0), new Point(Width, 0), new Point(Width, 14) });
            e.Graphics.FillPolygon(back, new[] { new Point(0, Height - 14), new Point(14, Height), new Point(0, Height) });
            e.Graphics.DrawPolygon(edge, new[] { new Point(0, 0), new Point(Width - 15, 0), new Point(Width - 1, 14),
                new Point(Width - 1, Height - 1), new Point(14, Height - 1), new Point(0, Height - 15) });
            using var bar = new SolidBrush(t.Accent);
            e.Graphics.FillRectangle(bar, 0, 0, 5, Height - 15);
        }
        else e.Graphics.DrawRectangle(edge, 0, 0, Width - 1, Height - 1);
        if (Image is not null) e.Graphics.DrawImage(Image, 16, (Height - 28) / 2, 28, 28);
        TextRenderer.DrawText(e.Graphics, Text, Font, new Rectangle(60, 0, Width - 64, Height), t.Text,
            TextFormatFlags.Left | TextFormatFlags.VerticalCenter);
    }
}

/// <summary>Date and time entry with a pop-up calendar, fully themed. Up/Down: minute; Page Up/Down: hour.</summary>
internal sealed class DateBox : Panel
{
    private const string Format = "yyyy-MM-dd HH:mm";
    private readonly TextBox _text = new() { Width = 134, Location = new Point(0, 1), MaxLength = 16 };
    private DateTime _value = DateTime.Today;

    public event EventHandler? ValueChanged;

    public DateBox()
    {
        Size = new Size(172, 28);
        var open = new Button { Text = "▾", Location = new Point(138, 0), Size = new Size(34, 26) };
        Controls.Add(_text);
        Controls.Add(open);
        open.Click += (_, _) => PickDate();
        _text.TextChanged += (_, _) =>
        {
            if (DateTime.TryParseExact(_text.Text, Format, System.Globalization.CultureInfo.InvariantCulture,
                    System.Globalization.DateTimeStyles.None, out var typed) && typed.Year > 1900 && typed != _value)
            {
                _value = typed;
                ValueChanged?.Invoke(this, EventArgs.Empty);
            }
        };
        _text.Leave += (_, _) => Write();
        _text.KeyDown += (_, e) =>
        {
            var step = e.KeyCode switch { Keys.Up => 1, Keys.Down => -1, Keys.PageUp => 60, Keys.PageDown => -60, _ => 0 };
            if (step == 0) return;
            Value = _value.AddMinutes(step);
            e.Handled = e.SuppressKeyPress = true;
        };
    }

    public DateTime Value
    {
        get => _value;
        set
        {
            var changed = _value != value;
            _value = value;
            Write();
            if (changed) ValueChanged?.Invoke(this, EventArgs.Empty);
        }
    }

    private void Write() => _text.Text = _value.ToString(Format, System.Globalization.CultureInfo.InvariantCulture);

    private void PickDate()
    {
        var calendar = new MonthCalendar { MaxSelectionCount = 1 };
        var popup = new ToolStripDropDown { Padding = Padding.Empty };
        var t = Theme.Active;
        // Visual styles ignore calendar colours, so switch them off for this one control.
        calendar.HandleCreated += (_, _) =>
        {
            Theme.PlainStyle(calendar);
            calendar.BackColor = calendar.TitleForeColor = t.Surface;
            calendar.ForeColor = t.Text;
            calendar.TitleBackColor = t.Accent;
        };
        calendar.SetDate(_value);
        calendar.DateSelected += (_, e) =>
        {
            Value = e.Start.Date + _value.TimeOfDay;
            popup.Close();
        };
        popup.Items.Add(new ToolStripControlHost(calendar) { Margin = Padding.Empty });
        popup.Show(this, new Point(0, Height));
    }
}
