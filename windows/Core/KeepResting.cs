using System;

namespace BusyBees;

/// <summary>How long a chat stays in the list after its agent finished, in hours.</summary>
enum KeepResting { Always = 0, Hour = 1, FourHours = 4, Day = 24 }

static class KeepRestingRules
{
    public static readonly KeepResting[] All = { KeepResting.Hour, KeepResting.FourHours, KeepResting.Day, KeepResting.Always };

    public static string Name(this KeepResting keep) => keep switch
    {
        KeepResting.Hour => "1 hour",
        KeepResting.FourHours => "4 hours",
        KeepResting.Day => "1 day",
        _ => "Never",
    };

    public static bool Hides(this KeepResting keep, Agent agent, DateTime now) =>
        keep != KeepResting.Always && agent.State == AgentState.Idle && agent.Since is DateTime since && (now - since).TotalHours >= (int)keep;
}
