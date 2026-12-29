using System;
using HarmonyLib;

namespace MiniRealisticAirways;

// Route preview must never issue a clearance. The actual Land call is the commit point.
[HarmonyPatch(typeof(Aircraft), "TrySetupLanding", new[] { typeof(Runway), typeof(bool) })]
internal static class PatchTrySetupLanding
{
    private static bool Prefix(Runway runway, bool doLand, Aircraft __instance, out TurnSpeedScope __state)
    {
        __state = TurnSpeedScope.Enter(__instance);
        if (!FlightSession.Enabled) return true;
        if (TakeoffOrders.Pending(__instance)) return false;
        var target = runway ? runway : Aircraft.CurrentCommandingRunway;
        if (target == null) return true;
        var start = __instance.GetClosestRunwayPoint(target);
        bool restricted = start == (UnityEngine.Vector2)target.PILSStart.position
            ? target.DisablePILSStart : target.DisablePILSEnd;
        if (!EmergencyRunways.Closed(target) && (!restricted || FlightIncidents.Urgent(__instance))) return true;
        if (doLand) AudioManager.instance?.PlayCanNotComply();
        return false;
    }
    private static void Postfix(ref TurnSpeedScope __state) => __state.Dispose();
    private static Exception Finalizer(ref TurnSpeedScope __state, Exception __exception) { __state.Dispose(); return __exception; }
}

[HarmonyPatch(typeof(Aircraft), "Land", new[] { typeof(Runway), typeof(bool) })]
internal static class LandingRunwayCommit
{
    private static void Prefix(Aircraft __instance)
    {
        EngineOut.PrepareApproach(__instance);
        LandingClearance.Issue(__instance);
    }
}
[HarmonyPatch(typeof(Aircraft), "Land", new[] { typeof(bool) })]
internal static class LandingCommit
{
    private static void Prefix(Aircraft __instance)
    {
        EngineOut.PrepareApproach(__instance);
        LandingClearance.Issue(__instance);
    }
}
