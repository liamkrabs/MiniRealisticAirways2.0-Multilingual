using System.Collections.Generic;
using HarmonyLib;
using UnityEngine;

namespace MiniRealisticAirways;

// Straight, uncommanded flight is the only case in which the stock ten-tick
// predictor repeats the same displacement. Never replace the game's display
// path, landing generator, a caller's preview, or a turn/waypoint manoeuvre.
internal static class StraightFlight
{
    private static readonly AccessTools.FieldRef<Aircraft, Camera> MainCamera = CameraGetter();

    private static AccessTools.FieldRef<Aircraft, Camera> CameraGetter()
    {
        var field = AccessTools.Field(typeof(Aircraft), "_mainCamera");
        return field?.FieldType == typeof(Camera) ? AccessTools.FieldRefAccess<Aircraft, Camera>(field) : null;
    }

    private static bool Eligible(Aircraft a) =>
        a.state == Aircraft.State.Flying && !a.manualTurn && a.NextWayPoint == null &&
        a.NextWayPointPos == Vector3.zero && a.HARWCurWP == null && a.HARWNxtWP == null;

    private static Vector2 Step(Aircraft a) =>
        Quaternion.AngleAxis(a.heading, Vector3.back) * (Vector3)Vector2.up * a.speed * Aircraft.SpeedScale * 10f;

    // Used only within one TCAS scan. A constant heading with no fix or
    // corridor can only shorten its path at an exit or a screen boundary.
    // The continuous closest approach along the *longer* rays is therefore
    // a lower bound on separation for every discrete check in the window.
    internal readonly struct Motion
    {
        private readonly Vector2 origin, travel;
        private readonly bool linear;

        internal Motion(Aircraft a, float ticks)
        {
            this = default;
            if (a == null || !Eligible(a) || CorridorForecast.Assigned(a) ||
                !(a.speed > 0) || !(ticks > 0 && ticks <= 600)) return;
            origin = a.transform.position;
            travel = Step(a) * ticks;
            // Fall back for nonstandard map scales, speeds or invalid values.
            linear = Mathf.Abs(origin.x) <= 64f && Mathf.Abs(origin.y) <= 64f && travel.sqrMagnitude <= 48f * 48f;
        }

        internal bool SafelyApart(in Motion other)
        {
            if (!linear || !other.linear) return false;
            float x = origin.x - other.origin.x, y = origin.y - other.origin.y;
            float dx = travel.x - other.travel.x, dy = travel.y - other.travel.y;
            float length2 = dx * dx + dy * dy;
            float u = length2 > 0 ? Mathf.Clamp01(-(x * dx + y * dy) / length2) : 0;
            x += u * dx;
            y += u * dy;
            // At most 600 float additions, with each coordinate bounded by
            // 112. Leave room for roundoff in both polylines and interpolation.
            const float margin = SafetyDirector.SafetyDistance + .10f;
            return x * x + y * y > margin * margin;
        }
    }

    internal static List<Vector3> TryPath(Aircraft a, int count)
    {
        if (!Eligible(a) || WaypointManager.Instance == null || count < 1 || count > 600) return null;
        var camera = MainCamera?.Invoke(a);
        if (camera == null || !camera.orthographic) return null;
        var position = (Vector2)a.transform.position;
        var step = Step(a);
        bool exit = WaypointManager.Instance.TryGetWaypoint(a.colorCode, a.shapeCode, out var point) && point != null;
        var destination = exit ? (Vector2)point.transform.position : default;
        var path = new List<Vector3>(count);
        for (int i = 0; i < count; i++)
        {
            // Preserve float addition order and the last 21 samples after
            // reaching an exit. Multiply-by-index would shift threshold cases.
            position.x += step.x;
            position.y += step.y;
            path.Add(new Vector3(position.x, position.y, 0f));
            if (exit && Vector2.Distance(position, destination) < .2064f)
            {
                count = System.Math.Min(count, i + 22);
                exit = false;
            }
        }
        if (a.aircraftEverInView) Clip(camera, path);
        return path;
    }

    private static void Clip(Camera camera, List<Vector3> path)
    {
        // Over orthographic maps a line whose whole axis-aligned rectangle
        // projects inside the viewport cannot have an intermediate point out
        // of bounds. For a boundary crossing retain the stock inclusive test.
        Vector3 first = path[0], last = path[path.Count - 1];
        if (Inside(camera.WorldToViewportPoint(first)) && Inside(camera.WorldToViewportPoint(last)) &&
            Inside(camera.WorldToViewportPoint(new Vector3(first.x, last.y))) &&
            Inside(camera.WorldToViewportPoint(new Vector3(last.x, first.y)))) return;
        for (int i = 0; i < path.Count; i++)
        {
            Vector3 p = camera.WorldToViewportPoint(path[i]);
            if (p.x >= 0f && p.x <= 1f && p.y >= 0f && p.y <= 1f) continue;
            path.RemoveRange(i + 1, path.Count - i - 1);
            return;
        }
    }

    private static bool Inside(Vector3 p) => p.x > .0001f && p.x < .9999f && p.y > .0001f && p.y < .9999f;
}
