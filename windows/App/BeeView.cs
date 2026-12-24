using System;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Media;
using System.Windows.Media.Animation;

namespace BusyBees;

/// <summary>The bee: napping when nobody works, buzzing when someone does, worried when you are needed.</summary>
sealed class BeeView : Grid
{
    private readonly BeeBody bee = new();
    private readonly Border badge = new()
    {
        Width = 26, Height = 26, CornerRadius = new CornerRadius(13), BorderThickness = new Thickness(2), BorderBrush = Brushes.White,
        HorizontalAlignment = HorizontalAlignment.Right, VerticalAlignment = VerticalAlignment.Top, Margin = new Thickness(0, -2, -8, 0),
    };
    private readonly TranslateTransform height = new();
    private Mood? mood;

    public BeeView(Mood mood)
    {
        Width = 104;
        Height = 80;
        RenderTransform = height;
        Children.Add(bee);
        Children.Add(badge);
        Show(mood);
    }

    public void Show(Mood next)
    {
        if (next == mood) return;
        var isChange = mood != null;
        mood = next;
        bee.Face = next switch { Mood.Working => Face.Happy, Mood.NeedsYou or Mood.Confused => Face.Worried, _ => Face.Asleep };
        badge.Visibility = next == Mood.Working ? Visibility.Collapsed : Visibility.Visible;
        badge.Background = Palette.Solid(next == Mood.NeedsYou ? Palette.Red : Palette.Dusk);
        badge.Child = next switch
        {
            Mood.NeedsYou => Symbols.Make(Symbols.Exclamation, 13, 2.4, Brushes.White),
            Mood.Confused => Symbols.Make(Symbols.Question, 13, 2.1, Brushes.White),
            _ => Symbols.Make(Symbols.Sleep, 13, 1.7, Brushes.White),
        };
        if (isChange && next is (Mood.Working or Mood.NeedsYou) && SystemLook.MayMove) Hop();
    }

    /// <summary>One small hop when something changes. Nothing keeps moving after that.</summary>
    private void Hop()
    {
        var hop = new DoubleAnimationUsingKeyFrames { FillBehavior = FillBehavior.Stop };
        void Frame(double y, double at, EasingMode ease) =>
            hop.KeyFrames.Add(new EasingDoubleKeyFrame(y, TimeSpan.FromSeconds(at), new CubicEase { EasingMode = ease }));
        Frame(-7, 0.14, EasingMode.EaseOut);
        Frame(0, 0.30, EasingMode.EaseIn);
        Frame(-2, 0.40, EasingMode.EaseOut);
        Frame(0, 0.52, EasingMode.EaseIn);
        height.BeginAnimation(TranslateTransform.YProperty, hop);
    }
}
