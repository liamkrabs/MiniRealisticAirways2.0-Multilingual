using System;
using System.Collections.Generic;
using System.Reflection;
using System.Runtime.CompilerServices;
using HarmonyLib;
using UnityEngine;

namespace MiniRealisticAirways;

// A protected interval is independent of the underlying low/normal/high
// transition. Never advance the live route: Steer mutates a value-type copy.
internal sealed class CorridorForecast
{
    private const float Never = float.PositiveInfinity;
    private float enter = Never, leave = Never;
    private readonly List<Vector3> points = new(600);
    internal bool Protected(float t) => t >= enter && t < leave;
    internal bool Overlaps(CorridorForecast other) => other != null &&
        Mathf.Max(enter,other.enter) < Mathf.Min(leave,other.leave);
    internal bool Covers(float horizon) => enter <= 0 && leave > horizon;
    internal List<Vector3> Points => points;
    internal Vector2 At(Vector3 origin, float time)
    {
        float index=time / (10f*Time.fixedDeltaTime);
        int i=Mathf.FloorToInt(index);
        if (i >= points.Count) return points[points.Count-1];
        return Vector2.Lerp(i==0 ? origin : points[i-1],points[i],index-i);
    }
    private static Func<Aircraft,CorridorForecast,bool> predict;
    private static HashSet<Aircraft> active;
    private static readonly Dictionary<Aircraft,CorridorForecast> cache = new();
    private static readonly Stack<CorridorForecast> reuse = new();
    private static Func<object> states;
    private static float climb, delay;
    private static readonly AccessTools.FieldRef<Aircraft,float> Gain =
        AccessTools.FieldRefAccess<Aircraft,float>("speedFactor");
    private static readonly AccessTools.FieldRef<Aircraft,float> Acceleration =
        AccessTools.FieldRefAccess<Aircraft,float>("acceleration");

    internal static bool Assigned(Aircraft a) => active != null && active.Count != 0 && active.Contains(a);
    internal static void Reset() { cache.Clear(); reuse.Clear(); }
    internal static void NewScan()
    {
        foreach (var item in cache.Values) if (item != null) reuse.Push(item);
        cache.Clear();
    }
    internal static void Invalidate(Aircraft a)
    {
        if (cache.TryGetValue(a,out var old))
        {
            if (old != null) reuse.Push(old);
            cache.Remove(a);
        }
    }
    internal static CorridorForecast For(Aircraft a)
    {
        if (predict == null || active.Count == 0 || !active.Contains(a)) return null;
        if (cache.TryGetValue(a,out var existing))
        {
            // Handle manual cancellation or segment removal between scans.
            if ((existing?.Protected(0) == true) == CompanionMods.IsCruising(a)) return existing;
            Invalidate(a);
        }
        var item = reuse.Count != 0 ? reuse.Pop() : new CorridorForecast();
        item.enter = item.leave = Never;
        item.points.Clear();
        try
        {
            if (predict(a,item)) return cache[a] = item;
        }
        catch (Exception e)
        {
            predict = null;
            Plugin.Log?.LogWarning("Corridor forecast disabled: " + e.GetBaseException().Message);
        }
        reuse.Push(item);
        return cache[a] = null;
    }

    internal static bool ClearedNow(Aircraft a,Aircraft b)
    {
        if (SpecialFlights.Parallel(a,b)) return true;
        if (!CompanionMods.Separated(a,b)) return false;
        var first = For(a);
        var second = For(b);
        if (first == null && second == null) return true;
        return (first?.Covers(SafetyDirector.WarningLeadTime) == true && second == null)
            || (second?.Covers(SafetyDirector.WarningLeadTime) == true && first == null);
    }

    internal static bool ProtectedFromTerrain(Aircraft a) =>
        For(a)?.Covers(SafetyDirector.WarningLeadTime) ?? CompanionMods.AboveTerrain(a);

    private delegate float Step<T>(ref T route, Vector2 pos, float heading, float gain, float ticks, Matrix4x4 view);
    private delegate bool Flag<T>(ref T route);
    private delegate U Segment<T,U>(ref T route);

    internal static void Bind(Type manager)
    {
        if (manager == null) return;
        try
        {
            var field = AccessTools.Field(manager,"FlightStates");
            var type = manager.GetNestedType("CorridorFlightState", BindingFlags.NonPublic);
            var route = AccessTools.Field(type,"Route").FieldType;
            if (!route.IsValueType) return;
            var segment = AccessTools.Property(route,"Segment").PropertyType;
            var constants = manager.Assembly.GetType(manager.Namespace+".AirCorridorSettingsData");
            float Constant(string name) => (float)AccessTools.Field(constants,name).GetRawConstantValue();
            climb = Constant("TransitionDuration");
            delay = Constant("DescendStartDelay");
            active = (HashSet<Aircraft>)AccessTools.Field(manager,"ActiveCorridorAircraft").GetValue(null);
            states = () => field.GetValue(null);
            AccessTools.Method(typeof(CorridorForecast),nameof(BindTyped))
                .MakeGenericMethod(type,route,segment).Invoke(null,null);
        }
        catch (Exception e) { Plugin.Log?.LogWarning("Optional corridor detail unavailable: "+e.GetBaseException().Message); }
    }

    private static void BindTyped<S,T,U>() where S:class where T:struct where U:UnityEngine.Object
    {
        var route = AccessTools.FieldRefAccess<S,T>("Route");
        var timer = AccessTools.FieldRefAccess<S,float>("Timer");
        var phase = AccessTools.Field(typeof(S),"Phase");
        var steer = (Step<T>)AccessTools.Method(typeof(T),"Steer",
            new[]{typeof(Vector2),typeof(float),typeof(float),typeof(float),typeof(Matrix4x4)})
            .CreateDelegate(typeof(Step<T>));
        Flag<T> Read(string name) => (Flag<T>)AccessTools.PropertyGetter(typeof(T),name).CreateDelegate(typeof(Flag<T>));
        var onTrack=Read("OnTrack");
        var past=Read("PastExit");
        var segment=(Segment<T,U>)AccessTools.PropertyGetter(typeof(T),"Segment").CreateDelegate(typeof(Segment<T,U>));
        predict = (a,f) =>
        {
            var table=(ConditionalWeakTable<Aircraft,S>)states();
            if (!table.TryGetValue(a,out var snapshot)) return false;
            string mode=phase.GetValue(snapshot).ToString();
            if (mode != "Cruising" && mode != "Approaching" && mode != "Climbing") return false;
            T copy=route(snapshot);
            if (segment(ref copy)==null) return false;
            float elapsed=timer(snapshot);
            if (mode=="Cruising") f.enter=0;
            if (mode=="Climbing") f.enter=Mathf.Max(0,climb-elapsed);
            bool exited=past(ref copy);
            if (exited) f.leave=Mathf.Max(0,f.enter+delay-(mode=="Cruising"?elapsed:0));
            var cam=Camera.main;
            var view=cam!=null ? cam.projectionMatrix*cam.worldToCameraMatrix : Matrix4x4.identity;
            float heading=a.heading, gain=Gain(a), speed=a.speed, acceleration=Acceleration(a);
            var origin=a.transform.position;
            Vector2 pos=origin;
            float dt=Time.fixedDeltaTime;
            if (!(dt>0f) || !(speed>0f)) return false;
            // The stock predictor uses ten physics ticks per sample. Extend the
            // prediction beyond the last leg for post-descent conflict checks.
            for (int i=0;i<600;i++)
            {
                float t=i*10*dt;
                if (!exited)
                {
                    heading=steer(ref copy,pos,heading,gain,10f,view);
                    if (float.IsInfinity(f.enter) && onTrack(ref copy)) f.enter=t+climb;
                    if (past(ref copy))
                    {
                        exited=true;
                        f.leave=Mathf.Max(f.enter,t)+delay;
                    }
                }
                float rad=heading*Mathf.Deg2Rad;
                pos+=new Vector2(Mathf.Sin(rad),Mathf.Cos(rad))*(speed*Aircraft.SpeedScale*10f);
                speed=Mathf.MoveTowards(speed,a.targetSpeed,acceleration*10f);
                f.points.Add(new Vector3(pos.x,pos.y,origin.z));
            }
            return true;
        };
    }
}
