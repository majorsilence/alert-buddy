using System.Drawing;
using AlertBuddy.Shared.Views;
using AlertBuddy.ViewModels.Screens;
using Majorsilence.Forms;
using Majorsilence.Forms.Headless;
using SkiaSharp;
using Xunit;

namespace AlertBuddy.Shared.Tests
{
    /// <summary>
    /// Wrapped text at a phone's size. At a scale such as 2.75 (<c>MF_HEADLESS_SCALE=2.75</c>, a Pixel 5) the drawn font rounds up, and a
    /// paragraph given only its measured height lost its last line: first run never said "smoke or heat alarms".
    /// </summary>
    public class PhoneScaleTests
    {
        [Fact]
        public async Task EveryWrappedParagraph_InFirstRun_DrawsItsLastLine ()
        {
            var app = SmokeTests.CreateApp ();
            try {
                var form = new MainForm (app);
                form.Show ();
                app.Navigator.GoTo<FirstRunViewModel> ();
                var firstRun = Assert.IsType<FirstRunViewModel> (app.Navigator.Current);

                firstRun.BuddyName = "Pip";
                firstRun.NextCommand.Execute (null);
                var seen = AssertLastLines (form);

                firstRun.Pin = "1234";
                firstRun.PinConfirm = "1234";
                firstRun.NextCommand.Execute (null);
                firstRun.ServerUrl = "https://ntfy.example.com";
                firstRun.Topic = "home-alerts";
                firstRun.NextCommand.Execute (null);
                firstRun.NextCommand.Execute (null);
                Assert.Equal (FirstRunStep.Practice, firstRun.Step);
                seen += AssertLastLines (form);

                Assert.True (seen >= 3, $"only {seen} wrapped paragraphs were looked at");
            } finally {
                await app.DisposeAsync ();
            }
        }

        private static int AssertLastLines (MainForm form)
        {
            using var picture = SKBitmap.Decode (HeadlessRenderer.CapturePng (form, 393, 851));
            var scale = picture.Width / 393f;
            var seen = 0;

            foreach (var label in AccessibilityTests.Descendants (form.Controls.Cast<Control> ()).OfType<Label> ()) {
                if (label.Parent is not FormColumn || !label.Visible || label.Height < 40 || label.Text.Length < 40)
                    continue;

                int x = 0, y = 0;
                for (Control? c = label; c is not null; c = c.Parent) {
                    x += c.Left;
                    y += c.Top;
                }

                // The bottom third of the label holds nothing but its last line.
                var ground = picture.GetPixel ((int)((x + label.Width - 2) * scale), (int)((y + label.Height - 2) * scale));
                var inked = false;
                for (var row = (int)((y + label.Height * 2 / 3) * scale); row < (int)((y + label.Height) * scale) && !inked; row++)
                    for (var column = (int)(x * scale); column < (int)((x + label.Width / 2) * scale) && !inked; column++)
                        inked = picture.GetPixel (column, row) != ground;

                Assert.True (inked, $"the last line is missing at scale {scale}: {label.Text}");
                seen++;
            }

            return seen;
        }
    }
}
