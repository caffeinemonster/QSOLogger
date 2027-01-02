using System.Runtime.InteropServices;
using QsoLogger.Core;

namespace QsoLogger.App;

/// <summary>Colour themes. Add a line to All to make your own.</summary>
public sealed partial record Theme(string Name, Color Back, Color Surface, Color Line, Color Text, Color Accent, Color OnAccent)
{
    private static Color C(int rgb) => Color.FromArgb(255, Color.FromArgb(rgb));

    // Slate and Daylight borrow the default and daylight palettes of the Ferrite RT-950 Pro firmware.
    public static readonly Theme[] All =
    {
        new("Slate dark", C(0x050608), C(0x0B0D10), C(0x2A2F36), C(0xF0F3F6), C(0x4DA3FF), C(0x08121F)),
        new("Daylight", C(0xFFFFFF), C(0xEEF1F4), C(0xB3BCC7), C(0x0B0D10), C(0x0057C2), Color.White),
        new("Phosphor", Color.Black, C(0x001A00), C(0x006600), C(0x00FF00), C(0x00FF00), Color.Black),
        new("Amber CRT", Color.Black, C(0x1A1200), C(0x664600), C(0xFFB000), C(0xFFB000), Color.Black),
        new("Night red", Color.Black, Color.Black, C(0x800000), C(0xFF0000), C(0xFF0000), Color.Black),
        // Rack equipment: black case, grey panel, ivory silk-screen lettering, fluorescent (VFD) display.
        new("Technical colours", C(0x101214), C(0x1D2023), C(0x6B737A), C(0xE8E4D8), C(0x4FE3C1), C(0x04140F)),
        // Neon on deep indigo: hot pink controls, violet edges.
        new("Cyberpunk", C(0x0D0221), C(0x1A0A38), C(0x7B46C9), C(0xF4ECFF), C(0xFF4D9D), C(0x1A0214)),
        // Army kit: olive drab, khaki lettering, desert sand highlights.
        new("Field camouflage", C(0x1B1F14), C(0x2A301F), C(0x78825A), C(0xE8E2C6), C(0xD2B96A), C(0x1B1F14)),
        // Game-inspired neon: black, electric yellow controls, cyan lettering and edges.
        new("Cyberpunk neon", C(0x07070A), C(0x121218), C(0x00B7C7), C(0x6DFCF4), C(0xFCEE0A), C(0x0A0A00)),
        // Maximum legibility: pure black or white, solid borders, one strong accent.
        new("High contrast dark", Color.Black, Color.Black, Color.White, Color.White, C(0xFFFF00), Color.Black),
        new("High contrast light", Color.White, Color.White, Color.Black, Color.Black, C(0x00338F), Color.White),
        new("Windows", SystemColors.Control, SystemColors.Window, SystemColors.ControlDark,
            SystemColors.ControlText, SystemColors.Highlight, SystemColors.HighlightText)
    };

    public static object[] Names => All.Select(t => (object)t.Name).ToArray();
    public static Theme Find(string? name) => All.FirstOrDefault(t => t.Name == name) ?? All[0];
    // Set once at start-up when "random theme" is ticked; choosing a theme afterwards clears it.
    private static string? _startupPick;

    /// <summary>Picks a theme for this session, different from the saved one.</summary>
    public static void PickRandom(LogStore store)
    {
        var settings = store.Settings();
        if (settings.GetValueOrDefault("RandomTheme") != "true") return;
        var saved = Find(settings.GetValueOrDefault("Theme")).Name;
        // "Windows" is the plain system look, so it is left out of the draw.
        var choices = All.Where(t => t.Name != saved && t.Name != "Windows").ToArray();
        _startupPick = choices[Random.Shared.Next(choices.Length)].Name;
    }

    public static void ClearRandom() => _startupPick = null;

    /// <summary>The theme in use: this session's random pick, or the saved one.</summary>
    public static string? NameInUse(IReadOnlyDictionary<string, string> settings) =>
        _startupPick ?? settings.GetValueOrDefault("Theme");

    public static Theme Current(LogStore store)
    {
        UiFont.Load(store);
        var settings = store.Settings();
        FormIcons.Choose(settings.GetValueOrDefault("IconSet", IconSets.MatchTheme));
        return Active = Find(NameInUse(settings));
    }

    [DllImport("dwmapi.dll")]
    private static extern int DwmSetWindowAttribute(IntPtr window, int attribute, ref int value, int size);

    /// <summary>Colours the title bar and its text. Windows 11 only; older versions ignore it.</summary>
    public static void Caption(Form form, Theme t)
    {
        AppVersion.Stamp(form);
        FormIcons.Apply(form, t);
        const int captionColour = 35, textColour = 36, systemDefault = -1;
        var plain = t.Name == "Windows";
        var back = plain ? systemDefault : t.Back.R | t.Back.G << 8 | t.Back.B << 16;
        var text = plain ? systemDefault : t.Accent.R | t.Accent.G << 8 | t.Accent.B << 16;
        void Set()
        {
            DwmSetWindowAttribute(form.Handle, captionColour, ref back, sizeof(int));
            DwmSetWindowAttribute(form.Handle, textColour, ref text, sizeof(int));
        }
        if (form.IsHandleCreated) Set();
        else form.HandleCreated += (_, _) => Set();
    }

    public static void Apply(Control c, Theme t)
    {
        if (c is GlobeForm) return;   // the world view keeps its own night-sky colours
        c.ForeColor = t.Text;
        c.BackColor = c is TextBox or ComboBox or ListBox ? t.Surface : t.Back;
        if (c is Form form)
        {
            Active = t;
            form.Font = UiFont.App();   // child controls inherit it
            Caption(form, t);
        }
        switch (c)
        {
            case Label { Tag: "callsign" } call:
                call.ForeColor = t.Accent;
                break;
            case Label { Tag: "section" } section:
                section.ForeColor = t.Accent;
                section.Font = UiFont.App(1, FontStyle.Bold);
                break;
            case Label { Tag: "header" } header:
                header.ForeColor = t.Accent;
                header.Font = UiFont.App(9, FontStyle.Bold);
                break;
            case Button { Tag: "primary" } main:   // the main action: solid accent
                main.FlatStyle = FlatStyle.Flat;
                main.AutoSize = true;
                main.BackColor = t.Accent;
                main.ForeColor = t.OnAccent;
                main.FlatAppearance.BorderColor = t.Text;
                main.FlatAppearance.MouseOverBackColor = Rst.Mix(t.Accent, t.OnAccent, 0.15);
                break;
            case Button b:
                b.FlatStyle = FlatStyle.Flat;
                if (b is not MenuButton) b.AutoSize = true;   // larger fonts must not be clipped
                b.Invalidate();
                b.BackColor = t.Surface;
                b.FlatAppearance.BorderColor = t.Line;
                b.FlatAppearance.MouseOverBackColor = Rst.Mix(t.Surface, t.Accent, 0.25);   // keeps text readable
                break;
            case ComboBox box:
                box.FlatStyle = FlatStyle.Flat;
                Painters.GetValue(box, b => new ComboPainter(b));
                Native(box, t);
                box.Invalidate();
                break;
            case TextBox entry:
                entry.BorderStyle = BorderStyle.FixedSingle;
                Native(entry, t);
                break;
            case CheckBox check:
                check.FlatStyle = FlatStyle.Flat;
                check.FlatAppearance.BorderColor = t.Accent;
                check.FlatAppearance.CheckedBackColor = t.Surface;
                break;
            case ListBox or ScrollableControl and { AutoScroll: true }:
                Native(c, t);
                break;
            case DataGridView g:
                Native(g, t);
                foreach (Control bar in g.Controls) Native(bar, t);
                g.EnableHeadersVisualStyles = false;
                g.BackgroundColor = t.Back;
                g.GridColor = t.Line;
                g.BorderStyle = BorderStyle.None;
                g.DefaultCellStyle.BackColor = t.Surface;
                g.DefaultCellStyle.ForeColor = t.Text;
                g.DefaultCellStyle.SelectionBackColor = t.Accent;
                g.DefaultCellStyle.SelectionForeColor = t.OnAccent;
                g.ColumnHeadersDefaultCellStyle.BackColor = t.Back;
                g.ColumnHeadersDefaultCellStyle.ForeColor = t.Accent;
                g.RowHeadersVisible = false;
                g.RowTemplate.Height = UiFont.App().Height + 8;
                break;
            case ToolStrip strip:
                strip.Font = UiFont.App();
                strip.Renderer = t.Name == "Windows" ? new ToolStripProfessionalRenderer() : new ThemedStrip(t, new Colours(t));
                Items(strip.Items, t);
                break;
        }
        foreach (Control child in c.Controls) Apply(child, t);
    }

    private static void Items(ToolStripItemCollection items, Theme t)
    {
        foreach (ToolStripItem item in items)
        {
            item.ForeColor = t.Text;
            if (item is ToolStripTextBox or ToolStripComboBox) item.BackColor = t.Surface;
            if (item is ToolStripComboBox list) list.FlatStyle = FlatStyle.Flat;
            if (item is ToolStripMenuItem menu) Items(menu.DropDownItems, t);
        }
    }

    private sealed class Colours : ProfessionalColorTable
    {
        private readonly Theme _t;
        public Colours(Theme t) => _t = t;
        public override Color ToolStripGradientBegin => _t.Back;
        public override Color ToolStripGradientMiddle => _t.Back;
        public override Color ToolStripGradientEnd => _t.Back;
        public override Color MenuStripGradientBegin => _t.Back;
        public override Color MenuStripGradientEnd => _t.Back;
        public override Color StatusStripGradientBegin => _t.Back;
        public override Color StatusStripGradientEnd => _t.Back;
        public override Color ToolStripDropDownBackground => _t.Surface;
        public override Color ImageMarginGradientBegin => _t.Surface;
        public override Color ImageMarginGradientMiddle => _t.Surface;
        public override Color ImageMarginGradientEnd => _t.Surface;
        public override Color MenuItemSelected => _t.Line;
        public override Color MenuItemSelectedGradientBegin => _t.Line;
        public override Color MenuItemSelectedGradientEnd => _t.Line;
        public override Color MenuItemPressedGradientBegin => _t.Surface;
        public override Color MenuItemPressedGradientEnd => _t.Surface;
        public override Color ButtonSelectedGradientBegin => _t.Line;
        public override Color ButtonSelectedGradientMiddle => _t.Line;
        public override Color ButtonSelectedGradientEnd => _t.Line;
        public override Color MenuItemBorder => _t.Accent;
        public override Color ButtonCheckedGradientBegin => _t.Line;
        public override Color ButtonCheckedGradientMiddle => _t.Line;
        public override Color ButtonCheckedGradientEnd => _t.Line;
        public override Color ButtonSelectedBorder => _t.Accent;
        public override Color ToolStripBorder => _t.Line;
        public override Color SeparatorDark => _t.Line;
    }
}
