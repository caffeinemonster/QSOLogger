using System.Drawing.Drawing2D;
using QsoLogger.Core;

namespace QsoLogger.App;

// Which card the world view is showing, and what goes on contact and country cards.
public sealed partial class GlobeForm
{
    // Two places for cards: one that follows the mouse (or an arrival alert), and one pinned satellite.
    private Func<InfoCard>? _content;          // rebuilt each frame, so live figures stay live
    private string _cardKey = "";
    private PointF _anchor;
    private bool _docked, _timed;              // docked: no dot to sit beside; timed: an arrival alert
    private double _until;
    private Rectangle _cardBox, _pinBox;
    private Point _mouse = new(-100, -100);
    private bool _cards = true, _alertsOn, _wasInRange;
    private double? _alertRange;               // saved distance; null means "above the horizon"
    private SatelliteAlert? _satellite, _pinnedSatellite;

    private bool CardOpen => _content is not null && Seconds < _until;
    // The satellite list in the bottom right gives way to a card sitting there.
    private bool AlertShowing => _pinnedSatellite is not null || (CardOpen && _docked);

    private static GraphicsPath Rounded(Rectangle r, int corner) => InfoCard.Rounded(r, corner);

    private void CloseCard()
    {
        (_content, _satellite, _timed, _docked, _cardKey) = (null, null, false, false, "");
        _cardBox = Rectangle.Empty;
    }

    // Used when the view moves: an arrival alert stays, a hover card goes.
    private void CloseHoverCard()
    {
        if (!_timed) CloseCard();
    }

    private void Open(string key, Func<InfoCard> content, PointF anchor, SatelliteAlert? satellite = null)
    {
        CloseCard();
        (_cardKey, _content, _anchor, _satellite, _until) = (key, content, anchor, satellite, Seconds + 2);
    }

    /// <summary>An arrival alert, shown beside its satellite. Always handled on this view.</summary>
    internal bool ShowAlert(SatelliteAlert alert)
    {
        if (_pinnedSatellite?.Id == alert.Id) return true;   // already on screen
        Open(alert.Id, alert.Card, PointF.Empty, alert);
        (_timed, _until) = (true, Seconds + 30);
        return true;
    }

    // Ground distance test against the alert circle, or the horizon if that is the setting.
    private bool InAlertRange((double Lat, double Lon, double Height) p) =>
        _alertsOn && _home is { } home &&
        Angle(home.Lat, home.Lon, p.Lat, p.Lon) * KmPerDegree <= (_alertRange ?? Math.Acos(1 / p.Height) * 6371);

    // Pinning is offered only when the orbit on screen passes through the alert range.
    private bool CanPin(SatelliteAlert alert) =>
        alert.Active(_alertRange) ? _alertsOn
            : _tracks.Any(t => t.Key.Id == alert.Id && t.Value.Any(InAlertRange));

    // The thing under the mouse: its key, or null. Contacts are drawn over countries, so they win.
    private (string Key, PointF At, Qso? Qso, string Text)? Under()
    {
        foreach (var h in Enumerable.Reverse(_hover))
        {
            if (Math.Abs(h.At.X - _mouse.X) >= 8 || Math.Abs(h.At.Y - _mouse.Y) >= 8) continue;
            var key = h.Qso?.Id.ToString() ?? _satellites.FirstOrDefault(s => h.Text.StartsWith(s.Label + "\n"))?.Id ?? h.Text;
            return (key, h.At, h.Qso, h.Text);
        }
        return null;
    }

    private void CardMouseMove(Point at, Control canvas)
    {
        _mouse = at;
        canvas.Cursor = Cursors.Default;
        var (font, small, _) = CardFonts();
        if (_pinBox.Contains(at))   // the pinned card sits over whatever is beneath it
        {
            if (InfoCard.CloseBox(_pinBox).Contains(at) || InfoCard.PinBox(_pinBox, small).Contains(at)) canvas.Cursor = Cursors.Hand;
        }
        // The margin bridges the gap between a dot and its card.
        else if (CardOpen && Rectangle.Inflate(_cardBox, 22, 22).Contains(at))
        {
            if (InfoCard.CloseBox(_cardBox).Contains(at) || (_satellite is not null && InfoCard.PinBox(_cardBox, small).Contains(at)) ||
                (_satellite is null && InfoCard.ActionBox(_cardBox, font, small).Contains(at))) canvas.Cursor = Cursors.Hand;
        }
        else if (_cards && Under() is { } near && !(near.Key == _cardKey && CardOpen) && near.Key != _pinnedSatellite?.Id)
            OpenFor(near.Key, near.At, near.Qso, near.Text);
        canvas.Invalidate();
    }

    private void OpenFor(string key, PointF at, Qso? q, string text)
    {
        if (q is not null)
        {
            var card = ContactInfo(q);
            Open(key, () => card, at);
        }
        else if (text.StartsWith("country:"))
        {
            var card = CountryInfo(text, at);
            Open(key, () => card, at);
        }
        else if (_home is { } home && _satellites.FirstOrDefault(s => s.Id == key) is { } sat)
        {
            var alert = SatelliteWatch.Build(_store.Settings(), sat, home, 0);
            Open(key, alert.Card, at, alert);
        }
    }

    // Clicks on a card stay on the card.
    private bool ClickCard(Point at)
    {
        var (font, small, _) = CardFonts();
        if (_pinBox.Contains(at))
        {
            if (InfoCard.CloseBox(_pinBox).Contains(at) || InfoCard.PinBox(_pinBox, small).Contains(at))
                (_pinnedSatellite, _pinBox) = (null, Rectangle.Empty);
            return true;
        }
        if (!CardOpen || !_cardBox.Contains(at)) return false;
        if (InfoCard.CloseBox(_cardBox).Contains(at)) CloseCard();
        else if (_satellite is { } alert && CanPin(alert) && InfoCard.PinBox(_cardBox, small).Contains(at))
        {
            (_pinnedSatellite, _wasInRange) = (alert, alert.Active(_alertRange));
            CloseCard();
        }
        else if (Guid.TryParse(_cardKey, out var id) && InfoCard.ActionBox(_cardBox, font, small).Contains(at))
            BeginInvoke(new Action(() => EditContact(id)));
        return true;
    }

    // Opens the log at this contact with the edit form showing, then reloads the map.
    private void EditContact(Guid id)
    {
        CloseCard();
        using (var browser = new MainForm(_store, id))
            browser.ShowDialog(TopLevelControl as Form ?? this);
        LoadContacts();
    }

    private static (Font, Font, Font) CardFonts() => (UiFont.World(-1), UiFont.World(-2), UiFont.World(4, FontStyle.Bold));

    private void DrawCard(Graphics g, Size size)
    {
        DrawFloating(g, size);
        DrawPinned(g, size);   // drawn last, so it is always readable
    }

    private Rectangle BottomRight(Size size, int width, int height) =>
        new(Math.Max(6, size.Width - width - 12), Math.Max(6, size.Height - height - 30), width, height);   // leaves the version number clear

    private void PaintCard(Graphics g, InfoCard card, Rectangle box, bool? pinned)
    {
        var (font, small, title) = CardFonts();
        using var shadow = new SolidBrush(Color.FromArgb(90, 0, 0, 0));
        g.FillRectangle(shadow, box.X + 5, box.Y + 7, box.Width, box.Height);
        card.Draw(g, box, font, small, title, pinned, _mouse);
    }

    private void DrawFloating(Graphics g, Size size)
    {
        // Hover cards stay while the mouse is on them or their subject.
        if (CardOpen && !_timed && (Rectangle.Inflate(_cardBox, 22, 22).Contains(_mouse) || Under()?.Key == _cardKey))
            _until = Seconds + 2.5;
        if (_timed && _cardBox.Contains(_mouse)) _until = Math.Max(_until, Seconds + 3);
        if (!CardOpen)
        {
            _cardBox = Rectangle.Empty;
            return;
        }
        if (_timed)   // follow the satellite; if it is round the back, use the corner
        {
            var dot = _hover.FirstOrDefault(h => h.Qso is null &&
                _satellites.Any(s => s.Id == _cardKey && h.Text.StartsWith(s.Label + "\n")));
            (_anchor, _docked) = (dot.At, dot.Text is null);
        }

        var (font, small, title) = CardFonts();
        var card = _content!();
        var (width, height) = (card.Width(font), card.Height(font, small, title));
        if (_docked) _cardBox = BottomRight(size, width, height);
        else
        {
            var minX = _about is null ? 6 : 316;   // stay clear of the description panel
            var x = (int)_anchor.X + 18;
            if (x + width > size.Width - 6) x = (int)_anchor.X - 18 - width;
            x = Math.Clamp(x, minX, Math.Max(minX, size.Width - width - 6));
            var y = Math.Clamp((int)_anchor.Y - 30, 6, Math.Max(6, size.Height - height - 6));
            _cardBox = new Rectangle(x, y, width, height);
        }

        PaintCard(g, card, _cardBox, _satellite is { } alert && CanPin(alert) ? false : null);
        if (!_docked)
        {
            using var ring = new Pen(_theme.Accent, 1.5f);
            g.DrawEllipse(ring, _anchor.X - 10, _anchor.Y - 10, 20, 20);   // marks the subject
        }
    }

    private void DrawPinned(Graphics g, Size size)
    {
        if (_pinnedSatellite is { } alert)
        {
            var inRange = alert.Active(_alertRange);
            _wasInRange |= inRange;
            // Released when the pass is over, or if the orbit no longer reaches the circle.
            if (!inRange && (_wasInRange || !CanPin(alert)))
            {
                _pinnedSatellite = null;
                ShowHint("Pass ended");
            }
        }
        if (_pinnedSatellite is null)
        {
            _pinBox = Rectangle.Empty;
            return;
        }
        var (font, small, title) = CardFonts();
        var card = _pinnedSatellite.Card();
        _pinBox = BottomRight(size, card.Width(font), card.Height(font, small, title));
        PaintCard(g, card, _pinBox, true);
    }

    private static string Km(double km) => $"{km:N0} km";

    private InfoCard ContactInfo(Qso q)
    {
        var card = new InfoCard { Kicker = "CONTACT", Title = q.Call, Flag = Countries.Flag(q.Country), Action = "✎  Edit contact" };
        var time = q.StartUtc.UtcDateTime;
        if (_home is { } home && Sky.Place(q.Lat, q.Lon, q.GridSquare) is { } there)
        {
            var km = Angle(home.Lat, home.Lon, there.Lat, there.Lon) * KmPerDegree;
            var bearing = Bearing(home, there.Lat, there.Lon);
            card.Plot = InfoCard.Compass(bearing, km, Rst.Colour(q.RstReceived));
            card.Stats.Add(("Bearing", $"{bearing:000}°"));
            card.Stats.Add(("Distance", Km(km)));
            card.Stats.Add(("Long path", $"{(bearing + 180) % 360:000}° {Km(360 * KmPerDegree - km)}"));
        }
        var days = (int)(DateTime.UtcNow.Date - time.Date).TotalDays;
        card.Stats.Add(("Date", time.ToString("dd MMM yyyy")));
        card.Stats.Add(("UTC", time.ToString("HH:mm")));
        card.Stats.Add(("Age", days <= 0 ? "today" : days == 1 ? "1 day" : $"{days:N0} days"));

        void Add(string label, string? value)
        {
            if (!string.IsNullOrWhiteSpace(value)) card.Grid.Add((label, value));
        }
        Add("Band", q.Band);
        Add("Mode", q.Mode);
        Add("MHz", q.FrequencyMHz?.ToString());
        Add("Grid", q.GridSquare);
        Add("Power", q.TxPowerWatts is { } tx ? $"{tx} W" : null);
        Add("Theirs", q.RxPowerWatts is { } rx ? $"{rx} W" : null);
        Add("Name", q.Name);
        Add("QTH", q.Qth);
        if (!string.IsNullOrWhiteSpace(q.Comment)) card.Lines.Add(q.Comment);
        card.Highlight.Add(($"Sent {q.RstSent ?? "--"}", Rst.OnSurface(Rst.Colour(q.RstSent))));
        card.Highlight.Add(($"Received {q.RstReceived ?? "--"}", Rst.OnSurface(Rst.Colour(q.RstReceived))));

        var same = _store.All().Where(o => o.Call.Equals(q.Call, StringComparison.OrdinalIgnoreCase)).ToList();
        card.Footer = same.Count < 2 ? "Your only contact with this station so far"
            : $"Worked {same.Count} times · {same.Select(o => o.Band).Distinct().Count()} band(s) · first {same.Min(o => o.StartUtc):dd MMM yyyy}";
        return card;
    }

    private InfoCard CountryInfo(string text, PointF at)
    {
        var parts = text.Split(':', 3);
        var (code, name) = (parts[1], parts[2]);
        // The UK is one country on the map but four in the flag list.
        var names = Countries.All.Where(n => n.Code == code || (code == "gb" && n.Code.StartsWith("gb-")))
            .Select(n => n.Name).Append(name).ToHashSet(StringComparer.OrdinalIgnoreCase);
        var mine = _placed.Select(p => p.Qso).Where(c => c.Country is not null && names.Contains(c.Country)).ToList();
        var card = new InfoCard { Kicker = "COUNTRY", Title = name, Flag = names.Select(Countries.Flag).FirstOrDefault(f => f is not null) };
        if (_home is { } home && Map.Value.Countries.FirstOrDefault(a => a.Name == name) is { } area)
        {
            var km = Angle(home.Lat, home.Lon, area.Lat, area.Lon) * KmPerDegree;
            var bearing = Bearing(home, area.Lat, area.Lon);
            card.Plot = InfoCard.Compass(bearing, km, Theme.Active.Accent);
            card.Stats.Add(("Bearing", $"{bearing:000}°"));
            card.Stats.Add(("Distance", Km(km)));
        }
        card.Stats.Add(("Code", code.ToUpperInvariant()));
        card.Stats.Add(("Towns", $"{Cities.Count(code)} stored"));
        card.Grid.Add(("Contacts", mine.Count.ToString()));
        card.Grid.Add(("Stations", mine.Select(c => c.Call).Distinct().Count().ToString()));
        if (mine.Count > 0)
        {
            card.Grid.Add(("First", mine.Min(c => c.StartUtc).ToString("dd MMM yy")));
            card.Grid.Add(("Last", mine.Max(c => c.StartUtc).ToString("dd MMM yy")));
            card.Lines.Add("Bands: " + string.Join(" ", mine.Select(c => c.Band).Where(b => b is not null).Distinct()));
            card.Lines.Add("Modes: " + string.Join(" ", mine.Select(c => c.Mode).Distinct()));
        }
        card.Footer = "Counts your contacts shown with a position on the map";
        return card;
    }
}
