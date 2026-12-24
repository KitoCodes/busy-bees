using System;
using System.ComponentModel;
using System.Diagnostics;
using System.Runtime.InteropServices;

namespace BusyBees;

/// <summary>Opens a chat in the Claude app through the app's own link.</summary>
static class ChatLink
{
    /// <summary>False when no app opens such links, or when Windows refuses.</summary>
    public static bool Open(string link)
    {
        if (!HasApp(link.Substring(0, link.IndexOf(':')))) return false;
        try
        {
            using (Process.Start(new ProcessStartInfo(link) { UseShellExecute = true })) return true;
        }
        catch (Exception error) when (error is Win32Exception or InvalidOperationException) { return false; }
    }

    /// <summary>Whether some app says it opens links that start with this word. Store apps answer in other ways than classic ones.</summary>
    public static bool HasApp(string scheme)
    {
        foreach (var question in new[] { Command, DelegateExecute, AppId })
        {
            uint length = 0;
            if (AssocQueryString(IsProtocol | IgnoreUnknown, question, scheme, null, IntPtr.Zero, ref length) >= 0 && length > 1) return true;
        }
        return false;
    }

    private const int IsProtocol = 0x1000, IgnoreUnknown = 0x400;
    private const int Command = 1, DelegateExecute = 18, AppId = 21;

    [DllImport("shlwapi.dll", EntryPoint = "AssocQueryStringW", CharSet = CharSet.Unicode)]
    private static extern int AssocQueryString(int flags, int question, string subject, string? extra, IntPtr answer, ref uint length);
}
