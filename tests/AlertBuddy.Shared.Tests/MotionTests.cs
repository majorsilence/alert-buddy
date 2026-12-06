using AlertBuddy.Core.Settings;
using AlertBuddy.Shared.Controls;
using AlertBuddy.Shared.Platform;
using AlertBuddy.Shared.Theme;
using Xunit;

namespace AlertBuddy.Shared.Tests
{
    public class MotionTests
    {
        [Theory]
        [InlineData (true, false, true)]    // the grown-up chose Calmer; the system does not ask for it
        [InlineData (false, true, false)]   // the grown-up chose Full; that beats the system
        [InlineData (null, true, true)]     // follow the device
        [InlineData (null, false, false)]
        public void AnExplicitChoiceWins_OtherwiseTheSystemDecides (bool? setting, bool system, bool expected)
            => Assert.Equal (expected, AlertMotion.Resolve (setting, system));

        [Fact]
        public void AStrobe_FlashesOnceASecond_NeverFasterThanThreeTimesASecond ()
        {
            // Rising edges of the flash over ten seconds, sampled every 10 ms. Over three a second can trouble people sensitive to flashing.
            var edges = 0;
            var wasOn = false;
            for (var t = 0.0; t < 10; t += 0.01) {
                var on = AlarmDevice.FlashIsOn (t);
                if (on && !wasOn)
                    edges++;
                wasOn = on;
            }

            Assert.InRange (edges, 9, 11);
        }

        [Fact]
        public void TheHorn_BeepsThreeTimes_ThenPauses ()
        {
            var beeps = 0;
            var wasOn = false;
            for (var t = 0.0; t < 4; t += 0.01) {
                var on = AlarmDevice.HornIsOn (t);
                if (on && !wasOn)
                    beeps++;
                wasOn = on;
            }

            Assert.Equal (3, beeps);
            Assert.False (AlarmDevice.HornIsOn (3.2));   // the pause
        }

        [Fact]
        public void TheBeacon_FollowsTheSavedSetting_AndSavingChangesIt ()
        {
            var settings = new SettingsService (new MemorySettingsStore (new AppSettings { ReduceMotion = true }));
            AlertMotion.Follow (settings);
            using var beacon = new BeaconBuddy ();

            Assert.True (beacon.ReduceMotion);

            settings.Save (settings.Current with { ReduceMotion = false });
            Assert.False (beacon.ReduceMotion);

            beacon.ReduceMotion = true;     // an explicit setting on the control beats the global one
            Assert.True (beacon.ReduceMotion);
        }
    }
}
