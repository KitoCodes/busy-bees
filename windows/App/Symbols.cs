using System;
using System.Globalization;
using System.Linq;
using System.Text;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Media;
using System.Windows.Shapes;

namespace BusyBees;

/// <summary>The small pictures, drawn as lines on a square of 12 by 12.</summary>
static class Symbols
{
    public const string Exclamation = "M6,1.8 L6,6.8 M6,10 L6,10.1";
    public const string Question = "M3.7,3.9 C3.7,0.9 8.3,0.9 8.3,3.8 C8.3,5.7 6,5.6 6,7.2 M6,10.1 L6,10.2";
    public const string Prompt = "M1.8,1.6 H10.2 Q11.2,1.6 11.2,2.6 V9.4 Q11.2,10.4 10.2,10.4 H1.8 Q0.8,10.4 0.8,9.4 V2.6 Q0.8,1.6 1.8,1.6 Z M3.2,4 L5.1,5.7 L3.2,7.4 M6.4,7.8 H8.8";
    public const string Moon = "M9.6,8.7 A4.6,4.6 0 1 1 4.6,2 A3.9,3.9 0 0 0 9.6,8.7 Z M7.6,1 H10.6 L7.6,4.4 H10.6";
    public const string Sleep = "M0.6,7 H4.2 L0.6,11 H4.2 M5,3.9 H8 L5,7.3 H8 M8.6,1 H11.2 L8.6,3.9 H11.2";
    public const string Helper = "M2,1.5 V4.5 Q2,7 4.5,7 H10 M7.4,4.4 L10,7 L7.4,9.6";
    public const string Done = "M2,6.6 L4.7,9.4 L10,3";
    public const string Now = "M1.5,6 H10.3 M6.8,2.5 L10.3,6 L6.8,9.5";
    public const string Close = "M2.4,2.4 L9.6,9.6 M9.6,2.4 L2.4,9.6";
    public const string Open = "M4,1.8 L8.4,6 L4,10.2";
    public const string Up = "M1.8,8.2 L6,3.8 L10.2,8.2";
    public const string Look = "M1,2 H11 M1,5 H4 M1,8 H3.4 M8.6,8.8 L11.2,11.4 M9.4,6.6 A2.4,2.4 0 1 1 4.6,6.6 A2.4,2.4 0 1 1 9.4,6.6 Z";
    public const string Network = "M1.2,4.6 Q6,0.4 10.8,4.6 M3,6.8 Q6,4.2 9,6.8 M6,9.4 L6,9.5";
    public const string Sound = "M1.2,4.4 H3 L5.8,2 V10 L3,7.6 H1.2 Z M7.8,4 Q9.2,6 7.8,8 M9.4,2.6 Q12,6 9.4,9.4";
    public static readonly string Gear = MakeGear();

    /// <param name="brush">The name of a colour in the palette.</param>
    public static Path Make(string shape, double size, double thickness, string brush) => Make(shape, size, thickness).Tint(Shape.StrokeProperty, brush);

    public static Path Make(string shape, double size, double thickness, Brush? brush = null)
    {
        var scale = size / 12;
        var geometry = Geometry.Parse(shape).Clone();
        geometry.Transform = new ScaleTransform(scale, scale);
        return new Path
        {
            Data = geometry, Stroke = brush, StrokeThickness = thickness, Width = size, Height = size,
            StrokeStartLineCap = PenLineCap.Round, StrokeEndLineCap = PenLineCap.Round, StrokeLineJoin = PenLineJoin.Round,
            VerticalAlignment = VerticalAlignment.Center, HorizontalAlignment = HorizontalAlignment.Center,
        };
    }

    /// <summary>Eight teeth around a hole.</summary>
    private static string MakeGear()
    {
        var points = Enumerable.Range(0, 8).SelectMany(tooth => new[] { (-15.0, 4.0), (-9.5, 5.4), (9.5, 5.4), (15.0, 4.0) }.Select(corner =>
        {
            var angle = (tooth * 45 + corner.Item1) * Math.PI / 180;
            return string.Format(CultureInfo.InvariantCulture, "{0:0.##},{1:0.##}", 6 + corner.Item2 * Math.Cos(angle), 6 + corner.Item2 * Math.Sin(angle));
        }));
        return new StringBuilder("M").Append(string.Join(" L", points)).Append(" Z M7.9,6 A1.9,1.9 0 1 1 4.1,6 A1.9,1.9 0 1 1 7.9,6 Z").ToString();
    }
}
