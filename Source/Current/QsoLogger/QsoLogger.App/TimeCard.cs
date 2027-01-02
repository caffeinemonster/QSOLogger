namespace QsoLogger.App;

/// <summary>
/// Local time and UTC side by side, each with a date picker and a large readout.
/// Change either one and the other follows. UTC is what gets stored.
/// </summary>
internal sealed class TimeCard : Panel
{
    private const string Format = "yyyy-MM-dd HH:mm";
    private readonly DateBox _local = Picker(8), _utcPicker = Picker(188);
    private readonly TimeZoneInfo _zone;
    private DateTime _utc;   // keeps the original seconds until a picker is changed
    private bool _busy;

    public TimeCard(TimeZoneInfo zone, DateTimeOffset utc)
    {
        _zone = zone;
        _utc = utc.UtcDateTime;
        Size = new Size(372, 92);
        DoubleBuffered = true;
        Controls.Add(_local);
        Controls.Add(_utcPicker);
        Show(null);

        _local.ValueChanged += (_, _) =>
        {
            if (_busy) return;
            var time = Minute(_local.Value);
            if (_zone.IsInvalidTime(time)) time = time.AddHours(1);   // skipped by the clocks going forward
            _utc = TimeZoneInfo.ConvertTimeToUtc(time, _zone);
            Show(_local);
        };
        _utcPicker.ValueChanged += (_, _) =>
        {
            if (_busy) return;
            _utc = DateTime.SpecifyKind(Minute(_utcPicker.Value), DateTimeKind.Utc);
            Show(_utcPicker);
        };
    }

    public DateTimeOffset Utc => new(DateTime.SpecifyKind(_utc, DateTimeKind.Utc));

    private static DateBox Picker(int x) => new() { Location = new Point(x, 60) };

    private static DateTime Minute(DateTime t) => new(t.Year, t.Month, t.Day, t.Hour, t.Minute, 0, DateTimeKind.Unspecified);

    private DateTime Local => TimeZoneInfo.ConvertTimeFromUtc(DateTime.SpecifyKind(_utc, DateTimeKind.Utc), _zone);

    // Updates the other picker (never the one being edited) and repaints the readouts.
    private void Show(DateBox? edited)
    {
        _busy = true;
        if (edited != _local) _local.Value = Minute(Local);
        if (edited != _utcPicker) _utcPicker.Value = Minute(_utc);
        _busy = false;
        Invalidate();
    }

    protected override void OnPaint(PaintEventArgs e)
    {
        using var small = new Font("Consolas", 8);
        using var big = new Font("Consolas", 22, FontStyle.Bold);
        using var local = new SolidBrush(Theme.Active.Accent);
        using var utc = new SolidBrush(Theme.Active.Text);
        using var grey = new SolidBrush(Theme.Active.Text);
        var offset = _zone.GetUtcOffset(DateTime.SpecifyKind(_utc, DateTimeKind.Utc));
        var sign = offset < TimeSpan.Zero ? "-" : "+";
        e.Graphics.DrawString($"LOCAL  UTC{sign}{offset.Duration():hh\\:mm}", small, grey, 8, 6);
        e.Graphics.DrawString("UTC  (stored)", small, grey, 188, 6);
        e.Graphics.DrawString(Local.ToString("HH:mm"), big, local, 4, 20);
        e.Graphics.DrawString(_utc.ToString("HH:mm"), big, utc, 184, 20);
    }
}
