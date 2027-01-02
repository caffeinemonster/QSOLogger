using System.Drawing.Drawing2D;
using System.Drawing.Imaging;
using System.Globalization;
using System.Runtime.InteropServices;
using System.Text.Json;
using QsoLogger.Core;

namespace QsoLogger.App;

/// <summary>Sky-watching style world view. Embedded it is fixed; on its own you can drag to rotate.</summary>
public sealed partial class GlobeForm : Form
{
    private static readonly HttpClient Http = new() { Timeout = TimeSpan.FromSeconds(10) };
    private readonly LogStore _store;
    private readonly GlobeRenderer _renderer = new();
    private readonly List<(PointF At, Qso? Qso, string Text)> _hover = new();   // things with a pop-up card
    private readonly Dictionary<Satellite, (double Lat, double Lon, double Height)[]> _tracks = new();
    private readonly System.Windows.Forms.Timer _timer = new() { Interval = 125 };
    private readonly Random _random = new();
    private List<(double Lat, double Lon, Qso Qso)> _placed = new();
    private List<(double Lat, double Lon, Qso Qso)> _contacts = new();
    private string _show;
    private bool _lines, _rings, _stream, _borders, _zones;
    private DateTime _filtered;
    private readonly (double Lat, double Lon)? _home;
    private double _lat0 = 30, _lon0, _kp = 2, _sfi;
    private string _source = "Kp is a placeholder until downloaded or entered";
    private DateTime _rendered;
    private Point _drag;
    private float _zoom = 1;          // 1 = whole globe
    private double _extent = 1.08;    // bitmap coverage used for the last render
    private readonly bool _labelCall, _labelTown, _labelGrid, _labelDistance;
    private int _tick;
    private bool _aurora = true, _meteors = true, _paths = true, _sats = true, _info = true, _stars = true;
    private List<Satellite> _satellites = new();
    private Dictionary<string, List<string>> _frequencies = new();
    private readonly string? _about;
    private readonly Theme _theme;
    private readonly List<(PointF From, int Born)> _streaks = new();

    private sealed class Canvas : Panel
    {
        public Canvas()
        {
            DoubleBuffered = true;
            ResizeRedraw = true;
            SetStyle(ControlStyles.Selectable, true);   // so it can receive the mouse wheel
        }
    }

    public GlobeForm(LogStore store, bool embedded = false, string? about = null)
    {
        _store = store;
        _about = about;
        _theme = Theme.Current(store);   // also loads the fonts
        Text = "World view";
        Icon = Icon.ExtractAssociatedIcon(Application.ExecutablePath);
        ClientSize = new Size(1360, 760);
        StartPosition = FormStartPosition.CenterParent;

        var settings = store.Settings();
        bool Shows(string key) => settings.GetValueOrDefault(key) != "false";
        _aurora = Shows("WvAurora");
        _meteors = Shows("WvMeteors");
        _paths = Shows("WvContacts");
        _sats = Shows("WvSatellites");
        _info = Shows("WvInfo");
        _stars = Shows("WvStars");
        _home = Sky.Place(settings.GetValueOrDefault("MyLat"), settings.GetValueOrDefault("MyLon"), settings.GetValueOrDefault("MyGrid"));
        var start = Start();
        _lat0 = start.Lat;
        _lon0 = start.Lon;
        _labelCall = Shows("WvLabelCall");
        _labelDistance = settings.GetValueOrDefault("WvLabelDistance") == "true";
        _labelTown = settings.GetValueOrDefault("WvLabelTown") == "true";
        _labelGrid = settings.GetValueOrDefault("WvLabelGrid") == "true";
        LoadContacts();
        // The start screen stays uncluttered unless the user asks for cards there.
        _cards = Shows("WvCards") && (!embedded || settings.GetValueOrDefault("WvCardsStart") == "true");
        _show = ContactFilter.Saved(settings);
        _lines = Shows("WvLines");
        _rings = Shows("WvRings");
        _stream = Shows("WvStream");
        _radar = Shows("WvRadar");
        _borders = Shows("WvBorders");
        _zones = settings.GetValueOrDefault("WvZones") == "true";
        _latLong = Shows("WvLatLong");
        _alertsOn = !embedded && settings.GetValueOrDefault("SatAlert") == "true";
        _alertRange = SatelliteWatch.Kilometres(settings.GetValueOrDefault("SatAlertRange"));
        if (settings.GetValueOrDefault("SatAlert") == "true")
            _alertKm = SatelliteWatch.Kilometres(settings.GetValueOrDefault("SatAlertRange"));
        _barInFullScreen = Shows("WvFullScreenBar");
        _trackGlow = Shows("SatTrackGlow");
        if (double.TryParse(settings.GetValueOrDefault("Kp"), NumberStyles.Float, CultureInfo.InvariantCulture, out var kp))
        {
            _kp = kp;
            _source = "Last saved values";
        }
        double.TryParse(settings.GetValueOrDefault("Sfi"), NumberStyles.Float, CultureInfo.InvariantCulture, out _sfi);

        var canvas = new Canvas { Dock = DockStyle.Fill, BackColor = Color.FromArgb(3, 5, 12) };
        canvas.Paint += (_, e) =>
        {
            Draw(e.Graphics, canvas.ClientSize);
            DrawCard(e.Graphics, canvas.ClientSize);
            DrawHint(e.Graphics, canvas.ClientSize);
            if (_fullScreen || _capturing) DrawVersion(e.Graphics, canvas.ClientSize);
            DrawBarTip(e.Graphics, canvas.ClientSize);
        };
        canvas.MouseDown += (_, e) =>
        {
            _drag = e.Location;
            if (ClickCard(e.Location)) { canvas.Invalidate(); return; }
        };
        canvas.MouseMove += (_, e) =>
        {
            if (embedded || e.Button != MouseButtons.Left || _cardBox.Contains(_drag)) return;
            CloseCard();
            _lon0 -= (e.X - _drag.X) * 0.4 / _zoom;
            _lat0 = Math.Clamp(_lat0 + (e.Y - _drag.Y) * 0.4 / _zoom, -89, 89);
            _drag = e.Location;
            _rendered = default;
        };

        void Zoom(float factor)
        {
            CloseHoverCard();
            _zoom = Math.Clamp(_zoom * factor, 1, 20);
            _rendered = default;
            canvas.Invalidate();
        }
        void Home()
        {
            CloseHoverCard();
            (_lat0, _lon0) = Start();
            _zoom = 1;
            _rendered = default;
            canvas.Invalidate();
        }
        if (!embedded)
        {
            canvas.MouseEnter += (_, _) => canvas.Focus();
            canvas.MouseWheel += (_, e) => Zoom(e.Delta > 0 ? 1.25f : 0.8f);
            canvas.DoubleClick += (_, _) => { if (!_cardBox.Contains(_mouse)) Home(); };
        }

        var bar = new ToolStrip { Dock = DockStyle.Bottom };
        var addButton = new ToolStripButton("+ Add contact") { Tag = "primary" };
        addButton.Click += (_, _) => AddContact();
        bar.Items.Add(addButton);
        bar.Items.Add("Zoom +", null, (_, _) => Zoom(1.25f));
        bar.Items.Add("Zoom -", null, (_, _) => Zoom(0.8f));
        bar.Items.Add("Reset view", null, (_, _) => Home());
        bar.Items.Add("Full screen", null, (_, _) => SetFullScreen(!_fullScreen));
        void Toggle(string text, bool on, Action<bool> set)
        {
            var b = new ToolStripButton(text) { CheckOnClick = true, Checked = on };
            b.CheckedChanged += (_, _) => set(b.Checked);
            bar.Items.Add(b);
        }
        Toggle("Aurora", _aurora, on => _aurora = on);
        Toggle("Meteors", _meteors, on => _meteors = on);
        Toggle("Contacts", _paths, on => _paths = on);
        Toggle("Satellites", _sats, on => _sats = on);
        Toggle("Lines", _lines, on =>
        {
            _lines = on;
            _store.SaveSettings(new Dictionary<string, string> { ["WvLines"] = on ? "true" : "false" });
        });
        void Animation(string text, string key, bool on, Action<bool> set) => Toggle(text, on, value =>
        {
            set(value);
            _timer.Interval = _rings || _stream || _radar ? 66 : 125;   // smoother only while animating
            _store.SaveSettings(new Dictionary<string, string> { [key] = value ? "true" : "false" });
        });
        Animation("Rings", "WvRings", _rings, on => _rings = on);
        Animation("Radar sweep", "WvRadar", _radar, on => _radar = on);
        Animation("Data stream", "WvStream", _stream, on => _stream = on);
        void Layer(string text, string key, bool on, Action<bool> set) => Toggle(text, on, value =>
        {
            set(value);
            _store.SaveSettings(new Dictionary<string, string> { [key] = value ? "true" : "false" });
        });
        Layer("Borders", "WvBorders", _borders, on => _borders = on);
        Layer("Lat/long", "WvLatLong", _latLong, on => _latLong = on);
        Layer("Time zones", "WvZones", _zones, on => _zones = on);
        var show = new ToolStripComboBox { DropDownStyle = ComboBoxStyle.DropDownList };
        show.Items.AddRange(ContactFilter.Options);
        show.SelectedItem = _show;
        show.SelectedIndexChanged += (_, _) =>
        {
            _show = show.Text;
            _filtered = default;
            _store.SaveSettings(new Dictionary<string, string> { ["WvShow"] = _show });
        };
        bar.Items.Add(show);
        bar.Items.Add(new ToolStripSeparator());
        bar.Items.Add("Screenshot", null, (_, _) => TakeScreenshot(canvas));
        _canvas = canvas;
        bar.Items.Add("Download data", null, async (_, _) => await Download());
        var sfiBox = new ToolStripTextBox { Width = 50 };
        var kpBox = new ToolStripTextBox { Width = 40 };
        bar.Items.Add(new ToolStripLabel("SFI"));
        bar.Items.Add(sfiBox);
        bar.Items.Add(new ToolStripLabel("Kp"));
        bar.Items.Add(kpBox);
        bar.Items.Add("Set", null, (_, _) =>
        {
            if (double.TryParse(sfiBox.Text, NumberStyles.Float, CultureInfo.InvariantCulture, out var f) && f >= 0) _sfi = f;
            if (double.TryParse(kpBox.Text, NumberStyles.Float, CultureInfo.InvariantCulture, out var k) && k is >= 0 and <= 9) _kp = k;
            Save("Entered by hand");
        });

        Controls.Add(canvas);
        if (about is not null)
        {
            // A real text box over the drawn card, so the description can scroll.
            var text = new TextBox
            {
                Multiline = true, ReadOnly = true, ScrollBars = ScrollBars.Vertical, BorderStyle = BorderStyle.None,
                BackColor = Theme.Current(store).Back, ForeColor = Theme.Active.Text,
                Font = UiFont.World(), Text = about.ReplaceLineEndings(), TabStop = false
            };
            canvas.Controls.Add(text);
            Theme.Apply(text, _theme);
            text.BorderStyle = BorderStyle.None;
            text.BackColor = _theme.Back;
            void Fit() => text.SetBounds(24, 68, 268, Math.Max(40, canvas.Height - 92));
            canvas.Resize += (_, _) => Fit();
            Fit();
        }
        Controls.Add(bar);
        _bar = bar;
        if (!embedded)
        {
            // Sits under the moon, and only appears when full screen hides the toolbar.
            _floatingAdd.Click += (_, _) => AddContact();
            canvas.Controls.Add(_floatingAdd);
            Theme.Apply(_floatingAdd, _theme);
            canvas.Resize += (_, _) => _floatingAdd.Location = new Point(canvas.Width - _floatingAdd.Width - 16, 88);
        }
        if (!embedded) Shown += (_, _) => ShowHint("Press Alt + Enter for full screen");
        if (embedded)
        {
            TopLevel = false;
            FormBorderStyle = FormBorderStyle.None;
            Dock = DockStyle.Fill;
            bar.Visible = false;
        }
        _satellites = Describe(Satellite.Parse(settings.GetValueOrDefault("Tle", ""), settings.GetValueOrDefault("Satellites")), settings);
        // Roomier buttons make bigger targets and clearer blocks of colour.
        bar.GripStyle = ToolStripGripStyle.Hidden;
        bar.Padding = new Padding(6, 4, 6, 4);
        foreach (ToolStripItem item in bar.Items)
        {
            item.Margin = new Padding(2, 1, 2, 1);
            if (item is ToolStripButton) item.Padding = new Padding(6, 4, 6, 4);
            if (item is ToolStripTextBox box) box.BorderStyle = BorderStyle.FixedSingle;
        }
        Theme.Apply(bar, _theme);
        if (!embedded) Theme.Caption(this, _theme);
        Tips.Apply(this);
        UseToolIcons(bar);
        QuietTips(bar, canvas);

        // Only animate while our window is in front, so an idle app uses almost no CPU.
        _timer.Tick += (_, _) =>
        {
            if (TopLevelControl is not Form top || top.WindowState == FormWindowState.Minimized || Form.ActiveForm != top) return;
            _tick++;
            canvas.Invalidate();
        };
        canvas.MouseMove += (_, e) =>
        {
            if (e.Button == MouseButtons.None) CardMouseMove(e.Location, canvas);
        };
        canvas.MouseLeave += (_, _) => { _mouse = new Point(-100, -100); canvas.Invalidate(); };
        _timer.Interval = _rings || _stream || _radar ? 66 : 125;
        _timer.Start();
        Load += async (_, _) => await Download();
        Disposed += (_, _) => { _timer.Dispose(); _renderer.Dispose(); _borderPath.Dispose(); _zonePath.Dispose(); _gridPath.Dispose(); };
    }

    // Centre on the user's own grid square; without one, guess longitude from the PC's time zone.
    private (double Lat, double Lon) Start() =>
        _home ?? (30, TimeZoneInfo.Local.BaseUtcOffset.TotalHours * 15);

    // Every contact with a position or grid square, newest first; the filter picks from these.
    private void LoadContacts()
    {
        _placed = _store.All()
            .Select(q => (Place: Sky.Place(q.Lat, q.Lon, q.GridSquare), Qso: q))
            .Where(x => x.Place.HasValue)
            .Select(x => (x.Place!.Value.Lat, x.Place!.Value.Lon, x.Qso))
            .ToList();
        _filtered = default;   // re-apply the filter on the next frame
    }

    // Puts downloaded frequencies (or just the name, if hidden) on each satellite.
    private List<Satellite> Describe(List<Satellite> list, IReadOnlyDictionary<string, string> settings)
    {
        var show = settings.GetValueOrDefault("WvSatFreq") != "false";
        _frequencies = show ? Transmitters.Saved(settings) : new();
        return list.Select(s => s with
        {
            Label = !show ? s.Name : _frequencies.TryGetValue(s.Id, out var links) ? $"{s.Name}  {links[0]}" : s.Label
        }).ToList();
    }

    // Distance from your grid square, when that label is switched on.
    private string? DistanceLabel(double lat, double lon) =>
        _labelDistance && _home is { } home ? $"{Angle(home.Lat, home.Lon, lat, lon) * KmPerDegree:N0} km" : null;

    private void Save(string source)
    {
        _source = $"{source} {DateTime.UtcNow:HH:mm} UTC";
        _store.SaveSettings(new Dictionary<string, string>
        {
            ["Kp"] = _kp.ToString(CultureInfo.InvariantCulture),
            ["Sfi"] = _sfi.ToString(CultureInfo.InvariantCulture)
        });
    }

    // Orbit data is cached and fetched at most every 12 hours, to go easy on CelesTrak.
    private async Task DownloadOrbits()
    {
        var saved = _store.Settings();
        if (_satellites.Count > 0 && DateTime.TryParse(saved.GetValueOrDefault("TleTime"), CultureInfo.InvariantCulture,
                DateTimeStyles.RoundtripKind, out var at) && DateTime.UtcNow - at < TimeSpan.FromHours(12)) return;
        try
        {
            var text = await Http.GetStringAsync("https://celestrak.org/NORAD/elements/gp.php?GROUP=amateur&FORMAT=tle");
            var list = Satellite.Parse(text, saved.GetValueOrDefault("Satellites"));
            if (IsDisposed || list.Count == 0) return;
            _satellites = Describe(list, saved);
            _store.SaveSettings(new Dictionary<string, string> { ["Tle"] = text, ["TleTime"] = DateTime.UtcNow.ToString("O") });
        }
        catch (Exception e) when (e is HttpRequestException or TaskCanceledException or FormatException) { }
    }

    private async Task Download()
    {
        await DownloadOrbits();
        if (IsDisposed) return;
        static async Task<double> Latest(string url, string key)
        {
            using var doc = JsonDocument.Parse((await Http.GetStringAsync(url)).TrimEnd('\0'));
            var row = doc.RootElement[doc.RootElement.GetArrayLength() - 1];
            return row.EnumerateObject().First(p => p.Name.Equals(key, StringComparison.OrdinalIgnoreCase)).Value.GetDouble();
        }
        try
        {
            const string root = "https://services.swpc.noaa.gov/products/";
            var kp = await Latest(root + "noaa-planetary-k-index.json", "Kp");
            var sfi = await Latest(root + "summary/10cm-flux.json", "flux");
            if (IsDisposed) return;
            _kp = kp;
            _sfi = sfi;
            Save("NOAA SWPC, fetched");
        }
        catch (Exception e) { _source = "Download failed: " + e.Message; }
    }

    private PointF? Project(double lat, double lon, PointF centre, float radius, double height = 1)
    {
        double p = lat * Sky.Rad, p0 = _lat0 * Sky.Rad, d = (lon - _lon0) * Sky.Rad;
        var x = Math.Cos(p) * Math.Sin(d) * height;
        var y = (Math.Cos(p0) * Math.Sin(p) - Math.Sin(p0) * Math.Cos(p) * Math.Cos(d)) * height;
        // Hidden only if it is on the far side AND behind the disc: high things show past the edge.
        if (Math.Sin(p0) * Math.Sin(p) + Math.Cos(p0) * Math.Cos(p) * Math.Cos(d) < 0 && x * x + y * y < 1) return null;
        return new PointF(centre.X + (float)(x * radius), centre.Y - (float)(y * radius));
    }

    private void Draw(Graphics g, Size size)
    {
        var now = DateTime.UtcNow;
        _hover.Clear();
        // Refresh the selection twice a minute, so time ranges stay current.
        if ((now - _filtered).TotalSeconds > 30)
        {
            _contacts = ContactFilter.Apply(_placed, x => x.Qso.StartUtc, _show, now)
                .Reverse()   // oldest first, so the newest contact is drawn on top
                .ToList();
            _filtered = now;
        }
        g.SmoothingMode = SmoothingMode.AntiAlias;

        if (size.Width < 1 || size.Height < 1) return;
        using (var sky = new LinearGradientBrush(new Rectangle(Point.Empty, size),
                   Color.FromArgb(2, 3, 10), Color.FromArgb(12, 18, 40), 70f))
            g.FillRectangle(sky, 0, 0, size.Width, size.Height);
        var stars = new Random(1);
        for (var i = 0; _stars && i < 400; i++)
        {
            var glow = 90 + (int)(80 * Math.Sin(_tick * 0.08 + i)) + stars.Next(60);
            using var star = new SolidBrush(Color.FromArgb(Math.Clamp(glow, 30, 230), 210, 225, 255));
            var width = i % 37 == 0 ? 2.5f : 1.2f;
            g.FillEllipse(star, stars.Next(size.Width), stars.Next(size.Height), width, width);
        }

        var left = _about is null ? 0 : 310;
        var radius = Math.Max(50, Math.Min(size.Width - left, size.Height) * 0.38f) * _zoom;
        var c = new PointF(left + (size.Width - left) / 2f, size.Height / 2f);
        g.InterpolationMode = InterpolationMode.Bilinear;   // cheap enough to animate
        // Only render what can be seen: when zoomed, the bitmap covers just the window.
        var extent = Math.Min(1.08, (Math.Max(size.Width, size.Height) / 2.0 + 20) / radius);
        // The sun moves slowly, so relight the globe and recompute orbits only every 30 seconds.
        if ((now - _rendered).TotalSeconds > 30 || Math.Abs(extent - _extent) > 0.001)
        {
            _renderer.Render((_lat0, _lon0, extent), Sky.SubSolar(now));
            _extent = extent;
            _tracks.Clear();
            _rendered = now;
        }
        var outer = radius * (float)extent;
        g.DrawImage(_renderer.Image, c.X - outer, c.Y - outer, outer * 2, outer * 2);
        var sun = Sky.SubSolar(now);

        DrawGraticule(g, c, radius, size);
        DrawLayers(g, c, radius, size);
        if (_aurora) DrawAurora(g, c, radius, sun);

        if (_paths)
        {
            var taken = new List<RectangleF>();   // labels already drawn, to avoid overlaps
            foreach (var contact in _contacts)
            {
                if (Project(contact.Lat, contact.Lon, c, radius) is { } dot)
                {
                    DrawNode(g, dot, contact.Qso.RstSent, contact.Qso.RstReceived);
                    _hover.Add((dot, contact.Qso, ""));

                    var label = string.Join(" · ", new[]
                    {
                        _labelCall ? contact.Qso.Call : null, _labelTown ? contact.Qso.Qth : null, _labelGrid ? contact.Qso.GridSquare : null, DistanceLabel(contact.Lat, contact.Lon)
                    }.Where(part => !string.IsNullOrEmpty(part)));
                    var box = new RectangleF(new PointF(dot.X + 5, dot.Y - 7), g.MeasureString(label, UiFont.World(-2)));
                    if (!_radar && label != "" && !taken.Any(box.IntersectsWith))
                    {
                        g.DrawString(label, UiFont.World(-2), Brushes.White, box.Location);
                        taken.Add(box);
                    }
                }
                if (_lines && _home is { } h) Path(g, h, (contact.Lat, contact.Lon), c, radius,
                    Rst.Strength(contact.Qso.RstSent), Rst.Strength(contact.Qso.RstReceived));
            }
            if (_home is { } me && Project(me.Lat, me.Lon, c, radius) is { } at)
                {
                using var homeInk = new SolidBrush(WorldColours.For(_theme).Home);
                g.FillEllipse(homeInk, at.X - 4, at.Y - 4, 8, 8);
            }
        }

        if (_paths && _home is { } origin) DrawTransmissions(g, origin, c, radius);
        if (_radar && _paths && _home is { } station) DrawRadar(g, station, c, radius);
        DrawAlertRange(g, c, radius);
        if (_sats) DrawSatellites(g, now, c, radius, size);

        var shower = Sky.NextShower(now);
        var near = (shower.Peak - now.Date).TotalDays <= 2;
        if (_meteors && _random.Next(near ? 4 : 18) == 0)
        {
            var angle = _random.NextDouble() * Math.PI * 2;
            _streaks.Add((new PointF(c.X + (float)Math.Cos(angle) * radius * 1.2f, c.Y + (float)Math.Sin(angle) * radius * 1.2f), _tick));
        }
        _streaks.RemoveAll(m => _tick - m.Born > 6);
        if (_meteors)
            foreach (var (from, born) in _streaks)
            {
                var head = new PointF(from.X + (_tick - born) * 9 + 6, from.Y + (_tick - born) * 6 + 4);
                var tail = new PointF(head.X - 36, head.Y - 24);
                using var fade = new LinearGradientBrush(tail, head, Color.Transparent, Color.FromArgb(230, 255, 250, 225));
                using var streak = new Pen(fade, 2);
                g.DrawLine(streak, tail, head);
            }

        var font = UiFont.World();
        using var ink = new SolidBrush(WorldColours.For(_theme).Hud);
        var age = Sky.MoonAge(now);
        var lit = (1 - Math.Cos(age / 29.530588853 * 2 * Math.PI)) / 2;
        var phase = lit < 0.03 ? "New" : lit > 0.97 ? "Full" : age < 14.77 ? "Waxing" : "Waning";
        var cycle = (now - new DateTime(2019, 12, 1)).TotalDays / 365.25;
        var top = 10f;   // where the band key can start
        if (_info)
        {
            // Measured, not assumed, so larger fonts push the lines below them down.
            var clock = $"{now:yyyy-MM-dd HH:mm:ss} UTC\nSubsolar {sun.Lat:0.0}°, {sun.Lon:0.0}°\n" +
                        $"Moon: {phase}, {lit:P0} lit, day {age:0.0}";
            var meteor = $"Next meteor shower: {shower.Name}, about {shower.Peak:d MMM yyyy}";
            var meteorTop = 12 + g.MeasureString(clock, font).Height;
            top = meteorTop + g.MeasureString(meteor, font).Height + 6;
            g.DrawString(clock, font, ink, left + 10, 10);
            g.DrawString(meteor, font, ink, left + 10, meteorTop);
            g.DrawString($"Solar cycle 25: year {cycle:0.0} of about 11\nSFI {(_sfi > 0 ? _sfi.ToString("0") : "--")}   Kp {_kp:0.0}\n" +
                         $"{_source}", font, ink, left + 10, size.Height - font.Height * 3 - 10);
            DrawMoon(g, new RectangleF(size.Width - 80, 16, 60, 60), age / 29.530588853);
        }
        DrawBandLegend(g, size, left, top);

        if (_about is null) return;
        var card = new RectangleF(12, 12, left - 24, size.Height - 24);
        using var shade = new SolidBrush(_theme.Back);
        using var edge = new Pen(_theme.Line);
        g.FillRectangle(shade, card);
        g.DrawRectangle(edge, card.X, card.Y, card.Width, card.Height);
        var title = UiFont.World(10, FontStyle.Bold);
        var heading = _theme.Accent;
        using var accent = new SolidBrush(heading);
        g.DrawString("QSO LOGGER", title, accent, card.X + 10, card.Y + 8);
    }

    private void DrawSatellites(Graphics g, DateTime now, PointF c, float radius, Size size)
    {
        var font = UiFont.World(-2);
        var width = _satellites.Count == 0 ? 0 : _satellites.Max(s => g.MeasureString(s.Label + "  (old orbit data)", font).Width);
        using var track = new Pen(Color.FromArgb(90, WorldColours.For(_theme).Satellite)) { DashStyle = DashStyle.Dash };
        using var satelliteInk = new SolidBrush(WorldColours.For(_theme).Satellite);
        var row = size.Height - 20 - _satellites.Count * font.Height;
        foreach (var sat in _satellites)
        {
            if (!_tracks.TryGetValue(sat, out var points))
            {
                var period = 1440 / sat.RevsPerDay;   // minutes for one orbit
                _tracks[sat] = points = Enumerable.Range(0, 181).Select(k => sat.At(now.AddMinutes(period * k / 180))).ToArray();
            }
            // Heading for your alert range? Light up the whole orbit underneath.
            var approaching = _trackGlow && points.Any(InAlertRange);
            if (approaching) DrawOrbitGlow(g, points, c, radius);
            // The stretch inside the range glows in the accent colour.
            using var reach = new Pen(Color.FromArgb(150, _theme.Accent), 2);
            PointF? last = null;
            var wasInside = false;
            foreach (var p in points)
            {
                var next = Project(p.Lat, p.Lon, c, radius, p.Height);
                var inside = _trackGlow && InAlertRange(p);
                if (last is { } from && next is { } to) g.DrawLine(inside && wasInside ? reach : track, from, to);
                (last, wasInside) = (next, inside);
            }
            var here = sat.At(now);
            if (Project(here.Lat, here.Lon, c, radius, here.Height) is { } at)
            {
                g.FillRectangle(satelliteInk, at.X - 3, at.Y - 3, 6, 6);
                if (approaching) DrawApproachMarker(g, sat, points, at, now, InAlertRange(here));
                _hover.Add((at, null, $"{sat.Label}\nAbout {(here.Height - 1) * 6378:0} km up\n{string.Join("\n", _frequencies.GetValueOrDefault(sat.Id) ?? new())}"));
                g.DrawString(sat.Name, font, Brushes.White, at.X + 5, at.Y - 7);
            }
            var old = (now - sat.Epoch).TotalDays > 7 ? "  (old orbit data)" : "";
            if (!AlertShowing) g.DrawString(sat.Label + old, font, satelliteInk, size.Width - width - 8, row);
            row += font.Height;
        }
    }

    // Left side shows the report you sent, right side the one you received, blended between.
    private static void DrawNode(Graphics g, PointF at, string? sent, string? received)
    {
        var box = new RectangleF(at.X - 6, at.Y - 6, 12, 12);
        using var blend = new LinearGradientBrush(box, Rst.Colour(sent), Rst.Colour(received), LinearGradientMode.Horizontal);
        blend.Blend = new Blend { Positions = new[] { 0f, 0.3f, 0.7f, 1f }, Factors = new[] { 0f, 0f, 1f, 1f } };
        g.FillEllipse(blend, box);
        g.DrawEllipse(Pens.Black, box);
    }

    // The app icon as vector shapes, so it is sharp at any size.
    internal static void DrawLogo(Graphics g, RectangleF box)
    {
        var state = g.Save();
        g.TranslateTransform(box.X, box.Y);
        g.ScaleTransform(box.Width / 240, box.Height / 240);
        g.TranslateTransform(-15, -3);
        using var sea = new SolidBrush(Color.FromArgb(20, 70, 130));
        using var night = new SolidBrush(Color.FromArgb(8, 20, 40));
        using var grid = new Pen(Color.FromArgb(77, 163, 255), 5);
        using var wave = new Pen(Color.FromArgb(245, 197, 66), 12) { StartCap = LineCap.Round, EndCap = LineCap.Round };
        using var dot = new SolidBrush(wave.Color);
        g.FillEllipse(sea, 20, 60, 180, 180);
        g.FillPie(night, 20, 60, 180, 180, -60, 180);
        g.DrawEllipse(grid, 70, 110, 80, 80);
        g.DrawEllipse(grid, 100, 60, 20, 180);
        g.DrawLine(grid, 20, 150, 200, 150);
        foreach (var r in new[] { 24, 49, 74 }) g.DrawArc(wave, 170 - r, 86 - r, r * 2, r * 2, -90, 90);
        g.FillEllipse(dot, 160, 76, 20, 20);
        g.Restore(state);
    }

    private void Path(Graphics g, (double Lat, double Lon) a, (double Lat, double Lon) b, PointF c, float radius,
        Color near, Color far)
    {
        // Fades along its whole length: your end is the report sent, theirs the report received.
        using var pen = new Pen(near, 2);
        static double[] V((double Lat, double Lon) p) => new[]
        {
            Math.Cos(p.Lat * Sky.Rad) * Math.Cos(p.Lon * Sky.Rad),
            Math.Cos(p.Lat * Sky.Rad) * Math.Sin(p.Lon * Sky.Rad), Math.Sin(p.Lat * Sky.Rad)
        };
        double[] u = V(a), v = V(b);
        PointF? last = null;
        var steps = _contacts.Count > 200 ? 12 : 32;   // fewer segments when the map is busy
        for (var i = 0; i <= steps; i++)
        {
            var w = u.Zip(v, (m, n) => m + (n - m) * i / 32.0).ToArray();
            var length = Math.Sqrt(w.Sum(k => k * k));
            if (length < 1e-6) return;
            var next = Project(Math.Asin(w[2] / length) / Sky.Rad, Math.Atan2(w[1], w[0]) / Sky.Rad, c, radius);
            pen.Color = Color.FromArgb(200, Rst.Mix(near, far, i / (double)steps));
            if (last is { } from && next is { } to) g.DrawLine(pen, from, to);
            last = next;
        }
    }

    // Northern hemisphere view: lit on the right while waxing.
    private static void DrawMoon(Graphics g, RectangleF box, double phase)
    {
        using var dark = new SolidBrush(Color.FromArgb(45, 48, 60));
        g.FillEllipse(dark, box);
        var half = box.Width / 2;
        var k = Math.Cos(phase * 2 * Math.PI);
        for (var row = -half; row <= half; row++)
        {
            var w = (float)Math.Sqrt(Math.Max(0, half * half - row * row));
            float left = phase < 0.5 ? (float)(w * k) : -w, right = phase < 0.5 ? w : (float)(-w * k);
            if (right > left) g.FillRectangle(Brushes.Gainsboro, box.X + half + left, box.Y + half + row, right - left, 1);
        }
    }
}
