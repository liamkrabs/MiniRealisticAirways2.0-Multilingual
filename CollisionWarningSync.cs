using System.Collections;
using HarmonyLib;
using UnityEngine;

namespace MiniRealisticAirways;

// Own the lifetime of native red warning renderers; the stock material keeps its flash effect.
internal static class CollisionWarningSync
{
    private static readonly System.Reflection.FieldInfo Warnings = AccessTools.Field(typeof(Aircraft), "TCASWarns");
    private static readonly System.Reflection.FieldInfo Prefab = AccessTools.Field(typeof(Aircraft), "TCASPref");
    private static readonly System.Reflection.FieldInfo Sprite = AccessTools.Field(typeof(VWIndicator), "SR");
    private static readonly System.Reflection.FieldInfo Material = AccessTools.Field(typeof(VWIndicator), "mat");
    internal static bool Creating { get; private set; }

    internal static void Ensure(Aircraft aircraft, GameObject source)
    {
        if (aircraft == null || source == null || source.GetComponent<Collider2D>() == null
            || Prefab?.GetValue(aircraft) is not GameObject prefab || prefab == null || aircraft.Panel == null) return;
        if (Warnings.GetValue(aircraft) is not IDictionary warnings) return;
        if (warnings.Contains(source) && (warnings[source] is not VWIndicator existing || existing == null)) warnings.Remove(source);
        if (!warnings.Contains(source))
        {
            Creating = true;
            // Observe already played the warning audio; do not play it a second time here.
            try { aircraft.EnableVisualWarning(source, false); }
            finally { Creating = false; }
        }
        if (warnings[source] is not VWIndicator indicator || indicator == null) return;
        var marker = indicator.GetComponent<ManagedCollisionWarning>();
        if (marker == null) marker = indicator.gameObject.AddComponent<ManagedCollisionWarning>();
        marker.Owner = aircraft; marker.Source = source; marker.Renderer = Sprite.GetValue(indicator) as SpriteRenderer;
        Refresh(indicator);
    }

    internal static bool Refresh(VWIndicator indicator)
    {
        var marker = indicator.GetComponent<ManagedCollisionWarning>();
        if (marker == null) return false;
        bool active = SafetyDirector.CollisionSourceActive(marker.Owner, marker.Source);
        if (marker.Renderer != null)
        {
            marker.Renderer.gameObject.SetActive(active);
            if (active && marker.Source.GetComponent<Collider2D>() is Collider2D collider
                && Material.GetValue(indicator) is Material material && material.HasProperty("_Rotation"))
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
        if (aircraft == null || Warnings.GetValue(aircraft) is not IDictionary warnings) return false;
        bool visible = false;
        foreach (var value in warnings.Values)
        {
            if (value is not VWIndicator indicator || indicator == null) continue;
            Refresh(indicator);
            if (indicator.GetComponent<ManagedCollisionWarning>() is ManagedCollisionWarning marker
                && SafetyDirector.CollisionSourceActive(aircraft, marker.Source) && marker.Renderer != null
                && marker.Renderer.enabled && marker.Renderer.gameObject.activeInHierarchy) visible = true;
        }
        return visible;
    }

    internal static void Clear(Aircraft aircraft, GameObject source)
    {
        if (aircraft == null || ReferenceEquals(source, null) || SafetyDirector.CollisionSourceActive(aircraft, source)) return;
        if (Warnings.GetValue(aircraft) is IDictionary warnings && warnings[source] is VWIndicator indicator && indicator != null)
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
