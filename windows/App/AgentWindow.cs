using System;
using System.Collections.Generic;
using System.Runtime.InteropServices;
using System.Text;

namespace BusyBees;

/// <summary>Finds the window an agent runs in, such as its terminal, and brings it forward.</summary>
static class AgentWindow
{
    /// <summary>False when there is no such window.</summary>
    public static bool BringForward(int pid, ProcessTable processes)
    {
        var window = Find(pid, processes);
        if (window == IntPtr.Zero) return false;
        if (IsIconic(window)) ShowWindow(window, Restore);
        return SetForegroundWindow(window);
    }

    public static IntPtr Find(int pid, ProcessTable processes)
    {
        // A terminal agent's console knows its window, even when Windows opened the terminal by itself.
        var console = ConsoleWindow(pid);
        if (console != IntPtr.Zero) return console;
        // Otherwise it's the nearest app around it. The desktop is one too, but never the right one.
        var windows = MainWindows();
        foreach (var parent in processes.Ancestors(pid))
        {
            if (processes.Entries[parent].Name == "explorer") break;
            if (windows.TryGetValue(parent, out var window)) return window;
        }
        return IntPtr.Zero;
    }

    public static string Title(IntPtr window)
    {
        var text = new StringBuilder(256);
        GetWindowText(window, text, text.Capacity);
        return text.ToString();
    }

    private static IntPtr ConsoleWindow(int pid)
    {
        if (!AttachConsole(pid)) return IntPtr.Zero;
        SetConsoleCtrlHandler(IntPtr.Zero, true); // Ctrl and C typed there must not reach us
        // In Windows Terminal this is a hidden window that belongs to the real one.
        var window = GetAncestor(GetConsoleWindow(), RootOwner);
        FreeConsole();
        SetConsoleCtrlHandler(IntPtr.Zero, false);
        return window != IntPtr.Zero && IsWindowVisible(window) ? window : IntPtr.Zero;
    }

    /// <summary>Every process with an ordinary window, and the front one of its windows.</summary>
    private static Dictionary<int, IntPtr> MainWindows()
    {
        var found = new Dictionary<int, IntPtr>();
        EnumWindows((window, _) =>
        {
            var isOrdinary = IsWindowVisible(window) && GetWindow(window, Owner) == IntPtr.Zero
                && (GetWindowLong(window, ExtendedStyle) & ToolWindow) == 0 && Title(window) != "";
            if (isOrdinary && GetWindowThreadProcessId(window, out var pid) != 0 && !found.ContainsKey(pid)) found[pid] = window;
            return true;
        }, IntPtr.Zero);
        return found;
    }

    private const int Restore = 9, RootOwner = 3, Owner = 4, ExtendedStyle = -20, ToolWindow = 0x80;
    private delegate bool WindowSeen(IntPtr window, IntPtr extra);

    [DllImport("kernel32.dll")] private static extern bool AttachConsole(int pid);
    [DllImport("kernel32.dll")] private static extern bool FreeConsole();
    [DllImport("kernel32.dll")] private static extern IntPtr GetConsoleWindow();
    [DllImport("kernel32.dll")] private static extern bool SetConsoleCtrlHandler(IntPtr handler, bool add);
    [DllImport("user32.dll")] private static extern IntPtr GetAncestor(IntPtr window, int which);
    [DllImport("user32.dll")] private static extern bool EnumWindows(WindowSeen seen, IntPtr extra);
    [DllImport("user32.dll")] private static extern bool IsWindowVisible(IntPtr window);
    [DllImport("user32.dll")] private static extern IntPtr GetWindow(IntPtr window, int which);
    [DllImport("user32.dll", EntryPoint = "GetWindowLongW")] private static extern int GetWindowLong(IntPtr window, int which);
    [DllImport("user32.dll")] private static extern int GetWindowThreadProcessId(IntPtr window, out int pid);
    [DllImport("user32.dll", EntryPoint = "GetWindowTextW", CharSet = CharSet.Unicode)] private static extern int GetWindowText(IntPtr window, StringBuilder text, int size);
    [DllImport("user32.dll")] private static extern bool IsIconic(IntPtr window);
    [DllImport("user32.dll")] private static extern bool ShowWindow(IntPtr window, int how);
    [DllImport("user32.dll")] private static extern bool SetForegroundWindow(IntPtr window);
}
