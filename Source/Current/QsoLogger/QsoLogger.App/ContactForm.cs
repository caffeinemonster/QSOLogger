using System.Globalization;
using QsoLogger.Core;

namespace QsoLogger.App;

/// <summary>Adds a new contact, or edits one when given it. Field names follow ADIF.</summary>
public sealed class ContactForm : Form
{
    /// <summary>The record that was saved, so the browser can select it.</summary>
    public Guid SavedId { get; private set; }

    public ContactForm(LogStore store, Qso? existing = null)
    {
        Text = existing is null ? "New contact" : $"Edit {existing.Call}";
        ClientSize = new Size(610, 800);
        StartPosition = FormStartPosition.CenterParent;
        var settings = store.Settings();
        string Setting(string key) => settings.GetValueOrDefault(key, "");
        static string? OrNull(string s) => s.Trim() == "" ? null : s.Trim();
        static decimal? Number(string s) =>
            decimal.TryParse(s, NumberStyles.Number, CultureInfo.InvariantCulture, out var n) ? n : null;
        static string Show(IFormattable? value) => value?.ToString(null, CultureInfo.InvariantCulture) ?? "";

        // A new record starts with the station details saved in Settings.
        var q = existing ?? new Qso
        {
            Call = "", Mode = Setting("DefaultMode"), StartUtc = DateTimeOffset.UtcNow,
            FrequencyMHz = Number(Setting("DefaultFrequency")),
            // A default frequency takes priority over the default band.
            Band = Bands.FromMHz(Number(Setting("DefaultFrequency")) ?? 0) ?? OrNull(Setting("DefaultBand")),
            TxPowerWatts = Number(Setting("TxPower")),
            StationCallsign = OrNull(Setting("StationCallsign")), Operator = OrNull(Setting("Operator")),
            MyName = OrNull(Setting("MyName")), MyCity = OrNull(Setting("MyCity")), MyCountry = OrNull(Setting("MyCountry")),
            MyGridSquare = OrNull(Setting("MyGrid")),
            MyLat = Geo.Parse(Setting("MyLat"), true) is { } myLat ? Geo.ToAdif(myLat, true) : null,
            MyLon = Geo.Parse(Setting("MyLon"), false) is { } myLon ? Geo.ToAdif(myLon, false) : null,
            MyRig = OrNull(Setting("MyRig")), MyAntenna = OrNull(Setting("MyAntenna"))
        };

        var tabs = new ThemedTabs { Dock = DockStyle.Fill };
        TableLayoutPanel Page(string title)
        {
            var page = new TabPage(title);
            var table = new TableLayoutPanel { Dock = DockStyle.Fill, ColumnCount = 2, Padding = new Padding(10), AutoScroll = true };
            page.Controls.Add(table);
            tabs.TabPages.Add(page);
            return table;
        }
        const int InputWidth = 372;   // same as the time cards, so every edge lines up
        // Anchoring left only centres a label vertically against its input.
        void Caption(TableLayoutPanel table, string text) => table.Controls.Add(
            new Label { Text = text, AutoSize = true, Anchor = AnchorStyles.Left, Margin = new Padding(3, 3, 12, 3) });
        void Section(TableLayoutPanel table, string title)
        {
            var heading = new Label { Text = title, AutoSize = true, Tag = "section", Margin = new Padding(3, 12, 3, 4) };
            table.Controls.Add(heading);
            table.SetColumnSpan(heading, 2);
        }
        T Row<T>(TableLayoutPanel table, string label, T box, string? value) where T : Control
        {
            box.Width = InputWidth;
            box.Anchor = AnchorStyles.Left;
            Caption(table, label);
            table.Controls.Add(box);
            box.Text = value ?? "";
            return box;
        }
        TextBox Field(TableLayoutPanel table, string label, string? value) => Row(table, label, new TextBox(), value);
        ComboBox Choice(TableLayoutPanel table, string label, string? value, params string[] items)
        {
            var box = new ComboBox().WithTypeAhead();
            box.Items.AddRange(items);
            return Row(table, label, box, value);
        }

        // Tab 1: what you need during the contact.
        var main = Page("Contact");
        var zone = TimeZoneInfo.GetSystemTimeZones().FirstOrDefault(z => z.Id == Setting("TimeZone")) ?? TimeZoneInfo.Local;
        Section(main, "Time");
        Caption(main, "Start time");
        var start = new TimeCard(zone, q.StartUtc);
        main.Controls.Add(start);
        Section(main, "Station worked");
        var call = Choice(main, "Callsign", q.Call, store.Lookup("Callsign").ToArray());
        var mhz = Choice(main, "Frequency (MHz)", Show(q.FrequencyMHz), store.Lookup("Frequency").ToArray());
        var band = Choice(main, "Band", q.Band, store.Lookup("Band").ToArray());
        var mode = Choice(main, "Mode", q.Mode, store.Lookup("Mode").ToArray());
        // RST label with a remembered meter style under it, then the meter itself.
        RstMeter MeterRow(string caption, string key, string? value)
        {
            var meter = new RstMeter { Width = InputWidth, Anchor = AnchorStyles.Left, Style = Setting(key), Text = value ?? "" };
            var column = new FlowLayoutPanel { FlowDirection = FlowDirection.TopDown, AutoSize = true, Anchor = AnchorStyles.Left, Margin = Padding.Empty };
            var picker = new ComboBox { DropDownStyle = ComboBoxStyle.DropDownList, Width = 125 };
            picker.Items.AddRange(RstMeter.Styles);
            picker.SelectedItem = meter.Style;
            picker.SelectedIndexChanged += (_, _) =>
            {
                meter.Style = picker.Text;
                store.SaveSettings(new Dictionary<string, string> { [key] = meter.Style });
            };
            column.Controls.Add(new Label { Text = caption, AutoSize = true });
            column.Controls.Add(picker);
            main.Controls.Add(column);
            main.Controls.Add(meter);
            return meter;
        }
        Section(main, "Signal report");
        var sent = MeterRow("RST sent", "RstStyleSent", q.RstSent);
        var received = MeterRow("RST received", "RstStyleReceived", q.RstReceived);
        Section(main, "Location and remarks");
        var name = Field(main, "Name", q.Name);
        var country = Row(main, "Country", new CountryBox(q.Country), q.Country);
        var qth = Choice(main, "QTH", q.Qth);
        var grid = Field(main, "Grid square", q.GridSquare);
        var latitude = Field(main, "Latitude", Geo.Show(q.Lat, true));
        var longitude = Field(main, "Longitude", Geo.Show(q.Lon, false));
        var (shownLat, shownLon) = (latitude.Text, longitude.Text);
        var comment = Field(main, "Comment", q.Comment);
        var notes = Row(main, "Notes", new TextBox { Multiline = true, Height = 50 }, q.Notes);

        // Tab 2: equipment, power and how the signal got there.
        var station = Page("Station and activity");
        var hasEnd = new CheckBox { Text = "Record an end time", AutoSize = true, Checked = q.EndUtc is not null };
        station.Controls.Add(hasEnd);
        station.SetColumnSpan(hasEnd, 2);
        Caption(station, "End time");
        var end = new TimeCard(zone, q.EndUtc ?? q.StartUtc) { Enabled = hasEnd.Checked };
        station.Controls.Add(end);
        hasEnd.CheckedChanged += (_, _) => end.Enabled = hasEnd.Checked;
        Section(station, "Radio and path");
        var submode = Choice(station, "Submode", q.Submode, "USB", "LSB", "FT4", "PSK31", "DSTAR", "DMR", "C4FM");
        var txPower = Field(station, "TX power (W)", Show(q.TxPowerWatts));
        var rxPower = Field(station, "Their power (W)", Show(q.RxPowerWatts));
        var rig = Choice(station, "My rig", q.MyRig, store.Lookup("Rig").ToArray());
        var antenna = Choice(station, "My antenna", q.MyAntenna, store.Lookup("Antenna").ToArray());
        var prop = Choice(station, "Propagation", q.PropagationMode, "F2", "ES", "TR", "MS", "AUR", "EME", "SAT", "RPT");
        var satellite = Choice(station, "Satellite", q.SatelliteName, "ARISS", "SO-50", "AO-123", "RS-44", "AO-7", "JO-97");
        Section(station, "Activity references");
        var pota = Field(station, "Their POTA ref", q.PotaRef);
        var sota = Field(station, "Their SOTA ref", q.SotaRef);
        var myPota = Field(station, "My POTA ref", q.MyPotaRef);
        var mySota = Field(station, "My SOTA ref", q.MySotaRef);
        var iota = Field(station, "IOTA", q.Iota);
        var cqZone = Field(station, "CQ zone", Show(q.CqZone));
        var ituZone = Field(station, "ITU zone", Show(q.ItuZone));

        // Tab 3: confirmations and contest exchange.
        var extra = Page("QSL and contest");
        string[] status = { "", "Y", "N", "R", "Q", "I" };
        Section(extra, "Confirmations");
        var qslSent = Choice(extra, "QSL card sent", q.QslSent, status);
        var qslGot = Choice(extra, "QSL card received", q.QslReceived, status);
        var lotwSent = Choice(extra, "LoTW sent", q.LotwSent, status);
        var lotwGot = Choice(extra, "LoTW received", q.LotwReceived, status);
        var eqslSent = Choice(extra, "eQSL sent", q.EqslSent, status);
        var eqslGot = Choice(extra, "eQSL received", q.EqslReceived, status);
        Section(extra, "Contest");
        var contest = Field(extra, "Contest ID", q.ContestId);
        var serialSent = Field(extra, "Serial sent", q.SerialSent);
        var serialGot = Field(extra, "Serial received", q.SerialReceived);

        Cities.Link(country, qth, grid);
        // CW reports have a third digit for tone.
        void ToneRow() => sent.ShowTone = received.ShowTone = mode.Text.Trim().Equals("CW", StringComparison.OrdinalIgnoreCase);
        mode.TextChanged += (_, _) => ToneRow();
        ToneRow();
        mhz.TextChanged += (_, _) =>
        {
            if (Bands.FromMHz(Number(mhz.Text) ?? 0) is { } found) band.Text = found;
        };
        satellite.TextChanged += (_, _) => { if (satellite.Text != "") prop.Text = "SAT"; };

        var bar = new FlowLayoutPanel { Dock = DockStyle.Bottom, Height = 46, FlowDirection = FlowDirection.RightToLeft, Padding = new Padding(6) };
        var cancel = new Button { Text = "Cancel", DialogResult = DialogResult.Cancel };
        var save = new Button { Text = "Save" };
        bar.Controls.Add(cancel);
        bar.Controls.Add(save);
        Controls.Add(tabs);
        Controls.Add(bar);
        CancelButton = cancel;
        AcceptButton = save;

        save.Click += (_, _) =>
        {
            var badNumber = new[] { mhz.Text, txPower.Text, rxPower.Text, cqZone.Text, ituZone.Text }
                .Any(s => s.Trim() != "" && Number(s) is null);
            var hasPosition = latitude.Text.Trim() != "" || longitude.Text.Trim() != "";
            var lat = Geo.Parse(latitude.Text, true);
            var lon = Geo.Parse(longitude.Text, false);
            if (hasPosition && (lat is null || lon is null))
            {
                Dialog.Show(this, "Enter both latitude (-90 to 90) and longitude (-180 to 180), or leave both blank.");
                return;
            }
            if (badNumber || (hasEnd.Checked && end.Utc < start.Utc) ||
                call.Text.Trim() == "" || mode.Text.Trim() == "" || (mhz.Text.Trim() == "" && band.Text.Trim() == ""))
            {
                Dialog.Show(this, "Check the callsign, mode, frequency or band, power and zones. The end time cannot be before the start.");
                return;
            }

            q.StartUtc = start.Utc;
            q.EndUtc = hasEnd.Checked ? end.Utc : null;
            q.Call = call.Text.Trim().ToUpperInvariant();
            q.Mode = mode.Text.Trim().ToUpperInvariant();
            q.FrequencyMHz = Number(mhz.Text);
            q.Band = OrNull(band.Text);
            q.Submode = OrNull(submode.Text);
            q.RstSent = OrNull(sent.Text);
            q.RstReceived = OrNull(received.Text);
            q.Name = OrNull(name.Text);
            q.Country = OrNull(country.Text);
            q.Qth = OrNull(qth.Text);
            q.GridSquare = OrNull(grid.Text);
            // Untouched boxes keep the imported text exactly.
            if (latitude.Text != shownLat) q.Lat = lat is { } y ? Geo.ToAdif(y, true) : null;
            if (longitude.Text != shownLon) q.Lon = lon is { } x ? Geo.ToAdif(x, false) : null;
            if (q.GridSquare is null && lat is { } a && lon is { } b) q.GridSquare = Sky.Locator(a, b);
            q.Comment = OrNull(comment.Text);
            q.Notes = OrNull(notes.Text);
            q.TxPowerWatts = Number(txPower.Text);
            q.RxPowerWatts = Number(rxPower.Text);
            q.MyRig = OrNull(rig.Text);
            q.MyAntenna = OrNull(antenna.Text);
            q.PropagationMode = OrNull(prop.Text);
            q.SatelliteName = OrNull(satellite.Text);
            q.PotaRef = OrNull(pota.Text);
            q.SotaRef = OrNull(sota.Text);
            q.MyPotaRef = OrNull(myPota.Text);
            q.MySotaRef = OrNull(mySota.Text);
            q.Iota = OrNull(iota.Text);
            q.CqZone = (int?)Number(cqZone.Text);
            q.ItuZone = (int?)Number(ituZone.Text);
            q.QslSent = OrNull(qslSent.Text);
            q.QslReceived = OrNull(qslGot.Text);
            q.LotwSent = OrNull(lotwSent.Text);
            q.LotwReceived = OrNull(lotwGot.Text);
            q.EqslSent = OrNull(eqslSent.Text);
            q.EqslReceived = OrNull(eqslGot.Text);
            q.ContestId = OrNull(contest.Text);
            q.SerialSent = OrNull(serialSent.Text);
            q.SerialReceived = OrNull(serialGot.Text);

            try
            {
                if (existing is not null) store.Update(q);
                else if (store.Add(new[] { q }) == 0)
                {
                    Dialog.Show(this, "That contact is already in the log.");
                    return;
                }
                SavedId = q.Id;
                DialogResult = DialogResult.OK;
            }
            catch (Exception e) { Dialog.Show(this, e.Message); }
        };
        Theme.Decorate(this, store);
    }
}
