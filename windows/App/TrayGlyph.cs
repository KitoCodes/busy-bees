using System;
using System.Globalization;
using System.IO;
using System.Windows;
using System.Windows.Media;
using System.Windows.Media.Imaging;

namespace BusyBees;

/// <summary>
/// The small bee near the clock, drawn on 16 by 16. The shape tells the state as well as the colour: one folded wing
/// when nobody works, wings up when someone does, an exclamation mark when you are needed.
/// </summary>
static class TrayGlyph
{
    private static readonly Brush Red = Palette.Solid(Palette.Red);
    private static readonly Typeface Digits = new(Ui.Font, FontStyles.Normal, FontWeights.Bold, FontStretches.Normal);

    /// <param name="number">What to write above the bee, or nothing.</param>
    public static void Draw(DrawingContext context, Mood mood, string number, Theme theme, bool onDark)
    {
        // A yellow bee needs an edge on a light taskbar. On a dark one it stands out by itself.
        var ink = Palette.Solid(Palette.Ink);
        var contrast = onDark ? Brushes.White : ink;
        var wing = Palette.Solid(onDark ? Color.FromRgb(205, 230, 250) : Color.FromRgb(70, 120, 175));

        switch (mood)
        {
            case Mood.NeedsYou:
                var left = number == "" ? 4.0 : 0.0;
                context.DrawEllipse(Red, null, new Point(left + 4, 3.75), 4, 3.75);
                context.DrawRectangle(Brushes.White, null, new Rect(left + 3, 1, 2, 3));
                context.DrawRectangle(Brushes.White, null, new Rect(left + 3, 5, 2, 1.5));
                break;
            case Mood.Confused:
                Write(context, "?", contrast, 4, 9);
                break;
            case Mood.Working:
                Wing(context, wing, 3.6, 4.4, number == "" ? -14 : -22);
                if (number == "") Wing(context, wing, 9, 4.4, 24);
                break;
            default:
                Wing(context, wing, 9, 6.2, 74);
                break;
        }
        if (number != "" && mood is (Mood.Working or Mood.NeedsYou)) Write(context, number, contrast, 8, 8);

        var body = new Rect(0, 8, 14, 8);
        context.DrawGeometry(contrast, null, Geometry.Parse("M13.6,10.2 L16,12 L13.6,13.8 Z"));
        context.DrawRoundedRectangle(theme.Body(), null, body, 4, 4);
        context.PushClip(new RectangleGeometry(body, 4, 4));
        context.DrawRectangle(ink, null, new Rect(6, 8, 2, 8));
        context.DrawRectangle(ink, null, new Rect(10, 8, 2, 8));
        context.Pop();
        if (mood is Mood.Empty or Mood.Resting) context.DrawRectangle(ink, null, new Rect(2, 12, 3, 1));
        else context.DrawRectangle(ink, null, new Rect(3, 10, 1.5, 3));
        if (!onDark) context.DrawRoundedRectangle(null, new Pen(ink, 0.8), new Rect(0.4, 8.4, 13.2, 7.2), 3.6, 3.6);
    }

    private static void Wing(DrawingContext context, Brush color, double x, double y, double angle)
    {
        context.PushTransform(new RotateTransform(angle, x, y));
        context.DrawEllipse(color, null, new Point(x, y), 2.1, 4);
        context.Pop();
    }

    /// <summary>Digits seven units high that touch the top, made narrower when they don't fit.</summary>
    private static void Write(DrawingContext context, string text, Brush color, double left, double width)
    {
        var letters = new FormattedText(text, CultureInfo.InvariantCulture, FlowDirection.LeftToRight, Digits, 10, color, 1);
        var shape = letters.BuildGeometry(new Point(0, 0));
        var bounds = shape.Bounds;
        var high = 7 / bounds.Height;
        var wide = Math.Min(high, width / bounds.Width);
        context.PushTransform(new MatrixTransform(wide, 0, 0, high, left + (width - bounds.Width * wide) / 2 - bounds.X * wide, -bounds.Y * high));
        context.DrawGeometry(color, null, shape);
        context.Pop();
    }

    /// <summary>The bee as a PNG with this many pixels on each side.</summary>
    public static MemoryStream Png(Mood mood, string number, Theme theme, bool onDark, int size)
    {
        var drawing = new DrawingVisual();
        using (var context = drawing.RenderOpen())
        {
            context.PushTransform(new ScaleTransform(size / 16.0, size / 16.0));
            Draw(context, mood, number, theme, onDark);
        }
        var picture = new RenderTargetBitmap(size, size, 96, 96, PixelFormats.Pbgra32);
        picture.Render(drawing);
        var png = new PngBitmapEncoder();
        png.Frames.Add(BitmapFrame.Create(picture));
        var stream = new MemoryStream();
        png.Save(stream);
        stream.Position = 0;
        return stream;
    }
}

/// <summary>The same small bee inside a window, on a dark taskbar.</summary>
sealed class TrayPicture : FrameworkElement
{
    private readonly Mood mood;
    private readonly string number;

    public TrayPicture(Mood mood, string number, double size)
    {
        (this.mood, this.number) = (mood, number);
        Width = Height = size;
    }

    protected override void OnRender(DrawingContext context)
    {
        context.PushTransform(new ScaleTransform(Width / 16, Height / 16));
        TrayGlyph.Draw(context, mood, number, Theme.Honey, true);
        context.Pop();
    }
}
