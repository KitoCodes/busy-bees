using System;
using System.IO;
using System.Runtime.InteropServices;
using System.Security;
using System.Windows;
using System.Windows.Interop;
using Microsoft.Win32;

namespace BusyBees;

/// <summary>What you chose in Windows: light or dark, high contrast, and whether things may move.</summary>
static class SystemLook
{
    public static bool AppsAreDark => IsOff("AppsUseLightTheme");
    /// <summary>The taskbar has its own choice.</summary>
    public static bool TaskbarIsDark => IsOff("SystemUsesLightTheme");
    public static bool MayMove => SystemParameters.ClientAreaAnimation;

    private static bool IsOff(string name)
    {
        try
        {
            using var key = Registry.CurrentUser.OpenSubKey(@"Software\Microsoft\Windows\CurrentVersion\Themes\Personalize");
            return key?.GetValue(name) is 0;
        }
        catch (Exception error) when (error is IOException or UnauthorizedAccessException or SecurityException) { return false; }
    }

    /// <summary>Colours a window, and its title bar too.</summary>
    public static void Apply(Window window, Settings settings)
    {
        var dark = settings.Appearance == Appearance.Dark || (settings.Appearance == Appearance.Automatic && AppsAreDark);
        Palette.Apply(window, settings.Theme, dark, SystemParameters.HighContrast);
        var handle = new WindowInteropHelper(window).Handle;
        if (handle == IntPtr.Zero) return;
        var value = dark ? 1 : 0;
        // Windows 10 used another number for this before 2020.
        if (DwmSetWindowAttribute(handle, 20, ref value, sizeof(int)) != 0) DwmSetWindowAttribute(handle, 19, ref value, sizeof(int));
    }

    [DllImport("dwmapi.dll")] private static extern int DwmSetWindowAttribute(IntPtr window, int what, ref int value, int size);
}
