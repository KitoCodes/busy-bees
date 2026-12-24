using System;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Shapes;
using System.Windows.Threading;

namespace BusyBees;

/// <summary>Three dots that light up one by one while an agent works. They stop when out of sight.</summary>
sealed class WorkingDots : StackPanel
{
    private readonly DispatcherTimer timer = new() { Interval = TimeSpan.FromSeconds(0.4) };

    public WorkingDots()
    {
        Orientation = Orientation.Horizontal;
        HorizontalAlignment = HorizontalAlignment.Center;
        VerticalAlignment = VerticalAlignment.Center;
        for (var index = 0; index < 3; index++)
            Children.Add(new Ellipse { Width = 4.5, Height = 4.5, Margin = new Thickness(index == 0 ? 0 : 3, 0, 0, 0), Fill = Palette.Solid(Palette.Ink) });
        timer.Tick += (_, _) => Light();
        IsVisibleChanged += (_, _) => { if (IsVisible && SystemLook.MayMove) timer.Start(); else Rest(); };
    }

    private void Light()
    {
        if (!SystemLook.MayMove) { Rest(); return; }
        if (Window.GetWindow(this)?.WindowState == WindowState.Minimized) return;
        var lit = Environment.TickCount / 400 % 3; // every row in step
        for (var index = 0; index < 3; index++) Children[index].Opacity = index == Math.Abs(lit) ? 1 : 0.4;
    }

    private void Rest()
    {
        timer.Stop();
        foreach (UIElement dot in Children) dot.Opacity = 1;
    }
}
