using HarmonyLib;
using DG.Tweening;
using UnityEngine;

namespace MiniRealisticAirways;

internal sealed class TakeoffOrders : MonoBehaviour
{
    internal Aircraft Aircraft;
    internal Waypoint Waypoint;
    internal float Heading;
    internal bool HasRoute;
    internal SpeedLevel? Speed;
    internal static bool ApplyingPresets { get; private set; }
    internal static bool Pending(Aircraft a) => FlightSession.Enabled && a != null && a.direction == global::Aircraft.Direction.Outbound && a.state == global::Aircraft.State.TakingOff;
    internal static TakeoffOrders Get(Aircraft a)
    {
        var result = a.GetComponent<TakeoffOrders>();
        if (result == null) result = a.gameObject.AddComponent<TakeoffOrders>();
        result.Aircraft = a; return result;
    }
    internal static void Apply(Aircraft a)
    {
        var orders = a.GetComponent<TakeoffOrders>(); if (orders == null) return;
        ApplyingPresets = true;
        try
        {
            if (orders.HasRoute)
            {
                if (orders.Waypoint is WaypointAutoHover hover) a.SetVectorTo(hover);
                else if (orders.Waypoint is PlaceableWaypoint placeable) a.SetVectorTo(placeable);
                else if (orders.Waypoint != null) a.SetVectorTo(orders.Waypoint.transform);
                else a.SetFlyHeading(orders.Heading);
            }
            if (orders.Speed.HasValue && AircraftState.GetAircraftState(a, out var state)) state.aircraftSpeed_?.SetTargetSpeed(orders.Speed.Value);
        }
        finally { ApplyingPresets = false; Destroy(orders); }
    }
    private void LateUpdate()
    {
        if (Aircraft == null || (!Pending(Aircraft) && Aircraft.OnTheGround)) { Destroy(this); return; }
    }
}

[HarmonyPatch(typeof(Aircraft), "OnPointDown")]
internal static class TakeoffBeginCommand
{
    private static bool Prefix(Aircraft __instance)
    {
        return !TakeoffOrders.Pending(__instance) || FlightInputContext.CanFly;
    }
    private static System.Collections.Generic.IEnumerable<CodeInstruction> Transpiler(System.Collections.Generic.IEnumerable<CodeInstruction> instructions)
        => TakeoffProcessCommand.RemoveTakeoffGate(instructions);
}

[HarmonyPatch(typeof(Aircraft), "OnPointUp", new[] { typeof(bool) })]
internal static class TakeoffFinishCommand
{
    [HarmonyPriority(Priority.First)]
    private static bool Prefix(Aircraft __instance)
    {
        if (!TakeoffOrders.Pending(__instance)) return true;
        if (__instance.inCommand && Aircraft.CurrentCommandingRunway == null && __instance.Arrow != null && __instance.Arrow.activeSelf)
        {
            var orders = TakeoffOrders.Get(__instance);
            orders.Waypoint = Aircraft.CurrentCommandingWaypoint;
            orders.Heading = Mathf.Round((90f - __instance.Arrow.transform.eulerAngles.z + 360f) % 360f / 5f) * 5f;
            orders.HasRoute = true;
        }
        __instance.inCommand = false;
        if (__instance.Arrow != null) __instance.Arrow.SetActive(false);
        // Match the stock release animation without committing the clearance yet.
        if (__instance.PannelCommandBoarder != null)
        {
            var border = __instance.PannelCommandBoarder;
            border.transform.DOKill();
            border.transform.DOScale(0.5f, 0.1f).SetLink(border).SetUpdate(isIndependentUpdate: true).OnComplete(() =>
            {
                if (border != null) border.GetComponent<SpriteRenderer>().enabled = false;
            });
        }
        Aircraft.CurrentCommandingAircraft = null; Aircraft.CurrentCommandingWaypoint = null; Aircraft.CurrentCommandingRunway = null;
        foreach (var w in WaypointManager.Instance.GetAllWaypoints()) if (w != null) w.ShowBoarder = false;
        foreach (var r in Runway.Runways) if (r != null) r.ShowBoarder = false;
        return false;
    }
}

// Preserve the stock takeoff veto unless a realistic session was chosen.
// Switching the value on the evaluation stack avoids patching/unpatching on every flight.
[HarmonyPatch(typeof(Aircraft), "ProcessCommand")]
internal static class TakeoffProcessCommand
{
    private static System.Collections.Generic.IEnumerable<CodeInstruction> Transpiler(System.Collections.Generic.IEnumerable<CodeInstruction> instructions)
        => RemoveTakeoffGate(instructions);

    internal static int TakeoffGate() => FlightSession.Enabled ? -1 : (int)Aircraft.State.TakingOff;

    internal static System.Collections.Generic.IEnumerable<CodeInstruction> RemoveTakeoffGate(System.Collections.Generic.IEnumerable<CodeInstruction> instructions)
    {
        var codes=new System.Collections.Generic.List<CodeInstruction>(instructions);
        var state=typeof(Aircraft).GetField(nameof(Aircraft.state));int changed=0;
        for(int i=1;i+1<codes.Count;i++)
            if(codes[i-1].LoadsField(state) && codes[i].LoadsConstant((int)Aircraft.State.TakingOff)
                && (codes[i+1].opcode==System.Reflection.Emit.OpCodes.Beq || codes[i+1].opcode==System.Reflection.Emit.OpCodes.Beq_S
                    || codes[i+1].opcode==System.Reflection.Emit.OpCodes.Bne_Un || codes[i+1].opcode==System.Reflection.Emit.OpCodes.Bne_Un_S))
            {
                codes[i] = new CodeInstruction(System.Reflection.Emit.OpCodes.Call,
                    typeof(TakeoffProcessCommand).GetMethod(nameof(TakeoffGate), System.Reflection.BindingFlags.Static | System.Reflection.BindingFlags.NonPublic))
                    .WithLabels(codes[i].labels).WithBlocks(codes[i].blocks);
                changed++;
            }
        if(changed!=1)throw new System.InvalidOperationException("Takeoff pointer gate changed: "+changed);
        return codes;
    }
}

// Keep radio audio, while deferred preset execution only updates the flight icons/path.
[HarmonyPatch]
internal static class TakeoffPresetSubtitles
{
    private static System.Collections.Generic.IEnumerable<System.Reflection.MethodBase> TargetMethods()
    {
        foreach (string name in new[] { "SetFlyHeading", "SetVectorToWaypoint", "SetVectorToDestination" })
            yield return AccessTools.Method(typeof(SubtitlesManager), name);
    }
    private static bool Prefix() => !TakeoffOrders.ApplyingPresets && !PatchLandCoroutine.ApplyingGoAroundRoute;
}
