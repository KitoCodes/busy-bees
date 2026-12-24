using System;
using System.Collections.Generic;
using System.Linq;

namespace BusyBees;

enum Mood { Empty, Resting, Working, NeedsYou, Confused }

/// <summary>Everything the panel shows, worked out from plain values so it can be tested.</summary>
sealed class PanelState : IEquatable<PanelState>
{
    public List<PanelRow> Active { get; } = new();
    public List<PanelRow> Resting { get; } = new();
    /// <summary>Open chats left out of the list, because you closed the row or nothing happened in them for a while.</summary>
    public int HiddenCount { get; }
    public bool Problem { get; }

    public PanelState(bool problem = false) => Problem = problem;

    public PanelState(IEnumerable<Agent> agents, DateTime now, KeepResting keep = KeepResting.Hour, HashSet<int>? cleared = null)
    {
        foreach (var agent in agents.Select(agent => Settled(agent, now)))
        {
            if (cleared?.Contains(agent.Id) == true || keep.Hides(agent, now)) HiddenCount++;
            else (agent.State == AgentState.Idle ? Resting : Active).Add(PanelRow.From(agent, now));
        }
    }

    /// <summary>
    /// Claude also says "waiting" when only a menu is open in the terminal. That can stay open for days without
    /// anyone being asked anything, so after an hour it counts as resting. A real question never does.
    /// </summary>
    private static Agent Settled(Agent agent, DateTime now) =>
        agent.State == AgentState.Waiting && agent.Reason == "dialog open" && agent.Since is DateTime since && (now - since).TotalHours >= 1
            ? agent with { State = AgentState.Idle, Reason = null, Helpers = Lines.None, Peek = null } : agent;

    public int WorkingCount => Active.Count(row => row.Look == AgentState.Working);
    public int WaitingCount => Active.Count(row => row.Look == AgentState.Waiting);

    public Mood Mood =>
        Problem ? Mood.Confused
        : WaitingCount > 0 ? Mood.NeedsYou
        : WorkingCount > 0 ? Mood.Working
        : Active.Count + Resting.Count + HiddenCount == 0 ? Mood.Empty : Mood.Resting;

    public string Headline => Mood switch
    {
        Mood.Confused => "I can't see your agents",
        Mood.NeedsYou => WaitingCount == 1 ? "1 agent needs you" : $"{WaitingCount} agents need you",
        Mood.Working => WorkingCount == 1 ? "1 agent is working" : $"{WorkingCount} agents are working",
        Mood.Resting => "Nobody is working",
        _ => "No agents are running",
    };

    public string Advice => Mood switch
    {
        Mood.Confused => "I couldn't read Claude's list. I'll keep trying.",
        Mood.NeedsYou => WorkingCount switch
        {
            0 => "Click to answer.",
            1 => "Click to answer. 1 more is working.",
            var count => $"Click to answer. {count} more are working.",
        },
        Mood.Working => "Nobody needs you right now.",
        Mood.Resting => "Your agents are open and ready for you.",
        _ => "Start a chat in Claude and it shows up here.",
    };

    /// <summary>What the small bee near the clock says when you point at it. Windows allows 63 letters.</summary>
    public string TrayText => Mood == Mood.NeedsYou ? $"Busy Bees: {Headline}. {WorkingCount} working." : $"Busy Bees: {Headline}.";

    /// <summary>The number on the small bee. There is room for one digit, so more than nine is "9+".</summary>
    public string TrayNumber => WorkingCount switch { 0 => "", <= 9 => $"{WorkingCount}", _ => "9+" };

    public bool Equals(PanelState? other) => other != null && Problem == other.Problem && HiddenCount == other.HiddenCount
        && Active.SequenceEqual(other.Active) && Resting.SequenceEqual(other.Resting);
    public override bool Equals(object? other) => Equals(other as PanelState);
    public override int GetHashCode() => Active.Count;
}
