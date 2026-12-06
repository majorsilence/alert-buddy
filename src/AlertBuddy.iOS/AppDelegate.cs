using AlertBuddy.Core.Store;
using AlertBuddy.Shared;
using AlertBuddy.Shared.Platform;
using AlertBuddy.Shared.Theme;
using AlertBuddy.ViewModels;
using Avalonia.Controls.ApplicationLifetimes;
using Avalonia.iOS;
using Foundation;

using MSForms = Majorsilence.Forms;

namespace AlertBuddy.iOS
{
    [Register ("AppDelegate")]
    public class AppDelegate : AvaloniaAppDelegate<AvaloniaApp>
    {
    }

    /// <summary>
    /// Initial iPhone and iPad support (PLAN.md section 6.3). iOS cannot hold a stream open in the background, so alerts arrive only while
    /// the app is open: the head says so through <see cref="ForegroundOnlyListener"/>, and local notifications and a keep-awake bedside
    /// mode are later work. It has not run on a device or a simulator yet; it is written against the framework's own iOS head.
    /// </summary>
    public sealed class AvaloniaApp : Avalonia.Application
    {
        private static MainForm CreateMainForm ()
        {
            var data = Environment.GetFolderPath (Environment.SpecialFolder.LocalApplicationData);
            Directory.CreateDirectory (data);
            var settingsStore = new Core.Settings.JsonFileSettingsStore (Path.Combine (data, "settings.json"));
            AlertBuddyTheme.Apply (settingsStore.Load ().Look);

            MainForm? form = null;
            var app = AlertBuddyApp.Create (new PlatformServices {
                Sound = new DesktopSoundPlayer (),
                Haptics = new QuietHaptics (),
                Notifier = new QuietNotifier (),
                Speaker = new PlatformSpeaker (),
                Background = new ForegroundOnlyListener ("Keep Alert Buddy open to hear alerts. iPhone and iPad do not let it listen in the background."),
                Dispatcher = new DesktopUiDispatcher (() => form ?? throw new InvalidOperationException ("The window has not been created yet.")),
                Secrets = new PlatformSecretStore (),
                KeepAwake = new DesktopKeepAwake (),
                SettingsStore = settingsStore,
                AlertState = new JsonFileAlertStateStore (Path.Combine (data, "alerts.json")),
                Version = typeof (AvaloniaApp).Assembly.GetName ().Version?.ToString (3) ?? "0.0.0",
            });

            form = new MainForm (app);
            app.Start ();
            return form;
        }

        public override void OnFrameworkInitializationCompleted ()
        {
            // The single-view host registers itself as ISingleViewApplicationLifetime.MainView as a side effect of Run.
            if (ApplicationLifetime is ISingleViewApplicationLifetime)
                MSForms.Application.RunIOS (CreateMainForm);

            base.OnFrameworkInitializationCompleted ();
        }
    }
}
