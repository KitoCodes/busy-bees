using System;
using System.IO;
using System.Text;

namespace BusyBees;

/// <summary>Prints what the app sees, to compare it with Claude's own list. Send the output to a file or another program to read it.</summary>
static class Report
{
    public static int List(bool detailed)
    {
        Console.SetOut(new StreamWriter(Console.OpenStandardOutput(), new UTF8Encoding(false)) { AutoFlush = true });
        var reader = Hive.NewReader();
        reader.Detailed = detailed;
        var panel = new PanelState(reader.Read(LiveProcesses.Look()), DateTime.UtcNow);
        Console.WriteLine(panel.Headline);
        foreach (var rows in new[] { panel.Active, panel.Resting })
        foreach (var row in rows)
        {
            Console.WriteLine(string.Join("\t", row.Id, row.Status, row.Title, row.Folder, row.Place));
            foreach (var helper in row.Helpers) Console.WriteLine($"\t  helper: {helper}");
            if (row.Peek == null) continue;
            Console.WriteLine($"\t  asked: {row.Peek.Asked ?? "-"}");
            foreach (var step in row.Peek.Steps) Console.WriteLine($"\t  step: {step}");
        }
        return 0;
    }

    /// <summary>Which window a click on this agent would bring forward.</summary>
    public static int Window(int pid)
    {
        var window = AgentWindow.Find(pid, LiveProcesses.Look());
        Console.WriteLine($"{window.ToInt64()}\t{AgentWindow.Title(window)}");
        return window == IntPtr.Zero ? 1 : 0;
    }
}
