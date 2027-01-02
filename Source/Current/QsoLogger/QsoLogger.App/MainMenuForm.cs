using QsoLogger.Core;

namespace QsoLogger.App;

/// <summary>Start screen: about text plus the way into each part of the app.</summary>
public sealed class MainMenuForm : Form
{
    public MainMenuForm()
    {
        var folder = Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.MyDocuments), "QsoLogger");
        Directory.CreateDirectory(folder);
        var store = new LogStore(Path.Combine(folder, "log.db"));

        Theme.PickRandom(store);   // before anything is drawn
        IconSets.EnsureFolder();
        AlertSounds.EnsureFiles();
        var watch = new SatelliteWatch(store);   // runs while the app is open
        Disposed += (_, _) => watch.Dispose();
        try { store.AutoBackup(); }
        catch (Exception e) { Dialog.Show(this, "The daily backup failed: " + e.Message); }

        Text = "QSO Logger";
        Icon = Icon.ExtractAssociatedIcon(Application.ExecutablePath);
        ClientSize = new Size(1180, 740);
        StartPosition = FormStartPosition.CenterScreen;

        using var stream = typeof(MainMenuForm).Assembly.GetManifestResourceStream("ABOUT.md")!;
        using var reader = new StreamReader(stream);
        var about = reader.ReadToEnd().ReplaceLineEndings("\n");

        var buttons = new FlowLayoutPanel
        {
            Dock = DockStyle.Left, Width = 230, FlowDirection = FlowDirection.TopDown, Padding = new Padding(10)
        };
        void Button(string text, Action action)
        {
            var b = new MenuButton { Text = text, Size = new Size(205, 50), Margin = new Padding(3, 4, 3, 4) };
            b.Click += (_, _) =>
            {
                try { action(); }
                catch (Exception e) { Dialog.Show(this, e.Message, "Something went wrong"); }
            };
            buttons.Controls.Add(b);
        }
        // Logo and station callsign, under the buttons.
        var callsign = new CallsignBadge();
        void ShowCallsign()
        {
            var s = store.Settings();
            var station = s.GetValueOrDefault("StationCallsign", "").ToUpperInvariant();
            var op = s.GetValueOrDefault("Operator", "").ToUpperInvariant();
            var main = station != "" ? station : op;
            callsign.Country = s.GetValueOrDefault("MyCountry", "");
            callsign.Callsign = main == "" ? "No callsign\nset" : op != "" && op != main ? $"{main}\nop {op}" : main;
            UiFont.Load(store);
        }
        // Puts the chosen icon set on the menu buttons.
        void ShowIcons()
        {
            var s = store.Settings();
            var theme = Theme.Current(store);
            var texts = new[] { "QSO browser", "World view", "Settings", "About", "Exit" };
            foreach (var b in buttons.Controls.OfType<Button>())
            {
                var i = Array.IndexOf(texts, b.Text);
                if (i < 0) continue;
                b.Image?.Dispose();
                b.Image = IconSets.Get(IconSets.Names[i], s.GetValueOrDefault("IconSet", IconSets.MatchTheme),
                    theme.Name, theme.Accent);
            }
        }

        GlobeForm? world = null;
        void ShowWorld()
        {
            world?.Dispose();
            // With the blog hidden the globe has the whole space.
            var blog = store.Settings().GetValueOrDefault("HideAbout") == "true" ? null : about;
            world = new GlobeForm(store, embedded: true, about: blog);
            Controls.Add(world);
            world.BringToFront();
            world.Show();
        }
        void Browse()
        {
            using var form = new MainForm(store);
            form.ShowDialog(this);
            ShowWorld();
        }

        Button("QSO browser", Browse);
        Button("World view", () =>
        {
            using var form = new GlobeForm(store);
            form.ShowDialog(this);
            ShowWorld();   // pick up choices made on the world view toolbar
        });
        Button("Settings", () =>
        {
            using var form = new SettingsForm(store);
            void Refresh()
            {
                Theme.Apply(this, Theme.Current(store));
                ShowCallsign();
                ShowIcons();
                ShowWorld();
            }
            form.Applied += Refresh;
            form.ShowDialog(this);
            Refresh();
        });
        Button("About", () =>
        {
            using var form = new AboutForm(store, about);
            form.ShowDialog(this);
        });
        Button("Exit", Close);

        buttons.Controls.Add(callsign);

        buttons.WrapContents = false;
        buttons.AutoScroll = true;   // short windows can still reach everything

        Controls.Add(buttons);
        Theme.Decorate(this, store);
        ShowCallsign();
        ShowIcons();
        ShowWorld();

        Shown += (_, _) =>
        {
            if (store.Settings().GetValueOrDefault("OpenBrowser") == "true") Browse();
        };
    }
}
