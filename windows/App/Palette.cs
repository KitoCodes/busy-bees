using System.Windows;
using System.Windows.Media;

namespace BusyBees;

/// <summary>Every colour, under a name that Styles.xaml and the screens use.</summary>
static class Palette
{
    public static readonly Color Ink = Color.FromRgb(59, 41, 31);
    public static readonly Color Red = Color.FromRgb(219, 66, 51);
    public static readonly Color Dusk = Color.FromRgb(107, 115, 173);

    /// <summary>Top and bottom of the bee. All light enough for its dark stripes to show.</summary>
    public static (Color Top, Color Bottom) Colors(this Theme theme) => theme switch
    {
        Theme.Mint => (Color.FromRgb(158, 232, 179), Color.FromRgb(77, 191, 140)),
        Theme.Sky => (Color.FromRgb(153, 217, 255), Color.FromRgb(79, 166, 242)),
        Theme.Lavender => (Color.FromRgb(214, 194, 255), Color.FromRgb(168, 138, 240)),
        Theme.Rose => (Color.FromRgb(255, 199, 217), Color.FromRgb(242, 140, 179)),
        _ => (Color.FromRgb(255, 209, 77), Color.FromRgb(245, 158, 33)),
    };

    public static Brush Body(this Theme theme) => Frozen(new LinearGradientBrush(theme.Colors().Top, theme.Colors().Bottom, 90));

    /// <summary>Colours this part of the screen, and everything inside it.</summary>
    public static void Apply(FrameworkElement root, Theme theme, bool dark, bool highContrast)
    {
        var brushes = highContrast ? HighContrast() : dark ? Dark() : Light();
        brushes["BeeBody"] = theme.Body();
        brushes["BeeTop"] = Solid(theme.Colors().Top);
        // Antennae and sting sit on the panel itself, so they need a lighter colour in dark mode.
        if (!highContrast) brushes["BeeOutline"] = Solid(dark ? Color.FromRgb(204, 158, 107) : Ink);
        root.Resources.MergedDictionaries.Clear();
        root.Resources.MergedDictionaries.Add(brushes);
    }

    private static ResourceDictionary Light() => new()
    {
        ["Back"] = Solid(0xFFFFFF), ["Text"] = Solid(0x262626), ["Quiet"] = Solid(0x666666), ["Alert"] = Solid(0xB52B1F),
        ["Row"] = Solid(0xF0F0F0), ["RowHover"] = Solid(0xE4E4E4), ["Card"] = Solid(0xF6F6F6), ["Line"] = Solid(0xE3E3E3),
        ["Control"] = Solid(0xECECEC), ["ControlLine"] = Solid(0xDADADA), ["Grey"] = Solid(0xD6D6D6), ["PaleGrey"] = Solid(0xE6E6E6),
        ["Accent"] = Solid(0x0067C0), ["OnAccent"] = Solid(0xFFFFFF), ["Faint"] = Solid(0xCFCFCF),
    };

    private static ResourceDictionary Dark() => new()
    {
        ["Back"] = Solid(0x1E1E1E), ["Text"] = Solid(0xE4E4E4), ["Quiet"] = Solid(0xA3A3A3), ["Alert"] = Solid(0xFF8C78),
        ["Row"] = Solid(0x2A2A2A), ["RowHover"] = Solid(0x383838), ["Card"] = Solid(0x282828), ["Line"] = Solid(0x3A3A3A),
        ["Control"] = Solid(0x353535), ["ControlLine"] = Solid(0x454545), ["Grey"] = Solid(0x4A4A4A), ["PaleGrey"] = Solid(0x3A3A3A),
        ["Accent"] = Solid(0x4CC2FF), ["OnAccent"] = Solid(0x101010), ["Faint"] = Solid(0x5A5A5A),
    };

    /// <summary>The colours you picked in Windows for high contrast.</summary>
    private static ResourceDictionary HighContrast()
    {
        Brush back = SystemColors.WindowBrush, text = SystemColors.WindowTextBrush;
        return new ResourceDictionary
        {
            ["Back"] = back, ["Text"] = text, ["Quiet"] = text, ["Alert"] = text, ["Row"] = back, ["RowHover"] = back, ["Card"] = back,
            ["Line"] = text, ["Control"] = back, ["ControlLine"] = text, ["Grey"] = back, ["PaleGrey"] = back,
            ["Accent"] = SystemColors.HighlightBrush, ["OnAccent"] = SystemColors.HighlightTextBrush, ["Faint"] = text, ["BeeOutline"] = text,
        };
    }

    public static Brush Solid(Color color) => Frozen(new SolidColorBrush(color));
    private static Brush Solid(int rgb) => Solid(Color.FromRgb((byte)(rgb >> 16), (byte)(rgb >> 8), (byte)rgb));

    private static Brush Frozen(Brush brush)
    {
        brush.Freeze();
        return brush;
    }
}
