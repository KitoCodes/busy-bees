using System;

namespace BusyBees;

/// <summary>Where the panel goes when you click the small bee. All in real screen pixels.</summary>
static class Placement
{
    /// <param name="left">The part of the screen without the taskbar, as its four edges.</param>
    /// <returns>The panel's top left corner: next to the click, and always whole on the screen.</returns>
    public static (int X, int Y) Near(int clickX, int clickY, int width, int height, int left, int top, int right, int bottom)
    {
        var x = Math.Max(left, Math.Min(clickX - width / 2, right - width));
        // The taskbar is usually at the bottom. If it is at the top, open downwards.
        var y = clickY > (top + bottom) / 2 ? Math.Max(top, bottom - height) : top;
        return (x, y);
    }
}
