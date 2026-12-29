using UnityEngine;

namespace MiniRealisticAirways;

internal static class AircraftGaugeLayout
{
    internal const float ChevronSlope = 68f / 105;
    internal const float ChevronInner = 19.5f / 105;
    internal const float ChevronHeight = ChevronSlope / 2 + ChevronInner / (1 + ChevronSlope * ChevronSlope);
    private const float ChevronSpriteHeight = 59f / 128;
    private const float StackFraction = MiniAirways.Presentation.AircraftLabelRules.StackFraction;
    private const float SlotFraction = MiniAirways.Presentation.AircraftLabelRules.SlotFraction;
    private static readonly Color Unlit = new Color(85f / 255, 86f / 255, 93f / 255, 1f);

    internal static bool IsLit(int level, int current, int target, bool blink) =>
        level <= (blink ? Mathf.Max(current, target) : Mathf.Min(current, target));

    internal static void PanelFrame(Aircraft aircraft, ref SpriteRenderer panel, out Vector3 center, out float width)
    {
        var root = aircraft.transform;
        if (panel == null && aircraft.Panel != null) panel = aircraft.Panel.GetComponent<SpriteRenderer>();
        if (panel != null && panel.sprite != null && Mathf.Abs(root.lossyScale.x) > .001f)
        {
            var bounds = panel.bounds;
            center = root.InverseTransformPoint(bounds.center);
            width = bounds.size.x / Mathf.Abs(root.lossyScale.x);
            return;
        }
        center = Vector3.zero;
        width = 2.95f;
    }

    internal static void Render(Transform target, SpriteRenderer arrow, Vector3 center, float width,
        bool speed, int index, bool visible, bool lit, bool cruise = false)
    {
        float side = width * StackFraction;
        float halfFrame = width * .5f;
        float arrowCenter = side * (ChevronHeight * .5f + (index == 0 ? 0 : (31f + (index - 1) * 30f) / 61f) * (1 - ChevronHeight));
        var position = speed
            ? new Vector3(center.x + halfFrame - side + arrowCenter, center.y - halfFrame + side * .5f, -9f)
            : new Vector3(center.x - halfFrame + side * .5f, center.y - halfFrame + arrowCenter, -9f);
        target.localPosition = position;
        target.localScale = new Vector3(side, side * ChevronHeight / ChevronSpriteHeight, 1f);
        if (arrow.enabled != visible) arrow.enabled = visible;
        // Only the extra cruise level uses a fade, with the fourth arrow at full white.
        arrow.color = cruise ? new Color(1f, 1f, 1f, 1f - (3 - index) * .18f)
            : lit ? Color.white : Unlit;
    }

    internal static void PlaceStatusIcon(Transform target, Vector3 center, float width, bool engine)
    {
        float slot = width * SlotFraction;
        float right = engine ? 45f / 48 : 215f / 256;
        float top = engine ? 45f / 48 : 227f / 256;
        // The vector sprites share the original 0.35-unit canvas and lower-left pivot.
        float scale = slot / .35f;
        target.localScale = new Vector3(scale, scale, 1f);
        target.localPosition = new Vector3(center.x + width * .5f - slot * right,
            center.y + width * .5f - slot * top, -5f);
    }
}
