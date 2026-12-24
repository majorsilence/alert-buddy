using AlertBuddy.Core.Practice;
using AlertBuddy.Core.Settings;
using AlertBuddy.ViewModels.Copy;
using AlertBuddy.ViewModels.Services;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;

namespace AlertBuddy.ViewModels.Screens
{
    /// <summary>The kinds of alarm device on the test board. Named for what they are, not for a maker.</summary>
    public enum BoardDevice
    {
        /// <summary>A strobe light: a bright flash about once a second, no sound.</summary>
        Strobe,

        /// <summary>A wall horn with a strobe: the three-beep horn and the flash together.</summary>
        HornStrobe,

        /// <summary>A bell.</summary>
        Bell,

        /// <summary>A ceiling speaker: a chime, then a voice.</summary>
        Speaker,

        /// <summary>A home smoke alarm: three high beeps and a pause.</summary>
        SmokeAlarm,

        /// <summary>An outdoor siren that slides up and down.</summary>
        Siren,

        /// <summary>A light that turns, no sound.</summary>
        SpinningLight,

        /// <summary>A buzzer that stops and starts.</summary>
        Buzzer,
    }

    /// <summary>
    /// A pretend alarm panel, like the test board an alarm company sets up on a wall (PLAN.md section 4.4): the child presses a device and sees it
    /// move and hears it sound, quietly, one at a time. Nothing is raised and nothing is saved; it is a place to learn what the real ones look and
    /// sound like. The sound is the same quiet one Practice uses, and it respects the sounds switch.
    /// </summary>
    public sealed partial class TestBoardViewModel : ScreenViewModel
    {
        /// <summary>How often a strobe flashes. Real strobes flash once or twice a second; keeping it at one stays well under the rate that can trouble anyone sensitive to flashing.</summary>
        public const double FlashesPerSecond = 1;

        private readonly SettingsService settings;
        private readonly ISoundPlayer sound;
        private readonly INavigator navigator;
        private readonly IScheduler scheduler;
        private readonly ISpeaker? speaker;
        private IDisposable? announcement;
        private IDisposable? voiceRepeat;
        private bool looping;

        [ObservableProperty]
        private BoardDevice? active;

        [ObservableProperty]
        private string soundNote = "";

        /// <summary>The devices on the board, in the order they are laid out.</summary>
        public IReadOnlyList<BoardDevice> Devices { get; } = [
            BoardDevice.Strobe, BoardDevice.HornStrobe, BoardDevice.Bell, BoardDevice.Speaker,
            BoardDevice.SmokeAlarm, BoardDevice.Siren, BoardDevice.SpinningLight, BoardDevice.Buzzer,
        ];

        /// <summary>The title of the screen.</summary>
        public string Heading => Words.BoardHeading;

        /// <summary>The line that says what to do.</summary>
        public string Intro => Words.BoardIntro;

        /// <summary>Creates the board.</summary>
        public TestBoardViewModel (SettingsService settings, ISoundPlayer sound, INavigator navigator, IScheduler scheduler, ISpeaker? speaker = null)
        {
            this.settings = settings ?? throw new ArgumentNullException (nameof (settings));
            this.sound = sound ?? throw new ArgumentNullException (nameof (sound));
            this.navigator = navigator ?? throw new ArgumentNullException (nameof (navigator));
            this.scheduler = scheduler ?? throw new ArgumentNullException (nameof (scheduler));
            this.speaker = speaker;
        }

        /// <summary>The sound a device makes, or null for one that is silent.</summary>
        public static Cue? CueFor (BoardDevice device) => device switch {
            BoardDevice.HornStrobe => Cue.Code3,          // the "temporal 3" horn: three beeps, a pause
            BoardDevice.Bell => Cue.Bell,
            BoardDevice.Speaker => Cue.VoiceEvacuation,
            BoardDevice.SmokeAlarm => Cue.SmokeAlarm,
            BoardDevice.Siren => Cue.Siren,
            BoardDevice.Buzzer => Cue.Buzzer,
            _ => null,
        };

        /// <summary>Turns a device on, or off if it is already the one sounding. Only one runs at a time.</summary>
        [RelayCommand]
        private void Toggle (BoardDevice device)
        {
            if (Active == device) {
                Stop ();
                return;
            }

            Stop ();
            Active = device;

            if (CueFor (device) is not { } cue)
                return;

            if (!settings.Current.SoundsEnabled) {
                SoundNote = Words.SoundsAreOff;
                return;
            }

            if (device == BoardDevice.Speaker) {
                if (speaker is { IsSupported: true }) {
                    StartVoiceCycle ();
                    return;
                }

                SoundNote = Words.NoVoice;
            }

            sound.StartLoop (cue, PracticeViewModel.PracticeVolume);
            looping = true;
        }

        // The chime once, the voice after it, and the pair again until it is stopped, as the real alarm does. A looping chime would ring over the words.
        private void StartVoiceCycle ()
        {
            ChimeThenAnnounce ();
            voiceRepeat = scheduler.Every (AlertFeedback.VoiceRepeat, ChimeThenAnnounce);
        }

        private void ChimeThenAnnounce ()
        {
            if (IsDisposed || Active != BoardDevice.Speaker)
                return;

            sound.Play (Cue.VoiceEvacuation, PracticeViewModel.PracticeVolume);
            announcement?.Dispose ();
            announcement = scheduler.Schedule (AlertFeedback.AnnounceAfterTone, Announce);
        }

        private void StopVoice ()
        {
            voiceRepeat?.Dispose ();
            voiceRepeat = null;
            announcement?.Dispose ();
            announcement = null;
        }

        private void Announce ()
        {
            if (!IsDisposed && Active == BoardDevice.Speaker && speaker is { } s)
                s.Speak (Words.AlarmAnnouncement (PracticeAlertSource.Source, hot: true), settings.Current.Voice, 1, settings.Current.VoiceId);
        }

        /// <summary>Turns whatever is running off.</summary>
        [RelayCommand]
        private void Stop ()
        {
            StopVoice ();
            if (looping) {
                looping = false;
                sound.StopLoop ();
            }

            SoundNote = "";
            Active = null;
        }

        [RelayCommand]
        private void Back ()
        {
            Stop ();
            navigator.GoBack ();
        }

        /// <inheritdoc/>
        protected override void OnDisposed ()
        {
            StopVoice ();
            if (looping) {
                looping = false;
                sound.StopLoop ();
            }
        }
    }
}
