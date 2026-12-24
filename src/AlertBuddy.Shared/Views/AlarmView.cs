using System.Drawing;
using AlertBuddy.Shared.Controls;
using AlertBuddy.Shared.Theme;
using AlertBuddy.ViewModels.Screens;
using Majorsilence.Forms;
using Majorsilence.Forms.Mvvm;

namespace AlertBuddy.Shared.Views
{
    /// <summary>
    /// The alarm takeover (PLAN.md sections 4.3, 8.3 and 9): replaces Home while an alarm is unanswered. One big button for the child,
    /// a small hold button for a grown-up.
    /// </summary>
    public sealed class AlarmView : UserControl
    {
        private readonly AlarmViewModel vm;
        private readonly BindingScope scope = new ();

        private readonly BeaconBuddy beacon;
        private readonly Label heading;
        private readonly Label detail;
        private readonly Label stopwatch;
        private readonly ChunkyButton toldButton;
        private readonly Label thankYou;
        private readonly ChunkyButton gotItButton;

        /// <summary>Builds the takeover for <paramref name="vm"/>.</summary>
        public AlarmView (AlarmViewModel vm)
        {
            this.vm = vm ?? throw new ArgumentNullException (nameof (vm));
            Dock = DockStyle.Fill;
            // A neutral ground, not a Cherry wash: state colour is the beacon's job (PLAN.md section 8.2's "colour is never
            // decoration"), and a Cherry background would also swallow the beacon's own Cherry lamp and Paper ring whole.
            BackColor = AlertPalette.Ground;

            beacon = new BeaconBuddy { Size = new Size (200, 200), Level = BeaconMood.Alarm }.Named ("alarm.buddy");
            Controls.Add (beacon);

            // The one instruction on the one screen that must be understood at a glance: big, in the buddy's own face.
            heading = new Label { AutoSize = false, Text = vm.Heading, ForeColor = AlertPalette.OnGround, Font = AlertFonts.Display (24), TextAlign = ContentAlignment.TopCenter };
            Controls.Add (heading);

            // These lines are as wide as the page and centre their own words. Sizing them to their words and centring them by that size put them
            // off to one side, because a label that has just been given its words has not measured them yet.
            detail = new Label { AutoSize = false, ForeColor = AlertPalette.OnGround, TextAlign = ContentAlignment.TopCenter }.Named ("alarm.detail");
            Controls.Add (detail);

            stopwatch = new Label { AutoSize = false, ForeColor = AlertPalette.OnGround, Font = AlertFonts.Display (20), TextAlign = ContentAlignment.TopCenter }.Named ("alarm.stopwatch");
            Controls.Add (stopwatch);

            toldButton = new ChunkyButton { Text = vm.ToldButtonText, Height = 72, Primary = true }.Named ("alarm.told");
            toldButton.Click += (_, _) => vm.ToldAGrownUpCommand.Execute (null);
            Controls.Add (toldButton);

            thankYou = new Label { AutoSize = false, TextAlign = ContentAlignment.TopCenter, ForeColor = AlertPalette.OnGround, Visible = false, Text = vm.ThankYouText };
            Controls.Add (thankYou);

            // A plain tap: it only changes local state, and a hold in front of it made a grown-up wait while the alarm sounded.
            gotItButton = new ChunkyButton { Text = vm.GotItButtonText, Size = new Size (140, 48) }.Named ("alarm.gotIt");
            gotItButton.Click += (_, _) => vm.GotItCommand.Execute (null);
            Controls.Add (gotItButton);

            scope.Add (vm.Observe (nameof (AlarmViewModel.StopwatchText), v => v.StopwatchText, text => {
                stopwatch.Text = text;
                PerformCustomLayout ();
            }));
            scope.Add (vm.Observe (nameof (AlarmViewModel.Detail), v => v.Detail, text => {
                detail.Text = text;
                PerformCustomLayout ();
            }));
            scope.Add (vm.Observe (nameof (AlarmViewModel.IsAcknowledged), v => v.IsAcknowledged, acknowledged => {
                beacon.Level = acknowledged ? BeaconMood.Reassured : BeaconMood.Alarm;
                toldButton.Visible = !acknowledged;
                thankYou.Visible = acknowledged;
                beacon.Invalidate ();
                PerformCustomLayout ();
            }));

            Resize += (_, _) => PerformCustomLayout ();
            PerformCustomLayout ();
        }

        private void PerformCustomLayout ()
        {
            var w = Width;
            var centerX = w / 2;

            beacon.Location = new Point (centerX - beacon.Width / 2, 32);
            // The one instruction wraps rather than runs off a narrow screen: a longer language needs a second line.
            const int headingLine = 36, headingCharWidth = 14;
            var headingWidth = Math.Max (100, w - 32);
            var headingLines = Math.Max (1, (heading.Text.Length * headingCharWidth + headingWidth - 1) / headingWidth);
            heading.Size = new Size (headingWidth, headingLines * headingLine);
            heading.Location = new Point (centerX - heading.Width / 2, beacon.Bottom + 16);
            detail.Size = new Size (headingWidth, FormColumn.ParagraphHeight (detail.Text, headingWidth));
            detail.Location = new Point (heading.Left, heading.Bottom + 8);

            stopwatch.Size = new Size (headingWidth, 32);
            stopwatch.Location = new Point (heading.Left, detail.Bottom + 8);

            if (!vm.IsAcknowledged) {
                toldButton.Size = new Size (Math.Min (420, w - 48), 72);
                toldButton.Location = new Point (centerX - toldButton.Width / 2, stopwatch.Bottom + 28);
            } else {
                thankYou.Size = new Size (headingWidth, FormColumn.ParagraphHeight (thankYou.Text, headingWidth));
                thankYou.Location = new Point (heading.Left, stopwatch.Bottom + 28);
            }

            gotItButton.Location = new Point (centerX - gotItButton.Width / 2, Height - gotItButton.Height - 24);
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
