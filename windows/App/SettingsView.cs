using System;
using System.Linq;
using System.Windows;
using System.Windows.Controls;

namespace BusyBees;

/// <summary>What the settings screen can do besides changing your choices.</summary>
sealed record SettingsActions(Action<Action<Settings>> Change, bool OpensAtLogin, Func<bool, string?> SetOpensAtLogin, Action ShowWelcome);

sealed class SettingsView : Border
{
    private static readonly (Appearance, string)[] Appearances =
        { (Appearance.Automatic, "Same as Windows"), (Appearance.Light, "Light"), (Appearance.Dark, "Dark") };

    public SettingsView(Settings settings, SettingsActions actions)
    {
        Width = 420;
        Padding = new Thickness(20);
        void Change(Action<Settings> change) => actions.Change(change);

        var swatches = Ui.Across(6, Enum.GetValues(typeof(Theme)).Cast<Theme>().Select(theme => (UIElement)Swatch(theme, settings.Theme, Change)).ToArray());
        var appearance = Choice("Appearance", Appearances.Select(item => item.Item2).ToArray(),
            Array.FindIndex(Appearances, item => item.Item1 == settings.Appearance), index => Change(all => all.Appearance = Appearances[index].Item1));
        var resting = Choice("Hide resting chats after", KeepRestingRules.All.Select(keep => keep.Name()).ToArray(),
            Array.IndexOf(KeepRestingRules.All, settings.KeepResting), index => Change(all => all.KeepResting = KeepRestingRules.All[index]));

        var loginProblem = Ui.Paragraph("", 12, "Alert");
        loginProblem.Visibility = Visibility.Collapsed;
        CheckBox? login = null;
        login = Switch("Open when I log in", actions.OpensAtLogin, on =>
        {
            var problem = actions.SetOpensAtLogin(on);
            loginProblem.Text = problem ?? "";
            loginProblem.Visibility = problem == null ? Visibility.Collapsed : Visibility.Visible;
            if (problem != null && on) login!.IsChecked = false;
        });

        var note = Ui.Paragraph("To do this, Busy Bees reads the end of those chats. Nothing is saved, and nothing leaves your PC.", 12);
        note.Margin = new Thickness(10, 6, 10, 0);
        Child = Ui.Stack(10,
            Section(Item("Theme", null, swatches), Item("Appearance", null, appearance)),
            Section(
                Item("Hide resting chats after", "They stay open in Claude, and come back here when they work again.", resting),
                Item("Show the number on the small bee", "How many agents are working, in the picture near the clock.",
                    Switch("Show the number on the small bee", settings.ShowsCount, on => Change(all => all.ShowsCount = on)))),
            Ui.Stack(0,
                Section(Item("Detailed mode", "Shows what you asked and the last steps of every agent that is working or needs you.",
                    Switch("Detailed mode", settings.Detailed, on => Change(all => all.Detailed = on)))),
                note),
            Section(
                Ui.Stack(0, Item("Open when I log in", null, login), loginProblem),
                Item("Show the window when it opens", "When this is off, click the bee near the clock to see your agents.",
                    Switch("Show the window when it opens", settings.ShowsWindowAtStart, on => Change(all => all.ShowsWindowAtStart = on)))),
            Section(Item("Welcome", "The short tour from the first time you opened Busy Bees.",
                Ui.Button("Push", "Show", actions.ShowWelcome).Named("Show the welcome"))));
    }

    /// <summary>Rows in one box, with a thin line between them.</summary>
    private static UIElement Section(params UIElement[] items)
    {
        var stack = new StackPanel();
        foreach (var item in items)
        {
            if (stack.Children.Count > 0) stack.Children.Add(new Border { Height = 1, Margin = new Thickness(0, 9, 0, 9) }.Tint(BackgroundProperty, "Line"));
            stack.Children.Add(item);
        }
        return Ui.Card(stack, new Thickness(12, 10, 12, 10));
    }

    private static UIElement Item(string title, string? text, FrameworkElement control)
    {
        var row = new Grid();
        row.ColumnDefinitions.Add(new ColumnDefinition());
        row.ColumnDefinitions.Add(new ColumnDefinition { Width = GridLength.Auto });
        var words = Ui.Stack(1, Ui.Text(title));
        if (text != null) words.Children.Add(Ui.Paragraph(text, 12));
        words.VerticalAlignment = VerticalAlignment.Center;
        control.VerticalAlignment = text == null ? VerticalAlignment.Center : VerticalAlignment.Top;
        control.Margin = new Thickness(14, 0, 0, 0);
        row.Children.Add(words);
        row.Children.Add(control.At(1));
        return row;
    }

    public static CheckBox Switch(string name, bool isOn, Action<bool> set)
    {
        var box = new CheckBox { IsChecked = isOn, Style = (Style)Application.Current.FindResource("Switch") }.Named(name);
        box.Click += (_, _) => set(box.IsChecked == true);
        return box;
    }

    private static ComboBox Choice(string name, string[] words, int chosen, Action<int> set)
    {
        var box = new ComboBox { ItemsSource = words, SelectedIndex = chosen, FontSize = 14, Style = (Style)Application.Current.FindResource("Choice") }.Named(name);
        box.SelectionChanged += (_, _) => { if (box.SelectedIndex >= 0) set(box.SelectedIndex); };
        return box;
    }

    private static RadioButton Swatch(Theme theme, Theme chosen, Action<Action<Settings>> change)
    {
        var swatch = new RadioButton
        {
            Background = theme.Body(), GroupName = "Theme", IsChecked = theme == chosen, ToolTip = theme.ToString(),
            Style = (Style)Application.Current.FindResource("Swatch"),
        }.Named($"{theme} theme");
        swatch.Checked += (_, _) => change(all => all.Theme = theme);
        return swatch;
    }
}
