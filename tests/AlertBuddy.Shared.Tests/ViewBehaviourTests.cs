using System.Drawing;
using AlertBuddy.Core.Ntfy;
using AlertBuddy.Shared.Controls;
using AlertBuddy.ViewModels.Screens;
using AlertBuddy.ViewModels.Services;
using Majorsilence.Forms;
using Majorsilence.Forms.Headless;
using SkiaSharp;
using Xunit;

namespace AlertBuddy.Shared.Tests
{
    /// <summary>
    /// The views actually drive, and are driven by, their view models (PLAN.md section 10): a property change reaches the control, a press
    /// reaches the command, and a view that has been left no longer listens. Real clicks and real text input through the Headless backend,
    /// controls found by the <c>Name</c> the accessibility pass gave them.
    /// </summary>
    public class ViewBehaviourTests
    {
        private static T Find<T> (MainForm form, string name) where T : Control
            => Assert.IsAssignableFrom<T> (AccessibilityTests.Descendants (form.Controls.Cast<Control> ()).First (c => c.Name == name));

        private static void Render (MainForm form) => HeadlessRenderer.CapturePng (form, 420, 1400);

        // The middle of a control in window coordinates: its own offset inside each parent, all the way up. The chain already passes
        // through the form's client area and chrome, so nothing is added for them (adding the chrome again put the click 34 low).
        private static Point Centre (Control control)
        {
            int x = control.Width / 2, y = control.Height / 2;
            for (Control? c = control; c is not null; c = c.Parent) {
                x += c.Left;
                y += c.Top;
            }

            return new Point (x, y);
        }

        private static void Press (MainForm form, Control control)
        {
            var at = Centre (control);
            HeadlessRenderer.Click (form, at.X, at.Y);
        }

        [Fact]
        public async Task OnAWideHome_TheDarkButton_DoesNotCoverTheFirstAlert ()
        {
            var app = SmokeTests.CreateApp ();
            try {
                var form = new MainForm (app);
                app.Engine.Handle (new NtfyEvent (NtfyEventKind.Message, new NtfyMessage (
                    "w1", DateTimeOffset.UtcNow, "home-alerts", "Workshop: temperature warning", "Workshop is at 41.2 °C", 4, [])));
                HeadlessRenderer.CapturePng (form, 1000, 640);

                var button = Find<Control> (form, "home.bedside");
                var card = AccessibilityTests.Descendants (form.Controls.Cast<Control> ()).OfType<TicketCard> ().Single ();
                var list = card.Parent!;
                Assert.Same (button.Parent, list.Parent);
                Assert.True (list.Right > button.Left, "the test needs the two side by side to mean anything");
                Assert.True (list.Top + card.Top >= button.Bottom, $"the card starts at {list.Top + card.Top}, the button ends at {button.Bottom}");
            } finally {
                await app.DisposeAsync ();
            }
        }

        [Fact]
        public void AnOutline_IsAsThickAtTheTopAndLeft_AsItsWidth ()
        {
            using var form = new Form ();
            form.Controls.Add (new PaperSurface { Location = new Point (20, 20), Size = new Size (100, 80), OutlineWidth = 4 });
            using var image = SKBitmap.Decode (HeadlessRenderer.CapturePng (form, 200, 200));

            // The dark run from the control's edge inward, through the middle of each side: the shape's fill is light, so it ends the run.
            var scale = image.Width / 200f;
            int At (int logical) => (int)Math.Round (logical * scale);
            int Run (int x, int y, int dx, int dy)
            {
                while (image.GetPixel (x, y).Red > 128)
                    (x, y) = (x + dx, y + dy);
                var length = 0;
                for (; image.GetPixel (x, y).Red <= 128; length++)
                    (x, y) = (x + dx, y + dy);
                return length;
            }

            // Starting clear of the window's own border and title bar.
            Assert.Equal (At (4), Run (At (5), At (100), 1, 0));
            Assert.Equal (At (4), Run (At (70), At (45), 0, 1));
        }

        [Fact]
        public async Task OnHome_TheDarkButton_IsNotCoveredByTheBuddy ()
        {
            var app = SmokeTests.CreateApp ();
            try {
                var form = new MainForm (app);
                Render (form);

                // The first control added is the topmost in WinForms' z-order, and the buddy reaches up beside the button's bottom corner.
                var button = Find<Control> (form, "home.bedside");
                var buddy = Find<Control> (form, "home.buddy");
                Assert.Same (button.Parent, buddy.Parent);
                Assert.True (button.Bounds.IntersectsWith (buddy.Bounds), "the test needs the two to overlap to mean anything");
                Assert.True (button.Parent!.Controls.GetChildIndex (button) < button.Parent.Controls.GetChildIndex (buddy), "the buddy is painted over the Dark button");
            } finally {
                await app.DisposeAsync ();
            }
        }

        [Fact]
        public async Task PressingPractice_OnHome_ReachesTheCommand ()
        {
            var app = SmokeTests.CreateApp ();
            try {
                var form = new MainForm (app);
                Render (form);

                Press (form, Find<Control> (form, "home.practice"));

                Assert.IsType<PracticeViewModel> (app.Navigator.Current);
            } finally {
                await app.DisposeAsync ();
            }
        }

        private sealed class CountingSound : ISoundPlayer
        {
            public List<Cue> Played { get; } = [];
            public bool IsSupported => true;
            public void Play (Cue cue, double volume = 1) => Played.Add (cue);
            public void StartLoop (Cue cue, double volume = 1) { }
            public void StopLoop () { }
        }

        [Fact]
        public async Task PracticeOffersEachSound_AndPressingOnePlaysIt ()
        {
            var sound = new CountingSound ();
            var app = SmokeTests.CreateApp (sound);
            try {
                var form = new MainForm (app);
                app.Main.StartPracticeCommand.Execute (null);
                Render (form);

                var whoop = Find<Control> (form, "practice.sound.Whoop");
                Assert.True (whoop.Visible);
                Assert.True (whoop.Bottom <= Find<Control> (form, "practice.told").Top);
                Press (form, whoop);

                Assert.Equal ([Cue.Alarm], sound.Played);
                foreach (var which in Enum.GetValues<PracticeSound> ().Where (w => w != PracticeSound.SameAsAlarm))     // that one is a setting, not a button
                    Assert.True (Find<Control> (form, $"practice.sound.{which}").Visible, which.ToString ());
            } finally {
                await app.DisposeAsync ();
            }
        }

        [Fact]
        public async Task OnTheTestBoard_PressingADevice_TurnsItOn_AndPressingItAgainTurnsItOff ()
        {
            var app = SmokeTests.CreateApp ();
            try {
                var form = new MainForm (app);
                form.Show ();         // Invalidate does nothing on a form that was never shown (docs/framework-versions.md, 26.9.0)
                app.Main.StartPracticeCommand.Execute (null);
                Render (form);
                Press (form, Find<Control> (form, "practice.board"));
                var board = Assert.IsType<TestBoardViewModel> (app.Navigator.Current);
                var idle = HeadlessRenderer.CapturePng (form, 420, 1400);

                foreach (var device in board.Devices) {
                    var picture = Find<AlarmDevice> (form, $"board.device.{device}");

                    Press (form, picture);
                    Assert.Equal ((device, true), (board.Active, picture.Sounding));
                    var on = HeadlessRenderer.CapturePng (form, 420, 1400);
                    Directory.CreateDirectory ("render-out");
                    File.WriteAllBytes ($"render-out/testboard-{device}.png", on);      // for the design review; the folder is git-ignored
                    Assert.False (on.AsSpan ().SequenceEqual (idle), $"{device} drew the same whether it was on or off");

                    Press (form, picture);
                    Assert.Equal ((null, false), (board.Active, picture.Sounding));
                }
            } finally {
                await app.DisposeAsync ();
            }
        }

        [Fact]
        public async Task PressingTold_OnTheAlarm_AcknowledgesIt_AndGoesHomeThankingThem ()
        {
            var app = SmokeTests.CreateApp ();
            try {
                var form = new MainForm (app);
                app.Engine.Handle (new NtfyEvent (NtfyEventKind.Message, new NtfyMessage (
                    "a1", DateTimeOffset.UtcNow, "home-alerts", "Workshop: temperature alarm", "Workshop is at 50.6 °C", 5, [])));
                Assert.IsType<AlarmViewModel> (app.Navigator.Current);
                Render (form);

                Press (form, Find<Control> (form, "alarm.told"));

                // Acknowledging silences the sound and returns to Home with the thanks, the alarm itself still open (PLAN.md section 4.3).
                var home = Assert.IsType<MainViewModel> (app.Navigator.Current);
                Assert.Equal ((BeaconMood.Reassured, AlertBuddy.ViewModels.Copy.Words.ThankYou), (home.Mood, home.StatusText));
                Render (form);
                Assert.Equal (AlertBuddy.ViewModels.Copy.Words.BeaconDescription (BeaconMood.Reassured), Find<Control> (form, "home.buddy").AccessibleDescription);
                Assert.Equal (AlertBuddy.ViewModels.Copy.Words.ThankYou, Find<Control> (form, "home.status").AccessibleName);
            } finally {
                await app.DisposeAsync ();
            }
        }

        [Fact]
        public async Task Settings_FieldsGoBothWays ()
        {
            var app = SmokeTests.CreateApp ();
            try {
                var form = new MainForm (app);
                app.Navigator.GoTo<SettingsViewModel> ();
                var vm = Assert.IsType<SettingsViewModel> (app.Navigator.Current);
                Render (form);

                var sounds = Find<CheckBox> (form, "settings.sounds");
                var name = Find<TextBox> (form, "settings.BuddyName");
                var silence = Find<NumericUpDown> (form, "settings.SilenceMinutes");

                // view model to control
                vm.SoundsEnabled = false;
                vm.BuddyName = "Sunny";
                vm.SilenceMinutes = 25;
                Assert.False (sounds.Checked);
                Assert.Equal ("Sunny", name.Text);
                Assert.Equal (25, (int)silence.Value);

                // control to view model
                sounds.Checked = true;
                name.Text = "Bo";
                silence.Value = 40;
                Assert.True (vm.SoundsEnabled);
                Assert.Equal ("Bo", vm.BuddyName);
                Assert.Equal (40, vm.SilenceMinutes);
            } finally {
                await app.DisposeAsync ();
            }
        }

        [Fact]
        public async Task ALeftView_NoLongerListens_ToItsViewModel ()
        {
            var app = SmokeTests.CreateApp ();
            try {
                var form = new MainForm (app);
                app.Navigator.GoTo<SettingsViewModel> ();
                var vm = Assert.IsType<SettingsViewModel> (app.Navigator.Current);
                Render (form);
                var name = Find<TextBox> (form, "settings.BuddyName");

                app.Navigator.GoBack ();        // Settings is left and its view disposed
                vm.BuddyName = "Nobody is listening";

                Assert.NotEqual ("Nobody is listening", name.Text);
            } finally {
                await app.DisposeAsync ();
            }
        }

        [Fact]
        public async Task Home_PaintsOverTheSpaceAResolvedCardLeft ()
        {
            // Seen on the Android emulator: the last card stayed on screen, its age frozen, after the alert was resolved, because removing
            // a control did not repaint the space it left (majorsilence/Majorsilence.Forms#370; Home invalidates its list itself meanwhile).
            var app = SmokeTests.CreateApp ();
            try {
                var form = new MainForm (app);
                form.Show ();
                app.Engine.Handle (new NtfyEvent (NtfyEventKind.Message, new NtfyMessage (
                    "w1", DateTimeOffset.UtcNow, "home-alerts", "Workshop: temperature warning", "Workshop is at 41.2 °C", 4, [])));
                Render (form);
                var card = Find<Control> (form, "home.alert.w1");
                var at = Centre (card);
                at = new Point (at.X - card.Width / 2 + 5, at.Y);     // on the card's coloured left edge, which is nothing like the page

                SKColor Sample ()
                {
                    // Logical coordinates in, device pixels out: at a scaled display the render is that many times wider than 420.
                    using var bitmap = SKBitmap.Decode (HeadlessRenderer.CapturePng (form, 420, 1400));
                    var scale = bitmap.Width / 420f;
                    return bitmap.GetPixel ((int)(at.X * scale), (int)(at.Y * scale));
                }
                var withCard = Sample ();

                app.Engine.Handle (new NtfyEvent (NtfyEventKind.Message, new NtfyMessage (
                    "w2", DateTimeOffset.UtcNow, "home-alerts", "Workshop: temperature alarm (resolved)", "Workshop is at 40.0 °C", 3, [])));
                Assert.Empty (app.Hub.Snapshot.Active);
                var afterwards = Sample ();

                Assert.NotEqual (SKColor.Parse ("F6F2FF"), withCard);     // the sample really is on the card
                Assert.Equal (SKColor.Parse ("F6F2FF"), afterwards);       // and is the page again, not the card left behind
            } finally {
                await app.DisposeAsync ();
            }
        }

        [Fact]
        public async Task ARelayoutOfScrolledSettings_KeepsTheFormWhereTheyScrolledTo ()
        {
            var app = SmokeTests.CreateApp ();
            try {
                var form = new MainForm (app);
                Render (form);
                app.Main.OpenSettingsCommand.Execute (null);
                Assert.IsType<GateViewModel> (app.Navigator.Current).HoldCompletedCommand.Execute (null);
                Render (form);

                var column = AccessibilityTests.Descendants (form.Controls.Cast<Control> ()).OfType<AlertBuddy.Shared.Views.FormColumn> ().First (c => c.AutoScroll);
                var field = Find<Control> (form, "settings.BuddyName");
                column.AutoScrollPosition = new Point (0, 600);     // the setter takes the distance to scroll to; the getter answers it negated (framework 26.9.0)
                Render (form);
                var before = (column.AutoScrollPosition.Y, field.Top);
                Assert.True (before.Y < 0, "the form did not scroll, so this proves nothing");

                // What a tap, the keyboard resizing the window, or a keystroke that changes the problem line all end in.
                column.Relayout ();
                Render (form);

                Assert.Equal (before, (column.AutoScrollPosition.Y, field.Top));
            } finally {
                await app.DisposeAsync ();
            }
        }
    }
}
