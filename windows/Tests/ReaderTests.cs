using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using static BusyBees.Tests.Program;

namespace BusyBees.Tests;

/// <summary>From files and processes to agents.</summary>
static class ReaderTests
{
    public static void Run(PretendClaude claude)
    {
        var reader = claude.NewReader();
        Agent? One(int pid) => reader.Read(claude.Processes(new[] { pid })).FirstOrDefault();

        // Missing files
        Check("no Claude folder means nobody is running", One(1) == null);
        Directory.CreateDirectory(claude.Sessions);
        Check("empty folder means nobody is running", One(1) == null);

        // States and order
        claude.Write(10, new { status = "idle", statusUpdatedAt = claude.Ms(9000) });
        claude.Write(11, new { status = "busy", statusUpdatedAt = claude.Ms(60), entrypoint = "cli" });
        claude.Write(12, new { status = "waiting", waitingFor = "permission prompt", statusUpdatedAt = claude.Ms(30), hostSessionId = PretendClaude.Chat });
        claude.Write(13, new { status = "idle", statusUpdatedAt = claude.Ms(100) });
        claude.Write(14, new { status = "busy", statusUpdatedAt = claude.Ms(600) });
        claude.Write(15, new { status = "shell", statusUpdatedAt = claude.Ms(5) });
        claude.Write(16, new { status = "something new" });
        claude.Write(17, new { status = "idle", statusUpdatedAt = claude.Ms(1) });
        claude.Write(18, new { status = "busy" });
        claude.Write(19, new { status = "idle", statusUpdatedAt = claude.Ms(50) });
        var everyone = claude.Processes(new[] { 10, 11, 12, 13, 14, 15, 16, 17, 19 },
            (100, 17, "bash", @"bash.exe -c ""source /c/Users/k/.claude/shell-snapshots/snapshot-bash-1.sh && eval 'npm start'"""), (101, 19, "bash", "bash.exe hook.sh"));
        var agents = reader.Read(everyone);
        Agent Get(int id) => agents.First(agent => agent.Id == id);
        Check("waiting, working, unknown, command, resting", agents.Select(agent => agent.Id).SequenceEqual(new[] { 12, 14, 11, 16, 15, 17, 19, 13, 10 }));
        Check("a dead agent is not listed", agents.All(agent => agent.Id != 18));
        Check("a new status word is unknown, not a guess", Get(16).State == AgentState.Unknown);
        Check("idle with a running command", Get(17).State == AgentState.Background);
        Check("a hook's shell is not a running command", Get(19).State == AgentState.Idle);
        Check("chat link", Get(12).ChatLink == "claude://claude.ai/epitaxy/" + PretendClaude.Chat && Get(12).Home == Home.ClaudeApp);
        Check("terminal has no link", Get(11).Home == Home.Terminal && Get(11).ChatLink == null);
        var powerShell = claude.Processes(new[] { 17 }, (100, 17, "cmd", "cmd.exe /d /s /c chcp"), (101, 100, "pwsh", @"pwsh.exe -Command ""$env:CLAUDE_CODE_SHELL_LAUNCHER_SCRIPT"""));
        Check("a PowerShell command, one process further away", powerShell.AgentsWithRunningCommand(new() { 17 }).SetEquals(new[] { 17 }));
        Check("same answer when nothing changed", reader.Read(everyone).SequenceEqual(agents));
        claude.Write(13, new { status = "busy", statusUpdatedAt = claude.Ms(0) });
        Check("notices a changed file", reader.Read(everyone).First(agent => agent.Id == 13).State == AgentState.Working);

        // The exact file real Claude Code wrote on Windows, with its number and the process's own start time
        claude.Put("5488.json", @"{""pid"":5488,""sessionId"":""7dba501a-0000-4000-8000-000000000000"",""cwd"":""C:\\Users\\RUNNER~1\\AppData\\Local\\Temp\\probe-folder"",""startedAt"":1798072332910,""procStart"":""134425459321775976"",""kind"":""interactive"",""entrypoint"":""sdk-cli"",""pidDomain"":""win32:runnervm8z2it"",""name"":""probe-folder-8a"",""nameSource"":""derived"",""status"":""busy"",""updatedAt"":1798072332871,""statusUpdatedAt"":1798072332871}");
        ProcessTable Started(long fileTime) => new(new() { [5488] = new(1, "claude") }, _ => DateTime.FromFileTimeUtc(fileTime), _ => null);
        var real = reader.Read(Started(134425459321775970)).FirstOrDefault();
        Check("a real file from Windows", real is { State: AgentState.Working, Title: "Untitled chat", Folder: "probe-folder", Home: Home.Other });
        Check("the same process, a second off", reader.Read(Started(134425459321775976 + 10_000_000)).Count == 1);
        Check("someone else's process with the same number", reader.Read(Started(134425459321775976 + 30_000_000)).Count == 0
              && reader.Read(Started(134425459321775976 - 30_000_000)).Count == 0);

        // Reused process numbers
        foreach (var odd in new object?[] { "Tue Dec 22 07:04:25 2026", "", "-5", "0", "99999999999999999999", "9223372036854775807", 5, null })
        {
            claude.Write(30, new { status = "busy", procStart = odd });
            Check($"a start we can't read is believed: {odd ?? "nothing"}", One(30) != null);
        }
        claude.Write(30, new { status = "busy", procStart = "134425459321775976" });
        Check("a process that hides its start is believed", reader.Read(new ProcessTable(new() { [30] = new(1, "claude") }, _ => null, _ => null)).Count == 1);

        // Claude inside Linux on Windows has its own numbers
        claude.Write(31, new { status = "busy", pidDomain = "linux:my-pc" });
        Check("WSL sessions are left out", One(31) == null);
        claude.Write(31, new { status = "busy", pidDomain = "win32:my-pc" });
        Check("Windows sessions are not", One(31) != null);

        // Broken files
        claude.Put("20.json", "{\"pid\": 20, \"sess");
        claude.Put("21.json", "");
        claude.Put("22.json", "[1,2]");
        claude.Put("notes.json", "hello");
        claude.Put("20.abc.key", "secret");
        claude.Write(23, new { pid = 99, status = "busy" });
        agents = reader.Read(claude.Processes(new[] { 11, 20, 21, 22, 23 }));
        Check("broken files don't hide good ones", Get(11).State == AgentState.Working && agents.Count == 5);
        Check("broken files show as unknown", new[] { 20, 21, 22, 23 }.All(id => Get(id).State == AgentState.Unknown));
        Check("broken files of dead agents are ignored", reader.Read(claude.Processes(new[] { 11 })).Single().Id == 11);
        using (new FileStream(Path.Combine(claude.Sessions, "20.abc.key"), FileMode.Open, FileAccess.Read, FileShare.None))
            Check("the secret .key files are never opened", reader.Read(claude.Processes(new[] { 11, 20 })).Count == 2);
        using (new FileStream(Path.Combine(claude.Sessions, "11.json"), FileMode.Open, FileAccess.ReadWrite, FileShare.ReadWrite))
            Check("a file Claude has open can still be read", claude.NewReader().Read(claude.Processes(new[] { 11 })).Single().State == AgentState.Working);
        using (new FileStream(Path.Combine(claude.Sessions, "11.json"), FileMode.Open, FileAccess.ReadWrite, FileShare.None))
            Check("a locked file shows as unknown", claude.NewReader().Read(claude.Processes(new[] { 11 })).Single().State == AgentState.Unknown);

        // Crowds, odd names and odd values
        for (var pid = 200; pid < 300; pid++) claude.Put($"{pid}.json", "{oops");
        var clock = System.Diagnostics.Stopwatch.StartNew();
        Check("many broken files don't freeze the app", reader.Read(claude.Processes(Enumerable.Range(200, 100))).Count == 100 && clock.ElapsedMilliseconds < 2000);
        for (var pid = 1000; pid < 3000; pid++) claude.Write(pid, new { status = pid % 2 == 0 ? "busy" : "idle", statusUpdatedAt = claude.Ms(pid) });
        clock.Restart();
        var crowd = reader.Read(claude.Processes(Enumerable.Range(1000, 2000)));
        Console.WriteLine($"      2000 agents took {clock.ElapsedMilliseconds} ms");
        Check("two thousand agents", crowd.Count == 2000 && crowd[0].Id == 2998 && crowd[1999].Id == 2999 && clock.ElapsedMilliseconds < 10_000);
        claude.Write(24, new { status = "busy" });
        foreach (var copy in new[] { "+24", "024", " 24" }) File.Copy(Path.Combine(claude.Sessions, "24.json"), Path.Combine(claude.Sessions, copy + ".json"));
        Check("one row for each agent", reader.Read(claude.Processes(new[] { 24 })).Count == 1);
        foreach (var time in new[] { "-1e300", "1e300", "0", "\"soon\"", "null" })
        {
            claude.Put("25.json", $"{{\"pid\":25,\"sessionId\":\"a\",\"status\":\"busy\",\"statusUpdatedAt\":{time}}}");
            Check($"a time of {time} is left out", new PanelState(new[] { One(25)! }, claude.Now).Active.Single().Status == "Working");
        }
        claude.Write(26, new { status = "busy", name = 5, cwd = new[] { 1 }, waitingFor = new { } });
        Check("one changed part doesn't hide the rest", One(26)?.State == AgentState.Working);
        claude.Write(27, new { status = "busy", name = " two\nlines  " + new string('a', 5000) });
        var tidy = One(27)?.Title ?? "";
        Check("titles are one short line", tidy.StartsWith("two lines a", StringComparison.Ordinal) && tidy.Length <= 200);
        Check("a cut never splits an emoji", !char.IsHighSurrogate(Words.Cut("a" + string.Concat(Enumerable.Repeat("\U0001F41D", 5)), 4).Last()));

        // Links are only built from ids that look right
        foreach (var odd in new[] { "local_../../evil?x=1", PretendClaude.Chat + "\n", PretendClaude.Chat + "x", " " + PretendClaude.Chat, "local_" })
        {
            claude.Write(32, new { status = "idle", hostSessionId = odd });
            Check($"odd chat id makes no link: {odd.Trim()}", One(32) is { ChatLink: null, Home: Home.Other });
        }

        // A folder that can't be opened is a problem, not "nobody"
        var notAFolder = Path.Combine(claude.Root, "other");
        Directory.CreateDirectory(notAFolder);
        File.WriteAllText(Path.Combine(notAFolder, "sessions"), "x");
        var refused = false;
        try { new AgentReader(notAFolder, PretendClaude.Home).Read(claude.Processes(new[] { 40 })); } catch (IOException) { refused = true; }
        Check("unreadable folder is reported", refused);
    }
}
