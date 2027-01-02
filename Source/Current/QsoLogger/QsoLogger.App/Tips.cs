namespace QsoLogger.App;

/// <summary>Every tooltip in one place, so the wording is easy to review and translate.</summary>
internal static class Tips
{
    // Keyed by button or checkbox text, or by the label beside an input.
    private static readonly Dictionary<string, string> Controls = new()
    {
        ["QSO browser"] = "View, add, edit and delete your contacts",
        ["World view"] = "Large globe: drag to rotate, switch layers, Alt+Enter for full screen",
        ["Settings"] = "Station details, defaults and colour theme",
        ["About"] = "What the app does and what is planned",
        ["Exit"] = "Close QSO Logger",
        ["Save"] = "Keep these changes (Enter)",
        ["+ Add contact"] = "Log a new contact (Ctrl+N)",
        ["Cancel"] = "Close without saving (Esc)",
        ["Apply theme"] = "Save and use everything on this tab now",
        ["App font"] = "Used on menus, dialogs and the log",
        ["World view font"] = "Used for text drawn over the globe",
        ["Add"] = "Add the typed value to this list",
        ["Rename"] = "Change the selected value. Saved contacts are not altered",
        ["Remove"] = "Take the selected value off the list. Saved contacts are not altered",
        ["Date and time (UTC)"] = "Start of the contact as yyyy-MM-dd HH:mm, in UTC",
        ["Callsign"] = "The other station. Type, or pick a previous one",
        ["Frequency (MHz)"] = "In MHz, e.g. 14.074. The band fills in for you",
        ["Band"] = "Needed if you leave the frequency blank",
        ["Mode"] = "e.g. SSB, CW, FM or FT8",
        ["RST sent"] = "Your report to them. Click or drag the meter; right-click clears",
        ["RST received"] = "Their report to you. Click or drag the meter; right-click clears",
        ["TX power (W)"] = "Your transmit power in watts",
        ["Name"] = "Operator's name",
        ["QTH"] = "Their town. Picking a listed one fills in the grid square",
        ["Country"] = "Their country. Type its first letter to jump",
        ["My name"] = "Your name, saved with each new contact",
        ["My QTH"] = "Your town. Picking a listed one fills in your grid square",
        ["My country"] = "Your country, saved with each new contact",
        ["End time (UTC)"] = "Optional, as yyyy-MM-dd HH:mm",
        ["Submode"] = "e.g. USB or FT4",
        ["Their power (W)"] = "The other station's transmit power",
        ["Propagation"] = "How the signal travelled, e.g. ES or SAT",
        ["Satellite"] = "Choosing one sets propagation to SAT",
        ["Their POTA ref"] = "Parks on the Air reference",
        ["Their SOTA ref"] = "Summits on the Air reference",
        ["IOTA"] = "Islands on the Air reference",
        ["QSL card sent"] = "Y yes, N no, R requested, Q queued, I ignore",
        ["QSL card received"] = "Y yes, N no, R requested, I ignore",
        ["Contest ID"] = "Name of the contest",
        ["Back up database"] = "Copy the whole log, lists and settings to one file",
        ["Export CSV"] = "For spreadsheets",
        ["Export ADIF"] = "For other logging programs",
        ["Reset settings and lists"] = "Back to stock settings and lists. Contacts are kept",
        ["Factory reset"] = "Delete everything and start again. A backup is made first",
        ["Contacts on globe"] = "By number, by age, or all. Fewer is clearer",
        ["Search"] = "Callsign, name, town, country, grid, notes or references (Ctrl+F)",
        ["Show band"] = "Only contacts on this band",
        ["Show mode"] = "Only contacts in this mode",
        ["Period"] = "Only contacts from this time range",
        ["Clear filters"] = "Show the whole log again (Esc in the filter bar)",
        ["Start time"] = "Pick local time or UTC; the other follows. UTC is stored",
        ["End time"] = "Optional. Tick the box first",
        ["Local time zone"] = "Used to convert your local time to UTC, including summer time",
        ["Menu icons"] = "Match theme, another theme's set, or your own files",
        ["Custom icon folder"] = "browser.png, world.png, settings.png, about.png and exit.png",
        ["Choose folder"] = "Pick the folder holding your icon files",
        ["Pop-up contact cards"] = "Details when you hover over a contact in World view",
        ["Cards on the main menu too"] = "Also show cards on the start screen globe",
        ["Restore from backup"] = "Replace the log with an earlier copy",
        ["Open icon folder"] = "Put your own icon files here",
        ["Distance"] = "Kilometres from your grid square",
        ["Latitude"] = "Optional, e.g. 52.5862 (south is negative). Used instead of the grid square",
        ["Longitude"] = "Optional, e.g. -2.1288 (west is negative). Used instead of the grid square",
        ["My latitude"] = "Your exact position. Used instead of your grid square",
        ["My longitude"] = "West is negative, e.g. -2.1288",
        ["Show buttons in full screen"] = "Keep the world view toolbar when using Alt + Enter",
        ["Alert distance"] = "Ground distance to the point under the satellite",
        ["Alert sound"] = "Any .wav in the sound folder",
        ["Play sound"] = "Hear the selected alert",
        ["Open sound folder"] = "Add your own .wav files here",
        ["Pick a random theme at start"] = "A different look each time. Your saved theme is kept",
        ["Preview alert card"] = "Shows the pop-up for the nearest ticked satellite",
        ["GitHub  ↗"] = "Source code and releases (opens your browser)",
        ["Reddit  ↗"] = "The QSOLogger community (opens your browser)",
        ["QRZ · M6TIX  ↗"] = "The developer on QRZ (opens your browser)",
        ["Highlight orbits that reach the alert range"] = "Off: satellite tracks are drawn normally",
        ["Hide the development blog on the main menu"] = "Gives the globe the whole space",
        ["Grid square"] = "Their Maidenhead locator, e.g. IO82. Shows them on the globe",
        ["Comment"] = "Short remark, included in ADIF exports",
        ["Notes"] = "Longer private notes. Also included in ADIF exports",
        ["Station callsign"] = "The callsign you transmit with",
        ["Operator callsign"] = "Only if the operator differs from the station",
        ["My grid square"] = "Your locator. Centres the globe and draws contact paths",
        ["My rig"] = "Saved with each new contact",
        ["My antenna"] = "Saved with each new contact",
        ["Default frequency"] = "Pre-filled for new contacts; takes priority over default band",
        ["Default band"] = "Pre-filled for new contacts",
        ["Default mode"] = "Pre-filled for new contacts",
        ["Colour theme"] = "Preview below. Applied when you save",
        ["Open QSO browser at start"] = "Go straight to your log when the app opens"
    };

    // Toolbar and right-click menu commands.
    private static readonly Dictionary<string, string> Commands = new()
    {
        ["Add"] = "Log a new contact (Ctrl+N)",
        ["Edit"] = "Change the selected contact (Enter or double-click)",
        ["Delete"] = "Permanently remove selected contacts (Delete)",
        ["Import ADIF"] = "Bring in a log from another program; duplicates are skipped (Ctrl+I)",
        ["Export ADIF"] = "Save the whole log for other programs or backup (Ctrl+E)",
        ["Refresh"] = "Reload the log from disk (F5)",
        ["Close"] = "Back to the main menu (Esc)",
        ["Lookups"] = "Edit the drop-down lists",
        ["Aurora"] = "Decorative aurora, sized by the Kp index",
        ["Meteors"] = "Decorative meteor streaks, busier near shower peaks",
        ["Contacts"] = "Stations with a position or grid square, and paths from yours",
        ["Satellites"] = "Approximate satellite positions and next orbit",
        ["Zoom +"] = "Zoom in (or use the mouse wheel)",
        ["Zoom -"] = "Zoom out",
        ["Reset view"] = "Back to your location (or double-click)",
        ["Lines"] = "Paths from your grid square, coloured by signal strength",
        ["Rings"] = "Rings from your location out to the furthest contact shown",
        ["Data stream"] = "Pulses both ways for your 40 newest shown contacts. Colour: band. Size: power",
        ["Borders"] = "Country outlines and names, shown when zoomed in",
        ["Time zones"] = "Standard time zones, shown when zoomed in",
        ["Radar sweep"] = "A sweep from your location that pings each contact shown",
        ["Lat/long"] = "Latitude and longitude lines, more detailed as you zoom",
        ["Screenshot"] = "Picture of the globe (Ctrl+S). Choose where it goes under Settings > Data",
        ["Open screenshot folder"] = "Show saved pictures",
        ["+ Add contact"] = "Log a new contact (Ctrl+N)",
        ["Full screen"] = "Fill the screen (Alt+Enter). Esc to leave",
        ["Download data"] = "Fetch space weather and orbit data",
        ["Set"] = "Use the SFI and Kp values you typed"
    };

    public static void Apply(Form form)
    {
        var tip = new ToolTip { AutoPopDelay = 10000, InitialDelay = 400 };
        Theme.Style(tip);
        form.Disposed += (_, _) => tip.Dispose();
        Visit(form, tip);
    }

    // Menus are nested, so walk their drop-downs as well.
    private static void Items(ToolStripItemCollection items)
    {
        foreach (ToolStripItem item in items)
        {
            if (Commands.TryGetValue((item.Text ?? "").Replace("&", ""), out var help)) item.ToolTipText = help;
            if (item is ToolStripMenuItem menu)
            {
                menu.DropDown.ShowItemToolTips = true;
                Items(menu.DropDownItems);
            }
        }
    }

    private static void Visit(Control parent, ToolTip tip)
    {
        if (parent is ToolStrip strip)
            Items(strip.Items);

        string? fromLabel = null;   // a label's tip also applies to the input after it
        foreach (Control child in parent.Controls)
        {
            if (child is GlobeForm) continue;
            if (Controls.TryGetValue(child.Text, out var help) && child is Label or ButtonBase)
            {
                tip.SetToolTip(child, help);
                fromLabel = child is Label ? help : null;
            }
            else if (child is RstMeter) tip.SetToolTip(child, "Click or drag to set; right-click clears");
            else if (fromLabel is not null)
            {
                tip.SetToolTip(child, fromLabel);
                fromLabel = null;
            }
            Visit(child, tip);
        }
    }
}
