using System;
using System.Collections.Generic;
using System.Linq;

namespace BusyBees;

/// <summary>In the order of the list: who needs you comes first, then who is busy. Resting ones go last.</summary>
enum AgentState { Waiting, Working, Unknown, Background, Idle }

enum Home { ClaudeApp, Terminal, Other }

/// <summary>One running Claude: a chat in the Claude app, a <c>claude</c> in a terminal, or a scripted one.</summary>
/// <param name="Id">The process number.</param>
/// <param name="Since">When the current state began, or when the current turn began for a working agent.</param>
sealed record Agent(int Id, string Title, string Folder, AgentState State, DateTime? Since, Home Home)
{
    /// <summary>Claude's own words for what it is waiting for.</summary>
    public string? Reason { get; init; }
    /// <summary>The Claude app's id for this chat, already checked.</summary>
    public string? Chat { get; init; }
    public Lines Helpers { get; init; } = Lines.None;
    /// <summary>Only filled in detailed mode.</summary>
    public ChatPeek? Peek { get; init; }

    /// <summary>The Claude app's own link to this chat.</summary>
    public string? ChatLink => Chat == null ? null : "claude://claude.ai/epitaxy/" + Chat;

    /// <summary>Whoever has waited or worked longest comes first. Of the resting ones, the newest.</summary>
    public static List<Agent> Sorted(IEnumerable<Agent> agents) => agents
        .OrderBy(agent => agent.State)
        .ThenBy(agent => (agent.State == AgentState.Idle ? -1 : 1) * (agent.Since ?? DateTime.MinValue).Ticks)
        .ThenBy(agent => agent.Id)
        .ToList();
}
