using System;
using System.Collections.Generic;
using System.Linq;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Media;

namespace BusyBees;

/// <summary>One agent in the list: a big button that opens it, and a small one that clears the row.</summary>
sealed class AgentRow : Grid
{
    private readonly Button open;
    private readonly Button clear;
    private PanelRow? row;

    public AgentRow(Action openIt, Action clearIt)
    {
        open = Ui.Button("Plain", "", openIt);
        open.Padding = new Thickness(10, 8, 10, 8);
        clear = Ui.Button("Plain", Symbols.Make(Symbols.Close, 10, 1.8, "Quiet"), clearIt);
        clear.Width = clear.Height = 24;
        clear.Margin = new Thickness(5);
        clear.HorizontalAlignment = HorizontalAlignment.Right;
        clear.VerticalAlignment = VerticalAlignment.Top;
        clear.ToolTip = "Clear this row. It comes back when something new happens in the chat.";
        Children.Add(open);
        Children.Add(clear);
        MouseEnter += (_, _) => Highlight();
        MouseLeave += (_, _) => Highlight();
        IsKeyboardFocusWithinChanged += (_, _) => Highlight();
    }

    public void Show(PanelRow next)
    {
        if (next == row) return;
        row = next;
        open.Content = Content(next);
        open.ToolTip = $"{next.Title}\n{next.OpenHint}";
        open.Named(Spoken(next), next.OpenHint);
        clear.Named($"Clear {next.Title}");
        clear.Visibility = next.CanClear ? Visibility.Visible : Visibility.Collapsed;
        Highlight();
    }

    private void Highlight()
    {
        if (IsMouseOver) open.Tint(BackgroundProperty, "RowHover");
        else if (row?.Look == AgentState.Idle) open.Background = Brushes.Transparent;
        else open.Tint(BackgroundProperty, "Row");
        // Always there for the keyboard and screen readers, but only drawn when it is likely wanted.
        clear.Opacity = IsMouseOver || IsKeyboardFocusWithin || row?.Look == AgentState.Waiting ? 1 : 0;
    }

    private static string Spoken(PanelRow row)
    {
        var parts = new List<string> { row.Title, row.Status, $"Folder: {row.Folder}", row.Place };
        parts.AddRange(row.Helpers.Select(helper => $"Helper: {helper}"));
        if (row.Peek?.Asked is string asked) parts.Add($"You asked: {asked}");
        if (row.Peek != null) parts.AddRange(row.Peek.Steps);
        return string.Join(". ", parts);
    }

    private static UIElement Content(PanelRow row)
    {
        var title = Ui.Line(row.Title, 14, bold: true);
        if (row.CanClear) title.Margin = new Thickness(0, 0, 20, 0); // room for the close button

        var status = new DockPanel();
        status.Children.Add(Ui.Text(row.Status, 13, row.Look == AgentState.Waiting ? "Alert" : "Quiet").Docked(Dock.Left));
        var place = Ui.Text($" · {row.Place}", 12, "Quiet").Docked(Dock.Right);
        var folder = Ui.Line(row.Folder, 12, "Quiet");
        folder.HorizontalAlignment = HorizontalAlignment.Right;
        folder.Margin = new Thickness(8, 0, 0, 0);
        place.VerticalAlignment = folder.VerticalAlignment = VerticalAlignment.Bottom;
        status.Children.Add(place);
        status.Children.Add(folder);

        var text = Ui.Stack(2, title, status);
        foreach (var helper in row.Helpers) text.Children.Add(Marked(Symbols.Helper, helper, 13, "Quiet", 1, 2));
        if (row.Peek != null && row.Peek != ChatPeek.Empty) text.Children.Add(Details(row.Peek));

        var content = new Grid();
        content.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(38) });
        content.ColumnDefinitions.Add(new ColumnDefinition());
        content.Children.Add(Marker(row.Look));
        content.Children.Add(text.At(1));
        return content;
    }

    /// <summary>What you asked, then the newest steps with the current one last and darkest.</summary>
    private static UIElement Details(ChatPeek peek)
    {
        var details = new StackPanel { Margin = new Thickness(0, 5, 0, 0) };
        if (peek.Asked != null)
        {
            var asked = Ui.Paragraph($"“{peek.Asked}”", 12, mostLines: 2);
            asked.FontStyle = FontStyles.Italic;
            details.Children.Add(asked);
        }
        for (var index = 0; index < peek.Steps.Count; index++)
        {
            var isNewest = index == peek.Steps.Count - 1;
            details.Children.Add(Marked(isNewest ? Symbols.Now : Symbols.Done, peek.Steps[index], 12, isNewest ? "Text" : "Quiet", isNewest ? 2 : 1, 3));
        }
        return details;
    }

    private static UIElement Marked(string symbol, string text, double size, string brush, int mostLines, double gap)
    {
        var line = new Grid { Margin = new Thickness(0, gap, 0, 0) };
        line.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(18) });
        line.ColumnDefinitions.Add(new ColumnDefinition());
        var mark = Symbols.Make(symbol, 11, 1.4, brush);
        mark.VerticalAlignment = VerticalAlignment.Top;
        mark.HorizontalAlignment = HorizontalAlignment.Left;
        mark.Margin = new Thickness(0, size * 0.27, 0, 0);
        line.Children.Add(mark);
        line.Children.Add((mostLines == 1 ? Ui.Line(text, size, brush) : Ui.Paragraph(text, size, brush, mostLines: mostLines)).At(1));
        return line;
    }

    /// <summary>The shape tells the state as well as the colour.</summary>
    private static UIElement Marker(AgentState look)
    {
        var circle = new Border
        {
            Width = 28, Height = 28, CornerRadius = new CornerRadius(14), Margin = new Thickness(0, 2, 0, 0),
            HorizontalAlignment = HorizontalAlignment.Left, VerticalAlignment = VerticalAlignment.Top,
            Child = look switch
            {
                AgentState.Waiting => Symbols.Make(Symbols.Exclamation, 13, 2.4, Brushes.White),
                AgentState.Working => new WorkingDots(),
                AgentState.Background => Symbols.Make(Symbols.Prompt, 15, 1.4, "Text"),
                AgentState.Idle => Symbols.Make(Symbols.Moon, 14, 1.3, "Quiet"),
                _ => Symbols.Make(Symbols.Question, 13, 2, "Text"),
            },
        };
        if (look == AgentState.Waiting) circle.Background = Palette.Solid(Palette.Red);
        else circle.Tint(Border.BackgroundProperty, look switch { AgentState.Working => "BeeTop", AgentState.Idle => "PaleGrey", _ => "Grey" });
        return circle;
    }
}
