using UnityEngine;

namespace MiniRealisticAirways;

internal static class CollisionWarningIcon
{
    internal static Sprite Create(out Texture2D texture)
    {
        const int size = 32;
        texture = new Texture2D(size, size, TextureFormat.RGBA32, false);
        texture.name = "TCAS GPWS offset arrows";
        texture.wrapMode = TextureWrapMode.Clamp;
        texture.filterMode = FilterMode.Bilinear;
        var pixels = new Color32[size * size];
        for (int y = 0; y < size; y++) for (int x = 0; x < size; x++)
        {
            // Unity texture Y points upward: upper arrow right, lower arrow left.
            bool upper = (x >= 4 && x <= 24 && y >= 21 && y <= 24)
                || (x >= 22 && x <= 29 && System.Math.Abs(2 * y - 45) <= 2 * (29 - x) + 1);
            int mirrored = 31 - x;
            bool lower = (mirrored >= 4 && mirrored <= 24 && y >= 7 && y <= 10)
                || (mirrored >= 22 && mirrored <= 29 && System.Math.Abs(2 * y - 17) <= 2 * (29 - mirrored) + 1);
            pixels[y * size + x] = upper || lower ? new Color32(255, 255, 255, 255) : new Color32(0, 0, 0, 0);
        }
        texture.SetPixels32(pixels); texture.Apply(false, false);
        var sprite = Sprite.Create(texture, new Rect(0, 0, size, size), new Vector2(0.5f, 0.5f), 100f);
        sprite.name = "TCAS collision icon";
        return sprite;
    }
}

// Suppress collision captions while preserving the radio/audio calls.
[HarmonyLib.HarmonyPatch(typeof(SubtitlesManager), "SetTraffic")]
internal static class TrafficSubtitles
{
    private static bool Prefix() => !FlightSession.Enabled;
}

[HarmonyLib.HarmonyPatch(typeof(SubtitlesManager), "SetTerrain")]
internal static class TerrainSubtitles
{
    private static bool Prefix() => !FlightSession.Enabled;
}
