using System;
using System.IO;
using System.Reflection;
using System.Security;
using Microsoft.Win32;

namespace BusyBees;

/// <summary>Whether Windows opens this app when you log in. Windows keeps the setting, so ask it every time.</summary>
static class LoginItem
{
    private const string Name = "Busy Bees";
    private const string Run = @"Software\Microsoft\Windows\CurrentVersion\Run";
    /// <summary>Where Windows remembers what you switched off in its own list of startup apps.</summary>
    private const string Approved = @"Software\Microsoft\Windows\CurrentVersion\Explorer\StartupApproved\Run";

    private static string ThisApp => $"\"{Assembly.GetExecutingAssembly().Location}\"";

    public static bool IsOn => Read(Run) is string && !IsBlocked;

    private static bool IsBlocked => Read(Approved) is byte[] { Length: > 0 } state && (state[0] & 1) == 1;

    /// <summary>Returns what to tell the person when it didn't work.</summary>
    public static string? Set(bool on)
    {
        try
        {
            using var run = Registry.CurrentUser.CreateSubKey(Run);
            if (on) run.SetValue(Name, ThisApp); else run.DeleteValue(Name, false);
        }
        catch (Exception error) when (error is IOException or UnauthorizedAccessException or SecurityException)
        {
            return $"Windows didn't allow it: {error.Message}";
        }
        return on && IsBlocked ? "Windows has it switched off. Open Settings, then Apps, then Startup, and turn on Busy Bees." : null;
    }

    /// <summary>When you moved the app, Windows must open it from the new place.</summary>
    public static void FollowMove()
    {
        if (Read(Run) is string old && old != ThisApp && !File.Exists(old.Trim('"'))) Set(true);
    }

    private static object? Read(string key)
    {
        try
        {
            using var opened = Registry.CurrentUser.OpenSubKey(key);
            return opened?.GetValue(Name);
        }
        catch (Exception error) when (error is IOException or UnauthorizedAccessException or SecurityException) { return null; }
    }
}
