using System;
using System.Collections.Generic;
using HarmonyLib;
using UnityEngine;

namespace MiniRealisticAirways;

[HarmonyPatch(typeof(Aircraft), "PathBasedCollidePredict", new Type[]
{
	typeof(List<Vector3>),
	typeof(Aircraft)
})]
internal class PatchPathBasedCollidePredictAirAir
{
	// HarmonyX can run later prefixes after another owner has already
	// resolved the call. Keep its result, including a pre-descent alert.
	[HarmonyAfter(BaseModIdentity.PluginId, BaseModIdentity.PreviousId)]
	private static bool Prefix(bool __runOriginal, Aircraft __instance, List<Vector3> PathA, Aircraft otherAircraft, ref bool __result)
	{
		if (!__runOriginal) return false;
		if (!FlightSession.Enabled) return true;
		if (PathA == null || PathA.Count == 0 || otherAircraft == null)
		{
			return true;
		}
		Aircraft aircraft = __instance;
		if (!AircraftState.GetAircraftStates(aircraft, out var aircraftAltitude, out var aircraftSpeed, out var aircraftType) || !AircraftState.GetAircraftStates(otherAircraft, out var aircraftAltitude2, out aircraftSpeed, out aircraftType))
		{
			return true;
		}
		__result = SafetyDirector.Conflict(__instance, otherAircraft, PathA);
		return false;
	}
}
