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
    /// <summary>The test board: pretend alarm devices on a wall. Press one and it flashes, turns or shakes, and sounds quietly.</summary>
    public sealed class TestBoardView : UserControl
    {
        private const int Gap = 12;
        private const int ScrollBarRoom = 24;         // the framework's bar is 22 wide on a phone; any less and a sideways bar appears too
        private const int WideBoard = 700;
        private const int SmallestCard = 150;
        private const int LargestCard = 240;

        private readonly TestBoardViewModel vm;
        private readonly BindingScope scope = new ();
        private readonly ChunkyButton backButton;
        private readonly Label banner;
        private readonly Label intro;
        private readonly Label caption;
        private readonly Label note;
        private readonly Panel board;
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

            board = new Panel { AutoScroll = true };
            Controls.Add (board);

            foreach (var device in vm.Devices) {
                var picture = new AlarmDevice (device).Named ($"board.device.{device}");
                var chosen = device;
                picture.Click += (_, _) => vm.ToggleCommand.Execute (chosen);
                devices.Add (picture);
                board.Controls.Add (picture);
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
            var wide = Math.Max (0, w - 48);
            banner.Location = new Point (168, 24);
            banner.Size = new Size (Math.Max (0, w - 168 - 16), 52);
            intro.Location = new Point (24, 88);
            intro.Size = new Size (wide, FormColumn.ParagraphHeight (intro.Text, Math.Max (1, wide)));

            // The words stay put at the bottom while the board scrolls, so what a device does can be read whichever one was pressed.
            note.Size = new Size (wide, 28);
            note.Location = new Point (24, Height - note.Height - 8);
            caption.Size = new Size (wide, 52);
            caption.Location = new Point (24, note.Top - caption.Height);

            var top = intro.Bottom + 8;
            board.Location = new Point (20, top);
            board.Size = new Size (Math.Max (0, w - 24), Math.Max (0, caption.Top - 8 - top));

            // Two across on a phone and four on anything wider. The whole board is shown when it fits at a size worth looking at; otherwise
            // the devices keep their size and the board scrolls.
            var columns = w >= WideBoard ? 4 : 2;
            var rows = (devices.Count + columns - 1) / columns;
            var cardWidth = Math.Clamp ((board.Width - ScrollBarRoom - Gap * (columns - 1)) / columns, 0, LargestCard);
            var fits = (board.Height - Gap * (rows - 1)) / rows;
            var cardHeight = fits >= SmallestCard ? Math.Min (fits, cardWidth) : cardWidth;
            var left = Math.Max (0, (board.Width - ScrollBarRoom - (cardWidth * columns + Gap * (columns - 1))) / 2);

            // A scrolled panel places its children by where they are now, not by where they would be at the top.
            var scrolled = board.AutoScrollPosition.Y;
            for (var i = 0; i < devices.Count; i++) {
                devices[i].Size = new Size (cardWidth, cardHeight);
                devices[i].Location = new Point (left + i % columns * (cardWidth + Gap), scrolled + i / columns * (cardHeight + Gap));
            }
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
