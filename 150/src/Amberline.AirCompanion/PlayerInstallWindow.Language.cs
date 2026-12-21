using System.Drawing;
using System.Windows.Forms;

namespace Amberline.AirCompanion;

/// <summary>
/// NOT RETAIL (1.0.0.150 line, owner's choice of 20 December 2026: "Question à chaque lancement"): the start's language window. It opens before AIR,
/// on top of the start window, with the last language picked: Enter or Play starts in it, a double-click on another starts in that one, and closing
/// the window keeps the picked one (the start never stops here).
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
            }, "Languages", "The languages installed on this PC.");
            foreach (var choice in offered) list.Items.Add(choice.Name);
            list.SelectedIndex = Math.Max(0, offered.ToList().FindIndex(choice => choice.Locale == current.Locale));
            var play = Action("&Play", "Play", "Starts in the selected language.");
            play.Font = UiFont(FontStyle.Bold);
            var rows = Rows((heading, null), (note, null), (list, null), (Buttons(play), null));
            Named(rows, "Language", AccessibleDescription);
            Controls.Add(rows);
            AcceptButton = play;
            play.Click += (_, _) => Pick();
            list.DoubleClick += (_, _) => Pick();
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
