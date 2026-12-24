using System;
using System.Drawing;
using System.Runtime.InteropServices;
using System.Windows.Forms;

namespace BusyBees;

/// <summary>The bee near the clock. A click opens the list, and a right click a small menu.</summary>
sealed class TrayIcon : IDisposable
{
    private readonly NotifyIcon icon = new();
    private (Mood, string, Theme, bool, int) shown;
    private IntPtr picture;

    public TrayIcon(Action pressed, Action clicked, Action openSettings, Action quit)
    {
        var menu = new ContextMenuStrip();
        menu.Items.Add("Show my agents", null, (_, _) => clicked());
        menu.Items.Add("Settings", null, (_, _) => openSettings());
        menu.Items.Add(new ToolStripSeparator());
        menu.Items.Add("Quit", null, (_, _) => quit());
        icon.ContextMenuStrip = menu;
        icon.MouseDown += (_, click) => { if (click.Button == MouseButtons.Left) pressed(); };
        icon.MouseUp += (_, click) => { if (click.Button == MouseButtons.Left) clicked(); };
    }

    public void Show(PanelState panel, Settings settings)
    {
        // Windows keeps the first text as the icon's name in its own settings.
        icon.Text = icon.Visible ? panel.TrayText : "Busy Bees";
        var next = (panel.Mood, settings.ShowsCount ? panel.TrayNumber : "", settings.Theme, SystemLook.TaskbarIsDark, SystemInformation.SmallIconSize.Width);
        if (next.Equals(shown) && picture != IntPtr.Zero) return; // no change, no redraw
        shown = next;
        var old = picture;
        using (var png = TrayGlyph.Png(next.Mood, next.Item2, next.Theme, next.TaskbarIsDark, next.Width))
        using (var bitmap = new Bitmap(png)) picture = bitmap.GetHicon();
        icon.Icon = Icon.FromHandle(picture); // used again whenever the text changes, so it must stay
        icon.Visible = true;
        icon.Text = panel.TrayText;
        if (old != IntPtr.Zero) DestroyIcon(old);
    }

    public void Dispose()
    {
        icon.Visible = false; // otherwise the bee stays until you point at it
        icon.Dispose();
        if (picture != IntPtr.Zero) DestroyIcon(picture);
    }

    [DllImport("user32.dll")] private static extern bool DestroyIcon(IntPtr icon);
}
