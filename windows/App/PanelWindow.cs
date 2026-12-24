using System;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Input;
using System.Windows.Media;
using System.Windows.Media.Imaging;

namespace BusyBees;

/// <summary>An ordinary window that is always exactly as big as its content.</summary>
sealed class PanelWindow : Window
{
    public PanelWindow(string title, FrameworkElement content, Hive hive, Action? update = null)
    {
        Title = title;
        // Too small a screen for all of it? Then it scrolls.
        Content = new ScrollViewer
        {
            Content = content, Focusable = false, VerticalScrollBarVisibility = ScrollBarVisibility.Auto,
            MaxHeight = SystemParameters.WorkArea.Height - SystemParameters.WindowCaptionHeight - 24,
        };
        FontFamily = Ui.Font;
        UseLayoutRounding = true;
        SizeToContent = SizeToContent.WidthAndHeight;
        ResizeMode = ResizeMode.CanMinimize;
        WindowStartupLocation = WindowStartupLocation.CenterScreen;
        Icon = BitmapFrame.Create(new Uri("pack://application:,,,/app.ico"));
        this.Tint(BackgroundProperty, "Back");
        Look.Follow(this, hive, update);
    }

    /// <summary>Shows it in front, also when it was minimized.</summary>
    public void Present()
    {
        Show();
        if (WindowState == WindowState.Minimized) WindowState = WindowState.Normal;
        Activate();
    }
}

static class Look
{
    /// <summary>Keeps a window's colours and content up to date until it closes.</summary>
    public static void Follow(Window window, Hive hive, Action? update)
    {
        void Refresh()
        {
            SystemLook.Apply(window, hive.Settings);
            update?.Invoke();
        }
        Refresh();
        hive.Changed += Refresh;
        window.SourceInitialized += (_, _) => SystemLook.Apply(window, hive.Settings);
        window.Closed += (_, _) => hive.Changed -= Refresh;
    }

    public static void OnKey(this Window window, Key key, ModifierKeys modifiers, Action action) =>
        window.InputBindings.Add(new KeyBinding(new Pressed(action), key, modifiers));

    private sealed class Pressed(Action action) : ICommand
    {
        public event EventHandler? CanExecuteChanged { add { } remove { } }
        public bool CanExecute(object? parameter) => true;
        public void Execute(object? parameter) => action();
    }
}
