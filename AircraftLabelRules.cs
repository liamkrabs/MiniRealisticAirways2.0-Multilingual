// Shared by standalone mods. Canonical source: Base Mod Rendering.
// Update with tools/sync_aircraft_labels.py. Do not edit the generated copies.
using UnityEngine;

namespace MiniAirways.Presentation;

internal static class AircraftLabelRules
{
    // Match the lower-left chevrons and the visible (unpadded) right-hand icon.
    internal const float StackFraction = .21483f;
    internal const float SlotFraction = .35f / 1.18f;
    internal const float BadgeSize = 3.75f;
    // World units. Stock VT323 at 3 pt measures 0.17118 for a capital
    // and digit row. Camera zoom scales it along with the aircraft.
    // A descender, a reward or tighter tracking must not change this gap.
    private const float ReferenceHeight = .17118f;
    private const float Clearance = .75f * ReferenceHeight;

    internal static bool IsIncident(string code) => code is "EM" or "FU" or "EG";

    // Project the actual sprite outline on the vertical axis, excluding
    // transparent padding even when the frame is rotated or mirrored.
    internal static float OutlineTop(Vector2[] vertices, float x, float y)
    {
        float top = float.NegativeInfinity;
        foreach (var p in vertices) top = Mathf.Max(top, p.x * x + p.y * y);
        return top;
    }

    // Every visible flight number follows this calculation, including a
    // native bonus (part of the name mesh) or a separate identity prefix.
    internal static (float nameX, float prefixX, float y) Row(
        float center, float panelTop, Vector3 name, Vector3 prefix, float compact)
    {
        float height = Mathf.Max(name.y, prefix.y);
        float gap = prefix.x > 0 ? ReferenceHeight * Gap(compact) : 0;
        return (center + (prefix.x + gap) * .5f, center - (name.x + gap) * .5f,
            panelTop + Clearance + .5f * height);
    }

    internal static Vector3 IncidentAnchor(Vector3 center, float width, bool engine, out float span)
    {
        span = width * StackFraction;
        float height = width * SlotFraction * (engine ? 42f / 48f : 208f / 256f);
        return new Vector3(center.x - (width - span) * .5f, center.y + (width - height) * .5f, center.z);
    }

    // Short captions keep the stock type size. Long multi-word names
    // tighten gradually, with the same tracking on the two native meshes.
    internal static float Compactness(int length) => Mathf.Clamp01((length - 9) / 8f);
    internal static float Gap(float compact) => .7f - .18f * compact;
}
