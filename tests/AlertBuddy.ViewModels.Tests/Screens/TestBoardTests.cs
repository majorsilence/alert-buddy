using AlertBuddy.Core.Settings;
using AlertBuddy.ViewModels.Copy;
using AlertBuddy.ViewModels.Screens;
using AlertBuddy.ViewModels.Services;
using Xunit;

namespace AlertBuddy.ViewModels.Tests.Screens
{
    public class TestBoardTests
    {
        private static TestBoardViewModel Open (AppRig rig)
        {
            rig.Main.StartPracticeCommand.Execute (null);
            rig.Current<PracticeViewModel> ().OpenTestBoardCommand.Execute (null);
            return rig.Current<TestBoardViewModel> ();
        }

        [Fact]
        public async Task ItIsReachedFromPractice_AndBackReturnsThere ()
        {
            await using var rig = new AppRig ();
            var board = Open (rig);

            board.BackCommand.Execute (null);

            Assert.IsType<PracticeViewModel> (rig.Navigator.Current);
        }

        [Fact]
        public async Task ItIsNotOfferedWhilePracticeIsRunningItsOwnSounds ()
        {
            await using var rig = new AppRig ();
            rig.Main.StartPracticeCommand.Execute (null);
            var practice = rig.Current<PracticeViewModel> ();

            practice.StartCommand.Execute (null);

            Assert.False (practice.OpenTestBoardCommand.CanExecute (null));
        }

        [Theory]
        [InlineData (BoardDevice.HornStrobe, "Loop:Code3@0.4")]
        [InlineData (BoardDevice.Bell, "Loop:Bell@0.4")]
        [InlineData (BoardDevice.SmokeAlarm, "Loop:SmokeAlarm@0.4")]
        [InlineData (BoardDevice.Siren, "Loop:Siren@0.4")]
        [InlineData (BoardDevice.Buzzer, "Loop:Buzzer@0.4")]
        public async Task ADeviceSoundsQuietly_UntilItIsPressedAgain (BoardDevice device, string expected)
        {
            await using var rig = new AppRig ();
            var board = Open (rig);

            board.ToggleCommand.Execute (device);
            Assert.Equal (device, board.Active);
            Assert.Equal ([expected], rig.Sound.Calls);

            board.ToggleCommand.Execute (device);
            Assert.Null (board.Active);
            Assert.Equal ([expected, "StopLoop"], rig.Sound.Calls);
        }

        [Theory]
        [InlineData (BoardDevice.Strobe)]
        [InlineData (BoardDevice.SpinningLight)]
        public async Task ALightIsSilent_ButStillOn (BoardDevice light)
        {
            await using var rig = new AppRig ();
            var board = Open (rig);

            board.ToggleCommand.Execute (light);

            Assert.Equal (light, board.Active);
            Assert.Empty (rig.Sound.Calls);
        }

        [Fact]
        public async Task EveryKindOfDeviceIsOnTheBoard_WithItsOwnNameAndCaption ()
        {
            await using var rig = new AppRig ();
            var board = Open (rig);

            Assert.Equal (Enum.GetValues<BoardDevice> ().Order (), board.Devices.Order ());
            Assert.Equal (board.Devices.Count, board.Devices.Select (Words.BoardName).Distinct ().Count ());
            Assert.Equal (board.Devices.Count, board.Devices.Select (Words.BoardCaption).Distinct ().Count ());
        }

        [Fact]
        public async Task TheSpeakerTakesTurns_ChimeThenVoice_UntilStopped ()
        {
            await using var rig = new AppRig ();
            var board = Open (rig);

            // Not a loop: a chime ringing under the words would drown them.
            board.ToggleCommand.Execute (BoardDevice.Speaker);
            Assert.Equal (["Play:VoiceEvacuation@0.4"], rig.Sound.Calls);

            rig.Clock.Advance (AlertFeedback.VoiceRepeat);
            rig.Clock.Advance (AlertFeedback.AnnounceAfterTone);
            Assert.Equal (["Play:VoiceEvacuation@0.4", "Play:VoiceEvacuation@0.4"], rig.Sound.Calls);
            Assert.Equal (2, rig.Speaker.Said.Count);

            board.ToggleCommand.Execute (BoardDevice.Speaker);
            rig.Clock.Advance (AlertFeedback.VoiceRepeat);
            rig.Clock.Advance (AlertFeedback.AnnounceAfterTone);
            Assert.Equal (2, rig.Sound.Calls.Count);
            Assert.Equal (2, rig.Speaker.Said.Count);
        }

        [Fact]
        public async Task SwitchingTheSpeakerOffAndOn_LeavesNoOldTurnsRunning ()
        {
            await using var rig = new AppRig ();
            var board = Open (rig);
            board.ToggleCommand.Execute (BoardDevice.Speaker);
            board.ToggleCommand.Execute (BoardDevice.Speaker);
            board.ToggleCommand.Execute (BoardDevice.Speaker);
            rig.Sound.Calls.Clear ();

            rig.Clock.Advance (AlertFeedback.VoiceRepeat);

            Assert.Equal (["Play:VoiceEvacuation@0.4"], rig.Sound.Calls);      // one chime, not one for each time it was switched on
        }

        [Fact]
        public async Task OnlyOneDeviceRunsAtATime ()
        {
            await using var rig = new AppRig ();
            var board = Open (rig);

            board.ToggleCommand.Execute (BoardDevice.HornStrobe);
            board.ToggleCommand.Execute (BoardDevice.Bell);

            Assert.Equal (BoardDevice.Bell, board.Active);
            Assert.Equal (["Loop:Code3@0.4", "StopLoop", "Loop:Bell@0.4"], rig.Sound.Calls);
        }

        [Fact]
        public async Task LeavingTheBoard_SilencesIt ()
        {
            await using var rig = new AppRig ();
            var board = Open (rig);
            board.ToggleCommand.Execute (BoardDevice.Bell);

            board.BackCommand.Execute (null);

            Assert.Equal (["Loop:Bell@0.4", "StopLoop"], rig.Sound.Calls);
        }

        [Fact]
        public async Task WhenSoundsAreOff_TheDeviceStillMoves_ButSaysWhyItIsQuiet ()
        {
            await using var rig = new AppRig (new AppSettings { FirstRunComplete = true, SoundsEnabled = false });
            var board = Open (rig);

            board.ToggleCommand.Execute (BoardDevice.HornStrobe);

            Assert.Equal (BoardDevice.HornStrobe, board.Active);
            Assert.Empty (rig.Sound.Calls);
            Assert.Equal ("Sounds are switched off.", board.SoundNote);
        }

        [Fact]
        public async Task TheSpeakerSaysWhatToDo_AfterItsChime_AndNotIfStoppedFirst ()
        {
            await using var rig = new AppRig ();
            var board = Open (rig);

            board.ToggleCommand.Execute (BoardDevice.Speaker);
            rig.Clock.Advance (AlertFeedback.AnnounceAfterTone);
            Assert.Equal (["Alert. The practice room is too hot. Tell a grown-up now."], rig.Speaker.Said);

            board.ToggleCommand.Execute (BoardDevice.Speaker);       // off
            board.ToggleCommand.Execute (BoardDevice.Speaker);       // on again, then stopped before the voice
            board.ToggleCommand.Execute (BoardDevice.Speaker);
            rig.Clock.Advance (AlertFeedback.AnnounceAfterTone);
            Assert.Single (rig.Speaker.Said);
        }

        [Fact]
        public async Task ASpeakerDeviceWithNoVoice_SaysSo_InsteadOfLeavingAChimeAlone ()
        {
            await using var rig = new AppRig ();
            rig.Speaker.IsSupported = false;
            var board = Open (rig);

            board.ToggleCommand.Execute (BoardDevice.Speaker);

            Assert.Equal ("This device has no voice to read alerts aloud.", board.SoundNote);
        }
    }
}
