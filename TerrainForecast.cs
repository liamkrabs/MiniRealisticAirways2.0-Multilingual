using System.Collections.Generic;
using UnityEngine;

namespace MiniRealisticAirways;

// Check the collision geometry ahead, independently of native trigger-enter warnings.
internal static class TerrainForecast
{
    private static readonly int TerrainMask = LayerMask.GetMask("AircraftSafety");
    private static readonly RaycastHit2D[] Hits = new RaycastHit2D[32];
    private const float LookAhead = SafetyDirector.WarningLeadTime;

    private static readonly Collider2D[] Nearby = new Collider2D[32];

    private static float Radius(Aircraft a) => a.direction == Aircraft.Direction.Inbound ? 0.66f : 0.55f;

    // A bent polyline cannot take the aircraft farther than its distance budget.
    // Use live geometry (including custom maps), never a scene-wide "no terrain"
    // flag. Fall back to the full cast if the overlap buffer could be incomplete.
    internal static bool MayReachTerrain(Aircraft aircraft)
    {
        float velocity = aircraft.speed * Aircraft.SpeedScale / Time.fixedDeltaTime;
        if (!(velocity > 0f)) return false;
        float reach = Mathf.Max(velocity, aircraft.targetSpeed * Aircraft.SpeedScale / Time.fixedDeltaTime) * LookAhead + Radius(aircraft) + 0.01f;
        int count = Physics2D.OverlapCircleNonAlloc(aircraft.transform.position, reach, Nearby, TerrainMask);
        bool possible = count == Nearby.Length;
        for (int i = 0; i < count; i++)
        {
            var collider = Nearby[i];
            Nearby[i] = null;
            if (!possible && collider != null && collider.GetComponent<AircraftRef>() == null) possible = true;
        }
        return possible;
    }

    internal static bool TryFindHazard(Aircraft aircraft, List<Vector3> path, out Collider2D terrain)
    {
        terrain = null;
        if (aircraft == null || aircraft.OnTheGround || path == null || path.Count == 0
            || !AircraftState.GetAircraftState(aircraft, out var state) || state.aircraftAltitude_ == null) return false;
        var altitude = state.aircraftAltitude_;
        var corridor = CorridorForecast.For(aircraft);
        if (!altitude.CanReceiveAltitudeCommand || altitude.IsLanding() ||
            (corridor?.Covers(LookAhead) ?? CompanionMods.AboveTerrain(aircraft))) return false;
        float velocity = aircraft.speed * Aircraft.SpeedScale / Time.fixedDeltaTime;
        if (velocity <= 0f) return false;
        float radius = Radius(aircraft);
        Vector2 from = aircraft.transform.position;
        float elapsed = 0f;
        foreach (var point in path)
        {
            Vector2 delta = (Vector2)point - from;
            float distance = delta.magnitude;
            if (distance <= 0.0001f) continue;
            Vector2 direction = delta.normalized;
            if (corridor != null) velocity = distance / (Time.fixedDeltaTime * 10f);
            // Landing/route polylines can have long edges. Split by time so a descent
            // inside the same terrain area cannot be hidden by a safe first hit.
            while (distance > 0.0001f && elapsed < LookAhead)
            {
                float step = Mathf.Min(distance, Mathf.Min(0.2f, LookAhead - elapsed) * velocity);
                int count = Physics2D.CircleCastNonAlloc(from, radius, direction, Hits, step, TerrainMask);
                var hits = count == Hits.Length ? Physics2D.CircleCastAll(from, radius, direction, step, TerrainMask) : Hits;
                int length = count == Hits.Length ? hits.Length : count;
                for (int i = 0; i < length; i++)
                {
                    var hit = hits[i];
                    if (hit.collider == null || hit.collider.GetComponent<AircraftRef>() != null) continue;
                    float hitTime = elapsed + hit.distance / velocity;
                    if (corridor?.Protected(hitTime) != true && altitude.PredictAltitude(hitTime) < AltitudeLevel.High)
                    {
                        terrain = hit.collider;
                        return true;
                    }
                }
                elapsed += step / velocity;
                from += direction * step;
                distance -= step;
            }
            if (elapsed >= LookAhead) break;
        }
        return false;
    }
}
