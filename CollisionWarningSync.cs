using System.Collections.Generic;
using HarmonyLib;
using UnityEngine;

namespace MiniRealisticAirways;

// Own the lifetime of native red warning renderers; the stock material keeps its flash effect.
internal static class CollisionWarningSync
{
    // Bind once. Reading private fields through reflection on every scan and
    // on each HUD update used to cost more than simple separation tests.
    internal static readonly AccessTools.FieldRef<Aircraft, Dictionary<GameObject, VWIndicator>> Warnings =
        AccessTools.FieldRefAccess<Aircraft, Dictionary<GameObject, VWIndicator>>("TCASWarns");
    private static readonly AccessTools.FieldRef<Aircraft, GameObject> Prefab =
        AccessTools.FieldRefAccess<Aircraft, GameObject>("TCASPref");
    private static readonly AccessTools.FieldRef<VWIndicator, SpriteRenderer> Sprite =
        AccessTools.FieldRefAccess<VWIndicator, SpriteRenderer>("SR");
    private static readonly AccessTools.FieldRef<VWIndicator, Material> Material =
        AccessTools.FieldRefAccess<VWIndicator, Material>("mat");
    internal static bool Creating { get; private set; }

    internal static void Ensure(Aircraft aircraft, GameObject source)
    {
        if (aircraft == null || source == null || source.GetComponent<Collider2D>() == null
            || Prefab(aircraft) == null || aircraft.Panel == null) return;
        var warnings = Warnings(aircraft);
        if (warnings == null) return;
        if (!warnings.TryGetValue(source, out var indicator) || indicator == null)
        {
            warnings.Remove(source);
            Creating = true;
            // Observe already played the warning audio; do not play it a second time here.
            try { aircraft.EnableVisualWarning(source, false); }
            finally { Creating = false; }
            if (!warnings.TryGetValue(source, out indicator) || indicator == null) return;
        }
        var marker = indicator.GetComponent<ManagedCollisionWarning>();
        if (marker == null) marker = indicator.gameObject.AddComponent<ManagedCollisionWarning>();
        marker.Owner = aircraft; marker.Source = source; marker.Renderer = Sprite(indicator);
        Refresh(indicator);
    }

    internal static bool Refresh(VWIndicator indicator)
    {
        return Refresh(indicator, out _);
    }

    private static bool Refresh(VWIndicator indicator, out bool visible)
    {
        visible = false;
        var marker = indicator.GetComponent<ManagedCollisionWarning>();
        if (marker == null) return false;
        bool active = SafetyDirector.CollisionSourceActive(marker.Owner, marker.Source);
        if (marker.Renderer != null)
        {
            var icon = marker.Renderer.gameObject;
            if (icon.activeSelf != active) icon.SetActive(active);
            visible = active && marker.Renderer.enabled && icon.activeInHierarchy;
            if (active && marker.Source.GetComponent<Collider2D>() is Collider2D collider
                && Material(indicator) is Material material && material.HasProperty("_Rotation"))
            {
                Vector2 origin = indicator.transform.position;
                Vector2 direction = collider.ClosestPoint(origin) - origin;
                if (direction.sqrMagnitude < .000001f) direction = (Vector2)marker.Source.transform.position - origin;
                material.SetFloat("_Rotation", Vector2.SignedAngle(Vector2.up, direction));
            }
        }
        return true;
    }

    internal static bool Visible(Aircraft aircraft)
    {
        if (aircraft == null) return false;
        var warnings = Warnings(aircraft);
        if (warnings == null || warnings.Count == 0) return false;
        bool visible = false;
        foreach (var indicator in warnings.Values)
        {
            if (indicator != null && Refresh(indicator, out bool shown)) visible |= shown;
        }
        return visible;
    }

    internal static void Clear(Aircraft aircraft, GameObject source)
    {
        if (aircraft == null || ReferenceEquals(source, null) || SafetyDirector.CollisionSourceActive(aircraft, source)) return;
        var warnings = Warnings(aircraft);
        if (warnings != null && warnings.TryGetValue(source, out var indicator) && indicator != null)
        {
            var marker = indicator.GetComponent<ManagedCollisionWarning>();
            if (marker?.Renderer != null) marker.Renderer.gameObject.SetActive(false);
        }
        aircraft.DisableVisualWarning(source);
    }
}

internal sealed class ManagedCollisionWarning : MonoBehaviour
{
    internal Aircraft Owner;
    internal GameObject Source;
    internal SpriteRenderer Renderer;
}

[HarmonyPatch(typeof(VWIndicator), "Update")]
internal static class ManagedWarningUpdate
{
    private static bool Prefix(VWIndicator __instance) => !FlightSession.Enabled || !CollisionWarningSync.Refresh(__instance);
}
[HarmonyPatch(typeof(VWIndicator), "Start")]
internal static class ManagedWarningStart
{
    private static void Postfix(VWIndicator __instance) { if (FlightSession.Enabled) CollisionWarningSync.Refresh(__instance); }
}
[HarmonyPatch(typeof(Aircraft), "DisableVisualWarning")]
internal static class ManagedWarningClear
{
    private static bool Prefix(Aircraft __instance, GameObject other) => !FlightSession.Enabled || !SafetyDirector.CollisionSourceActive(__instance, other);
}
