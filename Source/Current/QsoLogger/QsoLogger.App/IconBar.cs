namespace QsoLogger.App;

// Turns the world view toolbar's text buttons into compact symbol buttons.
public sealed partial class GlobeForm
{
    // The text stays on each item (for tooltips and screen readers); only the drawing changes.
    private void UseToolIcons(ToolStrip bar)
    {
        // The same renderer in every theme, so "on" always means a solid accent block.
        bar.Renderer = bar.Renderer is ThemedStrip ? bar.Renderer : new ThemedStrip(_theme, new ProfessionalColorTable());
        var scale = bar.DeviceDpi / 96f;

        foreach (var button in bar.Items.OfType<ToolStripButton>())
        {
            var name = button.Text ?? "";
            if (!ToolIcons.Names.Contains(name)) continue;
            button.DisplayStyle = ToolStripItemDisplayStyle.None;
            button.AutoSize = false;
            button.Size = new Size((int)(34 * scale), (int)(32 * scale));
            button.Padding = Padding.Empty;
            button.AccessibleName = name;
            button.Paint += (_, e) =>
            {
                var solid = button.Checked || button.Tag as string == "primary";
                var side = 22 * scale;
                ToolIcons.Draw(e.Graphics, new RectangleF((button.Width - side) / 2, (button.Height - side) / 2, side, side),
                    name, solid ? _theme.OnAccent : _theme.Text);
            };
        }

        // Dividers group the symbols: log, view, sky, map, then filter.
        foreach (var first in new[] { "Zoom +", "Aurora", "Borders" })
        {
            var item = bar.Items.OfType<ToolStripButton>().First(b => b.Text == first);
            bar.Items.Insert(bar.Items.IndexOf(item), new ToolStripSeparator());
        }
        var filter = bar.Items.OfType<ToolStripComboBox>().First();
        bar.Items.Insert(bar.Items.IndexOf(filter), new ToolStripSeparator());
    }

    // The hint shown on the globe: the button's name first, and whether it is switched on.
    private static string Describe(ToolStripItem item)
    {
        var help = item.ToolTipText ?? "";
        if (item is not ToolStripButton button || button.DisplayStyle != ToolStripItemDisplayStyle.None) return help;
        var state = button.CheckOnClick ? button.Checked ? " (on)" : " (off)" : "";
        return $"{(button.Text ?? "").TrimStart('+', ' ')}{state}: {help}";
    }
}
