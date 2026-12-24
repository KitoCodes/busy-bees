using System;
using System.IO;
using System.Linq;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Media;
using System.Windows.Media.Imaging;
using System.Windows.Threading;

namespace BusyBees;

/// <summary>Draws every screen, light and dark, with made-up names.</summary>
static class Pictures
{
    private static readonly DateTime Now = DateTime.UtcNow;

    public static int Draw(string folder)
    {
        Directory.CreateDirectory(folder);
        _ = new Application { Resources = BeesApp.Styles(), ShutdownMode = ShutdownMode.OnExplicitShutdown };

        var waiting = Bee(1, "Fix the booking page", "bakery-site", AgentState.Waiting, 2) with { Reason = "permission prompt" };
        var working = Bee(2, "Write the launch plan", "Website", AgentState.Working, 12) with { Helpers = new Lines(new[] { "Read the old plan", "Check the prices" }) };
        var terminal = Bee(3, "Clean up photos", "Home folder", AgentState.Working, 0, Home.Terminal);
        var command = Bee(4, "Test server", "volunteer-hub", AgentState.Background, 90, Home.Terminal);
        var unknown = Bee(5, "Untitled chat", "Unknown folder", AgentState.Unknown, 0, Home.Other);
        var names = new[] { "Chess trainer", "Economics notes", "Winter poster" };
        var resting = Enumerable.Range(10, 6).Select(id => Bee(id, names[id % 3], "School", AgentState.Idle, (id - 9) * 9)).ToArray();
        var longOne = Bee(6, "A very long chat title that can't possibly fit on one line of this panel", "a-folder-with-a-very-long-name", AgentState.Waiting, 5000) with
        {
            Reason = "input needed", Helpers = new Lines(new[] { "A helper whose job also has a name that is much too long for the panel" }),
        };
        var asked = waiting with { Peek = new ChatPeek("The booking button does nothing on phones. Can you fix it?", new Lines(new[] { "Reading booking.js", "Changing booking.js", "Run the booking tests" })) };
        var planned = working with
        {
            Helpers = new Lines(new[] { "Check the prices" }),
            Peek = new ChatPeek("Write a one-page launch plan", new Lines(new[] { "Reading old-plan.md", "Searching the web", "I have the dates. Now I'll write the first draft." })),
        };

        void Panel(string name, PanelState state, bool? showsResting = null, string? notice = null, Theme theme = Theme.Honey) => Both(folder, name, theme, () =>
        {
            var panel = new PanelView(new PanelActions(_ => { }, _ => { }, () => { }, () => { })) { ShowsResting = showsResting };
            panel.Show(state, notice);
            return panel;
        });
        PanelState State(params Agent[] agents) => new(Agent.Sorted(agents), Now);

        Panel("empty", new PanelState());
        Panel("resting", State(resting.Take(3).ToArray()));
        Panel("working", State(resting.Concat(new[] { working, terminal }).ToArray()));
        Panel("needs-you", State(resting.Concat(new[] { waiting, working, terminal }).ToArray()));
        Panel("detailed", State(resting.Concat(new[] { asked, planned }).ToArray()));
        Panel("everything", State(resting.Concat(new[] { longOne, waiting, working, terminal, unknown, command }).ToArray()));
        Panel("resting-open", State(resting.Take(3).Concat(new[] { command, unknown }).ToArray()), true);
        Panel("problem", new PanelState(problem: true));
        Panel("notice", State(waiting), notice: "Windows can't open this chat for me. Open the Claude app yourself.");
        Panel("crowd", State(Enumerable.Range(1, 300).Select(id => Bee(id, $"Chat {id}", "Website", AgentState.Working, id)).ToArray()));
        foreach (Theme theme in Enum.GetValues(typeof(Theme))) Panel($"theme-{theme.ToString().ToLowerInvariant()}", State(waiting, working), theme: theme);

        Both(folder, "settings", Theme.Honey, () => new SettingsView(new Settings { Detailed = true }, new SettingsActions(_ => { }, false, _ => null, () => { })));
        for (var step = 0; step < WelcomeView.Steps; step++)
        {
            var index = step;
            Both(folder, $"welcome-{step + 1}", Theme.Honey, () => new WelcomeView(new Settings(), _ => { }, () => { }, index));
        }
        Save(TraySheet(), 1, Path.Combine(folder, "tray.png"));
        return 0;
    }

    private static Agent Bee(int id, string title, string folder, AgentState state, double minutes, Home home = Home.ClaudeApp) =>
        new(id, title, folder, state, Now.AddMinutes(-minutes), home);

    private static void Both(string folder, string name, Theme theme, Func<UIElement> make)
    {
        foreach (var dark in new[] { false, true })
        {
            var root = new Border { Child = make(), CornerRadius = new CornerRadius(12), UseLayoutRounding = true }.Tint(Border.BackgroundProperty, "Back");
            System.Windows.Documents.TextElement.SetFontFamily(root, Ui.Font);
            Palette.Apply(root, theme, dark, false);
            Save(root, 2, Path.Combine(folder, $"{name}-{(dark ? "dark" : "light")}.png"));
        }
    }

    private static void Save(FrameworkElement view, double scale, string file)
    {
        void Arrange()
        {
            view.Measure(new Size(double.PositiveInfinity, double.PositiveInfinity));
            view.Arrange(new Rect(view.DesiredSize));
            view.UpdateLayout();
        }
        Arrange();
        Dispatcher.CurrentDispatcher.Invoke(() => { }, DispatcherPriority.Background); // lets bindings finish
        Arrange();
        var picture = new RenderTargetBitmap((int)Math.Ceiling(view.ActualWidth * scale), (int)Math.Ceiling(view.ActualHeight * scale), 96 * scale, 96 * scale, PixelFormats.Pbgra32);
        picture.Render(view);
        var png = new PngBitmapEncoder();
        png.Frames.Add(BitmapFrame.Create(picture));
        using var stream = File.Create(file);
        png.Save(stream);
    }

    /// <summary>The small bee in every state and real size, on light and dark taskbars. Drawn eight times bigger, with its real pixels.</summary>
    private static FrameworkElement TraySheet()
    {
        var looks = new[] { (Mood.Resting, ""), (Mood.Working, ""), (Mood.Working, "2"), (Mood.Working, "9+"), (Mood.NeedsYou, ""), (Mood.NeedsYou, "3"), (Mood.Confused, "") };
        var sheet = new StackPanel();
        foreach (var size in new[] { 16, 20, 24, 32 })
        foreach (var dark in new[] { false, true })
        {
            var line = new StackPanel { Orientation = Orientation.Horizontal, Background = Palette.Solid(dark ? Color.FromRgb(28, 28, 32) : Color.FromRgb(238, 241, 246)) };
            foreach (var (mood, number) in looks)
            {
                var pixels = BitmapFrame.Create(TrayGlyph.Png(mood, number, Theme.Honey, dark, size), BitmapCreateOptions.None, BitmapCacheOption.OnLoad);
                line.Children.Add(new Image { Source = pixels, Width = size, Height = size, Margin = new Thickness(6), VerticalAlignment = VerticalAlignment.Center });
                var big = new Image { Source = pixels, Width = 96, Height = 96, Margin = new Thickness(6) };
                RenderOptions.SetBitmapScalingMode(big, BitmapScalingMode.NearestNeighbor);
                line.Children.Add(big);
            }
            sheet.Children.Add(line);
        }
        return sheet;
    }
}
