using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Text;
using System.Web.Script.Serialization;

namespace BusyBees.Tests;

/// <summary>A made-up .claude folder and made-up processes. No real chats.</summary>
sealed class PretendClaude : IDisposable
{
    public const string Chat = "local_00000000-0000-4000-8000-000000000001";
    public const string Home = @"C:\Users\k";
    public readonly DateTime Now = new(2026, 12, 22, 12, 0, 0, DateTimeKind.Utc);
    public readonly string Root = Path.Combine(Path.GetTempPath(), "busy-bees-" + Guid.NewGuid().ToString("N"));
    public string Sessions => Path.Combine(Root, "sessions");

    public AgentReader NewReader() => new(Root, Home);

    public double Ms(double secondsAgo) => (Now - new DateTime(1970, 1, 1, 0, 0, 0, DateTimeKind.Utc)).TotalMilliseconds - secondsAgo * 1000;

    public void Write(int pid, object fields)
    {
        var all = new Dictionary<string, object?> { ["pid"] = pid, ["sessionId"] = Guid.NewGuid().ToString(), ["cwd"] = @"C:\Users\k\Projects\website", ["name"] = $"Chat {pid}" };
        foreach (var field in fields.GetType().GetProperties()) all[field.Name] = field.GetValue(fields);
        Put($"{pid}.json", ToJson(all));
    }

    public void Put(string file, string text) => File.WriteAllText(Path.Combine(Sessions, file), text);

    public static string ToJson(object value) => new JavaScriptSerializer { MaxJsonLength = int.MaxValue }.Serialize(value);

    /// <param name="commands">Processes started by an agent: number, parent, program and what it was started with.</param>
    public ProcessTable Processes(IEnumerable<int> pids, params (int Pid, int Parent, string Name, string Line)[] commands)
    {
        var entries = pids.ToDictionary(pid => pid, _ => new ProcessTable.Entry(1, "claude"));
        foreach (var command in commands) entries[command.Pid] = new ProcessTable.Entry(command.Parent, command.Name);
        return new ProcessTable(entries, _ => Now, pid => commands.First(command => command.Pid == pid).Line);
    }

    public void Dispose() => Directory.Delete(Root, true);
}
