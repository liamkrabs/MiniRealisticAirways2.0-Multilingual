using System;
using System.Reflection;
using HarmonyLib;
using UnityEngine;
using UnityEngine.Rendering;

namespace MiniRealisticAirways;

// A name belongs to a single corridor. Never add a stock Waypoint or touch
// the host's routing graph, endpoint colliders, sorting groups or save data.
internal sealed class CorridorName : MonoBehaviour
{
    internal static WaypointNameInput Preview { get; private set; }
    private Transform start, end;
    private bool preview;
    private static Type managerType;

    internal static void Bind(Assembly assembly)
    {
        if (managerType != null) return;
        var manager = assembly.GetType("MiniAirwaysBaseMod.AirCorridorManager");
        var placer = assembly.GetType("MiniAirwaysBaseMod.AirCorridorPlacer");
        if (manager == null || placer == null) return;
        var create = AccessTools.Method(manager, "CreateSegment",
            new[] { typeof(Vector2), typeof(Vector2), typeof(int?), typeof(int?) });
        var begin = AccessTools.Method(placer, "Begin", new[] { typeof(bool), typeof(Action), typeof(Action) });
        if (create == null || !typeof(Component).IsAssignableFrom(create.ReturnType)) return;
        try
        {
            var harmony = new Harmony(PluginInfo.PLUGIN_GUID + ".corridor.names");
            harmony.Patch(create, postfix: new HarmonyMethod(typeof(CorridorName), nameof(Created)));
            managerType = manager;
            if (begin != null) harmony.Patch(begin, postfix: new HarmonyMethod(typeof(CorridorName), nameof(Began)));
        }
        catch (Exception e)
        {
            Plugin.Log?.LogWarning("Optional corridor naming unavailable: " + e.Message);
        }
    }

    private static void Began(Component __instance)
    {
        if (!FlightSession.Enabled || __instance == null) return;
        var manager = __instance.transform.parent?.GetComponent(managerType);
        var old = manager?.GetFieldValue<Component>("_relocating");
        var previous = old == null ? null : old.GetComponentInChildren<WaypointNameInput>(true);
        Preview = Attach(__instance, true, previous == null ? "" : previous.text);
    }

    private static void Created(Component __instance, Component __result)
    {
        if (!FlightSession.Enabled || __result == null) return;
        var placer = __instance.GetFieldValue<Component>("_activePlacer");
        var current = placer == null ? null : placer.GetComponentInChildren<WaypointNameInput>();
        Attach(__result, false, current == null ? "" : current.text);
    }

    private static WaypointNameInput Attach(Component owner, bool isPreview, string text)
    {
        var a = owner.transform.Find(isPreview ? "PlacerStartPreview" : "StartPoint");
        var b = owner.transform.Find(isPreview ? "PlacerEndPreview" : "EndPoint");
        if (a == null || b == null) return null;
        var go = new GameObject("MRA Corridor Name");
        go.transform.SetParent(owner.transform, false);
        go.transform.localScale = Vector3.one * 0.4f;
        var group = go.AddComponent<SortingGroup>();
        group.sortingLayerName = FlightVisualOrder.LayerName;
        group.sortingOrder = FlightVisualOrder.Navigation;
        group.sortAtRoot = true;
        var label = go.AddComponent<CorridorName>();
        label.start = a;
        label.end = b;
        label.preview = isPreview;
        var input = go.AddComponent<WaypointNameInput>();
        input.corridor_ = label;
        input.text = text;
        go.AddComponent<WaypointState>();
        label.Position();
        return input;
    }

    private void OnDestroy()
    {
        if (preview && (Preview == null || Preview.gameObject == gameObject)) Preview = null;
    }

    private void LateUpdate()
    {
        if (preview) Position();
    }

    private void Position()
    {
        if (start == null || end == null) return;
        Vector3 center = end.gameObject.activeSelf ? (start.position + end.position) / 2f : start.position;
        if (preview) center.y += 0.65f;
        transform.position = center;
    }

    internal bool Contains(Vector2 pointer)
    {
        if (preview || start == null || end == null) return false;
        Vector2 origin = start.position;
        Vector2 span = (Vector2)end.position - origin;
        float t = Mathf.Clamp01(Vector2.Dot(pointer - origin, span) / Mathf.Max(span.sqrMagnitude, 1e-6f));
        return (pointer - (origin + t * span)).sqrMagnitude <= 0.28f * 0.28f;
    }
}
