using System.Drawing.Drawing2D;
using QsoLogger.Core;

namespace QsoLogger.App;

/// <summary>Logo, name and version, then the development blog.</summary>
internal sealed class AboutForm : Form
{
    public AboutForm(LogStore store, string about)
    {
        Text = "About QSOLogger";
        ClientSize = new Size(560, 640);
        MinimumSize = new Size(420, 500);
        StartPosition = FormStartPosition.CenterParent;
        KeyPreview = true;

        var header = new Panel { Dock = DockStyle.Top, Height = 250 };
        header.Paint += (_, e) =>
        {
            var t = Theme.Active;
            var g = e.Graphics;
            g.SmoothingMode = SmoothingMode.AntiAlias;
            GlobeForm.DrawLogo(g, new RectangleF((header.Width - 140) / 2f, 14, 140, 140));
            using var name = new SolidBrush(t.Accent);
            using var ink = new SolidBrush(t.Text);
            using var line = new Pen(t.Accent, 2);
            using var centre = new StringFormat { Alignment = StringAlignment.Center };
            var title = UiFont.App(15, FontStyle.Bold);
            g.DrawString("QSOLogger", title, name, new RectangleF(0, 160, header.Width, title.Height + 4), centre);
            g.DrawString($"Version {AppVersion.Number}", UiFont.App(1), ink,
                new RectangleF(0, 164 + title.Height, header.Width, 40), centre);
            g.DrawLine(line, header.Width / 2 - 60, header.Height - 6, header.Width / 2 + 60, header.Height - 6);
        };
        header.Resize += (_, _) => header.Invalidate();

        var blog = new TextBox
        {
            Multiline = true, ReadOnly = true, ScrollBars = ScrollBars.Vertical, Dock = DockStyle.Fill,
            Text = about.ReplaceLineEndings(), TabStop = false
        };
        var body = new Panel { Dock = DockStyle.Fill, Padding = new Padding(20, 8, 20, 8) };
        body.Controls.Add(blog);
        var bar = new FlowLayoutPanel { Dock = DockStyle.Bottom, Height = 52, FlowDirection = FlowDirection.RightToLeft, Padding = new Padding(14, 8, 14, 8) };
        var close = new Button { Text = "Close", DialogResult = DialogResult.Cancel, MinimumSize = new Size(100, 30) };
        bar.Controls.Add(close);
        CancelButton = close;
        AcceptButton = close;

        // Community links, evenly spaced above the Close button.
        var links = new TableLayoutPanel { Dock = DockStyle.Bottom, Height = 46, ColumnCount = 3, Padding = new Padding(14, 4, 14, 0) };
        foreach (var (text, url) in new[]
        {
            ("GitHub", "https://github.com/caffeinemonster/QSOLogger/tree/main"),
            ("Reddit", "https://www.reddit.com/r/QSOLogger"),
            ("QRZ · M6TIX", "https://www.qrz.com/db/M6TIX")
        })
        {
            links.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 100f / 3));
            var link = new Button { Text = text + "  ↗", AutoSize = true, Anchor = AnchorStyles.None };
            link.Click += (_, _) => Open(url);
            links.Controls.Add(link);
        }

        Controls.Add(body);
        Controls.Add(header);
        Controls.Add(links);
        Controls.Add(bar);
        Theme.Decorate(this, store);
    }

    // Hands the address to the default browser.
    private void Open(string url)
    {
        try { System.Diagnostics.Process.Start(new System.Diagnostics.ProcessStartInfo(url) { UseShellExecute = true }); }
        catch (Exception e) when (e is System.ComponentModel.Win32Exception or InvalidOperationException)
        {
            Dialog.Show(this, "Could not open a browser. The address is:\n" + url);
        }
    }
}
