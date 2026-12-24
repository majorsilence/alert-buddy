using System.Drawing;
using AlertBuddy.Shared.Theme;
using AlertBuddy.ViewModels.Copy;
using AlertBuddy.ViewModels.Screens;
using Majorsilence.Forms;
using Majorsilence.Forms.Drawing;

namespace AlertBuddy.Shared.Controls
{
    /// <summary>
    /// One device on the test board: a sticker of a real alarm device with its name under it. It moves only while <see cref="Sounding"/>, in
    /// time with its sound (<see cref="BoardMotion"/>). Under reduced motion nothing flashes, turns, shakes or spreads: lights glow steadily
    /// and the sound marks are drawn still, so the picture still says "this one is on".
    /// </summary>
    public sealed class AlarmDevice : PaperSurface
    {
        private const int NameHeight = 44;
        private const float Line = 3f;

        private static readonly Color Metal = AlertPalette.Asleep;
        private static readonly Color DarkCherry = Mix (AlertPalette.Cherry, AlertPalette.GrapeInk, 0.35);

        // Same cadence as the beacon, and the timer runs only while something is on, so an idle board costs nothing. It only asks for a repaint:
        // the time comes from the clock, because a busy phone drops ticks and a picture that counts them falls behind its sound.
        private readonly Majorsilence.Forms.Timer timer = new () { Interval = 33, Enabled = false };
        private readonly TimeProvider time;
        private readonly string title;
        private readonly (float, float, float, float) corners;
        private long startedAt;
        private bool sounding;

        /// <summary>Creates the device picture for <paramref name="device"/>. <paramref name="time"/> is the clock it moves by, the system's when null.</summary>
        public AlarmDevice (BoardDevice device, TimeProvider? time = null)
        {
            Device = device;
            this.time = time ?? TimeProvider.System;

            // Like a button: a quick second tap turns the device off again rather than being swallowed as a double-click.
            SetStyle (ControlStyles.StandardDoubleClick, false);

            // Seeded by the device, not by how many surfaces were made before it, so the board looks the same every time it is opened.
            var random = new Random (100 + (int)device);
            float Corner () => 12f + (float)random.NextDouble () * 8f;
            corners = (Corner (), Corner (), Corner (), Corner ());

            title = Words.BoardName (device);
            AccessibleRole = AccessibleRole.PushButton;
            AccessibleName = title;
            AccessibleDescription = Words.BoardCaption (device);
            timer.Tick += (_, _) => Invalidate ();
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
                startedAt = time.GetTimestamp ();
                timer.Enabled = value;
                AccessibleDescription = value ? Words.BoardOn (Device) : Words.BoardCaption (Device);

                // Notice, not Cherry: at night Cherry would vanish into the Blueberry ground.
                OutlineColor = value ? AlertPalette.Notice : AlertPalette.GrapeInk;
                FillColor = value ? Color.White : AlertPalette.Paper;
                Invalidate ();
            }
        }

        private double Seconds => sounding ? time.GetElapsedTime (startedAt).TotalSeconds : 0;

        private bool Moving => sounding && !ReduceMotion;

        /// <inheritdoc/>
        protected override (float TopLeft, float TopRight, float BottomRight, float BottomLeft) CornerRadii => corners;

        /// <inheritdoc/>
        protected override RectangleF GetSurfaceBounds (float logicalWidth, float logicalHeight)
            => new (2, 2, logicalWidth - ShadowOffset - 4, logicalHeight - ShadowOffset - 4);

        /// <inheritdoc/>
        protected override void OnMouseDown (MouseEventArgs e)
        {
            base.OnMouseDown (e);
            Pressed = true;
        }

        /// <inheritdoc/>
        protected override void OnMouseUp (MouseEventArgs e)
        {
            base.OnMouseUp (e);
            Pressed = false;
        }

        /// <inheritdoc/>
        protected override void OnMouseLeave (EventArgs e)
        {
            base.OnMouseLeave (e);
            Pressed = false;
        }

        /// <inheritdoc/>
        protected override void OnPaint (PaintEventArgs e)
        {
            base.OnPaint (e);

            var g = e.Graphics;
            var card = GetSurfaceBounds (ClientSize.Width, ClientSize.Height);
            if (Pressed)
                card.Offset (ShadowOffset, ShadowOffset);

            var s = Math.Max (0, Math.Min (card.Width - 20, card.Height - NameHeight - 12));
            var c = new PointF (card.X + card.Width / 2, card.Y + 8 + (card.Height - NameHeight - 8) / 2);
            var t = Seconds;

            // Rays and sound marks reach out as far as the card and no further, and never across the name.
            var state = g.Save ();
            g.SetClip (new RectangleF (card.X + 3, card.Y + 3, card.Width - 6, card.Height - NameHeight - 3));
            switch (Device) {
                case BoardDevice.Strobe: DrawStrobe (g, c, s, t); break;
                case BoardDevice.HornStrobe: DrawHornStrobe (g, c, s, t); break;
                case BoardDevice.Bell: DrawBell (g, c, s, t); break;
                case BoardDevice.SmokeAlarm: DrawSmokeAlarm (g, c, s, t); break;
                case BoardDevice.Siren: DrawSiren (g, c, s, t); break;
                case BoardDevice.SpinningLight: DrawSpinningLight (g, c, s, t); break;
                case BoardDevice.Buzzer: DrawBuzzer (g, c, s, t); break;
                default: DrawSpeaker (g, c, s, t); break;
            }
            g.Restore (state);

            using var font = AlertFonts.Display (16);
            using var ink = new SolidBrush (AlertPalette.GrapeInk);
            var lines = TextLayout.Wrap (g, title, font, card.Width - 12);
            TextLayout.DrawCentered (g, lines, font, ink, new RectangleF (card.X, card.Bottom - NameHeight - 2, card.Width, NameHeight));
        }

        // ---- the devices ----

        private void DrawStrobe (Graphics g, PointF c, float s, double t)
        {
            var light = Light (t);
            Burst (g, c, s * 0.46f, s * 0.76f, light, squash: 0.68f);      // wider than tall, as the space above the name is

            var plate = Around (c, s * 0.70f, s * 0.70f);
            Box (g, plate, 12, Color.White);
            Screws (g, plate);
            Lens (g, Around (c, s * 0.50f, s * 0.40f), light);
        }

        private void DrawHornStrobe (Graphics g, PointF c, float s, double t)
        {
            var beeping = sounding && (ReduceMotion || BoardMotion.BeepIsOn (t));
            if (beeping)
                Waves (g, new PointF (c.X, c.Y + s * 0.2f), s * 0.36f, s * 0.68f, t);

            var light = Light (t);
            var lens = new PointF (c.X, c.Y - s * 0.22f);
            Burst (g, lens, s * 0.30f, s * 0.48f, light);

            c = Shaken (c, t, beeping);
            var plate = Around (c, s * 0.56f, s * 0.88f);
            Box (g, plate, 12, AlertPalette.Cherry);
            Lens (g, Around (new PointF (c.X, c.Y - s * 0.22f), s * 0.42f, s * 0.26f), light);

            // The horn: a round mouth behind slots.
            var mouth = new PointF (c.X, c.Y + s * 0.19f);
            Disc (g, mouth, s * 0.19f, DarkCherry);
            using var slot = new Pen (AlertPalette.Paper, Math.Max (2f, s * 0.03f));
            for (var i = -2; i <= 2; i++) {
                var y = mouth.Y + i * s * 0.062f;
                var half = (float)Math.Sqrt (0.145f * 0.145f - i * i * 0.062f * 0.062f + 0.002f) * s;
                g.DrawLine (slot, mouth.X - half, y, mouth.X + half, y);
            }
        }

        private void DrawBell (Graphics g, PointF c, float s, double t)
        {
            var back = Moving ? BoardMotion.HammerBack (t) : sounding ? 0 : 0.6;
            var sinceStrike = t % BoardMotion.BellStrikeSeconds;
            var r = s * 0.38f;
            var centre = new PointF (c.X - s * 0.04f, c.Y - s * 0.04f);

            if (sounding)
                Waves (g, centre, r * 1.15f, s * 0.72f, t);

            // The gong shivers after each strike and settles before the next.
            var gong = centre;
            if (Moving)
                gong.X -= (float)(Math.Cos (sinceStrike * 70) * Math.Exp (-9 * sinceStrike)) * s * 0.022f;

            // The hammer: an arm from the works box under the gong, its head meeting the rim at the lower right.
            var works = Around (new PointF (centre.X + s * 0.36f, centre.Y + s * 0.43f), s * 0.24f, s * 0.15f);
            var rim = new PointF (centre.X + r * 0.80f, centre.Y + r * 0.72f);
            var head = new PointF (rim.X + s * (0.045f + 0.075f * (float)back), rim.Y - s * 0.02f * (float)back);

            Disc (g, gong, r, AlertPalette.Cherry, shadow: true);
            using (var ring = new Pen (DarkCherry, Line))
                Circle (g, ring, gong, r * 0.70f);
            using (var shine = new Pen (AlertPalette.Paper, Math.Max (2.5f, s * 0.035f)))
                g.DrawArc (shine, gong.X - r * 0.84f, gong.Y - r * 0.84f, r * 1.68f, r * 1.68f, 195, 62);
            Disc (g, gong, r * 0.20f, AlertPalette.Butter);

            Box (g, works, 4, Metal);
            using (var arm = new Pen (AlertPalette.GrapeInk, Math.Max (3f, s * 0.04f)))
                g.DrawLine (arm, works.X + works.Width * 0.6f, works.Y, head.X, head.Y);
            Disc (g, head, s * 0.055f, AlertPalette.Butter);

            if (sounding && (ReduceMotion || sinceStrike < 0.1)) {
                using var spark = new Pen (AlertPalette.GrapeInk, 2.5f);
                for (var i = 0; i < 3; i++) {
                    var a = (-28 + i * 34) * Math.PI / 180;
                    Ray (g, spark, head, a, s * 0.09f, s * 0.16f);
                }
            }
        }

        private void DrawSpeaker (Graphics g, PointF c, float s, double t)
        {
            var r = s * 0.42f;
            if (sounding)
                Waves (g, c, r * 1.1f, s * 0.72f, t);

            Disc (g, c, r, Color.White, shadow: true);
            using (var rim = new Pen (AlertPalette.GrapeInk, 2f))
                Circle (g, rim, c, r * 0.80f);

            // A pierced grille: rings of holes. While it talks a ripple runs outward and each hole swells as it passes.
            using var hole = new SolidBrush (AlertPalette.GrapeInk);
            for (var ring = 0; ring <= 3; ring++) {
                var count = ring == 0 ? 1 : ring * 6;
                var swell = Moving ? 1 + 0.45 * Math.Sin (t * 9 - ring * 1.5) : 1;
                var size = (float)(r * 0.062 * swell);
                for (var i = 0; i < count; i++) {
                    var a = 2 * Math.PI * i / count;
                    var at = Along (c, a, r * 0.21f * ring);
                    g.FillEllipse (hole, at.X - size, at.Y - size, size * 2, size * 2);
                }
            }
        }

        private void DrawSmokeAlarm (Graphics g, PointF c, float s, double t)
        {
            var beeping = sounding && (ReduceMotion || BoardMotion.BeepIsOn (t));
            var r = s * 0.42f;
            if (beeping)
                Waves (g, c, r * 1.1f, s * 0.72f, t);

            Disc (g, c, r, Color.White, shadow: true);

            // The slots the smoke drifts in through.
            using (var vent = new Pen (Metal, Math.Max (2.5f, s * 0.03f))) {
                for (var i = 0; i < 20; i++)
                    Ray (g, vent, c, 2 * Math.PI * i / 20, r * 0.66f, r * 0.84f);
            }

            using (var inner = new Pen (AlertPalette.GrapeInk, 2f))
                Circle (g, inner, c, r * 0.54f);
            Disc (g, new PointF (c.X, c.Y + r * 0.10f), r * 0.24f, AlertPalette.Paper);

            // The lamp beats with the beeps, and has a ring round it when lit so it is not told by colour alone.
            var lamp = new PointF (c.X, c.Y - r * 0.33f);
            if (beeping) {
                using var glow = new Pen (AlertPalette.Cherry, 2.5f);
                Circle (g, glow, lamp, r * 0.17f);
            }
            using (var brush = new SolidBrush (beeping ? AlertPalette.Cherry : Metal))
                FillCircle (g, brush, lamp, r * 0.09f);
        }

        private void DrawSiren (Graphics g, PointF c, float s, double t)
        {
            var level = !sounding ? 0f : ReduceMotion ? 1f : (float)BoardMotion.SirenLevel (t);
            var y = c.Y - s * 0.12f;
            if (sounding) {
                // The higher it sings, the further it carries.
                var reach = s * (0.62f + 0.16f * level);
                Waves (g, new PointF (c.X, y), s * 0.46f, reach, t);
            }

            var pole = new RectangleF (c.X - s * 0.045f, y, s * 0.09f, s * 0.60f);
            Box (g, pole, 2, Metal);

            if (Moving)
                y += (float)Math.Sin (t * 60) * level * s * 0.008f;

            // Two trumpets, back to back.
            foreach (var side in new[] { -1f, 1f }) {
                PointF[] trumpet = [
                    new (c.X + side * s * 0.08f, y - s * 0.07f), new (c.X + side * s * 0.24f, y - s * 0.10f), new (c.X + side * s * 0.38f, y - s * 0.22f),
                    new (c.X + side * s * 0.38f, y + s * 0.22f), new (c.X + side * s * 0.24f, y + s * 0.10f), new (c.X + side * s * 0.08f, y + s * 0.07f),
                ];
                using (var brush = new SolidBrush (AlertPalette.Butter))
                    g.FillPolygon (brush, trumpet);
                using (var pen = new Pen (AlertPalette.GrapeInk, Line))
                    g.DrawPolygon (pen, trumpet);

                var mouth = new RectangleF (c.X + side * s * 0.38f - s * 0.05f, y - s * 0.22f, s * 0.10f, s * 0.44f);
                using (var brush = new SolidBrush (AlertPalette.GrapeInk))
                    g.FillEllipse (brush, mouth);
            }

            // The motor between them, with a rotor whose blades turn faster the higher the note.
            var motor = new PointF (c.X, y);
            Disc (g, motor, s * 0.15f, AlertPalette.Cherry);
            using (var blade = new Pen (AlertPalette.Paper, Math.Max (2.5f, s * 0.035f))) {
                // The angle is the siren's speed added up over time, so the blades never jump.
                var turned = Moving ? 5 * (t - BoardMotion.SirenSeconds / (2 * Math.PI) * Math.Sin (2 * Math.PI * t / BoardMotion.SirenSeconds)) : 0;
                for (var i = 0; i < 3; i++)
                    Ray (g, blade, motor, turned + i * 2 * Math.PI / 3, s * 0.03f, s * 0.10f);
            }
        }

        private void DrawSpinningLight (Graphics g, PointF c, float s, double t)
        {
            // Seen from the side, a turning beam is long when it points across and short when it points at you.
            var angle = Moving ? BoardMotion.TurnAngle (t) : 0;
            var across = (float)Math.Cos (angle);
            var towards = (float)Math.Abs (Math.Sin (angle));
            var lamp = new PointF (c.X, c.Y - s * 0.02f);

            // Pointing at you it is not a beam but a dazzle; between the two it is hidden behind the glass.
            if (sounding)
                Burst (g, lamp, s * 0.27f, s * 0.60f, (towards - 0.85f) / 0.15f);
            if (sounding && Math.Abs (across) > 0.4f) {
                using var beam = new SolidBrush (AlertPalette.Butter);
                foreach (var side in new[] { -1f, 1f }) {
                    var far = lamp.X + side * across * s * 0.95f;
                    g.FillPolygon (beam, (PointF[])[
                        new (lamp.X, lamp.Y - s * 0.05f), new (far, lamp.Y - s * 0.26f), new (far, lamp.Y + s * 0.26f), new (lamp.X, lamp.Y + s * 0.05f),
                    ]);
                }
            }

            var dome = new RectangleF (c.X - s * 0.28f, c.Y - s * 0.42f, s * 0.56f, s * 0.68f);
            var glass = sounding ? Mix (AlertPalette.Tangerine, AlertPalette.Butter, 0.55 * towards) : Mix (AlertPalette.Tangerine, AlertPalette.Paper, 0.45);
            using (var brush = new SolidBrush (glass))
                g.FillRoundedRectangle (brush, dome, s * 0.28f, s * 0.28f, 4, 4);

            // The mirror behind the bulb goes round with the beam.
            if (sounding) {
                var half = s * (0.05f + 0.09f * towards);
                using var mirror = new SolidBrush (Color.White);
                g.FillEllipse (mirror, lamp.X - half, lamp.Y - s * 0.14f, half * 2, s * 0.28f);
            } else {
                FillCircle (g, Metal, lamp, s * 0.07f);
            }

            using (var pen = new Pen (AlertPalette.GrapeInk, Line))
                g.DrawRoundedRectangle (pen, dome, s * 0.28f, s * 0.28f, 4, 4);
            using (var shine = new Pen (AlertPalette.Paper, Math.Max (2.5f, s * 0.035f)))
                g.DrawArc (shine, dome.X + s * 0.05f, dome.Y + s * 0.05f, s * 0.34f, s * 0.34f, 190, 55);

            Box (g, Around (new PointF (c.X, c.Y + s * 0.34f), s * 0.74f, s * 0.17f), 6, Metal);
        }

        private void DrawBuzzer (Graphics g, PointF c, float s, double t)
        {
            var buzzing = sounding && (ReduceMotion || BoardMotion.BuzzIsOn (t));
            if (buzzing) {
                // A buzz is rough, so it is drawn as zigzags and not as round waves.
                var jump = Moving && t % 0.12 < 0.06 ? s * 0.025f : 0;
                using var zig = new Pen (AlertPalette.GrapeInk, Line);
                foreach (var side in new[] { -1f, 1f }) {
                    for (var i = 0; i < 2; i++) {
                        var x = c.X + side * (s * (0.48f + i * 0.13f) + jump);
                        var tall = s * (0.15f + i * 0.07f);
                        for (var k = 0; k < 4; k++) {
                            var x1 = x + (k % 2 == 0 ? 0 : side * s * 0.06f);
                            var x2 = x + (k % 2 == 0 ? side * s * 0.06f : 0);
                            g.DrawLine (zig, x1, c.Y - tall + k * tall / 2, x2, c.Y - tall + (k + 1) * tall / 2);
                        }
                    }
                }
            }

            c = Shaken (c, t, buzzing);
            var plate = Around (c, s * 0.76f, s * 0.76f);
            Box (g, plate, 10, Metal);
            Screws (g, plate);
            Disc (g, c, s * 0.28f, AlertPalette.Butter);
            Disc (g, c, s * 0.19f, AlertPalette.GrapeInk);
            using var slot = new Pen (AlertPalette.Butter, Math.Max (2f, s * 0.028f));
            for (var i = -1; i <= 1; i++)
                g.DrawLine (slot, c.X + i * s * 0.07f, c.Y - s * (i == 0 ? 0.11f : 0.08f), c.X + i * s * 0.07f, c.Y + s * (i == 0 ? 0.11f : 0.08f));
        }

        // ---- the pieces they are made of ----

        private float Light (double t)
            => !sounding ? 0 : ReduceMotion ? 0.8f : (float)BoardMotion.FlashLevel (t);

        private PointF Shaken (PointF c, double t, bool shaking)
            => shaking && Moving ? new PointF (c.X + (float)Math.Sin (t * 75) * 1.5f, c.Y) : c;

        // A strobe's lens: a clear window over a flash tube.
        private static void Lens (Graphics g, RectangleF lens, float light)
        {
            using (var glass = new SolidBrush (Mix (Metal, Color.FromArgb (0xFF, 0xFF, 0xF0), light)))
                g.FillRoundedRectangle (glass, lens, 7);

            // The bevels of the moulded glass, and the tube across the middle.
            using (var bevel = new Pen (Mix (AlertPalette.Paper, AlertPalette.Butter, light), 2f)) {
                var dx = lens.Width * 0.2f;
                var dy = lens.Height * 0.26f;
                g.DrawLine (bevel, lens.X + 3, lens.Y + 3, lens.X + dx, lens.Y + dy);
                g.DrawLine (bevel, lens.Right - 3, lens.Y + 3, lens.Right - dx, lens.Y + dy);
                g.DrawLine (bevel, lens.X + 3, lens.Bottom - 3, lens.X + dx, lens.Bottom - dy);
                g.DrawLine (bevel, lens.Right - 3, lens.Bottom - 3, lens.Right - dx, lens.Bottom - dy);
            }

            var tube = new RectangleF (lens.X + lens.Width * 0.24f, lens.Y + lens.Height * 0.38f, lens.Width * 0.52f, lens.Height * 0.24f);
            using (var fill = new SolidBrush (Mix (AlertPalette.Paper, AlertPalette.Butter, light)))
                g.FillRoundedRectangle (fill, tube, tube.Height / 2);
            using (var thin = new Pen (AlertPalette.GrapeInk, 2f))
                g.DrawRoundedRectangle (thin, tube, tube.Height / 2);
            using (var pen = new Pen (AlertPalette.GrapeInk, 2.5f))
                g.DrawRoundedRectangle (pen, lens, 7);
        }

        // A cut-paper star behind a light, shooting out with the flash and drawn back as it fades.
        private static void Burst (Graphics g, PointF c, float inner, float outer, float light, float squash = 1)
        {
            if (light < 0.05f)
                return;

            const int points = 14;
            var star = new PointF[points * 2];
            for (var i = 0; i < star.Length; i++) {
                var tip = i % 2 == 0;
                var r = tip ? inner + (outer - inner) * light * (i % 4 == 0 ? 1f : 0.75f) : inner * 0.92f;
                star[i] = Along (c, Math.PI * i / points - Math.PI / 2, r);
                star[i].Y = c.Y + (star[i].Y - c.Y) * squash;
            }

            using (var fill = new SolidBrush (AlertPalette.Butter))
                g.FillPolygon (fill, star);
            using (var pen = new Pen (AlertPalette.GrapeInk, 2f))
                g.DrawPolygon (pen, star);
        }

        // Sound, as a pair of arcs spreading to each side and fading. Held still under reduced motion.
        private void Waves (Graphics g, PointF c, float from, float to, double t)
        {
            for (var i = 0; i < 3; i++) {
                var spread = Moving ? (t * 1.2 + i / 3.0) % 1.0 : (i + 0.4) / 3.0;
                var r = from + (to - from) * (float)spread;
                using var pen = new Pen (Color.FromArgb ((int)(255 * (1 - spread * 0.8)), AlertPalette.GrapeInk), Line);
                g.DrawArc (pen, c.X - r, c.Y - r, r * 2, r * 2, -32, 64);
                g.DrawArc (pen, c.X - r, c.Y - r, r * 2, r * 2, 148, 64);
            }
        }

        private static void Box (Graphics g, RectangleF box, float radius, Color fill)
        {
            using (var shadow = new SolidBrush (AlertPalette.GrapeInk))
                g.FillRoundedRectangle (shadow, new RectangleF (box.X + 3, box.Y + 3, box.Width, box.Height), radius);
            using (var brush = new SolidBrush (fill))
                g.FillRoundedRectangle (brush, box, radius);
            using var pen = new Pen (AlertPalette.GrapeInk, Line);
            g.DrawRoundedRectangle (pen, box, radius);
        }

        private static void Screws (Graphics g, RectangleF plate)
        {
            var inset = plate.Width * 0.09f;
            var r = Math.Max (1.5f, plate.Width * 0.025f);
            foreach (var x in new[] { plate.X + inset, plate.Right - inset })
                foreach (var y in new[] { plate.Y + inset, plate.Bottom - inset })
                    FillCircle (g, AlertPalette.GrapeInk, new PointF (x, y), r);
        }

        private static void Disc (Graphics g, PointF c, float r, Color fill, bool shadow = false)
        {
            if (shadow)
                FillCircle (g, AlertPalette.GrapeInk, new PointF (c.X + 3, c.Y + 3), r);
            FillCircle (g, fill, c, r);
            using var pen = new Pen (AlertPalette.GrapeInk, Line);
            Circle (g, pen, c, r);
        }

        private static void FillCircle (Graphics g, Color fill, PointF c, float r)
        {
            using var brush = new SolidBrush (fill);
            FillCircle (g, brush, c, r);
        }

        private static void FillCircle (Graphics g, Brush brush, PointF c, float r) => g.FillEllipse (brush, c.X - r, c.Y - r, r * 2, r * 2);

        private static void Circle (Graphics g, Pen pen, PointF c, float r) => g.DrawEllipse (pen, c.X - r, c.Y - r, r * 2, r * 2);

        private static void Ray (Graphics g, Pen pen, PointF c, double angle, float from, float to)
        {
            var a = Along (c, angle, from);
            var b = Along (c, angle, to);
            g.DrawLine (pen, a.X, a.Y, b.X, b.Y);
        }

        private static PointF Along (PointF c, double angle, float r) => new (c.X + (float)Math.Cos (angle) * r, c.Y + (float)Math.Sin (angle) * r);

        private static RectangleF Around (PointF c, float width, float height) => new (c.X - width / 2, c.Y - height / 2, width, height);

        private static Color Mix (Color from, Color to, double amount) => Color.FromArgb (
            (int)(from.R + (to.R - from.R) * amount), (int)(from.G + (to.G - from.G) * amount), (int)(from.B + (to.B - from.B) * amount));

        /// <inheritdoc/>
        protected override void Dispose (bool disposing)
        {
            if (disposing)
                timer.Dispose ();

            base.Dispose (disposing);
        }
    }
}
