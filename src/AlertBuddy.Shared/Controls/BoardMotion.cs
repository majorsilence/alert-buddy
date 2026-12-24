using AlertBuddy.ViewModels.Screens;

namespace AlertBuddy.Shared.Controls
{
    /// <summary>
    /// When each test board device moves, as plain functions of the seconds since it was switched on. The numbers are those of the generated
    /// sounds (<c>tools/SoundSynth</c>), so a picture beeps with its beep; the tests read the sound files and hold the two together.
    /// </summary>
    public static class BoardMotion
    {
        /// <summary>The three-beep pattern of the horn and the smoke alarm, start to start.</summary>
        public const double ThreeBeepSeconds = 4;

        /// <summary>The time between two strikes of the bell's hammer.</summary>
        public const double BellStrikeSeconds = 0.28;

        /// <summary>The siren's slide from low to high and back.</summary>
        public const double SirenSeconds = 6;

        /// <summary>One buzz and the gap after it.</summary>
        public const double BuzzSeconds = 1;

        /// <summary>One turn of the spinning light. Its two beams each pass the viewer once a turn, so this stays well under three flashes a second.</summary>
        public const double TurnSeconds = 1.8;

        /// <summary>Whether a strobe's lens is at its brightest now: a short flash each time round.</summary>
        public static bool FlashIsOn (double seconds) => seconds * TestBoardViewModel.FlashesPerSecond % 1 < 0.15;

        /// <summary>How bright a strobe is, 0 to 1: full for the flash, then a quick fade, as a real flash tube has.</summary>
        public static double FlashLevel (double seconds)
        {
            var since = seconds * TestBoardViewModel.FlashesPerSecond % 1;
            return FlashIsOn (seconds) ? 1 : Math.Max (0, 1 - (since - 0.15) / 0.3);
        }

        /// <summary>Whether the horn, or the smoke alarm, is mid-beep: three beeps of half a second, then a pause.</summary>
        public static bool BeepIsOn (double seconds) => seconds % ThreeBeepSeconds is var t && t < 2.5 && t % 1 < 0.5;

        /// <summary>Whether the buzzer is mid-buzz.</summary>
        public static bool BuzzIsOn (double seconds) => seconds % BuzzSeconds < 0.6;

        /// <summary>How far the bell's hammer is from the gong, 0 (touching) to 1 (drawn right back).</summary>
        public static double HammerBack (double seconds) => Math.Sin (Math.PI * (seconds / BellStrikeSeconds % 1));

        /// <summary>How fast the siren is turning, 0 (its lowest note) to 1 (its highest).</summary>
        public static double SirenLevel (double seconds) => 0.5 - 0.5 * Math.Cos (2 * Math.PI * seconds / SirenSeconds);

        /// <summary>Which way the spinning light points, in radians.</summary>
        public static double TurnAngle (double seconds) => 2 * Math.PI * (seconds / TurnSeconds % 1);
    }
}
