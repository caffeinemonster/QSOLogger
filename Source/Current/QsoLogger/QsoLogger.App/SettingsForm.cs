using System.Globalization;
using QsoLogger.Core;

namespace QsoLogger.App;

/// <summary>System settings, grouped into tabs.</summary>
public sealed class SettingsForm : Form
{
    /// <summary>Raised by Apply, so the window behind can restyle itself at once.</summary>
    public event Action? Applied;

    public SettingsForm(LogStore store)
    {
        Text = "Settings";
        ClientSize = new Size(520, 750);
        StartPosition = FormStartPosition.CenterParent;

        UiFont.Load(store);
        var saved = store.Settings();
        var inputs = new Dictionary<string, Control>();
        var tabs = new ThemedTabs { Dock = DockStyle.Fill };

        // Each tab holds a two-column table: label on the left, input on the right.
        TableLayoutPanel Page(string title)
        {
            var page = new TabPage(title);
            var table = new TableLayoutPanel { Dock = DockStyle.Fill, ColumnCount = 2, Padding = new Padding(10), AutoScroll = true };
            page.Controls.Add(table);
            tabs.TabPages.Add(page);
            return table;
        }
        void Add(TableLayoutPanel table, string label, string key, Control box)
        {
            box.Width = 220;
            box.Text = saved.GetValueOrDefault(key, "");
            inputs[key] = box;
            box.Anchor = AnchorStyles.Left;
            table.Controls.Add(new Label { Text = label, AutoSize = true, Anchor = AnchorStyles.Left });   // centred on the input
            table.Controls.Add(box);
        }
        ComboBox Pick(string category)
        {
            var box = new ComboBox();
            box.Items.AddRange(store.Lookup(category).ToArray());
            return box;
        }

        var station = Page("Station");
        Add(station, "Station callsign", "StationCallsign", new TextBox());
        Add(station, "Operator callsign", "Operator", new TextBox());
        Add(station, "My name", "MyName", new TextBox());
        var myCountry = new CountryBox(saved.GetValueOrDefault("MyCountry"));
        var myTown = new ComboBox().WithTypeAhead();
        var myGrid = new TextBox();
        Add(station, "My country", "MyCountry", myCountry);
        Add(station, "My QTH", "MyCity", myTown);
        Add(station, "My grid square", "MyGrid", myGrid);
        Add(station, "My latitude", "MyLat", new TextBox());
        Add(station, "My longitude", "MyLon", new TextBox());
        Cities.Link(myCountry, myTown, myGrid);
        Add(station, "My rig", "MyRig", Pick("Rig"));
        Add(station, "My antenna", "MyAntenna", Pick("Antenna"));
        Add(station, "TX power (W)", "TxPower", new TextBox());

        var zone = new ComboBox { DropDownStyle = ComboBoxStyle.DropDownList, DropDownWidth = 420 };
        var zones = TimeZoneInfo.GetSystemTimeZones();
        zone.Items.AddRange(zones.Select(z => (object)z.DisplayName).ToArray());
        station.Controls.Add(new Label { Text = "Local time zone", AutoSize = true });
        station.Controls.Add(zone);
        zone.Width = 220;
        var current = saved.GetValueOrDefault("TimeZone", TimeZoneInfo.Local.Id);
        zone.SelectedIndex = zones.ToList().FindIndex(z => z.Id == current);

        var defaults = Page("New contacts");
        Add(defaults, "Default frequency", "DefaultFrequency", Pick("Frequency"));
        Add(defaults, "Default band", "DefaultBand", Pick("Band"));
        Add(defaults, "Default mode", "DefaultMode", Pick("Mode"));

        // Appearance: related options boxed together in two columns.
        var lookPage = new TabPage("Appearance");
        var columns = new FlowLayoutPanel { Dock = DockStyle.Fill, AutoScroll = true, Padding = new Padding(6) };
        lookPage.Controls.Add(columns);
        tabs.TabPages.Add(lookPage);
        FlowLayoutPanel Column()
        {
            var column = new FlowLayoutPanel { FlowDirection = FlowDirection.TopDown, WrapContents = false, AutoSize = true };
            columns.Controls.Add(column);
            return column;
        }
        TableLayoutPanel Group(FlowLayoutPanel column, string title)
        {
            var box = new ThemedGroup { Text = title, AutoSize = true, MinimumSize = new Size(420, 0), Margin = new Padding(4, 4, 4, 8) };
            var table = new TableLayoutPanel { ColumnCount = 2, AutoSize = true, Location = new Point(10, 28) };
            box.Controls.Add(table);
            column.Controls.Add(box);
            return table;
        }
        void Wide(TableLayoutPanel table, Control control)
        {
            table.Controls.Add(control);
            table.SetColumnSpan(control, 2);
        }
        var left = Column();
        var right = Column();

        var themeGroup = Group(left, "Theme and icons");
        var theme = new ComboBox { DropDownStyle = ComboBoxStyle.DropDownList };
        theme.Items.AddRange(Theme.Names);
        Add(themeGroup, "Colour theme", "Theme", theme);
        theme.SelectedItem = Theme.Find(Theme.NameInUse(saved)).Name;
        var themeShown = theme.Text;
        var preview = new FlowLayoutPanel { Size = new Size(390, 100), Padding = new Padding(8) };
        preview.Controls.Add(new Label { Text = "QSO LOGGER", AutoSize = true, Tag = "header" });
        preview.SetFlowBreak(preview.Controls[0], true);
        preview.Controls.Add(new TextBox { Text = "M0ABC  20m  SSB", Width = 200 });
        preview.Controls.Add(new Button { Text = "Button" });

        // A drop-down showing the default until the user picks something else.
        ComboBox Choice(TableLayoutPanel table, string label, string key, string[] values, string fallback)
        {
            var box = new ComboBox { DropDownStyle = ComboBoxStyle.DropDownList };
            box.Items.AddRange(values);
            Add(table, label, key, box);
            box.SelectedItem = saved.GetValueOrDefault(key) is { Length: > 0 } v ? v : fallback;
            return box;
        }
        var icons = Choice(themeGroup, "Menu icons", "IconSet", IconSets.Options, IconSets.MatchTheme);
        var openFolder = new Button { Text = "Open icon folder", AutoSize = true };
        openFolder.Click += (_, _) =>
        {
            IconSets.EnsureFolder();
            System.Diagnostics.Process.Start(new System.Diagnostics.ProcessStartInfo(IconSets.Folder) { UseShellExecute = true });
        };
        Wide(themeGroup, openFolder);
        var strip = new FlowLayoutPanel { Size = new Size(360, 44) };
        foreach (var _ in IconSets.Names) strip.Controls.Add(new PictureBox { Size = new Size(36, 36), SizeMode = PictureBoxSizeMode.CenterImage });
        preview.SetFlowBreak(preview.Controls[preview.Controls.Count - 1], true);
        preview.Controls.Add(strip);
        preview.Size = new Size(390, 156);
        Wide(themeGroup, preview);

        var apply = new Button { Text = "Apply theme", Size = new Size(390, 38), Margin = new Padding(3, 8, 3, 3) };
        Wide(themeGroup, apply);

        var fonts = Group(left, "Fonts");
        var appFont = Choice(fonts, "App font", "AppFont", UiFont.Families, UiFont.DefaultFamily);
        var appSize = Choice(fonts, "App font size", "AppFontSize", UiFont.Sizes, UiFont.DefaultAppSize);
        Choice(fonts, "World view font", "WorldFont", UiFont.Families, UiFont.DefaultFamily);
        Choice(fonts, "World view font size", "WorldFontSize", UiFont.Sizes, UiFont.DefaultWorldSize);

        // World view options. Each check box is saved under its own key.
        var views = new List<(string Key, CheckBox Box)>();
        void Checks(TableLayoutPanel table, params (string Key, string Text, bool Default)[] items)
        {
            foreach (var (key, text, on) in items)
            {
                var box = new CheckBox { Text = text, AutoSize = true, Checked = saved.GetValueOrDefault(key, on ? "true" : "false") == "true" };
                table.Controls.Add(box);
                views.Add((key, box));
            }
        }
        var shown = Group(right, "Contacts on the globe");
        Choice(shown, "Contacts on globe", "WvShow", ContactFilter.Options, ContactFilter.Saved(saved));
        Checks(shown, ("WvContacts", "Show contacts", true), ("WvLines", "Lines to contacts", true),
            ("WvCards", "Pop-up contact cards", true),
            ("WvCardsStart", "Cards on the main menu too", false));
        Checks(Group(right, "Contact labels"), ("WvLabelCall", "Callsign", true), ("WvLabelTown", "Town", false),
            ("WvLabelGrid", "Grid square", false), ("WvLabelDistance", "Distance", false));
        Checks(Group(right, "Map layers"), ("WvBorders", "Country borders", true), ("WvZones", "Time zones", false),
            ("WvLatLong", "Latitude and longitude", true),
            ("WvSatellites", "Satellites", true), ("WvStars", "Stars", true), ("WvInfo", "Sun, moon and weather text", true));
        Checks(Group(right, "Effects"), ("WvAurora", "Aurora", true), ("WvMeteors", "Meteors", true),
            ("WvRings", "Transmit rings", true), ("WvStream", "Data stream", true),
            ("WvRadar", "Radar sweep", true));

        Checks(Group(right, "Full screen"), ("WvFullScreenBar", "Show buttons in full screen", true));

        // Keeps the icon previews matched to the theme and set being chosen.
        void PreviewIcons()
        {
            var chosen = Theme.Find(theme.Text);
            strip.BackColor = chosen.Back;
            for (var i = 0; i < IconSets.Names.Length; i++)
            {
                var box = (PictureBox)strip.Controls[i];
                box.Image?.Dispose();
                box.BackColor = chosen.Back;
                box.Image = IconSets.Get(IconSets.Names[i], icons.Text, chosen.Name, chosen.Accent);
            }
        }
        icons.SelectedIndexChanged += (_, _) => PreviewIcons();
        theme.SelectedIndexChanged += (_, _) => PreviewIcons();

        // Lookup manager: pick a list, then add, rename or remove its values.
        var listPage = new TabPage("Lookups");
        var host = new Panel { Dock = DockStyle.Fill };
        var picker = new ComboBox { Dock = DockStyle.Top, DropDownStyle = ComboBoxStyle.DropDownList };
        string[] lists = { "Callsign", "Band", "Mode", "Frequency", "Rig", "Antenna" };
        picker.Items.AddRange(new object[] { "Callsigns", "Bands", "Modes", "Frequencies", "Rigs", "Antennas" });
        listPage.Controls.Add(host);
        listPage.Controls.Add(picker);
        tabs.TabPages.Add(listPage);
        picker.SelectedIndexChanged += (_, _) =>
        {
            foreach (var old in host.Controls.OfType<Form>().ToList()) old.Dispose();
            var editor = new LookupForm(store, lists[picker.SelectedIndex])
            {
                TopLevel = false, FormBorderStyle = FormBorderStyle.None, Dock = DockStyle.Fill
            };
            host.Controls.Add(editor);
            Theme.Apply(editor, Theme.Active);
            Tips.Apply(editor);
            editor.Show();
        };
        picker.SelectedIndex = 0;

        // Satellite chooser: tick up to 15 from the downloaded amateur list.
        var satPage = new TabPage("Satellites");
        var satList = new CheckedListBox { Dock = DockStyle.Fill, CheckOnClick = true, IntegralHeight = false };
        var satButton = new Button { Text = "Download satellites and frequencies", Dock = DockStyle.Bottom, Height = 36 };
        var ticked = Satellite.Chosen(saved.GetValueOrDefault("Satellites")).ToHashSet();
        void FillSatellites(string tle)
        {
            satList.Items.Clear();
            foreach (var choice in Satellite.Available(tle)) satList.Items.Add(choice, ticked.Contains(choice.Id));
        }
        satList.ItemCheck += (_, e) =>
        {
            var id = ((SatelliteChoice)satList.Items[e.Index]).Id;
            if (e.NewValue != CheckState.Checked) ticked.Remove(id);
            else if (ticked.Count < 15 || ticked.Contains(id)) ticked.Add(id);
            else e.NewValue = CheckState.Unchecked;   // more than 15 clutters the globe
        };
        // Frequencies for the highlighted satellite, plus quick selection buttons.
        var details = new TextBox { Dock = DockStyle.Bottom, Height = 150, Multiline = true, ReadOnly = true, ScrollBars = ScrollBars.Vertical };
        void ShowFrequencies()
        {
            var links = satList.SelectedItem is SatelliteChoice choice
                ? Transmitters.Saved(store.Settings()).GetValueOrDefault(choice.Id) : null;
            details.Text = links is null ? "Select a satellite to see its frequencies (download first)."
                : string.Join(Environment.NewLine, links);
        }
        satList.SelectedIndexChanged += (_, _) => ShowFrequencies();
        var quick = new FlowLayoutPanel { Dock = DockStyle.Top, Height = 44 };
        void Tick(Func<SatelliteChoice, bool> wanted)
        {
            for (var i = 0; i < satList.Items.Count; i++)
                satList.SetItemChecked(i, wanted((SatelliteChoice)satList.Items[i]));
        }
        var popular = new Button { Text = "Popular set", AutoSize = true };
        popular.Click += (_, _) => Tick(c => Satellite.Chosen(null).Contains(c.Id));
        var none = new Button { Text = "Clear all", AutoSize = true };
        none.Click += (_, _) => Tick(_ => false);
        var showFreq = new CheckBox { Text = "Show frequencies on world view", AutoSize = true,
            Checked = saved.GetValueOrDefault("WvSatFreq") != "false" };
        views.Add(("WvSatFreq", showFreq));
        quick.Controls.Add(popular);
        quick.Controls.Add(none);
        quick.Controls.Add(showFreq);
        satButton.Click += async (_, _) =>
        {
            satButton.Enabled = false;
            try
            {
                using var http = new System.Net.Http.HttpClient { Timeout = TimeSpan.FromSeconds(15) };
                var tle = await http.GetStringAsync("https://celestrak.org/NORAD/elements/gp.php?GROUP=amateur&FORMAT=tle");
                if (IsDisposed) return;
                if (Satellite.Available(tle).Count == 0) throw new InvalidDataException("No satellites were returned.");
                store.SaveSettings(new Dictionary<string, string> { ["Tle"] = tle, ["TleTime"] = DateTime.UtcNow.ToString("O") });
                FillSatellites(tle);
                await Transmitters.Download(store);
                if (!IsDisposed) ShowFrequencies();
            }
            catch (Exception e) { if (!IsDisposed) Dialog.Show(this, "Download failed: " + e.Message); }
            if (!IsDisposed) satButton.Enabled = true;
        };
        satPage.Controls.Add(satList);
        satPage.Controls.Add(details);
        satPage.Controls.Add(satButton);
        satPage.Controls.Add(quick);
        tabs.TabPages.Add(satPage);
        FillSatellites(saved.GetValueOrDefault("Tle", ""));
        ShowFrequencies();

        // Satellite range alerts.
        var alerts = Page("Alerts");
        var alertOn = new CheckBox { Text = "Alert me when a ticked satellite is in range", AutoSize = true,
            Checked = saved.GetValueOrDefault("SatAlert") == "true" };
        alerts.Controls.Add(alertOn);
        alerts.SetColumnSpan(alertOn, 2);
        views.Add(("SatAlert", alertOn));
        var glow = new CheckBox { Text = "Highlight orbits that reach the alert range", AutoSize = true,
            Checked = saved.GetValueOrDefault("SatTrackGlow") != "false" };
        alerts.Controls.Add(glow);
        alerts.SetColumnSpan(glow, 2);
        views.Add(("SatTrackGlow", glow));
        ComboBox AlertChoice(string label, string key, string[] values, string fallback)
        {
            var box = new ComboBox { DropDownStyle = ComboBoxStyle.DropDownList };
            box.Items.AddRange(values);
            Add(alerts, label, key, box);
            box.SelectedItem = saved.GetValueOrDefault(key, fallback);
            if (box.SelectedIndex < 0) box.SelectedItem = fallback;
            return box;
        }
        AlertSounds.EnsureFiles();
        AlertChoice("Alert distance", "SatAlertRange", SatelliteWatch.Ranges, SatelliteWatch.DefaultRange);
        var sound = AlertChoice("Alert sound", "SatAlertSound", AlertSounds.Names(), AlertSounds.Default);
        var test = new Button { Text = "Play sound", AutoSize = true };
        test.Click += (_, _) => AlertSounds.Play(sound.Text);
        var sounds = new Button { Text = "Open sound folder", AutoSize = true };
        sounds.Click += (_, _) => System.Diagnostics.Process.Start(
            new System.Diagnostics.ProcessStartInfo(AlertSounds.Folder) { UseShellExecute = true });
        alerts.Controls.Add(test);
        alerts.Controls.Add(sounds);
        var preview2 = new Button { Text = "Preview alert card", AutoSize = true };
        preview2.Click += (_, _) => { if (SatelliteWatch.Preview(store) is { } why) Dialog.Show(this, why); };
        alerts.Controls.Add(preview2);

        var data = Page("Data");
        void Action(string text, Action run)
        {
            var button = new Button { Text = text, AutoSize = true };
            button.Click += (_, _) =>
            {
                try { run(); }
                catch (Exception e) { Dialog.Show(this, e.Message, "Something went wrong"); }
            };
            data.Controls.Add(button);
            data.SetColumnSpan(button, 2);
        }
        // Asks where to save, then hands the chosen path to the writer.
        void SaveAs(string filter, string name, Action<string> write)
        {
            using var dialog = new SaveFileDialog { Filter = filter, FileName = name };
            if (dialog.ShowDialog(this) != DialogResult.OK) return;
            if (Path.GetFullPath(dialog.FileName).Equals(Path.Combine(store.Folder, "log.db"), StringComparison.OrdinalIgnoreCase))
            {
                Dialog.Show(this, "Choose a different name: that is the log in use.");
                return;
            }
            write(dialog.FileName);
            Dialog.Show(this, "Saved to " + dialog.FileName);
        }
        void Reset(bool everything)
        {
            var what = everything ? "DELETE ALL CONTACTS and reset settings and lists" : "Reset settings and lists (contacts are kept)";
            if (Dialog.Show(this, $"{what}?\n\nA backup is made first.", "Reset", MessageBoxButtons.YesNo,
                    MessageBoxIcon.Warning, MessageBoxDefaultButton.Button2) != DialogResult.Yes) return;
            Dialog.Show(this, "Done. Backup saved to " + store.Reset(everything));
            Close();   // so the old values on screen cannot be saved back
        }
        var today = DateTime.Now.ToString("yyyyMMdd", CultureInfo.InvariantCulture);
        var shots = new ComboBox { DropDownStyle = ComboBoxStyle.DropDownList };
        shots.Items.AddRange(Screenshots.Choices);
        Add(data, "Screenshots", "ScreenshotTo", shots);
        shots.SelectedItem = saved.GetValueOrDefault("ScreenshotTo", Screenshots.ToFolder);
        Action("Open screenshot folder", () =>
        {
            Directory.CreateDirectory(Screenshots.Folder);
            System.Diagnostics.Process.Start(new System.Diagnostics.ProcessStartInfo(Screenshots.Folder) { UseShellExecute = true });
        });
        Action("Back up database", () => SaveAs("Database|*.db", $"qso-backup-{today}.db", store.Backup));
        Action("Restore from backup", () =>
        {
            using var dialog = new OpenFileDialog { Filter = "Database|*.db", InitialDirectory = Path.Combine(store.Folder, "backups") };
            if (dialog.ShowDialog(this) != DialogResult.OK) return;
            if (Dialog.Show(this, "Replace the current log, lists and settings with this backup?\n\nThe current log is saved first.",
                    "Restore", MessageBoxButtons.YesNo, MessageBoxIcon.Warning, MessageBoxDefaultButton.Button2) != DialogResult.Yes) return;
            Dialog.Show(this, "Restored. Your previous log was saved to " + store.Restore(dialog.FileName));
            Close();
        });
        Action("Export ADIF", () => SaveAs("ADIF|*.adi", $"log-{today}.adi", p => File.WriteAllText(p, Adif.Write(store.All()))));
        Action("Export CSV", () => SaveAs("CSV|*.csv", $"log-{today}.csv",
            p => File.WriteAllText(p, Csv.Write(store.All()), System.Text.Encoding.UTF8)));
        Action("Reset settings and lists", () => Reset(false));
        Action("Factory reset", () => Reset(true));

        var startup = Page("Startup");
        var open = new CheckBox
        {
            Text = "Open QSO browser at start", AutoSize = true,
            Checked = saved.GetValueOrDefault("OpenBrowser") == "true"
        };
        startup.Controls.Add(open);
        startup.SetColumnSpan(open, 2);
        var random = new CheckBox { Text = "Pick a random theme at start", AutoSize = true,
            Checked = saved.GetValueOrDefault("RandomTheme") == "true" };
        startup.Controls.Add(random);
        startup.SetColumnSpan(random, 2);
        views.Add(("RandomTheme", random));
        var hideAbout = new CheckBox { Text = "Hide the development blog on the main menu", AutoSize = true,
            Checked = saved.GetValueOrDefault("HideAbout") == "true" };
        startup.Controls.Add(hideAbout);
        startup.SetColumnSpan(hideAbout, 2);
        views.Add(("HideAbout", hideAbout));

        // Save and Cancel sit below the tabs and cover every page.
        var bar = new FlowLayoutPanel { Dock = DockStyle.Bottom, Height = 44, FlowDirection = FlowDirection.RightToLeft, Padding = new Padding(6) };
        var cancel = new Button { Text = "Cancel", DialogResult = DialogResult.Cancel };
        var save = new Button { Text = "Save" };
        bar.Controls.Add(cancel);
        bar.Controls.Add(save);
        Controls.Add(tabs);
        Controls.Add(bar);
        AcceptButton = save;
        // Enter must not save and close the window while editing a list.
        tabs.SelectedIndexChanged += (_, _) => AcceptButton = tabs.SelectedTab == listPage ? null : save;
        CancelButton = cancel;

        // Apply stores this tab straight away (even if you then press Cancel).
        apply.Click += (_, _) =>
        {
            var values = new[] { "Theme", "AppFont", "AppFontSize", "WorldFont", "WorldFontSize", "IconSet", "WvShow" }
                .ToDictionary(key => key, key => inputs[key].Text);
            foreach (var (key, box) in views) values[key] = box.Checked ? "true" : "false";
            store.SaveSettings(values);
            themeShown = theme.Text;
            Theme.ClearRandom();   // an applied theme takes over straight away
            Theme.Apply(this, Theme.Current(store));
            PreviewIcons();
            Applied?.Invoke();
        };
        save.Click += (_, _) =>
        {
            var power = inputs["TxPower"].Text.Trim();
            if (power != "" && !decimal.TryParse(power, NumberStyles.Number, CultureInfo.InvariantCulture, out _))
            {
                Dialog.Show(this, "TX power must be a number of watts.");
                return;
            }
            var myLat = inputs["MyLat"].Text.Trim();
            var myLon = inputs["MyLon"].Text.Trim();
            var latValue = Geo.Parse(myLat, true);
            var lonValue = Geo.Parse(myLon, false);
            if (myLat + myLon != "" && (latValue is null || lonValue is null))
            {
                Dialog.Show(this, "Enter both latitude (-90 to 90) and longitude (-180 to 180), or leave both blank.");
                return;
            }
            var values = inputs.ToDictionary(p => p.Key, p => p.Value.Text.Trim());
            // Keep the saved theme unless the user picked another, so a random one is not stored by accident.
            if (theme.Text == themeShown) values.Remove("Theme");
            else Theme.ClearRandom();
            if (zone.SelectedIndex >= 0) values["TimeZone"] = zones[zone.SelectedIndex].Id;
            if (satList.Items.Count > 0) values["Satellites"] = string.Join(",", ticked);
            values["OpenBrowser"] = open.Checked ? "true" : "false";
            foreach (var (key, box) in views) values[key] = box.Checked ? "true" : "false";
            if (values["MyGrid"] == "" && latValue is { } a && lonValue is { } b) values["MyGrid"] = Sky.Locator(a, b);
            store.SaveSettings(values);
            Close();
        };

        Theme.Apply(this, Theme.Find(Theme.NameInUse(saved)));
        Tips.Apply(this);
        PreviewIcons();
        theme.SelectedIndexChanged += (_, _) => Theme.Apply(preview, Theme.Find(theme.Text));
        void PreviewFont(object? sender, EventArgs e) =>
            preview.Font = new Font(appFont.Text, float.Parse(appSize.Text, CultureInfo.InvariantCulture));
        appFont.SelectedIndexChanged += PreviewFont;
        appSize.SelectedIndexChanged += PreviewFont;
    }
}
