using System;
using System.IO;

namespace BusyBees.Tests;

/// <summary>Runs every test and says how many failed. No test framework needed.</summary>
static class Program
{
    private static int failures;

    public static void Check(string name, bool passed)
    {
        Console.WriteLine(passed ? $"ok    {name}" : $"FAIL  {name}");
        if (!passed) failures++;
    }

    private static int Main()
    {
        using (var folder = new PretendClaude())
        {
            ReaderTests.Run(folder);
            DetailTests.Run(folder);
        }
        WordTests.Run();
        WindowsTests.Run();
        Console.WriteLine(failures == 0 ? "All good." : $"{failures} failed.");
        return failures == 0 ? 0 : 1;
    }
}
