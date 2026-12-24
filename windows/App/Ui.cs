using System.Windows;
using System.Windows.Automation;
using System.Windows.Controls;
using System.Windows.Media;

namespace BusyBees;

/// <summary>Short ways to make the parts every screen uses.</summary>
static class Ui
{
    /// <summary>Uses a colour from the palette, and keeps following it.</summary>
    public static T Tint<T>(this T element, DependencyProperty property, string brush) where T : FrameworkElement
    {
        element.SetResourceReference(property, brush);
        return element;
    }

    public static T Named<T>(this T element, string name, string? help = null) where T : FrameworkElement
    {
        AutomationProperties.SetName(element, name);
        if (help != null) AutomationProperties.SetHelpText(element, help);
        return element;
    }

    public static T At<T>(this T element, int column, int row = 0) where T : UIElement
    {
        Grid.SetColumn(element, column);
        Grid.SetRow(element, row);
        return element;
    }

    public static T Docked<T>(this T element, Dock side) where T : UIElement
    {
        DockPanel.SetDock(element, side);
        return element;
    }

    public static TextBlock Text(string text, double size = 14, string brush = "Text", bool bold = false) =>
        new TextBlock { Text = text, FontSize = size, FontWeight = bold ? FontWeights.SemiBold : FontWeights.Normal }.Tint(TextBlock.ForegroundProperty, brush);

    /// <summary>One line, with dots at the end when it doesn't fit.</summary>
    public static TextBlock Line(string text, double size = 14, string brush = "Text", bool bold = false)
    {
        var line = Text(text, size, brush, bold);
        line.TextTrimming = TextTrimming.CharacterEllipsis;
        return line;
    }

    public static TextBlock Paragraph(string text, double size = 14, string brush = "Quiet", TextAlignment align = TextAlignment.Left, int mostLines = 0)
    {
        var paragraph = Text(text, size, brush);
        paragraph.TextWrapping = TextWrapping.Wrap;
        paragraph.TextAlignment = align;
        if (mostLines > 0)
        {
            paragraph.LineHeight = System.Math.Round(size * 1.35);
            paragraph.MaxHeight = paragraph.LineHeight * mostLines;
            paragraph.TextTrimming = TextTrimming.CharacterEllipsis;
        }
        return paragraph;
    }

    public static Button Button(string style, object content, System.Action click)
    {
        var button = new Button { Content = content, FontSize = 14, Style = (Style)Application.Current.FindResource(style) };
        button.Click += (_, _) => click();
        return button;
    }

    public static StackPanel Stack(double gap, params UIElement[] children) => Fill(new StackPanel(), gap, children);
    public static StackPanel Across(double gap, params UIElement[] children) => Fill(new StackPanel { Orientation = Orientation.Horizontal }, gap, children);

    private static StackPanel Fill(StackPanel stack, double gap, UIElement[] children)
    {
        var isFirst = true;
        foreach (var child in children)
        {
            if (!isFirst && child is FrameworkElement element)
            {
                var margin = element.Margin;
                if (stack.Orientation == Orientation.Vertical) margin.Top += gap; else margin.Left += gap;
                element.Margin = margin;
            }
            isFirst = false;
            stack.Children.Add(child);
        }
        return stack;
    }

    /// <summary>A soft box around things that belong together.</summary>
    public static Border Card(UIElement content, Thickness padding) =>
        new Border { Child = content, Padding = padding, CornerRadius = new CornerRadius(11) }.Tint(Border.BackgroundProperty, "Card");

    /// <summary>The font every window starts with.</summary>
    public static readonly FontFamily Font = new("Segoe UI");
}
