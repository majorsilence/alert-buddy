using System.Drawing;
using AlertBuddy.Core.Localization;
using AlertBuddy.Shared.Controls;
using AlertBuddy.Shared.Theme;
using AlertBuddy.ViewModels.Copy;
using AlertBuddy.ViewModels.Screens;
using Majorsilence.Forms;
using Majorsilence.Forms.Mvvm;

namespace AlertBuddy.Shared.Views
{
    /// <summary>The test board: four pretend alarm devices on a wall. Press one and it flashes, swings or spreads, and sounds quietly.</summary>
    public sealed class TestBoardView : UserControl
    {
        private readonly TestBoardViewModel vm;
        private readonly BindingScope scope = new ();
        private readonly ChunkyButton backButton;
        private readonly Label banner;
        private readonly Label intro;
        private readonly Label caption;
        private readonly Label note;
        private readonly List<AlarmDevice> devices = [];

        /// <summary>Builds the board for <paramref name="vm"/>.</summary>
        public TestBoardView (TestBoardViewModel vm)
        {
            this.vm = vm ?? throw new ArgumentNullException (nameof (vm));
            Dock = DockStyle.Fill;
            BackColor = AlertPalette.Ground;

            backButton = new ChunkyButton { Text = Loc.T ("Back"), Size = new Size (136, 56), Location = new Point (16, 16) }.Named ("board.back");
            scope.Add (backButton.BindCommand (vm.BackCommand));
            Controls.Add (backButton);

            banner = new Label { AutoSize = false, TextAlign = ContentAlignment.TopRight, Text = Words.PracticeBanner, ForeColor = AlertPalette.Notice };
            Controls.Add (banner);

            intro = new Label { AutoSize = false, Text = vm.Heading + ". " + vm.Intro, ForeColor = AlertPalette.OnGround };
            Controls.Add (intro);

            foreach (var device in vm.Devices) {
                var picture = new AlarmDevice (device).Named ($"board.device.{device}");
                var chosen = device;
                picture.Click += (_, _) => vm.ToggleCommand.Execute (chosen);
                devices.Add (picture);
                Controls.Add (picture);
            }

            caption = new Label { AutoSize = false, TextAlign = ContentAlignment.TopCenter, ForeColor = AlertPalette.OnGround };
            Controls.Add (caption);
            note = new Label { AutoSize = false, TextAlign = ContentAlignment.TopCenter, ForeColor = AlertPalette.Notice };
            Controls.Add (note);

            scope.Add (vm.Observe (nameof (TestBoardViewModel.Active), v => v.Active, active => {
                foreach (var picture in devices)
                    picture.Sounding = picture.Device == active;
                caption.Text = active is { } on ? Words.BoardCaption (on) : "";
            }));
            scope.Add (vm.Observe (nameof (TestBoardViewModel.SoundNote), v => v.SoundNote, n => note.Text = n));

            Resize += (_, _) => PerformCustomLayout ();
            PerformCustomLayout ();
        }

        private void PerformCustomLayout ()
        {
            var w = Width;
            banner.Location = new Point (168, 24);
            banner.Size = new Size (Math.Max (0, w - 168 - 16), 52);
            intro.Location = new Point (24, 88);
            intro.Size = new Size (Math.Max (0, w - 48), 84);

            // Two by two, as wide as the page allows; on a short screen the pictures shrink to fit above the captions.
            const int gap = 12;
            var top = intro.Bottom + 8;
            var room = Math.Max (0, Height - top - 100);
            var side = Math.Max (0, Math.Min ((w - 48 - gap) / 2, (room - gap) / 2));
            var left = (w - (side * 2 + gap)) / 2;
            for (var i = 0; i < devices.Count; i++) {
                devices[i].Size = new Size (side, side);
                devices[i].Location = new Point (left + (i % 2) * (side + gap), top + (i / 2) * (side + gap));
            }

            var below = top + side * 2 + gap + 8;
            caption.Location = new Point (24, below);
            caption.Size = new Size (Math.Max (0, w - 48), 52);
            note.Location = new Point (24, caption.Bottom);
            note.Size = new Size (Math.Max (0, w - 48), 28);
        }

        /// <inheritdoc/>
        protected override void Dispose (bool disposing)
        {
            if (disposing)
                scope.Dispose ();

            base.Dispose (disposing);
        }
    }
}
