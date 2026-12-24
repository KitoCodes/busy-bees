using System;

namespace BusyBees;

/// <summary>One line of the list, in words.</summary>
sealed record PanelRow(int Id, string Title, string Folder, string Status, AgentState Look, string Place, string OpenHint, Lines Helpers, ChatPeek? Peek)
{
    /// <summary>Not while it works: the count of working agents has to stay true.</summary>
    public bool CanClear => Look != AgentState.Working;

    public static PanelRow From(Agent agent, DateTime now)
    {
        var time = agent.Since is DateTime since ? Words.Elapsed(since, now) : null;
        var isNew = agent.Since != null && time == null; // less than a minute
        var status = agent.State switch
        {
            AgentState.Waiting => time == null ? Need(agent.Reason) : $"{Need(agent.Reason)}, {time}",
            AgentState.Working => time != null ? $"Working for {time}" : isNew ? "Just started" : "Working",
            AgentState.Background => "Left a command running",
            AgentState.Idle => time != null ? $"Resting for {time}" : isNew ? "Just finished" : "Resting",
            _ => "I can't tell",
        };
        var (place, hint) = agent.Home switch
        {
            Home.ClaudeApp => ("Claude app", "Open this chat in the Claude app"),
            Home.Terminal => ("Terminal", "Bring its terminal to the front"),
            _ => ("Other", "Bring the app that runs it to the front"),
        };
        return new PanelRow(agent.Id, agent.Title, agent.Folder, status, agent.State, place, hint, agent.Helpers, agent.Peek);
    }

    private static string Need(string? reason) => reason switch
    {
        "permission prompt" or "sandbox request" => "Needs your OK",
        "input needed" => "Has a question",
        "dialog open" => "Has a menu open",
        _ => "Waiting for you",
    };
}
