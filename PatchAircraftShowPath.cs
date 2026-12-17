using System.Collections.Generic;
using HarmonyLib;
using UnityEngine;

namespace MiniRealisticAirways;

// The drag arrow owns the takeoff preview until the aircraft reaches Low.
// Decide before the optional Base Mod starts the generic line animation.
[HarmonyPatch(typeof(Aircraft), "ShowPath", new[] { typeof(List<Vector3>), typeof(bool) })]
internal static class PatchAircraftShowPath
{
    [HarmonyPriority(Priority.First)]
    private static bool Prefix(Aircraft __instance)
    {
        return !FlightSession.Enabled || __instance == null || __instance.direction != Aircraft.Direction.Outbound
            || !AircraftState.GetAircraftState(__instance, out var state)
            || state.aircraftAltitude_ == null || !state.aircraftAltitude_.IsDeparturePending;
    }
}
