using System.Drawing;
using System.Windows.Forms;

namespace Amberline.AirCompanion;

/// <summary>
/// NOT RETAIL (1.0.0.150 line, owner's choice of 20 December 2026: "Question à chaque lancement"): the start's language window. It opens before AIR,
/// on top of the start window, with the last language picked: Enter or Play starts in it, a double-click on another starts in that one, and closing
/// the window keeps the picked one (the start never stops here). Its Switch account button starts the same way and also forgets the kept sign-in.
/// </summary>
internal static partial class PlayerInstallWindow
{
    /// <summary>Asks the language on its own Windows thread (<see cref="GameLanguage.Ask"/>); null when the window was closed.</summary>
    internal static GameLanguage.Selection? AskLanguage(IReadOnlyList<GameLanguage.Choice> offered, IReadOnlyList<GameLanguage.Choice> voices,
        GameLanguage.Selection current)
    {
        GameLanguage.Selection? answer = null;
        OnWindowsThread(() =>
        {
            using var window = new LanguageWindow(offered, voices, current);
            Application.Run(window);
            answer = window.Answer;
        });
        return answer;
    }

    /// <summary>
    /// Downloads the picked language's pack (<see cref="LanguagePacks"/>) in a small window with a bar and Cancel, on its own Windows thread
    /// (<see cref="GameLanguage.Fetch"/>); true when the language's project is on the PC afterwards.
    /// </summary>
    internal static bool FetchLanguage(string game, GameLanguage.Choice choice)
    {
        var profile = PlayerProfile.Current();
        var work = Path.Combine(profile.PlayerFolder, "language-packs");
        return Download("Language", $"Downloading {choice.Name}…", "Language download", "Stops the download; the start keeps the current language.",
            (report, stop) => LanguagePacks.EnsureAsync(game, choice.Locale, work, report, stop, text => PlayerInstall.Log(profile, text)),
            exception => PlayerInstall.Log(profile, "language pack: " + exception)) && GameLanguagePack.FindNewestRelease(game, choice.Locale) is not null;
    }

    /// <summary>
    /// Downloads the autumn and winter rifts (<see cref="RiftScenePack"/>) in the same window; true when both are in the game folder afterwards. After a
    /// failure or a Cancel a dialog says what the player goes without and offers another try; the start goes on when it is closed.
    /// </summary>
    internal static bool FetchRiftScenes(string game)
    {
        var profile = PlayerProfile.Current();
        var work = Path.Combine(profile.PlayerFolder, "map-packs");
        while (true)
        {
            var why = "";
            void Log(string text) => PlayerInstall.Log(profile, why = text);
            if (Download("Maps", "Downloading the Autumn and Winter maps…", "Maps download", "Stops the download; the next start asks again.",
                    (report, stop) => RiftScenePack.EnsureAsync(game, work, report, stop, Log), exception => Log("map pack: " + exception.Message)) &&
                RiftScenePack.Installed(game)) return true;
            if (!AskTryAgain(new("Maps", "The Autumn and Winter maps were not downloaded.",
                    "Do not join a game on these two maps: it cannot load on this PC. The other maps work. Close this window to play; the next start asks again.",
                    why, null))) return false;
        }
    }

    /// <summary>A small window with a bar and Cancel, on its own Windows thread, while <paramref name="work"/> runs; its result.</summary>
    private static bool Download(string title, string text, string name, string cancelHint, Func<IProgress<InstallProgress>, CancellationToken, Task<bool>> work,
        Action<Exception> failed)
    {
        var done = false;
        OnWindowsThread(() =>
        {
            using var stop = new CancellationTokenSource();
            using var window = new Form
            {
                Text = title, FormBorderStyle = FormBorderStyle.FixedDialog, MaximizeBox = false, MinimizeBox = false, ShowInTaskbar = true,
                StartPosition = FormStartPosition.CenterScreen, AutoSize = true, AutoSizeMode = AutoSizeMode.GrowAndShrink, TopMost = true,
            };
            window.AutoScaleDimensions = new SizeF(96F, 96F);
            window.AutoScaleMode = AutoScaleMode.Dpi;
            window.Font = UiFont();
            var line = Named(new Label { Text = text, AutoSize = true, UseMnemonic = false, Margin = new Padding(0, 0, 0, 8) }, "Status", text);
            var bar = Named(new ProgressBar { Style = ProgressBarStyle.Continuous, Width = 360, Maximum = 100 }, "Progress", "Download progress.");
            var cancel = Action("&Cancel", "Cancel", cancelHint);
            var panel = Named(new FlowLayoutPanel { FlowDirection = FlowDirection.TopDown, AutoSize = true, WrapContents = false, Padding = new Padding(16) },
                name, text);
            panel.Controls.AddRange([line, bar, cancel]);
            window.Controls.Add(panel);
            cancel.Click += (_, _) => { cancel.Enabled = false; stop.Cancel(); };
            var report = new Progress<InstallProgress>(step =>
            {
                line.Text = line.AccessibleDescription = step.Text;
                if (step.Percent is { } percent) bar.Value = Math.Clamp(percent, 0, 100);
            });
            window.Shown += async (_, _) =>
            {
                try { done = await work(report, stop.Token); }
                catch (Exception exception) when (exception is not OutOfMemoryException) { failed(exception); }
                window.Close();
            };
            Application.Run(window);
        });
        return done;
    }

    internal sealed class LanguageWindow : Form
    {
        private readonly ListBox list, voiceList;
        private readonly IReadOnlyList<GameLanguage.Choice> offered, voices;

        /// <summary>The picked languages once Play was chosen; null while the window is open or when it was closed.</summary>
        public GameLanguage.Selection? Answer { get; private set; }

        internal LanguageWindow(IReadOnlyList<GameLanguage.Choice> offered, IReadOnlyList<GameLanguage.Choice> voices, GameLanguage.Selection current)
        {
            (this.offered, this.voices) = (offered, voices);
            SuspendLayout();
            AutoScaleDimensions = new SizeF(96F, 96F);
            AutoScaleMode = AutoScaleMode.Dpi;
            Font = UiFont();
            Text = "Language";
            AccessibleName = Text;
            AccessibleDescription = "Choose the language of the texts and of the voices for this start.";
            FormBorderStyle = FormBorderStyle.FixedDialog;
            MaximizeBox = MinimizeBox = false;
            StartPosition = FormStartPosition.CenterScreen;
            // The start window is already open on another thread: this one comes to the front.
            TopMost = true;
            ShowInTaskbar = true;
            AutoSize = true;
            AutoSizeMode = AutoSizeMode.GrowAndShrink;
            var width = (int)(560 * Font.SizeInPoints / 10F);

            var heading = Line("Language", "", width);
            heading.Font = UiFont(FontStyle.Bold, 2);
            heading.Text = "Choose your language";
            var note = Line("What the language changes", "", width);
            note.Text = note.AccessibleDescription = "Text is for the game and the AIR client. Voices are the announcer and the champions in game. Your choices are kept for the next start.";
            ListBox Languages(string name, string description, IEnumerable<string> labels, int selected)
            {
                var box = Named(new ListBox
                {
                    IntegralHeight = true, Width = width / 2 - 6, Height = (Math.Max(offered.Count, voices.Count + 1) * (Font.Height + 4)) + 8,
                    Margin = new Padding(0, 0, 12, 6), BorderStyle = BorderStyle.FixedSingle, HorizontalScrollbar = true,
                }, name, description);
                foreach (var label in labels) box.Items.Add(label);
                box.SelectedIndex = Math.Max(0, selected);
                box.DoubleClick += (_, _) => Pick();
                return box;
            }
            list = Languages("Text", "The languages of the texts: those on this PC, and the ones that download when picked.",
                offered.Select(choice => choice.Label), offered.ToList().FindIndex(choice => choice.Locale == current.Text.Locale));
            voiceList = Languages("Voices", "The language of the voices in game: the text's own, or another one.",
                voices.Select(choice => choice.Label).Prepend("Same as the text"),
                current.Voices is { } voice ? voices.ToList().FindIndex(choice => choice.Locale == voice.Locale) + 1 : 0);
            Label Title(string text) => new() { Text = text, AutoSize = true, UseMnemonic = false, Margin = new Padding(0, 6, 12, 2) };
            var play = Action("&Play", "Play", "Starts in the selected language; one that is not on this PC downloads first.");
            play.Font = UiFont(FontStyle.Bold);
            var switchAccount = Action("&Switch account", "Switch account",
                "Starts in the selected language and forgets the kept sign-in, so the game asks for a user name and password.");
            var rows = Rows((heading, null), (note, null), (Title("Text"), Title("Voices")), (list, voiceList), (Buttons(GameLanguage.AccountKept ? [play, switchAccount] : [play]), null));
            foreach (Control control in rows.Controls) if (rows.GetColumn(control) == 1) control.Anchor = AnchorStyles.Left | AnchorStyles.Top;
            Named(rows, "Language", AccessibleDescription);
            Controls.Add(rows);
            AcceptButton = play;
            play.Click += (_, _) => Pick();
            switchAccount.Click += (_, _) => { GameLanguage.SwitchAccountRequested = true; Pick(); };
            if (Theme(this, [heading], play)) foreach (var box in new[] { list, voiceList }) (box.BackColor, box.ForeColor) = (Tokens.Field, Tokens.Text);
            ResumeLayout(false);
            PerformLayout();
        }

        protected override void OnShown(EventArgs e)
        {
            base.OnShown(e);
            Activate();
            list.Select();
        }

        private void Pick()
        {
            if (list.SelectedIndex >= 0) Answer = new(offered[list.SelectedIndex], voiceList.SelectedIndex > 0 ? voices[voiceList.SelectedIndex - 1] : null);
            Close();
        }
    }
}
