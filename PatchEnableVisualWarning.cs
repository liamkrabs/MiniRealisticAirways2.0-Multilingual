using System;
using HarmonyLib;
using UnityEngine;

namespace MiniRealisticAirways;

[HarmonyPatch(typeof(Aircraft), "EnableVisualWarning", new Type[]
{
	typeof(GameObject),
	typeof(bool)
})]
internal class PatchEnableVisualWarning
{
	private static readonly int AircraftSafetyLayer = LayerMask.NameToLayer("AircraftSafety");
	private static bool Prefix(GameObject other, bool isAircraftWarner, Aircraft __instance)
	{
		if (!FlightSession.Enabled) return true;
		if (CollisionWarningSync.Creating || other == null) return true;
		if (isAircraftWarner && other.GetComponent<AircraftRef>() is AircraftRef reference)
			return !Settings.DISABLE_TCAS && (SafetyDirector.CollisionSourceActive(__instance, other)
				|| SafetyDirector.TrafficThreat(__instance, reference.aircraft));
		if (other.layer == AircraftSafetyLayer && other.GetComponent<AircraftRef>() == null) return !Settings.DISABLE_TCAS && !CompanionMods.AboveTerrain(__instance);
		return true;
	}

	private static void Postfix(GameObject other, bool isAircraftWarner, ref Aircraft __instance)
	{
		if (!FlightSession.Enabled) return;
		if (CollisionWarningSync.Creating || Settings.DISABLE_TCAS) return;
		if (isAircraftWarner && other != null && other.GetComponent<AircraftRef>() is AircraftRef reference)
		{
			if (SafetyDirector.CollisionSourceActive(__instance, other)
				|| SafetyDirector.TrafficThreat(__instance, reference.aircraft))
				SafetyDirector.TrafficWarning(__instance, reference.aircraft, other, true);
			return;
		}
        if (other != null && __instance != null && !isAircraftWarner && other.GetComponent<AircraftRef>() == null
            && AircraftState.GetAircraftStates(__instance, out var aircraftAltitude, out var _, out var _) && other.layer == AircraftSafetyLayer)
		{
			AltitudeLevel previousTarget = aircraftAltitude.targetAltitude_;
			SafetyDirector.TerrainWarning(__instance, other);
			if (previousTarget != aircraftAltitude.targetAltitude_) Plugin.Log?.LogInfo("GPWS activated, emergency climbing.");
		}
	}
}
