using System;
using System.Runtime.InteropServices;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Input;
using System.Windows.Interop;
using System.Windows.Media;
using System.Windows.Media.Effects;

namespace BusyBees;

/// <summary>The panel that opens from the bee near the clock. It closes when you click somewhere else.</summary>
sealed class Flyout : Window
{
    private readonly System.Drawing.Point click = System.Windows.Forms.Cursor.Position;
    private bool isClosing;

    public Flyout(FrameworkElement content, Hive hive, Action update)
    {
        Title = "Busy Bees";
        WindowStyle = WindowStyle.None;
        AllowsTransparency = true;
        Background = Brushes.Transparent;
        ShowInTaskbar = false;
        Topmost = true;
        ResizeMode = ResizeMode.NoResize;
        SizeToContent = SizeToContent.WidthAndHeight;
        FontFamily = Ui.Font;
        UseLayoutRounding = true;
        Content = new Border
        {
            Child = content, CornerRadius = new CornerRadius(12), BorderThickness = new Thickness(1), Margin = new Thickness(14),
            Effect = new DropShadowEffect { BlurRadius = 14, ShadowDepth = 2, Direction = 270, Opacity = 0.3 },
        }.Tint(Border.BackgroundProperty, "Back").Tint(Border.BorderBrushProperty, "Line");
        Look.Follow(this, hive, update);
        this.OnKey(Key.Escape, ModifierKeys.None, Leave);
        SourceInitialized += (_, _) => Place();
        SizeChanged += (_, _) => Place();
        Deactivated += (_, _) => Leave();
        Closing += (_, _) => isClosing = true;
    }

    public void Leave()
    {
        if (!isClosing) Close();
    }

    /// <summary>Above the bee you clicked, whatever the size of the panel and the scale of that screen.</summary>
    private void Place()
    {
        var handle = new WindowInteropHelper(this).Handle;
        if (handle == IntPtr.Zero) return;
        var area = System.Windows.Forms.Screen.FromPoint(click).WorkingArea;
        var scale = VisualTreeHelper.GetDpi(this).DpiScaleX;
        var (x, y) = Placement.Near(click.X, click.Y, (int)(ActualWidth * scale), (int)(ActualHeight * scale), area.Left, area.Top, area.Right, area.Bottom);
        SetWindowPos(handle, IntPtr.Zero, x, y, 0, 0, NoSize | NoZOrder | NoActivate);
    }

    private const int NoSize = 1, NoZOrder = 4, NoActivate = 16;
    [DllImport("user32.dll")] private static extern bool SetWindowPos(IntPtr window, IntPtr after, int x, int y, int width, int height, int flags);
}
