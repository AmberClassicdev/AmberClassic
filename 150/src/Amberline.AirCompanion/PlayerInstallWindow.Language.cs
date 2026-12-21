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
    internal static GameLanguage.Choice? AskLanguage(IReadOnlyList<GameLanguage.Choice> offered, GameLanguage.Choice current)
    {
        GameLanguage.Choice? answer = null;
        OnWindowsThread(() =>
        {
            using var window = new LanguageWindow(offered, current);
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
        var done = false;
        OnWindowsThread(() =>
        {
            using var stop = new CancellationTokenSource();
            using var window = new Form
            {
                Text = "Language", FormBorderStyle = FormBorderStyle.FixedDialog, MaximizeBox = false, MinimizeBox = false, ShowInTaskbar = true,
                StartPosition = FormStartPosition.CenterScreen, AutoSize = true, AutoSizeMode = AutoSizeMode.GrowAndShrink, TopMost = true,
            };
            window.AutoScaleDimensions = new SizeF(96F, 96F);
            window.AutoScaleMode = AutoScaleMode.Dpi;
            window.Font = UiFont();
            var text = $"Downloading {choice.Name}…";
            var line = Named(new Label { Text = text, AutoSize = true, UseMnemonic = false, Margin = new Padding(0, 0, 0, 8) }, "Status", text);
            var bar = Named(new ProgressBar { Style = ProgressBarStyle.Continuous, Width = 360, Maximum = 100 }, "Progress", "Download progress.");
            var cancel = Action("&Cancel", "Cancel", "Stops the download; the start keeps the current language.");
            var panel = Named(new FlowLayoutPanel { FlowDirection = FlowDirection.TopDown, AutoSize = true, WrapContents = false, Padding = new Padding(16) },
                "Language download", text);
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
                try { done = await LanguagePacks.EnsureAsync(game, choice.Locale, work, report, stop.Token, text => PlayerInstall.Log(profile, text)); }
                catch (Exception exception) when (exception is not OutOfMemoryException) { PlayerInstall.Log(profile, "language pack: " + exception); }
                window.Close();
            };
            Application.Run(window);
        });
        return done && GameLanguagePack.FindNewestRelease(game, choice.Locale) is not null;
    }

    internal sealed class LanguageWindow : Form
    {
        private readonly ListBox list;
        private readonly IReadOnlyList<GameLanguage.Choice> offered;

        /// <summary>The picked language once Play was chosen; null while the window is open or when it was closed.</summary>
        public GameLanguage.Choice? Answer { get; private set; }

        internal LanguageWindow(IReadOnlyList<GameLanguage.Choice> offered, GameLanguage.Choice current)
        {
            this.offered = offered;
            SuspendLayout();
            AutoScaleDimensions = new SizeF(96F, 96F);
            AutoScaleMode = AutoScaleMode.Dpi;
            Font = UiFont();
            Text = "Language";
            AccessibleName = Text;
            AccessibleDescription = "Choose the language of the game and of the AIR client for this start.";
            FormBorderStyle = FormBorderStyle.FixedDialog;
            MaximizeBox = MinimizeBox = false;
            StartPosition = FormStartPosition.CenterScreen;
            // The start window is already open on another thread: this one comes to the front.
            TopMost = true;
            ShowInTaskbar = true;
            AutoSize = true;
            AutoSizeMode = AutoSizeMode.GrowAndShrink;
            var width = (int)(360 * Font.SizeInPoints / 10F);

            var heading = Line("Language", "", width);
            heading.Font = UiFont(FontStyle.Bold, 2);
            heading.Text = "Choose your language";
            var note = Line("What the language changes", "", width);
            note.Text = note.AccessibleDescription = "The game's text and voices and the AIR client use it. Your choice is kept for the next start.";
            list = Named(new ListBox
            {
                IntegralHeight = true, Width = width, Height = (int)(offered.Count * (Font.Height + 4) + 8), Margin = new Padding(0, 6, 0, 6),
                BorderStyle = BorderStyle.FixedSingle,
            }, "Languages", "The languages installed on this PC, and the ones that download when picked.");
            foreach (var choice in offered) list.Items.Add(choice.Label);
            list.SelectedIndex = Math.Max(0, offered.ToList().FindIndex(choice => choice.Locale == current.Locale));
            var play = Action("&Play", "Play", "Starts in the selected language; one that is not on this PC downloads first.");
            play.Font = UiFont(FontStyle.Bold);
            var switchAccount = Action("&Switch account", "Switch account",
                "Starts in the selected language and forgets the kept sign-in, so the game asks for a user name and password.");
            var rows = Rows((heading, null), (note, null), (list, null), (Buttons(GameLanguage.AccountKept ? [play, switchAccount] : [play]), null));
            Named(rows, "Language", AccessibleDescription);
            Controls.Add(rows);
            AcceptButton = play;
            play.Click += (_, _) => Pick();
            list.DoubleClick += (_, _) => Pick();
            switchAccount.Click += (_, _) => { GameLanguage.SwitchAccountRequested = true; Pick(); };
            if (Theme(this, [heading], play)) (list.BackColor, list.ForeColor) = (Tokens.Field, Tokens.Text);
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
            if (list.SelectedIndex >= 0) Answer = offered[list.SelectedIndex];
            Close();
        }
    }
}
