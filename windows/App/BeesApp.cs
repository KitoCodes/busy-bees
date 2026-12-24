using System;
using System.IO;
using System.Windows;
using System.Windows.Input;
using Microsoft.Win32;

namespace BusyBees;

/// <summary>The running app: the bee near the clock and the windows it opens.</summary>
sealed class BeesApp : Application
{
    private readonly OneCopy copy;
    private Hive hive = null!; // made when the app starts
    private TrayIcon? tray;
    private PanelWindow? window, settings, welcome;
    private Flyout? flyout;
    private int flyoutClosed; // when, on the computer's own clock
    private bool pressedToClose;

    public BeesApp(OneCopy copy)
    {
        this.copy = copy;
        ShutdownMode = ShutdownMode.OnExplicitShutdown; // closing the window leaves the bee near the clock
        Resources = Styles();
    }

    public static ResourceDictionary Styles() => (ResourceDictionary)LoadComponent(new Uri("/Busy-Bees;component/Styles.xaml", UriKind.Relative));

    protected override void OnStartup(StartupEventArgs start)
    {
        base.OnStartup(start);
        hive = new Hive(Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.ApplicationData), "Busy Bees", "settings.json"));
        tray = new TrayIcon(() => pressedToClose = Environment.TickCount - flyoutClosed is >= 0 and < 250, ShowFlyout, ShowSettings, Shutdown);
        hive.Changed += ShowTray;
        ShowTray();
        SystemEvents.UserPreferenceChanged += LookChanged;
        copy.WhenAnotherOpens(() => Dispatcher.BeginInvoke(new Action(ShowAgain)));
        LoginItem.FollowMove();
        hive.Start();
        if (!hive.Settings.WelcomeSeen) ShowWelcome(); else if (hive.Settings.ShowsWindowAtStart) ShowWindow();
    }

    protected override void OnExit(ExitEventArgs exit)
    {
        SystemEvents.UserPreferenceChanged -= LookChanged;
        tray?.Dispose();
        base.OnExit(exit);
    }

    /// <summary>You switched Windows between light and dark.</summary>
    private void LookChanged(object sender, UserPreferenceChangedEventArgs change) => Dispatcher.BeginInvoke(new Action(() =>
    {
        ShowTray();
        foreach (Window open in Windows) SystemLook.Apply(open, hive.Settings);
    }));

    private void ShowTray() => tray?.Show(hive.Panel, hive.Settings);

    private void ShowAgain()
    {
        if (welcome != null) welcome.Present(); else ShowWindow();
    }

    /// <summary>The same list in a normal window, because Windows can hide the small bee.</summary>
    private void ShowWindow()
    {
        if (window == null)
        {
            var panel = NewPanel();
            window = new PanelWindow("Busy Bees", panel, hive, () => panel.Show(hive.Panel, hive.Notice));
            window.OnKey(Key.OemComma, ModifierKeys.Control, ShowSettings);
            window.Closed += (_, _) => window = null;
        }
        hive.Refresh();
        window.Present();
    }

    private void ShowFlyout()
    {
        if (pressedToClose) { pressedToClose = false; return; } // the click on the bee already closed it
        flyout?.Leave();
        var panel = NewPanel();
        flyout = new Flyout(panel, hive, () => panel.Show(hive.Panel, hive.Notice));
        flyout.OnKey(Key.OemComma, ModifierKeys.Control, ShowSettings);
        flyout.Closed += (_, _) => { flyout = null; flyoutClosed = Environment.TickCount; };
        hive.Refresh();
        flyout.Show();
        flyout.Activate();
    }

    private PanelView NewPanel() => new(new PanelActions(hive.Open, hive.Clear, ShowSettings, Shutdown))
    {
        // Everything around the list needs about 300.
        ListHeight = Math.Max(120, Math.Min(400, SystemParameters.WorkArea.Height - 300)),
    };

    private void ShowSettings()
    {
        if (settings == null)
        {
            settings = new PanelWindow("Busy Bees Settings",
                new SettingsView(hive.Settings, new SettingsActions(hive.Change, LoginItem.IsOn, LoginItem.Set, ShowWelcome)), hive);
            settings.OnKey(Key.Escape, ModifierKeys.None, () => settings?.Close());
            settings.Closed += (_, _) => settings = null;
        }
        settings.Present();
    }

    private void ShowWelcome()
    {
        if (welcome == null)
        {
            welcome = new PanelWindow("Welcome", new WelcomeView(hive.Settings, hive.Change, () => welcome?.Close()), hive);
            // Finishing, skipping and closing the welcome all end here.
            welcome.Closed += (_, _) =>
            {
                welcome = null;
                if (Dispatcher.HasShutdownStarted || isQuitting) return;
                hive.Change(all => all.WelcomeSeen = true);
                ShowWindow();
            };
        }
        welcome.Present();
    }

    private bool isQuitting;
    private new void Shutdown()
    {
        isQuitting = true;
        base.Shutdown();
    }

    /// <summary>You log out or switch the PC off. That isn't finishing the welcome.</summary>
    protected override void OnSessionEnding(SessionEndingCancelEventArgs ending)
    {
        isQuitting = true;
        base.OnSessionEnding(ending);
    }
}
