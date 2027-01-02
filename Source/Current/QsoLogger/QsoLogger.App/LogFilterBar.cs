using QsoLogger.Core;

namespace QsoLogger.App;

/// <summary>Search box and filters above the log. Raises Changed when the results should update.</summary>
internal sealed class LogFilterBar : FlowLayoutPanel
{
    private const string AnyBand = "All bands", AnyMode = "All modes", AnyTime = "All contacts";

    private readonly TextBox _search = new() { Width = 220, PlaceholderText = "Callsign, name, town, note..." };
    private readonly ComboBox _band = Drop(100), _mode = Drop(100), _period = Drop(140);
    // Waits for a pause in typing, so a large log is not redrawn on every key.
    private readonly System.Windows.Forms.Timer _pause = new() { Interval = 200 };
    private bool _loading;

    public event Action? Changed;
    public event Action? AddRequested;

    public LogFilterBar()
    {
        Dock = DockStyle.Top;
        AutoSize = true;   // wraps onto a second line in a narrow window
        Padding = new Padding(8, 6, 8, 6);

        _period.Items.Add(AnyTime);
        _period.Items.AddRange(ContactFilter.Options.Where(o => o.StartsWith("Last ")).ToArray<object>());
        _period.SelectedIndex = 0;

        var add = new Button { Text = "+ Add contact", AutoSize = true, Tag = "primary" };
        add.Click += (_, _) => AddRequested?.Invoke();
        Controls.Add(add);
        Add("Search", _search);
        Add("Show band", _band);
        Add("Show mode", _mode);
        Add("Period", _period);
        var clear = new Button { Text = "Clear filters", AutoSize = true };
        clear.Click += (_, _) => Clear();
        Controls.Add(clear);

        _pause.Tick += (_, _) => { _pause.Stop(); Changed?.Invoke(); };
        _search.TextChanged += (_, _) => { _pause.Stop(); if (!_loading) _pause.Start(); };
        foreach (var box in new[] { _band, _mode, _period })
            box.SelectedIndexChanged += (_, _) => { if (!_loading) Changed?.Invoke(); };
        Disposed += (_, _) => _pause.Dispose();
    }

    private static ComboBox Drop(int width) => new() { Width = width, DropDownStyle = ComboBoxStyle.DropDownList };

    private void Add(string label, Control input)
    {
        Controls.Add(new Label { Text = label, AutoSize = true, Margin = new Padding(6, 7, 2, 0) });
        Controls.Add(input);
    }

    public bool Active => _search.Text.Trim() != "" || _band.SelectedIndex > 0 || _mode.SelectedIndex > 0 || _period.SelectedIndex > 0;

    public void FocusSearch()
    {
        _search.Focus();
        _search.SelectAll();
    }

    public void Clear()
    {
        _loading = true;   // report one change, not four
        _pause.Stop();
        _search.Clear();
        _band.SelectedIndex = _mode.SelectedIndex = _period.SelectedIndex = 0;
        _loading = false;
        Changed?.Invoke();
    }

    /// <summary>Offers the bands and modes that are actually in the log, keeping the current pick.</summary>
    public void SetChoices(IReadOnlyCollection<Qso> log)
    {
        _loading = true;
        Fill(_band, AnyBand, log.Select(q => q.Band));
        Fill(_mode, AnyMode, log.Select(q => q.Mode));
        _loading = false;

        static void Fill(ComboBox box, string any, IEnumerable<string?> values)
        {
            var picked = box.SelectedItem as string;
            box.Items.Clear();
            box.Items.Add(any);
            box.Items.AddRange(values.OfType<string>().Where(v => v != "")
                .Distinct(StringComparer.OrdinalIgnoreCase).OrderBy(v => v).ToArray<object>());
            box.SelectedIndex = Math.Max(0, picked is null ? 0 : box.Items.IndexOf(picked));
        }
    }

    /// <summary>Returns the contacts matching every filter. Every search word must be found.</summary>
    public List<Qso> Match(IEnumerable<Qso> newestFirst)
    {
        var words = _search.Text.Split(' ', StringSplitOptions.RemoveEmptyEntries);
        var found = newestFirst.Where(q =>
        {
            if (_band.SelectedIndex > 0 && !string.Equals(q.Band, _band.Text, StringComparison.OrdinalIgnoreCase)) return false;
            if (_mode.SelectedIndex > 0 && !string.Equals(q.Mode, _mode.Text, StringComparison.OrdinalIgnoreCase)) return false;
            var text = string.Join('\n', q.Call, q.Name, q.Qth, q.Country, q.GridSquare, q.Comment, q.Notes,
                q.PotaRef, q.SotaRef, q.SatelliteName, q.ContestId);
            return words.All(w => text.Contains(w, StringComparison.OrdinalIgnoreCase));
        });
        return ContactFilter.Apply(found, q => q.StartUtc, _period.Text, DateTimeOffset.UtcNow).ToList();
    }
}
