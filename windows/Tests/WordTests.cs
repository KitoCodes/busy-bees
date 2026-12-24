using System;
using System.Collections.Generic;
using System.Linq;
using static BusyBees.Tests.Program;

namespace BusyBees.Tests;

/// <summary>What the panel says, and what it leaves out.</summary>
static class WordTests
{
    private static readonly DateTime Now = new(2026, 12, 22, 12, 0, 0, DateTimeKind.Utc);

    private static Agent Made(AgentState state, double? ago = 300, int id = 1, string? reason = null) =>
        new(id, "T", "F", state, ago is double seconds ? Now.AddSeconds(-seconds) : null, Home.Terminal) { Reason = reason };
    private static PanelState Panel(params AgentState[] states) => new(states.Select((state, id) => Made(state, id: id)), Now);
    private static PanelState After(double hours, AgentState state, KeepResting keep = KeepResting.Hour, string? reason = null) =>
        new(new[] { Made(state, hours * 3600, reason: reason) }, Now, keep);

    public static void Run()
    {
        // Folder names
        foreach (var (path, name) in new (string?, string)[]
        {
            (@"C:\Users\k\Projects\website", "website"), (@"C:\Users\k\Projects\website\", "website"), ("C:/Users/k/Projects/website", "website"),
            (@"C:\Users\k", "Home folder"), (@"c:\users\K\", "Home folder"), (@"\\?\C:\Users\k\Projects\website", "website"),
            (@"C:\Users\k\OS\cafe\.claude\worktrees\odd-name-1", "cafe"), (@"C:\Users\k\OS\cafe\.claude\worktrees\odd-name-1\src", "cafe"),
            (@"C:\Users\k\.claude\worktrees\odd-name-1", "Home folder"),
            (@"C:\Users\k\AppData\Roaming\Claude\scratch-workspaces\a\b", "No folder"),
            (@"C:\Users\k\AppData\Local\Packages\Claude_x\LocalCache\Roaming\Claude\scratch-workspaces\a\b", "No folder"),
            (@"D:\", "D:"), (@"\\server\share\plans", "plans"), (@"C:\Users\k\My Café 2", "My Café 2"), (null, "No folder"), ("", "No folder"), ("  ", "No folder"), (@"\", "No folder"),
        }) Check($"folder {path ?? "(none)"} is {name}", FolderName.Short(path, @"C:\Users\k") == name);

        // Words
        Check("nobody", new PanelState().Headline == "No agents are running" && new PanelState().Mood == Mood.Empty);
        Check("one working", Panel(AgentState.Working, AgentState.Idle).Headline == "1 agent is working");
        Check("two working", Panel(AgentState.Working, AgentState.Working).Headline == "2 agents are working");
        var both = Panel(AgentState.Waiting, AgentState.Working);
        Check("waiting comes first", both.Headline == "1 agent needs you" && both.Mood == Mood.NeedsYou && both.Advice == "Click to answer. 1 more is working.");
        Check("only resting", Panel(AgentState.Idle, AgentState.Idle) is { Mood: Mood.Resting, Resting.Count: 2 });
        Check("a leftover command doesn't count as working", Panel(AgentState.Background) is { WorkingCount: 0, Active.Count: 1 });
        Check("can't look is not the same as nobody", new PanelState(problem: true).Headline == "I can't see your agents");
        Check("working time", Panel(AgentState.Working).Active[0].Status == "Working for 5 min");
        Check("permission", After(0.1, AgentState.Waiting, reason: "permission prompt").Active[0].Status == "Needs your OK, 6 min");
        Check("less than a minute", new PanelState(new[] { Made(AgentState.Working, 5) }, Now).Active[0].Status == "Just started"
              && new PanelState(new[] { Made(AgentState.Idle, 5) }, Now).Resting[0].Status == "Just finished");
        Check("unknown time is left out", new PanelState(new[] { Made(AgentState.Working, null) }, Now).Active[0].Status == "Working");
        Check("lengths of time", new (double, string?)[] { (-5, null), (59, null), (60, "1 min"), (3599, "59 min"), (3600, "1 hour"), (7200, "2 hours"), (172_799, "47 hours"), (172_800, "2 days") }
            .All(span => Words.Elapsed(Now.AddSeconds(-span.Item1), Now) == span.Item2));
        Check("equal panels are equal, others are not", Panel(AgentState.Working).Equals(Panel(AgentState.Working)) && !Panel(AgentState.Working).Equals(Panel(AgentState.Idle)));

        // The small bee
        Check("no number when nobody works", Panel(AgentState.Idle).TrayNumber == "" && new PanelState().TrayNumber == "");
        Check("the number of working agents", both.TrayNumber == "1" && Panel(Enumerable.Repeat(AgentState.Working, 9).ToArray()).TrayNumber == "9");
        Check("more than nine", Panel(Enumerable.Repeat(AgentState.Working, 10).ToArray()).TrayNumber == "9+");
        Check("its text fits in Windows", both.TrayText == "Busy Bees: 1 agent needs you. 1 working."
              && Panel(Enumerable.Repeat(AgentState.Working, 5000).Concat(Enumerable.Repeat(AgentState.Waiting, 5000)).ToArray()).TrayText.Length < 64);

        // Letting go of quiet chats
        Check("a resting chat leaves after an hour, not before", After(0.99, AgentState.Idle).Resting.Count == 1 && After(1, AgentState.Idle).Resting.Count == 0);
        Check("or after the time you choose", After(23, AgentState.Idle, KeepResting.Day).Resting.Count == 1 && After(24, AgentState.Idle, KeepResting.Day).Resting.Count == 0
              && After(900, AgentState.Idle, KeepResting.Always).Resting.Count == 1);
        Check("hidden chats still count as open", After(5, AgentState.Idle) is { Mood: Mood.Resting, Headline: "Nobody is working", HiddenCount: 1 });
        Check("a real question stays until you answer", new[] { "input needed", "permission prompt", "sandbox request", null, "new word" }
            .All(reason => After(90, AgentState.Waiting, reason: reason).Mood == Mood.NeedsYou));
        Check("an open menu is not called a question", After(0.5, AgentState.Waiting, reason: "dialog open").Active[0].Status == "Has a menu open, 30 min");
        Check("a forgotten menu stops asking for you", After(34, AgentState.Waiting, reason: "dialog open").Mood == Mood.Resting
              && After(34, AgentState.Waiting, KeepResting.Always, "dialog open").Resting.Count == 1);
        Check("working, commands and unknowns stay", new[] { AgentState.Working, AgentState.Background, AgentState.Unknown }.All(state => After(90, state).Active.Count == 1));
        Check("a chat with no time stays", new PanelState(new[] { Made(AgentState.Idle, null) }, Now).Resting.Count == 1);

        // Rows you closed
        var cleared = new ClearedRows();
        var question = Made(AgentState.Waiting, reason: "input needed");
        var now = new[] { question, Made(AgentState.Working, id: 2) };
        cleared.Clear(question);
        var left = new PanelState(now, Now, cleared: cleared.Update(now));
        Check("a cleared question is gone, the rest stays", left is { Mood: Mood.Working, HiddenCount: 1 } && left.Active.Single().Id == 2);
        Check("it stays away while nothing changes", cleared.Update(new[] { question }).SetEquals(new[] { 1 }));
        Check("a new question brings it back", cleared.Update(new[] { Made(AgentState.Waiting, 5, reason: "input needed") }).Count == 0);
        Check("and it isn't hidden again later", cleared.Update(new[] { question }).Count == 0);
        cleared.Clear(question);
        Check("so does working again", cleared.Update(new[] { Made(AgentState.Working) }).Count == 0);
        cleared.Clear(question);
        Check("a chat that closed is forgotten", cleared.Update(new Agent[0]).Count == 0 && cleared.Update(new[] { question }).Count == 0);
        Check("working rows can't be cleared", !Panel(AgentState.Working).Active[0].CanClear && Panel(AgentState.Waiting).Active[0].CanClear);
    }
}
