using UnityEngine;

namespace MiniRealisticAirways;

internal static class CollisionWarningIcon
{
    // A scene owns one immutable sprite. Each flight keeps its own renderer
    // and blink clock, so clearing one warning cannot hide another flight's.
    private static Texture2D texture;
    private static Sprite sprite;

    internal static void Reset()
    {
        if (sprite != null) Object.Destroy(sprite);
        if (texture != null) Object.Destroy(texture);
        sprite = null;
        texture = null;
    }

    internal static Sprite GetSprite()
    {
        if (sprite != null) return sprite;
        sprite = StatusIconSprite.Solid("TCAS collision icon", StatusIconGeometry.Collision(),32,.32f,
            new Vector2(.5f,.5f), new Color32(255,255,255,255), out texture);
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
