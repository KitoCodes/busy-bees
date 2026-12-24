using System;
using System.Linq;
using System.Windows;
using System.Windows.Automation;
using System.Windows.Controls;
using System.Windows.Media;
using System.Windows.Media.Animation;
using System.Windows.Shapes;

namespace BusyBees;

/// <summary>Shown once, the first time Busy Bees opens. Settings can open it again.</summary>
sealed class WelcomeView : Border
{
    public const int Steps = 4;
    private readonly Settings settings;
    private readonly Action<Action<Settings>> change;
    private readonly Border page = new() { MinHeight = 380 };
    private readonly StackPanel dots = Ui.Across(7, Enumerable.Range(0, Steps).Select(_ => (UIElement)new Ellipse { Width = 7, Height = 7 }).ToArray());
    private readonly Button back, skip, next;
    private int step;

    public WelcomeView(Settings settings, Action<Action<Settings>> change, Action finish, int step = 0)
    {
        (this.settings, this.change, this.step) = (settings, change, step);
        Width = 460;
        Padding = new Thickness(24);

        back = Ui.Button("Push", "Back", () => Move(-1));
        back.HorizontalAlignment = HorizontalAlignment.Left;
        skip = Ui.Button("Plain", "Skip", finish);
        skip.IsCancel = true;
        skip.Padding = new Thickness(6, 4, 6, 5);
        next = Ui.Button("MainPush", "", () => { if (this.step == Steps - 1) finish(); else Move(1); });
        next.IsDefault = true;
        var right = Ui.Across(12, skip, next);
        right.HorizontalAlignment = HorizontalAlignment.Right;
        dots.HorizontalAlignment = HorizontalAlignment.Center;
        dots.VerticalAlignment = VerticalAlignment.Center;
        var bottom = new Grid { Margin = new Thickness(0, 20, 0, 0) };
        bottom.Children.Add(back);
        bottom.Children.Add(dots);
        bottom.Children.Add(right);
        Child = Ui.Stack(0, page, bottom);
        ShowStep();
    }

    private void Move(int by)
    {
        step += by;
        ShowStep();
        if (SystemLook.MayMove) page.BeginAnimation(OpacityProperty, new DoubleAnimation(0, 1, TimeSpan.FromSeconds(0.15)) { FillBehavior = FillBehavior.Stop });
    }

    private void ShowStep()
    {
        var isLast = step == Steps - 1;
        page.Child = step switch { 0 => Hello(), 1 => Signs(), 2 => NearTheClock(), _ => Detail() };
        back.Visibility = step == 0 ? Visibility.Hidden : Visibility.Visible;
        skip.Visibility = isLast ? Visibility.Collapsed : Visibility.Visible;
        next.Content = isLast ? "Show My Agents" : "Continue";
        for (var index = 0; index < Steps; index++) ((Ellipse)dots.Children[index]).Tint(Shape.FillProperty, index == step ? "Text" : "Faint");
        page.Named($"Step {step + 1} of {Steps}");
    }

    private static UIElement Hello()
    {
        var bee = new BeeBody { Face = Face.Happy, LayoutTransform = new ScaleTransform(1.5, 1.5), Margin = new Thickness(0, 30, 0, 0) };
        return Ui.Stack(20, bee,
            Title("Welcome to Busy Bees", "This little bee watches your Claude agents."),
            Ui.Paragraph("It shows who is working, and tells you when one needs you.\nThere is nothing to set up.", align: TextAlignment.Center));
    }

    private static UIElement Signs() => Ui.Stack(20,
        Title("Look at the bee", "Its face tells you how things are going."),
        Ui.Card(Ui.Stack(14,
            Row(Bee(Mood.Empty), "Napping", "Nobody is working."),
            Row(Bee(Mood.Working), "Happy", "Your agents are working. You can do something else."),
            Row(Bee(Mood.NeedsYou), "Worried", "An agent asked you something. Click it to answer."),
            Row(Bee(Mood.Confused), "Question mark", "The bee can't see your agents right now. It keeps trying.")), new Thickness(14)));

    private static UIElement NearTheClock() => Ui.Stack(18,
        Title("Find it near the clock", "A small bee lives at the right end of the taskbar."),
        TaskbarPicture(),
        Ui.Card(Ui.Stack(14,
            Row(Glyph(Mood.Working, "2"), "The number", "How many agents are working."),
            Row(Glyph(Mood.NeedsYou, ""), "The exclamation mark", "An agent needs you."),
            Row(Symbols.Make(Symbols.Up, 18, 1.8, "Text"), "Can't find the bee?",
                "Click the small arrow near the clock. Then drag the bee onto the taskbar, so it stays in sight.")), new Thickness(14)));

    private UIElement Detail()
    {
        var picture = Symbols.Make(Symbols.Look, 52, 4, Palette.Solid(Theme.Honey.Colors().Bottom));
        picture.Margin = new Thickness(0, 12, 0, 0);
        var row = new DockPanel();
        row.Children.Add(SettingsView.Switch("Detailed mode", settings.Detailed, on => change(all => all.Detailed = on)).Docked(Dock.Right));
        row.Children.Add(Ui.Text("Detailed mode", 14, bold: true));
        return Ui.Stack(20, picture,
            Title("Want to see more?", "Detailed mode shows what you asked, and the last three steps of each busy agent."),
            Ui.Card(row, new Thickness(14)),
            Ui.Paragraph("To do this, Busy Bees reads the end of those chats. Nothing is saved, and nothing leaves your PC. You can change your mind in Settings.",
                13, align: TextAlignment.Center));
    }

    private static UIElement Title(string title, string text)
    {
        var heading = Ui.Paragraph(title, 24, "Text", TextAlignment.Center);
        heading.FontWeight = FontWeights.Bold;
        AutomationProperties.SetHeadingLevel(heading, AutomationHeadingLevel.Level1);
        return Ui.Stack(5, heading, Ui.Paragraph(text, 16, align: TextAlignment.Center));
    }

    private static UIElement Row(FrameworkElement picture, string title, string text)
    {
        picture.HorizontalAlignment = HorizontalAlignment.Center;
        picture.VerticalAlignment = VerticalAlignment.Center;
        var row = new Grid();
        row.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(66) });
        row.ColumnDefinitions.Add(new ColumnDefinition());
        row.Children.Add(picture);
        var words = Ui.Stack(1, Ui.Text(title, 14, bold: true), Ui.Paragraph(text));
        words.VerticalAlignment = VerticalAlignment.Center;
        row.Children.Add(words.At(1));
        return row;
    }

    private static FrameworkElement Bee(Mood mood) => new BeeView(mood) { LayoutTransform = new ScaleTransform(0.5, 0.5) };

    /// <summary>The small bee on a piece of dark taskbar, twice as big as it really is.</summary>
    private static FrameworkElement Glyph(Mood mood, string number) => new Border
    {
        Background = TaskbarColor, CornerRadius = new CornerRadius(7), Padding = new Thickness(7, 5, 7, 5), Child = new TrayPicture(mood, number, 30),
    };

    private static readonly Brush TaskbarColor = Palette.Solid(Color.FromRgb(32, 34, 40));

    /// <summary>The right end of a taskbar, with the bee marked.</summary>
    private static UIElement TaskbarPicture()
    {
        var marked = new Border
        {
            Child = new TrayPicture(Mood.Working, "2", 24), Padding = new Thickness(7, 3, 7, 3), CornerRadius = new CornerRadius(7), BorderThickness = new Thickness(2),
            BorderBrush = Palette.Solid(Theme.Honey.Colors().Bottom), Background = Palette.Solid(Color.FromArgb(70, 255, 209, 77)),
        };
        var clock = Ui.Stack(0, new TextBlock { Text = "9:41", FontSize = 12, Foreground = Brushes.White, TextAlignment = TextAlignment.Right });
        clock.VerticalAlignment = VerticalAlignment.Center;
        var icons = Ui.Across(13, Symbols.Make(Symbols.Up, 12, 1.5, Brushes.White), marked, Symbols.Make(Symbols.Network, 15, 1.5, Brushes.White),
            Symbols.Make(Symbols.Sound, 15, 1.4, Brushes.White), clock);
        icons.HorizontalAlignment = HorizontalAlignment.Right;
        return new Border { Child = icons, Background = TaskbarColor, CornerRadius = new CornerRadius(8), Padding = new Thickness(12, 6, 12, 6) }
            .Named("The right end of the taskbar. The bee is left of the clock.");
    }
}
