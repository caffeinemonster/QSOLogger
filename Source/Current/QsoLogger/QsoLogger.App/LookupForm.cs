using QsoLogger.Core;

namespace QsoLogger.App;

/// <summary>Add, rename and remove the values in one lookup list.</summary>
public sealed class LookupForm : Form
{
    public LookupForm(LogStore store, string category)
    {
        Text = $"{category} list";
        ClientSize = new Size(300, 340);
        StartPosition = FormStartPosition.CenterParent;

        var list = new ListBox { Dock = DockStyle.Fill };
        var value = new TextBox { Dock = DockStyle.Bottom };
        var buttons = new FlowLayoutPanel { Dock = DockStyle.Bottom, Height = 36 };

        void Reload()
        {
            list.DataSource = store.Lookup(category);
            list.ClearSelected();
            value.Clear();
        }
        // Bands are lower case, codes upper case; equipment names are kept as typed.
        string Entry() => category switch
        {
            "Band" => value.Text.Trim().ToLowerInvariant(),
            "Rig" or "Antenna" => value.Text.Trim(),
            _ => value.Text.Trim().ToUpperInvariant()
        };
        void Button(string text, Action action)
        {
            var b = new Button { Text = text };
            b.Click += (_, _) =>
            {
                try { action(); Reload(); }
                catch (Exception e) { Dialog.Show(this, e.Message); }
            };
            buttons.Controls.Add(b);
        }

        bool Valid()
        {
            if (Entry() == "") return false;
            if (category != "Frequency" || decimal.TryParse(Entry(), System.Globalization.NumberStyles.Number,
                    System.Globalization.CultureInfo.InvariantCulture, out _)) return true;
            Dialog.Show(this, "Enter the frequency in MHz, e.g. 145.500");
            return false;
        }

        Button("Add", () => { if (Valid()) store.AddLookup(category, Entry()); });
        Button("Rename", () =>
        {
            if (list.SelectedItem is string old && Valid()) store.RenameLookup(category, old, Entry());
        });
        Button("Remove", () =>
        {
            if (list.SelectedItem is string old) store.RemoveLookup(category, old);
        });
        list.SelectedIndexChanged += (_, _) => { if (list.SelectedItem is string s) value.Text = s; };

        Controls.Add(list);
        Controls.Add(value);
        Controls.Add(buttons);
        Tips.Apply(this);
        Load += (_, _) => Reload();
    }
}
