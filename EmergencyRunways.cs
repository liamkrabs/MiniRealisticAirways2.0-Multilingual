using System.Collections.Generic;
using System.Reflection;
using System.Reflection.Emit;
using HarmonyLib;

namespace MiniRealisticAirways;

// Replace only the reads used for the current pointer. Never toggle shared
// Runway.Disable* flags, even for one frame or during a nested preview.
[HarmonyPatch]
internal static class EmergencyRunways
{
    internal static bool Closed(Runway runway) =>
        SpecialFlights.Flooded || RunwayClose.IsRunwayClosed(runway);

    // The aircraft does not exist yet during takeoff selection. The stock
    // generator reserves exactly the next outbound slot and gives VIP priority.
    internal static bool Reserved(TakeoffTask task)
    {
        var manager = AircraftManager.Instance;
        return FlightSession.Running && task != null && manager != null &&
            manager.AircraftTOGenCount + 1 == manager.NextGenEMAircraftCount &&
            manager.AircraftGenCount + 1 != manager.NextGenVIPAircraftCount &&
            task.GetComponent<ServicedDeparture>() == null;
    }

    private static bool Land(bool blocked, Runway runway, Aircraft a) =>
        !FlightSession.Running ? blocked : Closed(runway) || (blocked && !FlightIncidents.Urgent(a));
    private static bool TakeOff(bool blocked, Runway runway, TakeoffTask task) =>
        !FlightSession.Running ? blocked : Closed(runway) || (blocked && !Reserved(task));

    private static bool StartLanding(Runway r, Aircraft a) => Land(r.DisablePILSStart,r,a);
    private static bool EndLanding(Runway r, Aircraft a) => Land(r.DisablePILSEnd,r,a);
    private static bool StartDeparture(Runway r, TakeoffTask t) => TakeOff(r.DisableTakeoffStart,r,t);
    private static bool EndDeparture(Runway r, TakeoffTask t) => TakeOff(r.DisableTakeoffEnd,r,t);

    private static IEnumerable<MethodBase> TargetMethods()
    {
        yield return AccessTools.Method(typeof(Aircraft), "RunwayDetection");
        yield return AccessTools.Method(typeof(TakeoffTask), "FindNearestTakeoffPoint");
    }

    private static IEnumerable<CodeInstruction> Transpiler(IEnumerable<CodeInstruction> instructions)
    {
        foreach (var code in instructions)
        {
            if (code.opcode == OpCodes.Ldfld && code.operand is FieldInfo f && f.DeclaringType == typeof(Runway))
            {
                string name = f.Name switch
                {
                    nameof(Runway.DisablePILSStart) => nameof(StartLanding),
                    nameof(Runway.DisablePILSEnd) => nameof(EndLanding),
                    nameof(Runway.DisableTakeoffStart) => nameof(StartDeparture),
                    nameof(Runway.DisableTakeoffEnd) => nameof(EndDeparture),
                    _ => null
                };
                if (name != null)
                {
                    yield return new CodeInstruction(OpCodes.Ldarg_0).MoveLabelsFrom(code);
                    yield return new CodeInstruction(OpCodes.Call, AccessTools.Method(typeof(EmergencyRunways),name));
                    continue;
                }
            }
            yield return code;
        }
    }
}

internal sealed class ServicedDeparture : UnityEngine.MonoBehaviour { }

// Paris reports the soft-use offence synchronously on the first touchdown /
// takeoff step. Do not grant stock EM scoring or exempt airspace incursions.
[HarmonyPatch(typeof(RestrictedAreaManager), "AreaEnter")]
internal static class RunwayUsePenalty
{
    [System.ThreadStatic] internal static Aircraft Operating;
    private static bool Prefix(Aircraft __0)
    {
        if (!FlightSession.Running || __0 == null || MapManager.mapName != "Paris") return true;
        bool landing = __0.state == Aircraft.State.TouchedDown && Operating == __0;
        bool departing = __0.state == Aircraft.State.TakingOff && __0.takeOffRunway != null;
        return !(landing || departing) || !(__0.isEmergency || FlightIncidents.Urgent(__0) ||
            (departing && FlightIncidents.Reserved(__0)));
    }
}
