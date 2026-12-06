using System.Drawing;
using AlertBuddy.Shared.Theme;
using AlertBuddy.ViewModels.Copy;
using AlertBuddy.ViewModels.Screens;
using Majorsilence.Forms;
using Majorsilence.Forms.Drawing;

namespace AlertBuddy.Shared.Controls
{
    /// <summary>
    /// One device on the test board: a drawing of a strobe, a horn and strobe, a bell or a ceiling speaker, with its name under it. It moves only
    /// while <see cref="Sounding"/>, the way the real one does. Under reduced motion nothing flashes, swings or spreads: the light glows steadily
    /// and the waves are drawn still, so the picture still says "this one is on".
    /// </summary>
    public sealed class AlarmDevice : Control
    {
        private const int NameHeight = 44;

        // Same cadence as the beacon, and the timer runs only while something is on, so an idle board costs nothing.
        private readonly Majorsilence.Forms.Timer timer = new () { Interval = 33, Enabled = false };
        private double seconds;
        private bool sounding;
        private string title = "";

        /// <summary>Creates the device picture for <paramref name="device"/>.</summary>
        public AlarmDevice (BoardDevice device)
        {
            Device = device;

            // Like a button: a quick second tap turns the device off again rather than being swallowed as a double-click.
            SetStyle (ControlStyles.StandardDoubleClick, false);
            title = Words.BoardName (device);
            AccessibleRole = AccessibleRole.PushButton;
            AccessibleName = title;
            AccessibleDescription = Words.BoardCaption (device);
            timer.Tick += (_, _) => {
                seconds += 0.033;
                Invalidate ();
            };
        }

        /// <summary>Which device this draws.</summary>
        public BoardDevice Device { get; }

        /// <summary>Follows <see cref="AlertMotion"/> (the grown-up's choice, else the system's) unless set here.</summary>
        public bool ReduceMotion { get => reduceOverride ?? AlertMotion.Reduce; set => reduceOverride = value; }
        private bool? reduceOverride;

        /// <summary>Whether the device is on.</summary>
        public bool Sounding {
            get => sounding;
            set {
                if (sounding == value)
                    return;

                sounding = value;
                seconds = 0;
                timer.Enabled = value;
                Invalidate ();
            }
        }

        /// <summary>Whether a strobe's lens is bright now: a short flash each time round, or a steady glow under reduced motion.</summary>
        public static bool FlashIsOn (double seconds) => seconds * TestBoardViewModel.FlashesPerSecond % 1 < 0.25;

        /// <summary>Whether the horn is mid-beep now: three beeps of half a second, then a pause.</summary>
        public static bool HornIsOn (double seconds) => seconds % 4 is var t && t < 2.5 && t % 1 < 0.5;

        private float Brightness {
            get {
                if (!sounding)
                    return 0;

                if (ReduceMotion)
                    return 0.7f + (float)Math.Sin (seconds * 1.5) * 0.15f;

                return FlashIsOn (seconds) ? 1 : 0.1f;
            }
        }

        /// <inheritdoc/>
        protected override void OnPaint (PaintEventArgs e)
        {
            base.OnPaint (e);

            var g = e.Graphics;
            var w = ClientSize.Width;
            var h = ClientSize.Height;

            var card = new RectangleF (2, 2, w - 4, h - 4);
            using (var fill = new SolidBrush (AlertPalette.Paper))
                g.FillRoundedRectangle (fill, card, 16);
            using (var outline = new Pen (sounding ? AlertPalette.Cherry : AlertPalette.GrapeInk, sounding ? 4f : 2.5f))
                g.DrawRoundedRectangle (outline, card, 16);

            var picture = Math.Max (0, Math.Min (w - 24, h - NameHeight - 16));
            var centre = new PointF (w / 2f, 12 + picture / 2f);
            switch (Device) {
                case BoardDevice.Strobe: DrawStrobe (g, centre, picture); break;
                case BoardDevice.HornStrobe: DrawHornStrobe (g, centre, picture); break;
                case BoardDevice.Bell: DrawBell (g, centre, picture); break;
                default: DrawSpeaker (g, centre, picture); break;
            }

            using var font = AlertFonts.Display (16);
            using var ink = new SolidBrush (AlertPalette.GrapeInk);
            var lines = TextLayout.Wrap (g, title, font, w - 16);
            TextLayout.DrawCentered (g, lines, font, ink, new RectangleF (0, h - NameHeight - 4, w, NameHeight));
        }

        private void DrawLens (Graphics g, RectangleF lens)
        {
            var bright = Brightness;
            var off = AlertPalette.Asleep;
            var on = Color.FromArgb (0xFF, 0xFF, 0xF0);
            var colour = Color.FromArgb (
                (int)(off.R + (on.R - off.R) * bright), (int)(off.G + (on.G - off.G) * bright), (int)(off.B + (on.B - off.B) * bright));

            if (bright > 0.5f) {
                // Rays: a short burst round the lens, longer the brighter it is.
                var c = new PointF (lens.X + lens.Width / 2, lens.Y + lens.Height / 2);
                using var ray = new Pen (Color.FromArgb ((int)(220 * bright), AlertPalette.Butter), 4f);
                for (var i = 0; i < 12; i++) {
                    var a = i * Math.PI / 6;
                    var r1 = lens.Width * 0.62f;
                    var r2 = r1 + lens.Width * 0.22f * bright;
                    g.DrawLine (ray, c.X + (float)Math.Cos (a) * r1, c.Y + (float)Math.Sin (a) * r1, c.X + (float)Math.Cos (a) * r2, c.Y + (float)Math.Sin (a) * r2);
                }
            }

            using (var brush = new SolidBrush (colour))
                g.FillRoundedRectangle (brush, lens, 8);
            using var pen = new Pen (AlertPalette.GrapeInk, 2.5f);
            g.DrawRoundedRectangle (pen, lens, 8);
        }

        private void DrawStrobe (Graphics g, PointF c, float s)
        {
            var plate = new RectangleF (c.X - s * 0.36f, c.Y - s * 0.36f, s * 0.72f, s * 0.72f);
            using (var brush = new SolidBrush (Color.White))
                g.FillRoundedRectangle (brush, plate, 14);
            using (var pen = new Pen (AlertPalette.GrapeInk, 3f))
                g.DrawRoundedRectangle (pen, plate, 14);

            DrawLens (g, new RectangleF (c.X - s * 0.24f, c.Y - s * 0.24f, s * 0.48f, s * 0.48f));
        }

        private void DrawHornStrobe (Graphics g, PointF c, float s)
        {
            var plate = new RectangleF (c.X - s * 0.3f, c.Y - s * 0.4f, s * 0.6f, s * 0.8f);
            using (var brush = new SolidBrush (AlertPalette.Cherry))
                g.FillRoundedRectangle (brush, plate, 12);
            using (var pen = new Pen (AlertPalette.GrapeInk, 3f))
                g.DrawRoundedRectangle (pen, plate, 12);

            // The horn's grille: slots across the top half.
            using (var slot = new Pen (AlertPalette.Paper, 4f)) {
                for (var i = 0; i < 4; i++) {
                    var y = plate.Y + plate.Height * (0.10f + i * 0.09f);
                    g.DrawLine (slot, plate.X + plate.Width * 0.2f, y, plate.Right - plate.Width * 0.2f, y);
                }
            }

            DrawLens (g, new RectangleF (plate.X + plate.Width * 0.15f, plate.Y + plate.Height * 0.5f, plate.Width * 0.7f, plate.Height * 0.38f));

            if (sounding && (ReduceMotion || HornIsOn (seconds)))
                DrawWaves (g, new PointF (c.X, plate.Y + plate.Height * 0.22f), s * 0.55f, phase: 0.5);
        }

        private void DrawBell (Graphics g, PointF c, float s)
        {
            // Swings about the hook it hangs from; still under reduced motion.
            var swing = sounding && !ReduceMotion ? (float)Math.Sin (seconds * Math.PI * 2 * 3) * 16f : 0f;
            var hook = new PointF (c.X, c.Y - s * 0.42f);

            var state = g.Save ();
            g.TranslateTransform (hook.X, hook.Y);
            g.RotateTransform (swing);

            var body = new RectangleF (-s * 0.27f, s * 0.04f, s * 0.54f, s * 0.58f);
            using (var brush = new SolidBrush (AlertPalette.Butter))
                g.FillEllipse (brush, body);
            var rim = new RectangleF (-s * 0.34f, s * 0.54f, s * 0.68f, s * 0.12f);
            using (var brush = new SolidBrush (AlertPalette.Butter))
                g.FillRoundedRectangle (brush, rim, 6);
            using (var pen = new Pen (AlertPalette.GrapeInk, 3f)) {
                g.DrawEllipse (pen, body);
                g.DrawRoundedRectangle (pen, rim, 6);
                g.DrawLine (pen, 0, 0, 0, s * 0.06f);
            }

            using (var brush = new SolidBrush (AlertPalette.GrapeInk))
                g.FillEllipse (brush, -s * 0.05f, s * 0.64f, s * 0.1f, s * 0.1f);
            g.Restore (state);

            using (var brush = new SolidBrush (AlertPalette.GrapeInk))
                g.FillEllipse (brush, hook.X - 5, hook.Y - 5, 10, 10);

            if (sounding)
                DrawWaves (g, new PointF (c.X, c.Y + s * 0.1f), s * 0.6f, phase: 0.5);
        }

        private void DrawSpeaker (Graphics g, PointF c, float s)
        {
            var r = s * 0.36f;
            using (var brush = new SolidBrush (Color.White))
                g.FillEllipse (brush, c.X - r, c.Y - r, r * 2, r * 2);
            using (var pen = new Pen (AlertPalette.GrapeInk, 3f)) {
                g.DrawEllipse (pen, c.X - r, c.Y - r, r * 2, r * 2);
                for (var i = 1; i <= 3; i++) {
                    var ri = r * i / 4f;
                    g.DrawEllipse (pen, c.X - ri, c.Y - ri, ri * 2, ri * 2);
                }
            }

            using (var brush = new SolidBrush (AlertPalette.GrapeInk))
                g.FillEllipse (brush, c.X - r * 0.1f, c.Y - r * 0.1f, r * 0.2f, r * 0.2f);

            if (sounding)
                DrawWaves (g, c, s * 0.9f, phase: 0.5);
        }

        // Rings spreading out from a point and fading. Under reduced motion they are drawn still.
        private void DrawWaves (Graphics g, PointF centre, float reach, double phase)
        {
            for (var i = 0; i < 3; i++) {
                var t = ReduceMotion ? (i + phase) / 3.0 : (seconds * 0.8 + i / 3.0) % 1.0;
                var r = reach * (0.45f + 0.55f * (float)t);
                using var pen = new Pen (Color.FromArgb ((int)(200 * (1 - t)), AlertPalette.GrapeInk), 3f);
                g.DrawEllipse (pen, centre.X - r, centre.Y - r, r * 2, r * 2);
            }
        }

        /// <inheritdoc/>
        protected override void Dispose (bool disposing)
        {
            if (disposing)
                timer.Dispose ();

            base.Dispose (disposing);
        }
    }
}
