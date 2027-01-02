namespace QsoLogger.App;

/// <summary>
/// Toolbar and menu drawing that stays readable in every theme. A button that is on is a
/// solid accent block; one that is off is outlined; the one under the mouse gets a thick border.
/// </summary>
internal sealed class ThemedStrip : ToolStripProfessionalRenderer
{
    private readonly Theme _t;

    public ThemedStrip(Theme theme, ProfessionalColorTable colours) : base(colours) => _t = theme;

    private static bool IsOn(ToolStripItem item) => item is ToolStripButton { Checked: true } or ToolStripButton { Tag: "primary" };

    // Menu entries under the mouse (or open) are filled with the accent too.
    private static bool IsLit(ToolStripItem item) =>
        item is ToolStripMenuItem menu && menu.Enabled && (menu.Selected || menu.Pressed);

    protected override void OnRenderButtonBackground(ToolStripItemRenderEventArgs e)
    {
        var box = new Rectangle(1, 1, e.Item.Width - 3, e.Item.Height - 3);
        using var fill = new SolidBrush(IsOn(e.Item) ? _t.Accent : _t.Surface);
        e.Graphics.FillRectangle(fill, box);
        var hot = e.Item.Selected || e.Item.Pressed;
        using var edge = new Pen(hot ? (IsOn(e.Item) ? _t.Text : _t.Accent) : _t.Line, hot ? 3 : 1);
        e.Graphics.DrawRectangle(edge, box);
    }

    protected override void OnRenderMenuItemBackground(ToolStripItemRenderEventArgs e)
    {
        if (!IsLit(e.Item))
        {
            base.OnRenderMenuItemBackground(e);
            return;
        }
        using var fill = new SolidBrush(_t.Accent);
        e.Graphics.FillRectangle(fill, 2, 0, e.Item.Width - 4, e.Item.Height);
    }

    protected override void OnRenderItemText(ToolStripItemTextRenderEventArgs e)
    {
        e.TextColor = IsOn(e.Item) || IsLit(e.Item) ? _t.OnAccent : _t.Text;
        base.OnRenderItemText(e);
    }
}
