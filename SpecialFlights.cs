using System;
using System.Collections.Generic;
using System.Reflection;
using HarmonyLib;

namespace MiniRealisticAirways;

// Soft dependency. Never load a second copy of BaseMod or patch its methods.
internal static class SpecialFlights
{
    private static Func<Aircraft, bool> transit, stopover, promote;
    private static Func<bool> enabled;
    private static Action<Aircraft> revokeTransit, revokeStopover;
    private static Func<TakeoffTask, string> waiting;
    private static Func<Aircraft, Aircraft, bool> parallel;
    private static Func<bool> tide;
    private static bool bound;

    internal static T Bind<T>(Type type, string name) where T : Delegate
    {
        try
        {
            var method = type?.GetMethod(name, BindingFlags.Public | BindingFlags.NonPublic | BindingFlags.Static);
            return method == null ? null : Delegate.CreateDelegate(typeof(T), method, false) as T;
        }
        catch (Exception e)
        {
            Plugin.Log?.LogWarning($"Optional flight query {name} unavailable: {e.Message}");
            return null;
        }
    }

    internal static void Bind(Assembly assembly)
    {
        if (bound) return;
        Type Find(string name) => assembly.GetType(assembly.GetName().Name + "." + name);
        var tr = Find("TransitFlightService");
        var so = Find("StopoverFlightService");
        transit = Bind<Func<Aircraft,bool>>(tr, "IsTransitAircraft");
        revokeTransit = Bind<Action<Aircraft>>(tr, "RevokeTransit");
        stopover = Bind<Func<Aircraft,bool>>(so, "IsStopoverAircraft");
        revokeStopover = Bind<Action<Aircraft>>(so, "RevokeStopover");
        promote = Bind<Func<Aircraft,bool>>(so, "TryPromoteInbound");
        enabled = Bind<Func<bool>>(Find("AllMapMechanicsService"), "IsStopoverEnabledForCurrentMap");
        waiting = Bind<Func<TakeoffTask,string>>(BaseModIdentity.Api(assembly), "GetStopoverCallsign");
        parallel = Bind<Func<Aircraft,Aircraft,bool>>(Find("ParallelApproachManager"), "AreInParallelApproach");
        tide = Bind<Func<bool>>(Find("BarraTideCompatibility"), "get_ShouldHold");
        bound = true;
        CorridorForecast.Bind(Find("AirCorridorManager"));
    }

    internal static bool IsTransit(Aircraft a) => transit?.Invoke(a) == true;
    internal static bool Parallel(Aircraft a, Aircraft b) => parallel?.Invoke(a,b) == true;
    internal static bool Flooded => MapManager.mapName == "Barra" && (tide == null || tide());

    internal static bool ReleasePrevious(Aircraft a, IncidentKind kind, bool passing, bool departing)
    {
        bool remove = (kind != IncidentKind.Fuel || departing) && stopover?.Invoke(a) == true;
        if ((passing && revokeTransit == null) || (remove && revokeStopover == null)) return false;
        if (passing) revokeTransit(a);
        if (remove) revokeStopover(a);
        return !IsTransit(a);
    }

    internal static void TryStopover(Aircraft a)
    {
        if (MapManager.gameMode == GameMode.SandBox || waiting == null || enabled?.Invoke() != true) return;
        // A failed promotion leaves a perfectly serviceable ordinary arrival.
        promote?.Invoke(a);
    }

    // The host enqueues completed arrivals in landing completion order, including
    // a full apron. A FIFO per callsign handles duplicates and delayed departures.
    private readonly struct Leg
    {
        internal readonly Weight Weight;
        internal readonly bool Serviced;
        internal Leg(AircraftState s) { Weight = s.aircraftType_.weight_; Serviced = s.incident != IncidentKind.None; }
    }
    private static readonly Dictionary<string, Queue<Leg>> transfers = new();
    internal static void Reset() => transfers.Clear();
    internal static void Complete(Aircraft a)
    {
        if (a == null || a.state != Aircraft.State.TouchedDown || a.direction != Aircraft.Direction.Inbound ||
            waiting == null || MapManager.gameMode == GameMode.SandBox || string.IsNullOrEmpty(a.callsign) ||
            stopover?.Invoke(a) != true || !AircraftState.GetAircraftState(a,out var state) ||
            state.transferred || state.aircraftType_ == null || GameOverManager.Instance?.GameOverFlag == true) return;
        state.transferred = true;
        if (!transfers.TryGetValue(a.callsign,out var q)) transfers[a.callsign] = q = new();
        q.Enqueue(new Leg(state));
    }

    internal static Weight WeightFor(TakeoffTask task)
    {
        var id = waiting?.Invoke(task);
        if (string.IsNullOrEmpty(id) || !transfers.TryGetValue(id,out var q)) return BaseAircraftType.RandomWeight();
        var leg = q.Dequeue();
        if (q.Count == 0) transfers.Remove(id);
        if (leg.Serviced)
        {
            task.gameObject.AddComponent<ServicedDeparture>();
            task.AircraftCreateEvent.AddListener(MarkServiced);
        }
        return leg.Weight;
    }

    private static void MarkServiced(Aircraft a)
    {
        if (AircraftState.GetAircraftState(a,out var state)) state.serviced = true;
    }
}
