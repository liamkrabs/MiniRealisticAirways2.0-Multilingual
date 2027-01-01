using System.Collections.Generic;
using System.Reflection;
using UnityEngine;

namespace MiniRealisticAirways;

internal static class ApproachConflictProtection
{
    private static readonly Dictionary<Aircraft, long> clearances = new();
    private static long nextClearance;
    private static readonly FieldInfo Acceleration = typeof(Aircraft).GetField("acceleration", BindingFlags.Instance | BindingFlags.NonPublic);

    internal static void Record(Aircraft aircraft)
    {
        if (aircraft == null) return;
        clearances[aircraft] = ++nextClearance;
        SafetyDirector.InvalidatePath(aircraft);
    }
    internal static void Remove(Aircraft aircraft) { if (!ReferenceEquals(aircraft, null)) clearances.Remove(aircraft); }
    internal static void Reset() { clearances.Clear(); nextClearance = 0; }

    internal static bool Apply(Aircraft aircraft, Aircraft[] all = null)
    {
        if (aircraft == null || aircraft.state != Aircraft.State.Landing || Settings.DISABLE_TCAS) return true;
        if (aircraft.LandingRunway == null) return true;
        if (all == null)
        {
            var manager = AircraftManager.Instance;
            // A lone arrival needs neither a 600-point forecast nor the three
            // arrays created by GetAircraft. Both directions use the same runway.
            if (manager == null || (!HasTraffic(aircraft, manager.inboundAircraft)
                && !HasTraffic(aircraft, manager.outboundAircraft))) return true;
            all = AircraftManager.GetAircraft();
        }
        if (all == null) return true;
        Forecast self = default;
        foreach (var other in all)
        {
            if (!SameRunway(aircraft, other)) continue;
            if (self.Aircraft == null && !TryForecast(aircraft, out self)) return true;
            if (!TryForecast(other, out var candidate) || !Conflict(in self, in candidate)) continue;
            Aircraft loser = other.state == Aircraft.State.TouchedDown ? aircraft
                : IsLater(aircraft, other) ? aircraft : other;
            // Never stop the coroutine that is currently evaluating its own approach.
            PatchLandCoroutine.GoAround(loser, stopLandingCoroutine: loser != aircraft, reason: GoAroundReason.RunwayTraffic);
            SafetyDirector.InvalidatePath(loser);
            if (loser == aircraft) return false;
        }
        return true;
    }

    private static bool SameRunway(Aircraft aircraft, Aircraft other) =>
        other != null && other != aircraft &&
        (other.state == Aircraft.State.Landing || other.state == Aircraft.State.TouchedDown) &&
        other.LandingRunway == aircraft.LandingRunway;

    private static bool HasTraffic(Aircraft aircraft, List<Aircraft> traffic)
    {
        if (traffic != null)
            foreach (var other in traffic)
                if (SameRunway(aircraft, other)) return true;
        return false;
    }

    private static bool IsLater(Aircraft a, Aircraft b)
    {
        // Saved/externally created approaches may lack an order. They precede a new
        // recorded clearance; two such approaches use a stable instance tie-breaker.
        bool ak = clearances.TryGetValue(a, out long ao), bk = clearances.TryGetValue(b, out long bo);
        if (ak && bk) return ao > bo;
        if (ak != bk) return ak;
        return a.GetInstanceID() > b.GetInstanceID();
    }

    private struct Forecast
    {
        internal Aircraft Aircraft;
        internal AircraftAltitude Altitude;
        internal List<Vector3> Path;
        internal SafetyDirector.PathMetrics Metrics;
        internal Vector2 Origin, Touchdown, Direction;
        internal float Velocity, TouchAt, RollSpeed, Brake, ClearAt;
        internal bool WillTouchdown;

        internal readonly Vector2 Position(float time, ref int segment, ref float passed)
        {
            if (WillTouchdown && time >= TouchAt)
            {
                float t = Mathf.Min(time - TouchAt, RollSpeed / Brake);
                float distance = (RollSpeed * t - 0.5f * Brake * t * t) * Aircraft.SpeedScale / Time.fixedDeltaTime;
                return Touchdown + Direction * distance;
            }
            float travel = time * Velocity;
            while (segment < Path.Count)
            {
                // TouchAt already required the exact length of every segment. Only
                // read the two endpoints when this sample lies on that segment.
                float length = Metrics.Segment(segment);
                if (passed + length >= travel)
                {
                    Vector2 previous = segment == 0 ? Origin : (Vector2)Path[segment - 1];
                    return Vector2.Lerp(previous, Path[segment], length <= 0f ? 1f : (travel - passed) / length);
                }
                passed += length; segment++;
            }
            return Touchdown;
        }
        internal readonly AltitudeLevel Height(float time) => WillTouchdown && time >= TouchAt ? AltitudeLevel.Ground : Altitude.PredictAltitude(time);
    }

    private static bool TryForecast(Aircraft aircraft, out Forecast forecast)
    {
        forecast = default;
        bool rolling = aircraft.state == Aircraft.State.TouchedDown;
        if ((!rolling && aircraft.state != Aircraft.State.Landing) || aircraft.LandingRunway == null
            || !AircraftState.GetAircraftStates(aircraft, out var altitude, out var speed, out var type)) return false;
        if (!rolling && (!altitude.CanLand() || !speed.CanLand(type.weight_))) return false;
        if (rolling)
        {
            var colliders = aircraft.GetComponentsInChildren<Collider2D>(true);
            if (colliders.Length > 0 && !System.Array.Exists(colliders, c => c.enabled && c.gameObject.activeInHierarchy)) return false;
        }
        var runway = aircraft.LandingRunway;
        if (runway.PILSStart == null || runway.PILSEnd == null) return false;
        Vector2 start = aircraft.landingStartPoint;
        Vector2 end = Vector2.Distance(start, runway.PILSStart.position) < Vector2.Distance(start, runway.PILSEnd.position)
            ? (Vector2)runway.PILSEnd.position : (Vector2)runway.PILSStart.position;
        if ((end - start).sqrMagnitude < 0.0001f) return false;
        var path = rolling ? null : SafetyDirector.Path(aircraft);
        if (!rolling && (path == null || path.Count == 0 || aircraft.speed <= 0f)) return false;
        Vector2 position = aircraft.transform.position;
        var metrics = rolling ? null : SafetyDirector.Measure(aircraft, path, position);
        float distance = rolling ? 0f : metrics.LengthTo(float.PositiveInfinity);
        float velocity = Mathf.Max(0f, aircraft.speed) * Aircraft.SpeedScale / Time.fixedDeltaTime;
        float touchAt = rolling ? 0f : distance / velocity;
        float acceleration = (float)(Acceleration?.GetValue(aircraft) ?? 0.004f);
        if (acceleration <= 0f) acceleration = 0.004f;
        float rollSpeed = Mathf.Max(0f, rolling ? aircraft.speed
            : Mathf.MoveTowards(aircraft.speed, aircraft.targetSpeed, acceleration / Time.fixedDeltaTime * touchAt));
        // An approach that cannot satisfy the existing touchdown guard must not
        // invent a future ground obstacle and unnecessarily eject a valid approach.
        bool willTouchdown = rolling || (altitude.PredictAltitude(touchAt) == AltitudeLevel.Low
            && LandingPolicy.IsSpeedAllowed(rollSpeed, type.weight_));
        float brake = acceleration * 2.8f / Mathf.Max(0.01f, Runway.MinimumRunwayLengthMultiplier) / Time.fixedDeltaTime;
        forecast = new Forecast
        {
            Aircraft = aircraft, Altitude = altitude, Path = path, Metrics = metrics, Origin = position,
            Touchdown = rolling ? position : (Vector2)path[path.Count - 1],
            Direction = (end - start).normalized, Velocity = velocity, TouchAt = touchAt, RollSpeed = rollSpeed, Brake = brake,
            WillTouchdown = willTouchdown,
            // The stock rollout removes its collision geometry 1.5 s after speed <= 9.
            ClearAt = willTouchdown ? touchAt + Mathf.Max(0f, (rollSpeed - 9f) / brake) + 1.5f : touchAt
        };
        return true;
    }

    private static bool Conflict(in Forecast a, in Forecast b)
    {
        float end = Mathf.Min(a.ClearAt, b.ClearAt);
        int ai = 0, bi = 0; float ad = 0f, bd = 0f;
        float margin = SafetyDirector.SafetyDistance * SafetyDirector.SafetyDistance;
        // Before the first touchdown both trajectories advance by distance.
        // Even head-on they can close by at most (va + vb) * dt. Keep the
        // original 0.2 s float grid, allow for interpolation rounding and
        // always check rollout samples (including the transition) individually.
        float airborne = Mathf.Min(a.TouchAt, b.TouchAt);
        float closing = a.Velocity + b.Velocity;
        // An airborne approach whose entire altitude range is above Ground
        // cannot collide with a rolling aircraft until its own touchdown.
        bool aboveA = a.Altitude.altitude_ > AltitudeLevel.Ground && a.Altitude.targetAltitude_ > AltitudeLevel.Ground;
        bool aboveB = b.Altitude.altitude_ > AltitudeLevel.Ground && b.Altitude.targetAltitude_ > AltitudeLevel.Ground;
        float earliest = 0f;
        for (float time = 0f; time < end; time += 0.2f)
        {
            if (time < earliest) continue;
            if (time >= airborne && ((time < a.TouchAt && aboveA) || (time < b.TouchAt && aboveB))) continue;
            var x = a.Position(time, ref ai, ref ad); var y = b.Position(time, ref bi, ref bd);
            float gap2 = (x - y).sqrMagnitude;
            if (gap2 < margin && a.Height(time) == b.Height(time)) return true;
            if (time < airborne && closing > 0f)
                earliest = Mathf.Min(airborne, time + (Mathf.Sqrt(gap2) - SafetyDirector.SafetyDistance - .01f) / closing);
        }
        return false;
    }
}
