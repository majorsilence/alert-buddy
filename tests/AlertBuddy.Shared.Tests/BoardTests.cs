using System.Drawing;
using AlertBuddy.Core.Localization;
using AlertBuddy.Core.Ntfy;
using AlertBuddy.Core.Settings;
using AlertBuddy.Shared.Controls;
using AlertBuddy.Shared.Platform;
using AlertBuddy.Shared.Theme;
using AlertBuddy.TestSupport;
using AlertBuddy.ViewModels.Copy;
using AlertBuddy.ViewModels.Screens;
using AlertBuddy.ViewModels.Services;
using Majorsilence.Forms;
using Majorsilence.Forms.Headless;
using Xunit;

namespace AlertBuddy.Shared.Tests
{
    /// <summary>
    /// The test board's pictures and sounds keep time with each other. The sounds are generated files and the movement is code, so nothing
    /// but these tests would notice if one were changed without the other.
    /// </summary>
    public class BoardTests
    {
        private const double Window = 0.02;

        private static (double[] Samples, int Rate) Load (Cue cue)
        {
            var bytes = File.ReadAllBytes (Path.Combine (SoundFilesTests.SoundsDirectory (), SoundFiles.FileName (cue)));
            var samples = new double[(bytes.Length - 44) / 2];      // our own generator's files: a 44-byte header, then 16-bit mono
            for (var i = 0; i < samples.Length; i++)
                samples[i] = BitConverter.ToInt16 (bytes, 44 + i * 2) / (double)short.MaxValue;
            return (samples, BitConverter.ToInt32 (bytes, 24));
        }

        private static double Loudness (double[] samples, int rate, double at)
            => Math.Sqrt (samples.Skip ((int)(at * rate)).Take ((int)(Window * rate)).Average (s => s * s));

        [Fact]
        public void EverySound_StaysUnderTheLevelCap ()
        {
            foreach (var cue in Enum.GetValues<Cue> ())
                Assert.InRange (Load (cue).Samples.Max (Math.Abs), 0.05, 0.501);       // about -6 dBFS (PLAN.md section 8.8)
        }

        [Theory]
        [InlineData (Cue.Alarm, 0.20)]
        [InlineData (Cue.Code3, 0.19)]
        [InlineData (Cue.MarchTime, 0.22)]
        [InlineData (Cue.Bell, 0.11)]
        [InlineData (Cue.VoiceEvacuation, 0.12)]
        public void ASoundTheRealAlarmCanUse_IsNotQuietened (Cue cue, double atLeast)
        {
            // The average level of the first release's files. The peak is capped, so a change of timbre can quietly cost loudness.
            var (samples, _) = Load (cue);
            var level = Math.Sqrt (samples.Average (s => s * s));

            Assert.True (level >= atLeast, $"{cue} averages {level:0.000}");
        }

        [Theory]
        [InlineData (Cue.Bell)]
        [InlineData (Cue.Siren)]
        [InlineData (Cue.Code3)]
        [InlineData (Cue.SmokeAlarm)]
        [InlineData (Cue.Buzzer)]
        public void ALoopedSound_DoesNotClickWhereItJoins (Cue cue)
        {
            var (samples, _) = Load (cue);
            var biggestStep = samples.Zip (samples.Skip (1), (a, b) => Math.Abs (b - a)).Max ();

            Assert.True (Math.Abs (samples[0] - samples[^1]) <= biggestStep, "the join jumps further than the sound ever does");
        }

        [Theory]
        [InlineData (Cue.Code3, BoardMotion.ThreeBeepSeconds)]
        [InlineData (Cue.SmokeAlarm, BoardMotion.ThreeBeepSeconds)]
        [InlineData (Cue.Siren, BoardMotion.SirenSeconds)]
        [InlineData (Cue.Buzzer, BoardMotion.BuzzSeconds)]
        [InlineData (Cue.Bell, BoardMotion.BellStrikeSeconds * 6)]
        public void ThePictureGoesRound_AsOftenAsTheSoundDoes (Cue cue, double seconds)
        {
            var (samples, rate) = Load (cue);

            Assert.Equal (seconds, samples.Length / (double)rate, 0.001);
        }

        [Theory]
        [InlineData (Cue.Code3)]
        [InlineData (Cue.SmokeAlarm)]
        [InlineData (Cue.Buzzer)]
        public void ThePictureSounds_ExactlyWhileTheSoundDoes (Cue cue)
        {
            var (samples, rate) = Load (cue);
            Func<double, bool> drawn = cue == Cue.Buzzer ? BoardMotion.BuzzIsOn : BoardMotion.BeepIsOn;

            for (var t = 0.03; t < samples.Length / (double)rate - Window; t += 0.05)
                Assert.True (drawn (t) == Loudness (samples, rate, t) > 0.02, $"{cue} at {t:0.00} s: drawn {drawn (t)}, loudness {Loudness (samples, rate, t):0.000}");
        }

        [Fact]
        public void TheHammerMeetsTheGong_WhenTheBellIsStruck ()
        {
            var (samples, rate) = Load (Cue.Bell);

            for (var strike = 1; strike < 6; strike++) {
                var at = strike * BoardMotion.BellStrikeSeconds;
                Assert.InRange (BoardMotion.HammerBack (at + 1e-6), 0, 0.01);
                Assert.True (Loudness (samples, rate, at + 0.002) > Loudness (samples, rate, at - Window) * 1.2, $"no strike at {at:0.00} s");
            }
        }

        [Fact]
        public void TheSpinningLight_PassesTheViewer_FewerThanThreeTimesASecond ()
            => Assert.True (2 / BoardMotion.TurnSeconds < 3);

        [Theory]
        [MemberData (nameof (Devices))]
        public void ADevice_MovesWithTheClock_AndHoldsStillUnderReducedMotion (BoardDevice device)
        {
            var clock = new ManualTimeProvider (DateTimeOffset.UnixEpoch);
            using var form = new Form { ClientSize = new Size (200, 200) };
            var picture = new AlarmDevice (device, clock) { Size = new Size (180, 180), Location = new Point (10, 10), ReduceMotion = false };
            form.Controls.Add (picture);
            form.Show ();

            byte[] Frame ()
            {
                picture.Invalidate ();
                return HeadlessRenderer.CapturePng (form, 200, 240);
            }

            var off = Frame ();
            clock.Advance (TimeSpan.FromSeconds (0.6));
            Assert.Equal (off, Frame ());                   // off: nothing moves

            picture.Sounding = true;
            clock.Advance (TimeSpan.FromSeconds (0.1));
            var first = Frame ();
            clock.Advance (TimeSpan.FromSeconds (0.55));
            Assert.NotEqual (first, Frame ());

            picture.ReduceMotion = true;
            var still = Frame ();
            clock.Advance (TimeSpan.FromSeconds (0.55));
            Assert.Equal (still, Frame ());
            Assert.NotEqual (off, still);                   // but it still looks on
        }

        [Fact]
        public void ADeviceThatIsOn_SaysSo ()
        {
            using var picture = new AlarmDevice (BoardDevice.Bell);
            Assert.Equal (Words.BoardCaption (BoardDevice.Bell), picture.AccessibleDescription);

            picture.Sounding = true;
            Assert.Equal ("On now. A bell that rings and rings.", picture.AccessibleDescription);
        }

        private static async Task WithBoard (Action<MainForm, IReadOnlyList<AlarmDevice>, Panel> check, AppLanguage language = AppLanguage.English)
        {
            var app = SmokeTests.CreateApp ();
            Loc.Use (language);             // a new app applies its saved language, so this comes after it
            try {
                var form = new MainForm (app);
                form.Show ();
                app.Main.StartPracticeCommand.Execute (null);
                Assert.IsType<PracticeViewModel> (app.Navigator.Current).OpenTestBoardCommand.Execute (null);
                HeadlessRenderer.CapturePng (form, 420, 720);
                var devices = AccessibilityTests.Descendants (form.Controls.Cast<Control> ()).OfType<AlarmDevice> ().ToList ();
                check (form, devices, Assert.IsType<Panel> (devices[0].Parent));
            } finally {
                Loc.Use (AppLanguage.English);
                await app.DisposeAsync ();
            }
        }

        [Theory]
        [InlineData (360, 640, false)]      // a small phone: the devices keep their size and the board scrolls
        [InlineData (420, 720, false)]
        [InlineData (800, 700, true)]       // a tablet, and a desktop window: all eight at once
        [InlineData (1280, 800, true)]
        public Task TheDevices_AreBigEnough_InsideTheBoard_AndNeverOverlap (int width, int height, bool allAtOnce) => WithBoard ((form, devices, board) => {
            File.WriteAllBytes (Path.Combine (TestEnvironment.RenderDirectory, $"board-{width}x{height}.png"), HeadlessRenderer.CapturePng (form, width, height));

            foreach (var device in devices) {
                Assert.True (device.Width >= 140 && device.Height >= 140, $"{device.Device} is {device.Width}x{device.Height}");
                Assert.True (device.Left >= 0 && device.Right <= board.Width - 16, $"{device.Device} runs under the scroll bar at {width} wide");
                Assert.DoesNotContain (devices, other => other != device && other.Bounds.IntersectsWith (device.Bounds));
            }

            Assert.Equal (allAtOnce, devices.All (d => d.Bottom <= board.Height));
        });

        [Fact]
        public Task ScrolledDown_TheLastDeviceIsReached_AndALayoutPassDoesNotMoveTheBoard () => WithBoard ((form, devices, board) => {
            var last = devices[^1];
            Assert.True (last.Bottom > board.Height);

            board.AutoScrollPosition = new Point (0, 10_000);
            File.WriteAllBytes (Path.Combine (TestEnvironment.RenderDirectory, "board-scrolled.png"), HeadlessRenderer.CapturePng (form, 420, 720));
            var reached = last.Bottom;
            Assert.True (reached <= board.Height, $"the last device ends at {last.Bottom} in a board {board.Height} high");

            // Turning a phone or dragging a window edge lays the page out again while it is scrolled.
            HeadlessRenderer.CapturePng (form, 420, 719);
            HeadlessRenderer.CapturePng (form, 420, 720);
            Assert.Equal (reached, last.Bottom);
            Assert.Equal (devices[0].Height + 12, devices[2].Top - devices[0].Top);
        });

        [Fact]
        public async Task AtNight_ADeviceThatIsOn_IsNotOutlinedInCherry_WhichVanishesIntoTheGround ()
        {
            try {
                await WithBoard ((form, devices, _) => {
                    AlertBuddyTheme.Apply (LookPreference.Night);
                    devices[0].Sounding = true;
                    Assert.Equal (AlertPalette.Butter, devices[0].OutlineColor);
                });
            } finally {
                AlertBuddyTheme.Apply (LookPreference.Day);
            }
        }

        /// <summary>Every main screen in the Night look, for the design review; the ground really is Blueberry on each.</summary>
        [Fact]
        public async Task AtNight_EveryScreenIsOnTheNightGround ()
        {
            var app = SmokeTests.CreateApp ();
            try {
                AlertBuddyTheme.Apply (LookPreference.Night);
                var form = new MainForm (app);
                form.Show ();

                void Capture (string name)
                {
                    var png = HeadlessRenderer.CapturePng (form, 420, 720);
                    File.WriteAllBytes (Path.Combine (TestEnvironment.RenderDirectory, $"night-{name}.png"), png);
                    using var image = SkiaSharp.SKBitmap.Decode (png);
                    var ground = image.GetPixel (image.Width / 60, image.Height / 2);
                    Assert.True ((ground.Red, ground.Green, ground.Blue) == (AlertPalette.Blueberry.R, AlertPalette.Blueberry.G, AlertPalette.Blueberry.B), $"{name} is on {ground}");
                }

                void Send (string id, string title, string text, int priority) => app.Engine.Handle (new NtfyEvent (NtfyEventKind.Message,
                    new NtfyMessage (id, DateTimeOffset.UtcNow, "home-alerts", title, text, priority, [])));

                Send ("w1", "Workshop: temperature warning", "Workshop is at 41.2 °C", 4);
                Capture ("home");
                app.Main.OpenBookCommand.Execute (null);
                Capture ("book");
                var heading = AccessibilityTests.Descendants (form.Controls.Cast<Control> ()).OfType<Label> ().Single (l => l.Tag as string == "heading");
                var ticket = heading.Parent!.Controls.OfType<TicketCard> ().First ();
                Assert.True (heading.Height >= 26 && ticket.Top >= heading.Bottom, $"the day is {heading.Height} high and its first ticket starts at {ticket.Top}");
                app.Navigator.GoBack ();
                app.Main.StartPracticeCommand.Execute (null);
                Capture ("practice");
                Assert.IsType<PracticeViewModel> (app.Navigator.Current).OpenTestBoardCommand.Execute (null);
                Assert.IsType<TestBoardViewModel> (app.Navigator.Current).ToggleCommand.Execute (BoardDevice.Bell);
                Capture ("board");
                app.Navigator.GoBack ();
                app.Navigator.GoBack ();
                app.Navigator.GoTo<SettingsViewModel> ();
                Capture ("settings");
                app.Navigator.GoBack ();
                Send ("a1", "Workshop: temperature alarm", "Workshop is at 50.6 °C", 5);
                Assert.IsType<AlarmViewModel> (app.Navigator.Current);
                Capture ("alarm");
                var told = AccessibilityTests.Descendants (form.Controls.Cast<Control> ()).OfType<ChunkyButton> ().Single (b => b.Name == "alarm.told");
                Assert.Equal ((AlertPalette.Cherry, AlertPalette.Paper), (told.FillColor, told.OutlineColor));      // never Cherry straight on Blueberry
                var detail = AccessibilityTests.Descendants (form.Controls.Cast<Control> ()).Single (c => c.Name == "alarm.detail");
                Assert.InRange (detail.Left + detail.Width / 2, detail.Parent!.Width / 2 - 1, detail.Parent.Width / 2 + 1);
            } finally {
                await app.DisposeAsync ();
                AlertBuddyTheme.Apply (LookPreference.Day);
            }
        }

        [Fact]
        public Task InFrench_EveryNameFitsItsCard_OnASmallPhone () => WithBoard ((form, devices, _) => {
            File.WriteAllBytes (Path.Combine (TestEnvironment.RenderDirectory, "board-french.png"), HeadlessRenderer.CapturePng (form, 360, 1200));
            using var bitmap = new Majorsilence.Forms.Drawing.Bitmap (10, 10);
            using var g = Majorsilence.Forms.Drawing.Graphics.FromImage (bitmap);
            using var font = AlertFonts.Display (16);
            foreach (var device in devices) {
                var name = device.AccessibleName!;
                Assert.Equal (Words.BoardName (device.Device), name);
                var lines = TextLayout.Wrap (g, name, font, device.Width - 20);
                Assert.True (lines.Count <= 2, $"{name} needs {lines.Count} lines");
                foreach (var line in lines)
                    Assert.True (g.MeasureString (line, font).Width <= device.Width - 14, $"'{line}' is wider than its card");
            }
        }, AppLanguage.French);

        /// <summary>Not a check so much as a contact sheet: every device, off and at moments through its movement, for the design review.</summary>
        [Fact]
        public void DesignReview_ContactSheet ()
        {
            var clock = new ManualTimeProvider (DateTimeOffset.UnixEpoch);
            var devices = Enum.GetValues<BoardDevice> ();
            using var form = new Form ();
            var pictures = new List<AlarmDevice> ();
            double[] moments = [0, 0.07, 0.35, 0.62, 1.0, 2.9];
            for (var d = 0; d < devices.Length; d++) {
                for (var column = 0; column < moments.Length + 2; column++) {
                    var picture = new AlarmDevice (devices[d], clock) { Size = new Size (172, 172), Location = new Point (8 + column * 180, 8 + d * 180), ReduceMotion = column == moments.Length + 1, Tag = column };
                    pictures.Add (picture);
                    form.Controls.Add (picture);
                }
            }

            form.Show ();

            // Column 0 is off, the last is on with reduced motion; the others are switched on in turn so that they end at their moment.
            var now = 0.0;
            foreach (var moment in moments.OrderDescending ()) {
                var at = moments.Max () - moment;
                clock.Advance (TimeSpan.FromSeconds (at - now));
                now = at;
                foreach (var picture in pictures.Where (p => (int)p.Tag! - 1 == Array.IndexOf (moments, moment) || (int)p.Tag! == moments.Length + 1))
                    picture.Sounding = true;
            }

            var sheet = HeadlessRenderer.CapturePng (form, 180 * (moments.Length + 2) + 16, 180 * devices.Length + 60);
            File.WriteAllBytes (Path.Combine (TestEnvironment.RenderDirectory, "board-sheet.png"), sheet);
            Assert.NotEmpty (sheet);
        }

        public static TheoryData<BoardDevice> Devices () => [.. Enum.GetValues<BoardDevice> ()];
    }
}
