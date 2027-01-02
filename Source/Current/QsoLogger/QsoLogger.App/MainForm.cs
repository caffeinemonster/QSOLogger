using QsoLogger.Core;

namespace QsoLogger.App;

// Built in code to keep the rough version small; no designer file.
public sealed class MainForm : Form
{
    private readonly LogStore _store;
    private readonly DataGridView _grid = new()
    {
        Dock = DockStyle.Fill, ReadOnly = true, AllowUserToAddRows = false,
        AutoSizeColumnsMode = DataGridViewAutoSizeColumnsMode.Fill
    };
    private readonly ToolStripStatusLabel _status = new();
    private readonly LogFilterBar _filter = new();
    private List<Qso> _all = new();   // the whole log, so filtering never re-reads the database

    private Guid? _select;   // the record to highlight

    /// <summary>Opens the log; given an id, selects that contact and opens it for editing.</summary>
    public MainForm(LogStore store, Guid? edit = null)
    {
        _store = store;
        Text = "QSO Browser";
        Size = new Size(960, 580);
        StartPosition = FormStartPosition.CenterParent;
        KeyPreview = true;

        _grid.SelectionMode = DataGridViewSelectionMode.FullRowSelect;
        _grid.Columns.Add(new DataGridViewImageColumn
        {
            Name = "Flag", HeaderText = "", FillWeight = 30, DefaultCellStyle = { NullValue = null }
        });
        foreach (var title in new[] { "Country", "Call", "UTC", "Band", "MHz", "Mode", "Name", "Comment" })
        {
            var i = _grid.Columns.Add(title, title);
            _grid.Columns[i].ToolTipText = "Click to sort by " + title;
        }

        var commands = new (string Text, Keys Keys, Action Run)[]
        {
            ("Add", Keys.Control | Keys.N, () => Edit(null)),
            ("Edit", Keys.Enter, EditSelected),
            ("Delete", Keys.Delete, DeleteSelected),
            ("Import ADIF", Keys.Control | Keys.I, Import),
            ("Export ADIF", Keys.Control | Keys.E, Export),
            ("Refresh", Keys.F5, Reload),
            ("Close", Keys.Escape, Close)
        };
        // Right-click menu on the grid: the three contact commands.
        var context = new ContextMenuStrip();
        foreach (var (text, _, run) in commands.Take(3))
            context.Items.Add(text, null, (_, _) => Try(run));
        _grid.ContextMenuStrip = context;
        _grid.CellDoubleClick += (_, e) => { if (e.RowIndex >= 0) Try(EditSelected); };
        _filter.Changed += () => Try(ShowMatches);
        _filter.AddRequested += () => Try(() => Edit(null));
        KeyDown += (_, e) =>
        {
            if (e.KeyData == (Keys.Control | Keys.F))
            {
                e.Handled = e.SuppressKeyPress = true;
                _filter.FocusSearch();
                return;
            }
            // While using the filters, Delete and Enter must not act on the contacts.
            if (_filter.ContainsFocus && e.KeyData is Keys.Delete or Keys.Enter or Keys.Escape)
            {
                if (e.KeyData == Keys.Enter) _grid.Focus();
                else if (e.KeyData == Keys.Escape) _filter.Clear();
                else return;   // let the text box delete characters
                e.Handled = e.SuppressKeyPress = true;
                return;
            }
            foreach (var command in commands)
                if (e.KeyData == command.Keys)
                {
                    e.Handled = e.SuppressKeyPress = true;
                    Try(command.Run);
                    return;
                }
        };

        var status = new StatusStrip();
        status.Items.Add(_status);
        // Menu bar across the top. Shortcut keys are shown beside each command.
        var menu = new MenuStrip();
        ToolStripMenuItem Menu(string title)
        {
            var item = new ToolStripMenuItem(title);
            menu.Items.Add(item);
            return item;
        }
        void Command(ToolStripMenuItem parent, string name)
        {
            var command = commands.First(c => c.Text == name);
            var item = new ToolStripMenuItem(name, null, (_, _) => Try(command.Run))
            {
                // Display only: KeyDown above does the work, so each key runs once.
                ShortcutKeyDisplayString = new KeysConverter().ConvertToString(command.Keys)
            };
            parent.DropDownItems.Add(item);
        }

        var file = Menu("&File");
        Command(file, "Import ADIF");
        Command(file, "Export ADIF");
        file.DropDownItems.Add(new ToolStripSeparator());
        Command(file, "Close");

        var contact = Menu("&Contact");
        Command(contact, "Add");
        Command(contact, "Edit");
        Command(contact, "Delete");

        var view = Menu("&View");
        Command(view, "Refresh");
        view.DropDownItems.Add(new ToolStripMenuItem("Find", null, (_, _) => _filter.FocusSearch()) { ShortcutKeyDisplayString = "Ctrl+F" });
        view.DropDownItems.Add("Clear filters", null, (_, _) => _filter.Clear());

        var lookups = Menu("&Lookups");
        foreach (var (title, category) in new[] { ("Callsigns", "Callsign"), ("Bands", "Band"), ("Modes", "Mode"), ("Frequencies", "Frequency"), ("Rigs", "Rig"), ("Antennas", "Antenna") })
            lookups.DropDownItems.Add(title, null, (_, _) => Try(() =>
            {
                using var form = new LookupForm(_store, category);
                Theme.Apply(form, Theme.Current(_store));
                form.ShowDialog(this);
            }));

        Controls.Add(_grid);
        Controls.Add(_filter);
        Controls.Add(status);
        Controls.Add(menu);
        MainMenuStrip = menu;

        var theme = Theme.Current(_store);
        Theme.Apply(this, theme);
        Theme.Apply(context, theme);
        Tips.Apply(this);
        Reload();
        // Start on the most recently saved record, or the one asked for.
        _select = edit ?? _all.MaxBy(q => q.LastModified)?.Id;
        Shown += (_, _) =>
        {
            SelectRecord();
            if (edit is not null) Try(EditSelected);
        };
    }

    private void SelectRecord()
    {
        foreach (DataGridViewRow row in _grid.Rows)
            if (row.Tag is Qso q && q.Id == _select)
            {
                _grid.ClearSelection();
                _grid.CurrentCell = row.Cells["Call"];   // also scrolls it into view
                row.Selected = true;
                return;
            }
    }

    private void Reload()
    {
        _all = _store.All();
        _filter.SetChoices(_all);
        ShowMatches();
    }

    private void ShowMatches()
    {
        var shown = _filter.Match(_all);
        _grid.Rows.Clear();
        foreach (var q in shown)
        {
            var i = _grid.Rows.Add(Countries.Flag(q.Country), q.Country, q.Call,
                q.StartUtc.UtcDateTime.ToString("yyyy-MM-dd HH:mm"), q.Band, q.FrequencyMHz, q.Mode, q.Name, q.Comment);
            _grid.Rows[i].Tag = q;
        }
        if (_grid.SortedColumn is { } column)
            _grid.Sort(column, _grid.SortOrder == SortOrder.Descending
                ? System.ComponentModel.ListSortDirection.Descending : System.ComponentModel.ListSortDirection.Ascending);
        SelectRecord();
        _status.Text = !_filter.Active ? $"{_all.Count} QSOs"
            : shown.Count == 0 ? $"No matches in {_all.Count} QSOs" : $"Showing {shown.Count} of {_all.Count} QSOs";
    }

    private void Edit(Qso? q)
    {
        using var form = new ContactForm(_store, q);
        if (form.ShowDialog(this) != DialogResult.OK) return;
        _select = form.SavedId;
        Reload();
        // If the filters would hide the saved record, clear them so it can be seen.
        if (!_grid.Rows.Cast<DataGridViewRow>().Any(r => (r.Tag as Qso)?.Id == _select)) _filter.Clear();
    }

    private void EditSelected()
    {
        if (_grid.CurrentRow?.Tag is Qso q) Edit(q);
    }

    private void DeleteSelected()
    {
        var picked = _grid.SelectedRows.Cast<DataGridViewRow>().Select(r => r.Tag).OfType<Qso>().ToList();
        if (picked.Count == 0 || Dialog.Show(this, $"Delete {picked.Count} contact(s)? This cannot be undone.",
                "Delete", MessageBoxButtons.YesNo, MessageBoxIcon.Warning, MessageBoxDefaultButton.Button2) != DialogResult.Yes)
            return;
        _store.Delete(picked.Select(q => q.Id));
        Reload();
    }

    private void Try(Action action)
    {
        try { action(); }
        catch (Exception e) { Dialog.Show(this, e.Message, "Something went wrong"); }
    }

    private void Import()
    {
        using var dialog = new OpenFileDialog { Filter = "ADIF files|*.adi;*.adif|All files|*.*" };
        if (dialog.ShowDialog(this) != DialogResult.OK) return;
        var (qsos, skipped) = Adif.Parse(File.ReadAllText(dialog.FileName));
        var added = _store.Add(qsos);
        Reload();
        Dialog.Show(this, $"Added {added}, duplicates {qsos.Count - added}, unreadable {skipped}.");
    }

    private void Export()
    {
        using var dialog = new SaveFileDialog { Filter = "ADIF files|*.adi", FileName = "log.adi" };
        if (dialog.ShowDialog(this) == DialogResult.OK)
            File.WriteAllText(dialog.FileName, Adif.Write(_store.All()));
    }
}
