using System.Windows;
using System.Windows.Media;

namespace BusyBees;

enum Face { Asleep, Happy, Worried }

/// <summary>The drawing of the bee itself, 104 by 80. The same shapes as on the Mac.</summary>
sealed class BeeBody : FrameworkElement
{
    public static readonly DependencyProperty FaceProperty = Property(nameof(Face), typeof(Face), Face.Happy);
    public static readonly DependencyProperty BodyProperty = Property("Body", typeof(Brush), null);
    public static readonly DependencyProperty OutlineProperty = Property("Outline", typeof(Brush), null);

    private static readonly Brush Ink = Palette.Solid(Palette.Ink);
    private static readonly Brush WingFill = Palette.Solid(Color.FromArgb(230, 204, 232, 255));
    private static readonly Pen WingLine = new(Palette.Solid(Color.FromRgb(115, 161, 209)), 1.5);
    private static readonly Pen Feature = new(Ink, 2.4) { StartLineCap = PenLineCap.Round, EndLineCap = PenLineCap.Round };

    public BeeBody()
    {
        Width = 104;
        Height = 80;
        this.Tint(BodyProperty, "BeeBody").Tint(OutlineProperty, "BeeOutline");
    }

    public Face Face { get => (Face)GetValue(FaceProperty); set => SetValue(FaceProperty, value); }

    protected override void OnRender(DrawingContext context)
    {
        var (face, body, outline) = (Face, (Brush)GetValue(BodyProperty), (Brush)GetValue(OutlineProperty));
        Wing(context, 54, face == Face.Asleep ? -38 : -16);
        Wing(context, 66, face == Face.Asleep ? 2 : 24);
        context.DrawGeometry(outline, null, Geometry.Parse("M91.5,44.5 L104.5,51 L91.5,57.5 Z")); // sting

        var shape = new Rect(9, 24, 86, 54);
        context.DrawRoundedRectangle(body, null, shape, 27, 27);
        context.PushClip(new RectangleGeometry(shape, 27, 27));
        context.DrawRectangle(Ink, null, new Rect(54, 24, 10, 54));
        context.DrawRectangle(Ink, null, new Rect(72, 24, 10, 54));
        context.Pop();

        var line = new Pen(outline, 2.4) { StartLineCap = PenLineCap.Round, EndLineCap = PenLineCap.Round };
        context.DrawGeometry(null, line, Geometry.Parse("M21,26.5 Q21,17.5 16,14.5 M29,26.5 Q29,17.5 34,14.5")); // antennae
        context.DrawEllipse(outline, null, new Point(16, 14.5), 2.5, 2.5);
        context.DrawEllipse(outline, null, new Point(34, 14.5), 2.5, 2.5);

        switch (face)
        {
            case Face.Asleep:
                context.DrawGeometry(null, Feature, Geometry.Parse("M18,42.5 Q22,48.5 26,42.5 M38,42.5 Q42,48.5 46,42.5"));
                context.DrawRoundedRectangle(Ink, null, new Rect(29, 54.8, 6, 2.4), 1.2, 1.2);
                break;
            case Face.Happy:
                Eyes(context);
                context.DrawGeometry(null, Feature, Geometry.Parse("M25.5,54 Q32,62 38.5,54"));
                break;
            default:
                Eyes(context);
                context.DrawEllipse(Ink, null, new Point(32, 56), 3, 3);
                break;
        }
    }

    private static void Eyes(DrawingContext context)
    {
        context.DrawRoundedRectangle(Ink, null, new Rect(20, 39, 6, 10), 3, 3);
        context.DrawRoundedRectangle(Ink, null, new Rect(38, 39, 6, 10), 3, 3);
    }

    /// <summary>Turns around its lower end, where it meets the body.</summary>
    private static void Wing(DrawingContext context, double x, double angle)
    {
        context.PushTransform(new RotateTransform(angle, x, 31));
        context.DrawEllipse(WingFill, WingLine, new Point(x, 15), 10.25, 15.25);
        context.Pop();
    }

    private static DependencyProperty Property(string name, System.Type type, object? usual) =>
        DependencyProperty.Register(name, type, typeof(BeeBody), new FrameworkPropertyMetadata(usual, FrameworkPropertyMetadataOptions.AffectsRender));
}
