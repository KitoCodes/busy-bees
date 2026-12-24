using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Text;
using static BusyBees.Tests.Program;

namespace BusyBees.Tests;

/// <summary>Helpers, working time, and what detailed mode reads.</summary>
static class DetailTests
{
    private static string Line(string type, object content, string extra = "") =>
        $"{{\"type\":\"{type}\",{extra}\"message\":{{\"content\":{PretendClaude.ToJson(content)}}}}}";
    private static string Tool(string name, object input, string extra = "") => Line("assistant", new[] { new { type = "tool_use", name, input } }, extra);
    private static string Said(string text) => Line("assistant", new[] { new { type = "text", text } });
    private static ChatPeek Peek(params string[] lines) => ChatPeek.Empty.Add(lines);
    private static ChatPeek Expect(string? asked, params string[] steps) => new(asked, new Lines(steps));

    public static void Run(PretendClaude claude)
    {
        var reader = claude.NewReader();
        Agent? Read() => reader.Read(claude.Processes(new[] { 40 })).FirstOrDefault();
        var session = Guid.NewGuid().ToString();
        void Write(string status, double ago) => claude.Write(40, new { sessionId = session, status, statusUpdatedAt = claude.Ms(ago) });

        // How long, and helpers
        var helpers = Path.Combine(claude.Root, "projects", "some-project", session, "subagents");
        void Helper(string name, string json, double age)
        {
            var file = Path.Combine(helpers, $"agent-{name}.meta.json");
            File.WriteAllText(file, json);
            File.SetCreationTimeUtc(file, claude.Now.AddSeconds(-age));
        }
        Write("busy", 300);
        Check("no helper folder", Read()!.Helpers.Count == 0);
        Directory.CreateDirectory(helpers);
        Helper("a", "{\"description\":\"Read the code\"}", 200);
        Helper("b", "{\"description\":\"Done already\",\"finished\":true}", 250);
        Helper("c", "{\"description\":\"Stopped yesterday\"}", 80_000);
        Helper("d", "{\"agentType\":\"Explore\"}", 100);
        Helper("e", "{broken", 90);
        Check("only this turn's running helpers", Read()!.Helpers.Equals(new Lines(new[] { "Read the code", "Explore" })));
        Write("waiting", 50);
        Check("waiting time starts at the question", Read()!.Since == claude.Now.AddSeconds(-50));
        Write("busy", 20);
        Check("answering a question keeps the working time", Read()!.Since == claude.Now.AddSeconds(-300) && Read()!.Helpers.Count == 2);
        Write("idle", 10);
        Check("resting agents show no helpers", Read()!.Helpers.Count == 0);
        Write("busy", 5);
        Check("a new turn starts from zero", Read()!.Since == claude.Now.AddSeconds(-5) && Read()!.Helpers.Count == 0);

        // Your words and the steps since
        var talk = new[]
        {
            Line("user", "Old question"), Said("Old answer"),
            Line("user", "<system-reminder>\nnote\n</system-reminder>\n\nFix the **menu**\nplease"),
            Line("user", "Hidden note", "\"isMeta\":true,"), Line("user", new[] { new { type = "tool_result", content = "out" } }),
            Line("assistant", new[] { new { type = "thinking", thinking = "hm" } }), Said("\n## I'll look `first`\nMore"),
            Tool("Read", new { file_path = @"C:\a\b\Menu.cs" }), Tool("Grep", new { }, "\"isSidechain\":true,"),
            Tool("Bash", new { command = "curl -H token:abc" }), "{\"type\": \"assis",
        };
        Check("your words and the steps since", Peek(talk) == Expect("Fix the menu", "I'll look first", "Reading Menu.cs", "Running a command"));
        Check("only the newest steps", Peek(talk.Append(Tool("mcp__x__send_mail", new { })).ToArray()).Steps.Equals(new Lines(new[] { "Reading Menu.cs", "Running a command", "Using send mail" })));
        Check("PowerShell commands are not shown either", Peek(Tool("PowerShell", new { command = "$token" })) == Expect(null, "Running a command"));
        Check("shows the question it asks", Peek(Tool("AskUserQuestion", new { questions = new[] { new { question = "Which one?" } } })) == Expect(null, "Asks: Which one?"));
        Check("long text is cut", Peek(Line("user", new string('a', 500))).Asked?.Length == 160);
        Check("messages from apps are not yours", Peek(Line("user", "<task-notification>x</task-notification>")).Asked == null);
        var clock = System.Diagnostics.Stopwatch.StartNew();
        Peek(Line("user", string.Concat(Enumerable.Repeat("<system-reminder> a ", 3000))));
        Check("odd notes don't freeze the app", clock.ElapsedMilliseconds < 1000);

        var chatFile = Path.Combine(claude.Root, "projects", "some-project", session + ".jsonl");
        File.WriteAllText(chatFile, string.Join("\n", talk));
        Check("off unless you turn it on", Read()!.Peek == null);
        reader.Detailed = true;
        Check("detailed mode looks inside a busy chat", Read()!.Peek?.Asked == "Fix the menu");
        var peeks = new ChatPeekReader { TailSize = 200, Furthest = 200 };
        Check("reads only the end of a big chat", peeks.Read(chatFile) == Expect(null, "Running a command"));
        Check("looks further back for your question", new ChatPeekReader { TailSize = 200 }.Read(chatFile)?.Asked == "Fix the menu");

        // A chat that grows while it is watched, and stays open in Claude
        var growing = Path.Combine(claude.Root, "growing.jsonl");
        peeks = new ChatPeekReader();
        using (var file = new FileStream(growing, FileMode.Create, FileAccess.Write, FileShare.ReadWrite))
        {
            void Add(string text)
            {
                var bytes = Encoding.UTF8.GetBytes(text);
                file.Write(bytes, 0, bytes.Length);
                file.Flush();
            }
            Add(Line("user", "Build it") + "\n" + Said("One") + "\n");
            Check("before it grows", peeks.Read(growing) == Expect("Build it", "One"));
            var two = Said("Two") + "\n";
            Add(two.Substring(0, 20));
            Check("half a line waits", peeks.Read(growing) == Expect("Build it", "One"));
            Add(two.Substring(20));
            Check("then counts once", peeks.Read(growing) == Expect("Build it", "One", "Two") && peeks.Read(growing) == Expect("Build it", "One", "Two"));
            Add(Line("user", new[] { new { type = "tool_result", content = new string('x', 700_000) } }) + "\n");
            Check("a huge picture doesn't wipe the row", peeks.Read(growing) == Expect("Build it", "One", "Two"));
            for (var number = 0; number < 3000; number++) Add(Said($"Part {number} " + new string('y', 200)) + "\n");
            var longTurn = peeks.Read(growing);
            Check("a long turn keeps your question", longTurn?.Asked == "Build it" && longTurn.Steps.Last().StartsWith("Part 2999", StringComparison.Ordinal));
        }
        File.WriteAllText(growing, Line("user", "New") + "\n");
        Check("a replaced file starts over", peeks.Read(growing) == Expect("New"));
        File.WriteAllText(growing, "");
        Check("an empty chat shows nothing", new ChatPeekReader().Read(growing) == ChatPeek.Empty);
        Check("a missing chat shows nothing", peeks.Read(Path.Combine(claude.Root, "none.jsonl")) == null);
        Write("idle", 1);
        Check("resting chats are never opened", Read()!.Peek == null);
    }
}
