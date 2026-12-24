using System;
using System.Diagnostics;
using System.Linq;
using System.Windows;

namespace BusyBees;

static class Program
{
    [STAThread]
    private static int Main(string[] words)
    {
        // For developers. See CONTRIBUTING.md.
        if (words.FirstOrDefault() == "--list") return Report.List(words.Contains("detailed"));
        if (words.FirstOrDefault() == "--window" && words.Length == 2) return Report.Window(int.Parse(words[1]));
        if (words.FirstOrDefault() == "--pictures" && words.Length == 2) return Pictures.Draw(words[1]);

        using var copy = OneCopy.Claim();
        if (copy != null) return new BeesApp(copy).Run();
        if (OneCopy.ShowTheOther() is string other) Explain(other);
        return 0;
    }

    /// <summary>Opening a newer copy while an older one runs would otherwise show the old one without a word.</summary>
    private static void Explain(string other)
    {
        var answer = MessageBox.Show(
            "You have two copies, and only one can be open. To use this one, quit the other one first: click the bee near the clock, then Quit. "
            + "After that you can delete the other one. Your settings stay.\n\nDo you want to see where the other one is?",
            "Another Busy Bees is already open", MessageBoxButton.YesNo, MessageBoxImage.Information);
        if (answer == MessageBoxResult.Yes) using (Process.Start("explorer.exe", $"/select,\"{other}\"")) { }
    }
}
