using System;

namespace MiniRealisticAirways;

// Match ClockDial's visible diameter without depending on Base Mod. Keep the
// three convex vertices on the ring's centreline, and the rear notch open.
internal static class WindArrowShape
{
    internal const int Width = 180, Height = Width;
    internal const float Outer = 88f, Inner = 81f, Radius = (Outer + Inner) / 2f;
    // The original left-pointing arrow has length 192 and half-width 88.
    // Its circumcentre is (length² + half-width²) / (2 * length) from the tip.
    private const float Scale = Radius * 384f / (192f * 192f + 88f * 88f);
    internal const float Rear = 192f * Scale - Radius;
    internal const float HalfSpan = 88f * Scale;
    internal const float Notch = 148f * Scale - Radius;

    internal static byte Coverage(int x, int y)
    {
        int covered = 0;
        const int samples = 4;
        for (int sy = 0; sy < samples; sy++)
        for (int sx = 0; sx < samples; sx++)
        {
            float px = x + (sx + .5f) / samples - Width * .5f;
            float py = Math.Abs(y + (sy + .5f) / samples - Height * .5f);
            float d2 = px * px + py * py;
            if (d2 > Outer * Outer) continue;
            if (d2 >= Inner * Inner || (py <= (px + Radius) * (88f / 192f) && px <= Notch + py * .5f))
                covered++;
        }
        return (byte)((covered * 255 + 8) / 16);
    }
}
