using System.Collections.Generic;
using EventDirector;
using HarmonyLib;
using UnityEngine;

namespace MiniRealisticAirways;

// Owns the two former timed aircraft slots and the stock EM departure slot.
// Keep the same Aircraft on conversion: no second spawn, traffic count or
// inbound lottery. A corridor assignment is keyed by this exact instance.
internal static class FlightIncidents
{
    private static readonly Queue<Aircraft> pending = new();
    private static readonly Dictionary<Aircraft,IncidentKind> reservedKinds = new();
    private static readonly AccessTools.FieldRef<Aircraft, bool> Exited =
        AccessTools.FieldRefAccess<Aircraft, bool>("reachExit");
    private static readonly System.Action<Aircraft> SetColor =
        AccessTools.MethodDelegate<System.Action<Aircraft>>(AccessTools.Method(typeof(Aircraft), "SetColor"));
    private static float nextAllowed;
    private static IncidentKind timed;
    private static int lastDispatch = -1;
    private static Aircraft hudsonFlight;

    // AWE1549 reserves an aircraft at takeoff, several seconds before the
    // controller and EM label appear. Keep the reservation local to this scene.
    [HarmonyPatch(typeof(AWE1549), "SelectAC")]
    private static class HudsonSelection
    {
        private static void Postfix(AWE1549 __instance) => hudsonFlight = __instance.EventAircraft;
    }

    internal static bool IsScripted(Aircraft a) =>
        ReferenceEquals(a, hudsonFlight) || MiniAirways.Presentation.AircraftLabels.IsStoryFlight(a);

    internal static void Reset()
    {
        hudsonFlight = null;
        pending.Clear();
        reservedKinds.Clear();
        nextAllowed = 0;
        lastDispatch = -1;
        timed = IncidentKind.None;
        SpecialFlights.Reset();
        CorridorForecast.Reset();
        FuelFailure.Reset();
    }

    internal static bool Reserved(Aircraft a) =>
        pending.Contains(a) && (!AircraftState.GetAircraftState(a,out var state) || !state.serviced);
    internal static void QueueDeparture(Aircraft a) => pending.Enqueue(a);

    internal static bool RequestTimed()
    {
        if (!FlightSession.Running || Settings.DISABLE_EVENTS) return false;
        if (timed != IncidentKind.None || AircraftManager.Instance == null) return false;
        timed = Draw();
        return true;
    }

    internal static void StopNewEvents()
    {
        timed = IncidentKind.None;
        // Return unconsumed native slots to ordinary EM handling, never
        // reroll an active flight or reset an existing fuel clock.
        nextAllowed = 0;
    }

    internal static void Tick()
    {
        if ((pending.Count == 0 && timed == IncidentKind.None) || Time.timeScale <= 0 ||
            Time.time < nextAllowed || Time.frameCount == lastDispatch ||
            AircraftManager.Instance == null || GameOverManager.Instance?.GameOverFlag == true) return;
        lastDispatch = Time.frameCount;
        while (pending.Count != 0)
        {
            var a = pending.Peek();
            if (a == null || a.state == Aircraft.State.Crashed || Exited(a))
            {
                if (!ReferenceEquals(a,null)) reservedKinds.Remove(a);
                pending.Dequeue();
                continue;
            }
            if (a.state == Aircraft.State.TakingOff) return;
            // Aircraft.Update and this Update may run in either order on liftoff.
            if (!a.OnTheGround && a.direction == Aircraft.Direction.Outbound &&
                AircraftState.GetAircraftState(a, out var departure) && departure.aircraftAltitude_ != null &&
                departure.aircraftAltitude_.altitude_ == AltitudeLevel.Ground) return;
            pending.Dequeue();
            if (!reservedKinds.TryGetValue(a,out var kind))
                kind = Settings.DISABLE_EVENTS ? IncidentKind.Emergency : Draw();
            else
            {
                reservedKinds.Remove(a);
                if (Settings.DISABLE_EVENTS) continue;
            }
            if (!Eligible(a, kind, out var state)) continue;
            if (Assign(state, kind))
            {
                nextAllowed = Time.time + IncidentRules.Cooldown;
                return;
            }
        }
        if (timed == IncidentKind.None || Settings.DISABLE_EVENTS) return;
        var ticket = timed;
        Aircraft selected = null;
        int count = 0;
        foreach (var a in AircraftManager.GetAircraft())
        {
            if (!Eligible(a, ticket, out _, allowRoll:true)) continue;
            // Do not steal a departure selected for an upcoming stock slot.
            if (pending.Contains(a)) continue;
            if (Random.Range(0, ++count) == 0) selected = a;
        }
        if (selected == null || (selected.state != Aircraft.State.TakingOff &&
            (!AircraftState.GetAircraftState(selected, out var flight) || !Assign(flight,ticket))))
        {
            nextAllowed = Time.time + 1f;
            return;
        }
        if (selected.state == Aircraft.State.TakingOff)
        {
            // Keep the sampled incident until wheels-up. No second draw.
            pending.Enqueue(selected);
            reservedKinds[selected]=ticket;
        }
        else nextAllowed = Time.time + IncidentRules.Cooldown;
        timed = IncidentKind.None;
    }

    private static IncidentKind Draw() => IncidentRules.Draw(Random.Range(0,100),
        AircraftManager.Instance.NextGenEMAircraftCount >= 0);

    private static bool Eligible(Aircraft a, IncidentKind kind, out AircraftState state, bool allowRoll = false)
    {
        state = null;
        if (a == null || a.mainMenuMode || IsScripted(a) || a.isEmergency ||
            a.state == Aircraft.State.Crashed || a.state == Aircraft.State.TouchedDown ||
            (!allowRoll && a.OnTheGround) || Exited(a) ||
            a.commandBehaviour == CommandBehaviour.Ignore || a.commandBehaviour == CommandBehaviour.Reject ||
            a.commandBehaviour == CommandBehaviour.ReceiveButNotFollow ||
            !AircraftState.GetAircraftState(a, out state) || state.aircraftAltitude_ == null ||
            state.aircraftType_ == null || state.aircraftSpeed_ == null || (!allowRoll && state.aircraftAltitude_.altitude_ < AltitudeLevel.Low) ||
            state.incident != IncidentKind.None || state.serviced) return false;
        int remaining = state.aircraftType_.percentFuelLeft_;
        return remaining < 0 || remaining > (kind == IncidentKind.Fuel ? 40 : 20);
    }

    internal static bool Assign(AircraftState state, IncidentKind kind)
    {
        if (!FlightSession.Running || state == null || kind == IncidentKind.None) return false;
        var a = state.aircraft_;
        if (!Eligible(a, kind, out var own) || own != state) return false;
        bool outbound = a.direction == Aircraft.Direction.Outbound;
        bool transit = SpecialFlights.IsTransit(a);
        if (!SpecialFlights.ReleasePrevious(a, kind, transit, outbound)) return false;

        state.incident = kind;
        bool wasVip = a.isVIP;
        if (wasVip)
        {
            a.isVIP = false;
            if (kind != IncidentKind.Emergency) a.regularEventRewardRemaining = 0;
        }
        if (outbound || transit)
        {
            if (outbound)
            {
                var manager = AircraftManager.Instance;
                manager.Unregister(a);
                a.direction = Aircraft.Direction.Inbound;
                manager.Register(a);
                if (manager.InboundRoot != null) a.transform.SetParent(manager.InboundRoot.transform, true);
                if (a.statistics != null) a.statistics.direction = a.direction;
                if (a.VerticalStrip != null) a.VerticalStrip.SetActive(false);
                if (a.HorizontalStrip != null) a.HorizontalStrip.SetActive(false);
                var prefab = manager.AircraftLandPrefab == null ? null : manager.AircraftLandPrefab.GetComponent<Aircraft>();
                if (prefab != null)
                {
                    a.shapeCode = prefab.shapeCode;
                    UseArrivalFrame(a.Panel, prefab.Panel);
                    UseArrivalFrame(a.PannelCommandBoarder, prefab.PannelCommandBoarder);
                }
                a.colorCode = ColorCode.Option.Gray;
                SetColor(a);
            }
            a.HARWCurWP = null;
            a.NextWayPoint = null;
            a.NextWayPointPos = Vector3.zero;
            a.IsHovering = false;
            a.state = Aircraft.State.Flying;
            a.targetManualHeading = a.heading;
            a.manualTurn = false;
        }
        if (IncidentRules.NeedsStopover(kind, outbound, transit))
            SpecialFlights.TryStopover(a);

        var type = state.aircraftType_;
        type.percentFuelLeft_ = IncidentRules.CapFuel(type.percentFuelLeft_, kind);
        if (outbound) type.StartFuel();
        if (kind == IncidentKind.Engine) state.aircraftAltitude_.tcasAction_ = TCASAction.Disabled;
        if (kind == IncidentKind.Emergency)
        {
            // A VIP already owns the stock reward countdown. Starting it
            // twice would both accelerate the decay and double-write the label.
            if (wasVip) a.isEmergency = true;
            else a.SetupRegularEvent(RegularEventManager.RegularEventType.Emergency);
        }
        SafetyDirector.InvalidatePath(a);
        type.RefreshIncident();
        var events = Plugin.eventManager_;
        if (events != null)
        {
            var speaker = events.GetComponent<EngineOut>() ?? events.gameObject.AddComponent<EngineOut>();
            speaker.Announce(state, kind);
        }
        Plugin.Log?.LogInfo($"Incident {kind}: {a.callsign} ({type.weight_})");
        return true;
    }

    // The departure circle is a simple sprite. The inbound diamond is
    // nine-sliced and rotated. A texture-only swap collapses its bounds,
    // pulling the number, status, selection and gauges onto the aircraft.
    private static void UseArrivalFrame(GameObject target, GameObject source)
    {
        if (target == null || source == null) return;
        var panel = target.GetComponent<SpriteRenderer>();
        var template = source.GetComponent<SpriteRenderer>();
        if (panel == null || template == null || template.sprite == null) return;
        panel.sprite = template.sprite;
        panel.drawMode = template.drawMode;
        if (template.drawMode != SpriteDrawMode.Simple) panel.size = template.size;
        var scale = template.transform.localScale;
        scale.z = panel.transform.localScale.z;
        panel.transform.localScale = scale;
        panel.transform.localRotation = template.transform.localRotation;
    }

    internal static bool Urgent(Aircraft a) =>
        a != null && FlightSession.Running && (a.isEmergency ||
        (AircraftState.GetAircraftState(a, out var state) && state.aircraftType_ != null &&
         IncidentRules.Urgent(state.incident, state.aircraftType_.percentFuelLeft_, false)));
}

[HarmonyPatch(typeof(AircraftManager), "SetupEMAircraft")]
internal static class NativeEmergencySlot
{
    [HarmonyPriority(Priority.First)]
    private static bool Prefix(Aircraft aircraft)
    {
        if (!FlightSession.Running || Settings.DISABLE_EVENTS || aircraft == null) return true;
        FlightIncidents.QueueDeparture(aircraft);
        return false;
    }
}
