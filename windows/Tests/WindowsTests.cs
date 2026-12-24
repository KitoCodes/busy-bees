using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.IO;
using System.Linq;
using Microsoft.Win32;
using static BusyBees.Tests.Program;

namespace BusyBees.Tests;

/// <summary>The parts that ask Windows itself, and the settings file.</summary>
static class WindowsTests
{
    public static void Run()
    {
        // The real process list
        var table = LiveProcesses.Look();
        using (var self = Process.GetCurrentProcess())
        {
            var mine = table.Start(self.Id);
            Check("sees itself", table.Entries[self.Id].Name == "tests" && table.Ancestors(self.Id).Count > 0);
            Check("knows when it started", mine is DateTime start && Math.Abs((start - self.StartTime.ToUniversalTime()).TotalSeconds) < 0.01);
            Check("sees the system's processes too", table.Entries.Values.Any(entry => entry.Name == "services") && table.Entries.Count > 20);
        }

        // A real shell started the way Claude starts one, and one that isn't
        var claude = new HashSet<int> { Process.GetCurrentProcess().Id };
        using (var plain = Start("/c ping -n 30 127.0.0.1"))
        {
            Check("another command is not Claude's", LiveProcesses.Look().AgentsWithRunningCommand(claude).Count == 0);
            using (var command = Start("/c ping -n 30 127.0.0.1 & rem shell-snapshots"))
            {
                Check("finds a command that still runs", LiveProcesses.Look().AgentsWithRunningCommand(claude).SetEquals(claude));
                Stop(command);
            }
            Stop(plain);
        }

        // Who started whom
        var now = DateTime.UtcNow;
        ProcessTable Family(Func<int, DateTime?> start) => new(new()
        {
            [90] = new(80, "claude"), [80] = new(70, "pwsh"), [70] = new(60, "windowsterminal"), [60] = new(4, "explorer"), [50] = new(50, "loop"), [51] = new(52, "a"), [52] = new(51, "b"),
        }, start, _ => null);
        Check("finds the terminal behind an agent", Family(_ => now).Ancestors(90).SequenceEqual(new[] { 80, 70, 60 }));
        Check("a parent younger than its child is a stranger", Family(pid => pid == 70 ? now.AddHours(1) : now).Ancestors(90).SequenceEqual(new[] { 80 }));
        Check("circles end", Family(_ => now).Ancestors(50).Count == 0 && Family(_ => now).Ancestors(51).SequenceEqual(new[] { 52 }));

        // Links
        Check("knows that web links open", ChatLink.HasApp("https"));
        Check("knows when nothing opens a link", !ChatLink.HasApp("busy-bees-nobody") && !ChatLink.Open("busy-bees-nobody://x"));
        const string key = @"Software\Classes\busy-bees-test";
        using (var made = Registry.CurrentUser.CreateSubKey(key + @"\shell\open\command")) made.SetValue("", "cmd.exe /c rem \"%1\"");
        using (var made = Registry.CurrentUser.CreateSubKey(key)) made.SetValue("URL Protocol", "");
        Check("knows an app that added its own links", ChatLink.HasApp("busy-bees-test"));
        Registry.CurrentUser.DeleteSubKeyTree(key);

        // Settings
        var folder = Path.Combine(Path.GetTempPath(), "busy-bees-" + Guid.NewGuid().ToString("N"));
        var file = Path.Combine(folder, "Busy Bees", "settings.json");
        var fresh = Settings.Load(file);
        Check("a new person starts with the usual choices", fresh is { Detailed: false, WelcomeSeen: false, ShowsCount: true, ShowsWindowAtStart: true, KeepResting: KeepResting.Hour, Theme: Theme.Honey });
        (fresh.Detailed, fresh.WelcomeSeen, fresh.ShowsCount, fresh.Theme, fresh.Appearance, fresh.KeepResting) = (true, true, false, Theme.Rose, Appearance.Dark, KeepResting.Always);
        Check("saves twice", fresh.Save(file) && fresh.Save(file));
        Check("remembers", Settings.Load(file) is { Detailed: true, WelcomeSeen: true, ShowsCount: false, Theme: Theme.Rose, Appearance: Appearance.Dark, KeepResting: KeepResting.Always });
        Check("leaves nothing behind", Directory.GetFiles(Path.GetDirectoryName(file)!).Length == 1);
        File.WriteAllText(file, "{\"detailed\": true, \"theme\": \"7\", \"keepResting\": 9, \"showsCount\": \"no\"}");
        Check("odd values become the usual ones", Settings.Load(file) is { Detailed: true, Theme: Theme.Honey, KeepResting: KeepResting.Hour, ShowsCount: true });
        File.WriteAllText(file, "{\"deta");
        Check("a broken file does too", Settings.Load(file) is { Detailed: false });
        using (new FileStream(file, FileMode.Open, FileAccess.ReadWrite, FileShare.None)) Check("says when it can't save", !fresh.Save(file));
        Directory.Delete(folder, true);

        // Where the panel opens
        Check("above the bee", Placement.Near(1700, 1060, 400, 700, 0, 0, 1920, 1032) == (1500, 332));
        Check("whole on the screen", Placement.Near(1900, 1060, 400, 700, 0, 0, 1920, 1032) == (1520, 332) && Placement.Near(1900, 700, 400, 900, 0, 0, 1366, 728).Y == 0);
        Check("on a second screen, left of the first", Placement.Near(-100, 1060, 400, 700, -1920, 0, 0, 1032) == (-400, 332));
        Check("under a taskbar at the top", Placement.Near(1700, 20, 400, 700, 0, 48, 1920, 1080) == (1500, 48));
    }

    private static Process Start(string words) => Process.Start(new ProcessStartInfo("cmd.exe", words) { UseShellExecute = false, CreateNoWindow = true })!;

    private static void Stop(Process process)
    {
        using (Process.Start(new ProcessStartInfo("taskkill.exe", $"/PID {process.Id} /T /F") { UseShellExecute = false, CreateNoWindow = true })) process.WaitForExit(5000);
    }
}
