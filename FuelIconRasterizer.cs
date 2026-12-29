using System;

namespace MiniRealisticAirways;

// The texture supplies colour only. StatusIconGeometry owns the scalable
// silhouette, handle, cap and drops. All sprites sample this same palette.
internal static class FuelIconRasterizer
{
    internal const int Side = 256;

    // The fuel can extends from y=19 to y=227, excluding transparent margins.
    internal static int FuelLine(int percent)
    {
        if ((uint)percent > 100) throw new ArgumentOutOfRangeException(nameof(percent));
        return 19 + (208 * percent + 50) / 100;
    }

    internal static byte[] CreatePalette()
    {
        int band = Side * Side * 4;
        byte[] bytes = new byte[band * 2];
        for (int i = 0; i < bytes.Length; i += 4)
        {
            byte value = i < band ? (byte)255 : (byte)128;
            bytes[i] = bytes[i+1] = bytes[i+2] = value;
            bytes[i+3] = 255;
        }
        return bytes;
    }
}
