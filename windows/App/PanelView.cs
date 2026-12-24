using System;
using System.Collections.Generic;
using System.Linq;
using System.Windows;
using System.Windows.Automation;
using System.Windows.Automation.Peers;
using System.Windows.Controls;
using System.Windows.Input;
using System.Windows.Media;
using System.Windows.Media.Animation;

namespace BusyBees;

/// <summary>What the buttons of the panel do.</summary>
sealed record PanelActions(Action<int> Open, Action<int> Clear, Action OpenSettings, Action Quit);

/// <summary>The bee, how things are going, and the list of agents.</summary>
sealed class PanelView : Border
{
    /// <summary>How high a long list may get. Less on a small screen.</summary>
    public double ListHeight = 400;
    /// <summary>null until you choose. Then resting agents show only when nobody else is listed.</summary>
    public bool? ShowsResting;

    private readonly PanelActions actions;
    private readonly BeeView bee = new(Mood.Empty) { Margin = new Thickness(0, 10, 0, 0), HorizontalAlignment = HorizontalAlignment.Center };
    private readonly TextBlock headline = Ui.Paragraph("", 20, "Text", TextAlignment.Center);
    private readonly TextBlock advice = Ui.Paragraph("", 14, "Quiet", TextAlignment.Center);
    private readonly StackPanel list = new();
    private readonly ScrollViewer scroll = new() { Margin = new Thickness(0, 14, 0, 0), Focusable = false };
    private readonly TextBlock hint = Ui.Paragraph("", 12);
    private readonly Dictionary<int, AgentRow> rows = new();
    private readonly Button restingHeader;
    private readonly TextBlock restingText = Ui.Text("", 14, "Quiet");
    private readonly RotateTransform restingArrow = new();
    private PanelState state = new();

    public PanelView(PanelActions actions)
    {
        this.actions = actions;
        Width = 360;
        Padding = new Thickness(16);
        headline.FontWeight = FontWeights.SemiBold;
        AutomationProperties.SetLiveSetting(headline, AutomationLiveSetting.Polite);

        var arrow = Symbols.Make(Symbols.Open, 11, 1.9, "Quiet");
        arrow.RenderTransform = restingArrow;
        arrow.RenderTransformOrigin = new Point(0.5, 0.5);
        restingHeader = Ui.Button("Plain", Ui.Across(7, arrow, restingText), ToggleResting);
        restingHeader.Padding = new Thickness(10, 6, 10, 6);
        scroll.Content = list;

        var settings = Ui.Button("Push", Symbols.Make(Symbols.Gear, 16, 1.3, "Text"), actions.OpenSettings).Named("Settings").Docked(Dock.Right);
        settings.Padding = new Thickness(11, 4, 11, 4);
        settings.ToolTip = "Settings (Ctrl and comma)";
        var quit = Ui.Button("Push", "Quit", actions.Quit).Docked(Dock.Right);
        quit.Margin = new Thickness(8, 0, 0, 0);
        hint.VerticalAlignment = VerticalAlignment.Center;
        hint.Margin = new Thickness(0, 0, 10, 0);
        AutomationProperties.SetLiveSetting(hint, AutomationLiveSetting.Assertive);
        // The keyboard goes from left to right, so say so: a dock panel lists its right side first.
        KeyboardNavigation.SetTabIndex(settings, 1);
        KeyboardNavigation.SetTabIndex(quit, 2);
        var bottom = new DockPanel { Margin = new Thickness(0, 14, 0, 0) };
        KeyboardNavigation.SetTabNavigation(bottom, KeyboardNavigationMode.Local);
        bottom.Children.Add(quit);
        bottom.Children.Add(settings);
        bottom.Children.Add(hint);

        headline.Margin = new Thickness(0, 14, 0, 0);
        advice.Margin = new Thickness(0, 3, 0, 0);
        Child = Ui.Stack(0, bee, headline, advice, scroll, bottom);
        Show(state);
    }

    /// <param name="notice">Something to tell you once, in place of the hint at the bottom.</param>
    public void Show(PanelState next, string? notice = null)
    {
        state = next;
        bee.Show(next.Mood);
        advice.Text = next.Advice;
        Say(headline, next.Headline);
        Say(hint, notice ?? (next.Active.Count + next.Resting.Count == 0 ? "" : "Click an agent to open it."));
        hint.Tint(TextBlock.ForegroundProperty, notice == null ? "Quiet" : "Alert");
        ShowList();
    }

    private bool RestingIsOpen => ShowsResting ?? state.Active.Count == 0;

    private void ToggleResting()
    {
        ShowsResting = !RestingIsOpen;
        ShowList();
        if (!SystemLook.MayMove) return;
        var to = RestingIsOpen ? 90 : 0;
        restingArrow.BeginAnimation(RotateTransform.AngleProperty, new DoubleAnimation(90 - to, to, TimeSpan.FromSeconds(0.18))
        {
            EasingFunction = new CubicEase { EasingMode = EasingMode.EaseOut }, FillBehavior = FillBehavior.Stop,
        });
    }

    private void ShowList()
    {
        var resting = RestingIsOpen ? state.Resting : new List<PanelRow>();
        var wanted = new List<UIElement>();
        foreach (var row in state.Active) wanted.Add(Row(row));
        if (state.Resting.Count > 0)
        {
            restingText.Text = $"{state.Resting.Count} resting";
            restingArrow.Angle = RestingIsOpen ? 90 : 0;
            restingHeader.Named($"{state.Resting.Count} resting {(state.Resting.Count == 1 ? "agent" : "agents")}, {(RestingIsOpen ? "shown" : "hidden")}");
            wanted.Add(restingHeader);
        }
        foreach (var row in resting) wanted.Add(Row(row));

        // Rows that stay keep their place on the screen and the keyboard's focus.
        if (!list.Children.Cast<UIElement>().SequenceEqual(wanted))
        {
            var focused = Keyboard.FocusedElement as UIElement;
            var hadFocus = list.IsKeyboardFocusWithin;
            list.Children.Clear();
            foreach (FrameworkElement element in wanted)
            {
                element.Margin = new Thickness(0, list.Children.Count == 0 ? 0 : 6, 0, 0);
                list.Children.Add(element);
            }
            if (hadFocus) focused?.Focus();
            var gone = rows.Keys.Except(state.Active.Concat(resting).Select(row => row.Id)).ToList();
            foreach (var id in gone) rows.Remove(id);
        }

        // A short list takes only the room it needs. A long one scrolls, with a soft edge that shows there is more below.
        list.Measure(new Size(328, double.PositiveInfinity));
        var isLong = list.DesiredSize.Height > ListHeight;
        scroll.Visibility = wanted.Count == 0 ? Visibility.Collapsed : Visibility.Visible;
        scroll.Height = isLong ? ListHeight : double.NaN;
        scroll.VerticalScrollBarVisibility = isLong ? ScrollBarVisibility.Auto : ScrollBarVisibility.Disabled;
        list.Margin = new Thickness(0, 0, 0, isLong ? 14 : 0);
        scroll.OpacityMask = isLong ? new LinearGradientBrush(new GradientStopCollection
        {
            new(Colors.Black, 0), new(Colors.Black, 1 - 18 / ListHeight), new(Colors.Transparent, 1),
        }, 90) : null;
    }

    private AgentRow Row(PanelRow row)
    {
        if (!rows.TryGetValue(row.Id, out var view))
            rows[row.Id] = view = new AgentRow(() => actions.Open(row.Id), () => actions.Clear(row.Id));
        view.Show(row);
        return view;
    }

    /// <summary>Changes a text, and lets screen readers read it out.</summary>
    private static void Say(TextBlock block, string text)
    {
        if (block.Text == text) return;
        block.Text = text;
        if (text != "" && AutomationPeer.ListenerExists(AutomationEvents.LiveRegionChanged))
            UIElementAutomationPeer.CreatePeerForElement(block)?.RaiseAutomationEvent(AutomationEvents.LiveRegionChanged);
    }
}
