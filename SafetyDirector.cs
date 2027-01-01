using System;
using System.Collections.Generic;
using HarmonyLib;
using TMPro;
using UnityEngine;

namespace MiniRealisticAirways;

// Warnings and resolutions share timed paths; proximity alone never creates a resolution.
internal static class SafetyDirector
{
    internal sealed class Incident
    {
        internal string Kind, Detail;
        internal float Seen;
        internal bool Manual, Resolving;
        internal GameObject Source;
        internal bool HasSource;
    }
    private static readonly Dictionary<Aircraft, Dictionary<string, Incident>> incidents = new();
    private static readonly Dictionary<Aircraft, List<Vector3>> paths = new();
    private static readonly Dictionary<Aircraft, List<Vector3>> warningPaths = new();
    private static readonly Dictionary<Aircraft, PathMetrics> metrics = new();
    private static readonly List<GameObject> staleWarnings = new();
    private static readonly List<Aircraft> trackedAircraft = new();
    private static readonly List<string> trackedKeys = new();
    private static float nextScan;
    private static StraightFlight.Motion[] motions = Array.Empty<StraightFlight.Motion>();
    private static readonly System.Reflection.FieldInfo AudioReported=AccessTools.Field(typeof(Aircraft),"audioHasReported");
    private static readonly System.Reflection.MethodInfo Generate = AccessTools.Method(typeof(Aircraft), "GenerateFlyingPath", new[] { typeof(int) });
    private static readonly System.Reflection.FieldInfo PathCache = AccessTools.Field(typeof(Aircraft), "PathCache");
    internal const float SafetyDistance = 1.34f; // stock air/air prediction threshold
    internal const float WarningLeadTime = AircraftAltitude.StepDuration * 2f + 2f;
    internal static IReadOnlyDictionary<string, Incident> Notices(Aircraft a) => a != null && incidents.TryGetValue(a, out var entries) ? entries : null;
    internal static void InvalidatePath(Aircraft a)
    {
        if (ReferenceEquals(a, null)) return;
        CorridorForecast.Invalidate(a);
        paths.Remove(a);
        warningPaths.Remove(a);
        metrics.Remove(a);
    }

    internal static void Remove(Aircraft a)
    {
        if (ReferenceEquals(a, null)) return;
        incidents.Remove(a);
        InvalidatePath(a);
        ApproachConflictProtection.Remove(a);
    }

    internal static void Reset()
    {
        incidents.Clear();
        paths.Clear();
        warningPaths.Clear();
        metrics.Clear();
        staleWarnings.Clear();
        trackedAircraft.Clear();
        trackedKeys.Clear();
        ApproachConflictProtection.Reset();
        nextScan = 0;
        CollisionWarningIcon.Reset();
        if (weatherTone != null) UnityEngine.Object.Destroy(weatherTone);
        weatherTone = null;
    }
    internal static void ManualOverride(Aircraft a)
    {
        if (a == null) return;
        if (incidents.TryGetValue(a, out var entries)) foreach (var n in entries.Values) if(n.Kind!="APP") n.Manual = true;
    }
    internal static Incident Observe(Aircraft a, string id, string kind, string detail)
        => ObserveCore(a, id, kind, detail, true);

    private static Incident ObserveCore(Aircraft a, string id, string kind, string detail, bool playVoice)
    {
        if (a == null) return null;
        if (!incidents.TryGetValue(a, out var entries)) incidents[a] = entries = new();
        if (!entries.TryGetValue(id, out var n))
        {
            n = new Incident { Kind = kind }; entries[id] = n;
            var notice = a.GetComponent<SafetyNotice>(); if (notice == null) notice = a.gameObject.AddComponent<SafetyNotice>(); notice.Aircraft = a;
            if (kind == "TCAS") { if (playVoice && !(bool)(AudioReported.GetValue(a) ?? false)) a.aircraftVoiceAndSubtitles?.PlayTraffic(); }
            else if (kind == "GPWS") { if (playVoice) a.aircraftVoiceAndSubtitles?.PlayTerrain(); }
            else if(kind=="WX") PlayCautionTone(a.transform.position);
            Plugin.Log?.LogInfo(kind + " " + a.name + " " + detail);
        }
        n.Seen = Time.time; n.Detail = detail; return n;
    }
    internal static bool CollisionSourceActive(Aircraft a, GameObject source)
    {
        if (a == null || source == null || a.OnTheGround || Settings.DISABLE_TCAS || !incidents.TryGetValue(a, out var entries)) return false;
        foreach (var n in entries.Values)
        {
            if ((n.Kind != "TCAS" && n.Kind != "GPWS") || n.Source != source) continue;
            if (n.Kind == "GPWS" && CorridorForecast.ProtectedFromTerrain(a)) continue;
            if (n.Kind == "TCAS" && (a.IsHovering || (source.GetComponent<AircraftRef>() is AircraftRef reference
                && (reference.aircraft == null || reference.aircraft.OnTheGround || reference.aircraft.IsHovering || CorridorForecast.ClearedNow(a, reference.aircraft))))) continue;
            return true;
        }
        return false;
    }
    internal static void BindCollisionSource(Aircraft a, string id, GameObject source)
    {
        if (a == null || source == null || !incidents.TryGetValue(a, out var entries) || !entries.TryGetValue(id, out var n)) return;
        n.Source = source; n.HasSource = true;
        CollisionWarningSync.Ensure(a, source);
    }
    internal static void TrafficWarning(Aircraft a, Aircraft other, GameObject source, bool audioAlreadyPlayed)
    {
        if (a == null || other == null || Settings.DISABLE_TCAS || CorridorForecast.ClearedNow(a, other)) return;
        string id = "TCAS:" + other.GetInstanceID();
        ObserveCore(a, id, "TCAS", Callsign(other), !audioAlreadyPlayed);
        BindCollisionSource(a, id, source);
    }
    internal static void TerrainWarning(Aircraft a, GameObject source)
    {
        if (a == null || source == null || Settings.DISABLE_TCAS || CorridorForecast.ProtectedFromTerrain(a)) return;
        string id = "GPWS:" + source.GetInstanceID();
        // A native terrain warning still needs the shared icon when automatic
        // altitude control is unavailable (for example, during an approach).
        ObserveCore(a, id, "GPWS", "", false);
        Hazard(a, id, "GPWS", AltitudeLevel.High);
        BindCollisionSource(a, id, source);
    }
    private static AudioClip weatherTone;
    internal static void PrepareWarnings()
    {
        CollisionWarningIcon.GetSprite();
        if(weatherTone==null)
        {
            const int rate=22050;var samples=new float[rate/5];
            for(int i=0;i<samples.Length;i++)samples[i]=0.15f*Mathf.Sin(2*Mathf.PI*880*i/rate)*Mathf.Sin(Mathf.PI*i/samples.Length);
            weatherTone=AudioClip.Create("Safety caution",samples.Length,1,rate,false);weatherTone.SetData(samples,0);
        }
    }
    private static void PlayCautionTone(Vector3 position)
    {
        if (weatherTone == null) PrepareWarnings();
        AudioSource.PlayClipAtPoint(weatherTone,position);
    }
    internal static void Hazard(Aircraft a, string id, string kind, AltitudeLevel target)
    {
        if (Settings.DISABLE_TCAS || !AircraftState.GetAircraftStates(a, out var alt, out _, out _) || !alt.CanReceiveAltitudeCommand || alt.IsLanding()) return;
        var n = Observe(a,id,kind, target > alt.altitude_ ? "↑" : target < alt.altitude_ ? "↓" : "");
        if (!n.Manual)
        {
            alt.EmergencySetTargetAltitude(target, true);
            n.Resolving = alt.targetAltitude_ == target && alt.altitude_ != target;
        }
    }
    // Landing and resolution planning still need full paths. The 12 s warning
    // scan has its own cache and must never truncate a subsequent full query.
    private const int FullSamples = 600;
    private const int StepsPerSample = 10;
    internal static List<Vector3> Path(Aircraft a)
    {
        if (!paths.TryGetValue(a, out var cached)) paths[a] = cached = GeneratePath(a, FullSamples);
        return cached;
    }

    private static List<Vector3> WarningPath(Aircraft a)
    {
        if (paths.TryGetValue(a, out var cached) || warningPaths.TryGetValue(a, out cached)) return cached;
        int samples = Mathf.CeilToInt(WarningLeadTime / (Time.fixedDeltaTime * StepsPerSample)) + 1;
        return warningPaths[a] = GeneratePath(a, Mathf.Clamp(samples, 1, FullSamples));
    }

    private static List<Vector3> GeneratePath(Aircraft a, int samples)
    {
        var straight = StraightFlight.TryPath(a, samples);
        if (straight != null) return straight;
        object old = PathCache.GetValue(a);
        try { return Generate.Invoke(a, new object[] { samples }) as List<Vector3>; }
        finally { PathCache.SetValue(a, old); }
    }

    internal static bool Conflict(Aircraft a, Aircraft b, List<Vector3> aPath = null, AltitudeLevel? aTarget = null, AltitudeLevel? bTarget = null)
        => !float.IsPositiveInfinity(ConflictTime(a, b, aPath, aTarget, bTarget));

    internal static float ConflictTime(Aircraft a, Aircraft b, List<Vector3> aPath = null, AltitudeLevel? aTarget = null, AltitudeLevel? bTarget = null)
        => PredictConflict(a, b, aPath, aTarget, bTarget, warningOnly: false);

    internal static bool TrafficThreat(Aircraft a, Aircraft b)
        => PredictConflict(a, b, null, null, null, warningOnly: true) <= WarningLeadTime;

    private static float PredictConflict(Aircraft a, Aircraft b, List<Vector3> aPath, AltitudeLevel? aTarget, AltitudeLevel? bTarget, bool warningOnly)
    {
        const float clear = float.PositiveInfinity;
        if (a == null || b == null || a == b || a.OnTheGround || b.OnTheGround || SpecialFlights.Parallel(a,b)
            || !AircraftState.GetAircraftStates(a, out var aa, out _, out _)
            || !AircraftState.GetAircraftStates(b, out var ba, out _, out _)) return clear;
        var ca=CorridorForecast.For(a);
        var cb=CorridorForecast.For(b);
        if (ca==null && cb==null && CompanionMods.Separated(a,b)) return clear;
        if (warningOnly && ((ca?.Covers(WarningLeadTime)==true && cb==null) ||
            (cb?.Covers(WarningLeadTime)==true && ca==null))) return clear;
        if (aa.altitude_ < AltitudeLevel.Low || ba.altitude_ < AltitudeLevel.Low) return clear;
        if (ca?.Overlaps(cb) != true &&
            !AltitudeConflict.MayConflict(aa.altitude_, aTarget ?? aa.targetAltitude_, ba.altitude_, bTarget ?? ba.targetAltitude_))
            return clear;

        float tick = Time.fixedDeltaTime;
        if (!(tick > 0) || !(a.speed > 0) || !(b.speed > 0)) return clear;
        float av = a.speed * Aircraft.SpeedScale / tick;
        float bv = b.speed * Aircraft.SpeedScale / tick;
        if (!(av > 0) || !(bv > 0)) return clear;
        Vector3 ao = a.transform.position, bo = b.transform.position;
        if (warningOnly)
        {
            float speedA = ca == null ? av : Mathf.Max(av, a.targetSpeed * Aircraft.SpeedScale / tick);
            float speedB = cb == null ? bv : Mathf.Max(bv, b.targetSpeed * Aircraft.SpeedScale / tick);
            float reach = SafetyDistance + WarningLeadTime * (speedA + speedB);
            // Even direct head-on flight cannot close this distance in time.
            if (((Vector2)(ao - bo)).sqrMagnitude > reach * reach) return clear;
        }
        var pa = ca?.Points ?? aPath ?? (warningOnly ? WarningPath(a) : Path(a));
        var pb = cb?.Points ?? (warningOnly ? WarningPath(b) : Path(b));
        if (pa == null || pb == null || pa.Count == 0 || pb.Count == 0) return clear;
        // Different flight speeds and irregular landing polylines require distance sampling.
        // Caller-supplied preview lists can change in place. Never cache those.
        PathMetrics ma = ca==null && aPath == null ? Measure(a, pa, ao) : null;
        PathMetrics mb = cb==null ? Measure(b, pb, bo) : null;
        float limit = warningOnly ? WarningLeadTime : float.PositiveInfinity;
        float end = Mathf.Min(ca != null ? pa.Count*tick*StepsPerSample : ma == null ? Length(pa, ao) / av : ma.LengthTo(av * limit) / av,
            cb != null ? pb.Count*tick*StepsPerSample : mb.LengthTo(bv * limit) / bv);
        if (warningOnly) end = Mathf.Min(end, WarningLeadTime);
        if (!(end >= 0f) || float.IsInfinity(end)) return clear;
        // The boxes contain every measured segment, including a partial final one.
        // A drag preview can be mutated in place. Never reuse bounds for it.
        if (ma != null && mb != null && ma.SeparatedFrom(mb)) return clear;
        bool ordinary = ca == null && cb == null;
        var finalA = aTarget ?? aa.targetAltitude_;
        var finalB = bTarget ?? ba.targetAltitude_;
        bool steadyA = aa.altitude_ == finalA, steadyB = ba.altitude_ == finalB;
        float settledAt = AircraftAltitude.StepDuration * Math.Max(
            Math.Abs((int)finalA - (int)aa.altitude_), Math.Abs((int)finalB - (int)ba.altitude_));
        float step = tick * StepsPerSample;
        int ia = 0, ib = 0;
        float da = 0, db = 0;
        float earliest = 0f;
        for (float t = 0; ; )
        {
            if (t >= earliest)
            {
                bool upperA = ca?.Protected(t) == true, upperB = cb?.Protected(t) == true;
                bool settled = t >= settledAt;
                if (ordinary && settled && finalA != finalB) return clear;
                if (upperA == upperB && (upperA ||
                    (steadyA || settled ? finalA : aa.PredictAltitude(t, aTarget)) ==
                    (steadyB || settled ? finalB : ba.PredictAltitude(t, bTarget))))
                {
                    Vector2 x = ca?.At(ao,t) ?? Sample(pa, ao, av * t, ref ia, ref da, ma);
                    Vector2 y = cb?.At(bo,t) ?? Sample(pb, bo, bv * t, ref ib, ref db, mb);
                    float gap2 = (x - y).sqrMagnitude;
                    if (gap2 < SafetyDistance * SafetyDistance) return t;
                    // Ordinary polylines are sampled by distance. Even head-on
                    // they cannot close faster than av+bv. Keep the original
                    // float grid and a margin for interpolation roundoff.
                    if (ordinary)
                        earliest = t + (Mathf.Sqrt(gap2) - SafetyDistance - .001f) / (av + bv);
                }
            }
            // Include the exact last point when the path ends between samples.
            float next = Mathf.Min(t + step, end);
            if (next <= t) return clear;
            t = next;
        }
    }
    // The stock generator returns a fresh list each time. Cache distances,
    // never height decisions, and extend a short measurement for a full query.
    // Sample retains its original interpolation order and exact last point.
    internal sealed class PathMetrics
    {
        private List<Vector3> path;
        private Vector2 origin;
        private float[] segments = Array.Empty<float>();
        private int measured;
        private float distance;
        private float minX, maxX, minY, maxY;

        internal bool SeparatedFrom(PathMetrics other)
        {
            const float margin = SafetyDistance + .001f;
            return minX > other.maxX + margin || other.minX > maxX + margin
                || minY > other.maxY + margin || other.minY > maxY + margin;
        }

        internal void Bind(List<Vector3> points, Vector2 start)
        {
            if (ReferenceEquals(points, path))
            {
                if (start.x == origin.x && start.y == origin.y) return;
                // During one scan only the first leg of a fully measured path
                // moves. Re-sum in the original float order (a delta could
                // drift at the touchdown threshold). A box including the old
                // origin remains conservative for the TCAS rejection test.
                if (measured > 0 && measured == points.Count)
                {
                    origin = start;
                    if (start.x < minX) minX = start.x;
                    if (start.x > maxX) maxX = start.x;
                    if (start.y < minY) minY = start.y;
                    if (start.y > maxY) maxY = start.y;
                    segments[0] = Vector2.Distance(start, points[0]);
                    float sum = 0f;
                    for (int i = 0; i < measured; i++) sum += segments[i];
                    distance = sum;
                    return;
                }
            }
            path = points;
            origin = start;
            minX = maxX = start.x;
            minY = maxY = start.y;
            distance = 0f;
            measured = 0;
            if (segments.Length < points.Count) segments = new float[points.Count];
        }

        internal float LengthTo(float limit)
        {
            while (measured < path.Count && distance <= limit)
            {
                Vector2 previous = measured == 0 ? origin : (Vector2)path[measured - 1];
                Vector2 point = path[measured];
                if (point.x < minX) minX = point.x;
                if (point.x > maxX) maxX = point.x;
                if (point.y < minY) minY = point.y;
                if (point.y > maxY) maxY = point.y;
                float length = Vector2.Distance(previous, point);
                segments[measured++] = length;
                distance += length;
            }
            return distance;
        }

        internal float Segment(int index) => segments[index];
    }

    internal static PathMetrics Measure(Aircraft aircraft, List<Vector3> path, Vector2 origin)
    {
        if (!metrics.TryGetValue(aircraft, out var data)) metrics[aircraft] = data = new PathMetrics();
        data.Bind(path, origin);
        return data;
    }

    private static float Length(List<Vector3> p, Vector3 origin)
    { float d=0; foreach(var v in p) { d+=Vector2.Distance(origin,v);origin=v; } return d; }
    private static Vector2 Sample(List<Vector3> p, Vector3 origin, float distance, ref int i, ref float passed, PathMetrics data)
    {
        while(i<p.Count)
        {
            Vector3 previous=i==0?origin:p[i-1]; float length=data == null ? Vector2.Distance(previous,p[i]) : data.Segment(i);
            if(passed+length>=distance) return Vector2.Lerp(previous,p[i], length<=0?1:(distance-passed)/length);
            passed+=length;i++;
        }
        return p[p.Count-1];
    }
    internal static void Tick()
    {
        if (Time.timeScale <= 0 || Time.time < nextScan || LevelManager.Instance == null || AircraftManager.Instance == null) return;
        nextScan=Time.time+0.2f; paths.Clear(); warningPaths.Clear(); CorridorForecast.NewScan();
        var all=AircraftManager.GetAircraft(); if(all==null) return;
        if (!Settings.DISABLE_TCAS)
        {
            // One aircraft still needs terrain protection. Do not depend on paired traffic
            // scans or a previous native warning/command to discover a terrain hazard.
            Camera camera = null;
            foreach (var aircraft in all)
                if (AircraftState.GetAircraftState(aircraft, out var state) && state.aircraftAltitude_ != null
                    && (state.aircraftAltitude_.altitude_ != AltitudeLevel.High || state.aircraftAltitude_.targetAltitude_ != AltitudeLevel.High)
                    && state.aircraftAltitude_.CanReceiveAltitudeCommand && !state.aircraftAltitude_.IsLanding()
                    && AircraftViewport.IsVisible(aircraft, camera ??= Camera.main)
                    && !CorridorForecast.ProtectedFromTerrain(aircraft)
                    && TerrainForecast.MayReachTerrain(aircraft)
                    && TerrainForecast.TryFindHazard(aircraft, CorridorForecast.For(aircraft)?.Points ?? WarningPath(aircraft), out var terrain))
                {
                    Hazard(aircraft, "GPWS:" + terrain.gameObject.GetInstanceID(), "GPWS", AltitudeLevel.High);
                    BindCollisionSource(aircraft, "GPWS:" + terrain.gameObject.GetInstanceID(), terrain.gameObject);
                }
            // Prepare horizontal motion once per scan, after terrain checks.
            // TCAS resolutions change altitude only. A potential conflict still
            // goes through the original prediction and resolution in pair order.
            if (all.Length > 1)
            {
                if (motions.Length < all.Length) Array.Resize(ref motions, Math.Max(16, all.Length * 2));
                float ticks = WarningLeadTime / (Time.fixedDeltaTime * StepsPerSample);
                for (int i = 0; i < all.Length; ++i) motions[i] = new StraightFlight.Motion(all[i], ticks);
            }
            for(int i=0;i<all.Length;i++) for(int j=i+1;j<all.Length;j++)
            {
                if (motions[i].SafelyApart(motions[j])) continue;
                var a=all[i];var b=all[j];
                if(a==null||b==null||a.IsHovering||b.IsHovering||!TrafficThreat(a,b)) continue;
                string ak="TCAS:"+b.GetInstanceID(), bk="TCAS:"+a.GetInstanceID();
                var an=Observe(a,ak,"TCAS",Callsign(b));var bn=Observe(b,bk,"TCAS",Callsign(a));
                BindCollisionSource(a, ak, b.TCASPanel); BindCollisionSource(b, bk, a.TCASPanel);
                if(an.Manual||bn.Manual) continue;
                Resolve(a,b,all,an,bn);
            }
        }
        // The stock warning otherwise survives until trigger exit, even when altitude
        // separation already made its prediction safe. Keep its icons in sync as well.
        foreach (var aircraft in all)
        {
            if (aircraft == null) continue;
            var warnings = CollisionWarningSync.Warnings(aircraft);
            if (warnings == null || warnings.Count == 0) continue;
            foreach (var other in warnings.Keys)
            {
                if (other != null && other.GetComponent<AircraftRef>() is AircraftRef reference &&
                    (reference.aircraft == null || !TrafficThreat(aircraft, reference.aircraft)))
                    staleWarnings.Add(other);
            }
            foreach (var other in staleWarnings) aircraft.DisableVisualWarning(other);
            staleWarnings.Clear();
        }
        if (incidents.Count == 0) return;
        trackedAircraft.Clear();
        trackedAircraft.AddRange(incidents.Keys);
        foreach (var a in trackedAircraft)
        {
            if (a == null) { Remove(a); continue; }
            if (!incidents.TryGetValue(a, out var entries)) continue;
            trackedKeys.Clear();
            trackedKeys.AddRange(entries.Keys);
            foreach (var key in trackedKeys)
            {
                var incident=entries[key];
                if(incident.Resolving && !incident.Manual && AircraftState.GetAircraftState(a,out var state)
                    && (state.aircraftAltitude_.tcasAction_ == TCASAction.Climb || state.aircraftAltitude_.tcasAction_ == TCASAction.Descend)) incident.Seen=Time.time;
                if((Settings.DISABLE_TCAS && incident.Kind != "APP") || (incident.HasSource && incident.Source == null)
                    || Time.time-incident.Seen>(incident.Kind=="APP" ? 6f : 1f))
                {
                    entries.Remove(key);
                    if (incident.HasSource) CollisionWarningSync.Clear(a, incident.Source);
                }
            }
            if(entries.Count==0) incidents.Remove(a);
        }
        trackedAircraft.Clear();
        trackedKeys.Clear();
    }
    private static string Callsign(Aircraft a) => string.IsNullOrEmpty(a.callsign) ? a.name : a.callsign;

    private static void Resolve(Aircraft a,Aircraft b,Aircraft[] all,Incident an,Incident bn)
    {
        AircraftState.GetAircraftStates(a,out var aa,out _,out _); AircraftState.GetAircraftStates(b,out var ba,out _,out _);
        // A stable pair order plus least changed aircraft keeps decisions deterministic.
        for(int changed=1;changed<=2;changed++) for(int x=1;x<=3;x++) for(int y=1;y<=3;y++)
        {
            var at=(AltitudeLevel)x;var bt=(AltitudeLevel)y;
            if((at==aa.targetAltitude_?0:1)+(bt==ba.targetAltitude_?0:1)!=changed) continue;
            if((aa.IsLanding() && at!=aa.targetAltitude_) || (ba.IsLanding()&&bt!=ba.targetAltitude_)) continue;
            if(aa.tcasAction_==TCASAction.Disabled && at!=aa.targetAltitude_ || ba.tcasAction_==TCASAction.Disabled&&bt!=ba.targetAltitude_) continue;
            if(Conflict(a,b,null,at,bt)) continue;
            bool valid=true;
            foreach(var other in all) if(other!=null&&other!=a&&other!=b)
                if((at!=aa.targetAltitude_ && Conflict(a,other,null,at))||(bt!=ba.targetAltitude_ && Conflict(b,other,null,bt))) {valid=false;break;}
            if(!valid)continue;
            if(!an.Resolving && !bn.Resolving) PlayCautionTone(a.transform.position);
            if(at!=aa.targetAltitude_) {an.Resolving=true; aa.EmergencySetTargetAltitude(at); an.Detail=Callsign(b)+(at>aa.altitude_?" ↑":" ↓");}
            if(bt!=ba.targetAltitude_) {bn.Resolving=true; ba.EmergencySetTargetAltitude(bt); bn.Detail=Callsign(a)+(bt>ba.altitude_?" ↑":" ↓");}
            return;
        }
    }
}

internal sealed class SafetyNotice : MonoBehaviour
{
    internal Aircraft Aircraft;
    private TextMeshPro label;
    private SpriteRenderer collisionIcon;
    private bool trafficActive;
    private float trafficStarted;

    internal static bool TrafficBlink(float elapsed) => Mathf.Repeat(elapsed, 0.8f) < 0.4f;

    internal static string TextForNotices(IReadOnlyDictionary<string, SafetyDirector.Incident> notices)
    {
        if (notices == null || notices.Count == 0) return string.Empty;
        List<string> lines = null;
        foreach (var n in notices.Values)
            if (n.Kind != "APP" && n.Kind != "TCAS" && n.Kind != "GPWS")
            {
                string detail = n.Detail == "↑" ? ModLocalization.Get("controls.altitudeUp")
                    : n.Detail == "↓" ? ModLocalization.Get("controls.altitudeDown") : n.Detail;
                (lines ??= new List<string>()).Add(n.Kind + (n.Kind == "WX" ? " " + ModLocalization.Get("controls.weather") : "") + " " + detail
                    + (n.Manual ? "\n" + ModLocalization.Get("controls.manual") : ""));
            }
        return lines == null ? string.Empty : string.Join("\n", lines);
    }

    private void UpdateCollisionIcon(IReadOnlyDictionary<string, SafetyDirector.Incident> notices)
    {
        bool active = CollisionWarningSync.Visible(Aircraft);
        if (active && !trafficActive) trafficStarted = Time.unscaledTime;
        trafficActive = active;
        if (!active) { if (collisionIcon != null) collisionIcon.enabled = false; return; }
        var fuel = Aircraft.GetComponent<FuelGauge>()?.spriteRenderer_;
        if (collisionIcon == null)
        {
            var go = new GameObject("TCAS collision icon"); go.transform.SetParent(transform, false);
            collisionIcon = go.AddComponent<SpriteRenderer>(); collisionIcon.sprite = CollisionWarningIcon.GetSprite(); collisionIcon.color = Color.white;
            AircraftVisualSortingController.GetOrCreate(Aircraft)?.RegisterGaugeRenderers(new[] { collisionIcon });
        }
        collisionIcon.transform.rotation = Quaternion.identity;
        var goAround = Aircraft.GetComponent<GoAroundNotice>();
        GoAroundNotice.PlaceIcon(collisionIcon, fuel, goAround != null && goAround.WarningActive ? 1 : 0);
        collisionIcon.enabled = TrafficBlink(Time.unscaledTime - trafficStarted);
    }
    private void LateUpdate()
    {
        if(Aircraft==null) {Destroy(this);return;}
        var notices=SafetyDirector.Notices(Aircraft);
        UpdateCollisionIcon(notices);
        string text = TextForNotices(notices);
        if (string.IsNullOrEmpty(text))
        {
            if (label != null && !string.IsNullOrEmpty(label.text)) label.text = string.Empty;
            return;
        }
        if (label != null && label.text == text) return;
        if(label==null)
        {
            var go=new GameObject("Flight safety notice");go.transform.SetParent(transform,false);go.transform.localPosition=new Vector3(0,4f,-10);
            label=go.AddComponent<TextMeshPro>();label.fontSize=7f;label.alignment=TextAlignmentOptions.Center;label.rectTransform.sizeDelta=new Vector2(20,10);label.color=new Color(1,0.55f,0.15f);
            var source=GetComponentInChildren<TMP_Text>();if(source!=null&&source!=label) label.font=source.font;
            label.GetComponent<MeshRenderer>().sortingLayerName="Text";label.GetComponent<MeshRenderer>().sortingOrder=32000;
        }
        ChineseTypography.SetHudText(label,text,"Safety notice");
    }
    private void OnDestroy()
    {
        if(label!=null)Destroy(label.gameObject);
        if(collisionIcon!=null)Destroy(collisionIcon.gameObject);
    }
}
