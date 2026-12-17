using HarmonyLib;
using UnityEngine;

namespace MiniRealisticAirways;

// Keep native time controls from handling a naming session's entry/exit twice.
// Input is resolved once per frame, regardless of Unity Update callback order.
[HarmonyPatch(typeof(LevelManager), "OnPauseTimeBtnPressed", new System.Type[] { })]
internal static class PatchLevelManagerPauseKey
{
	[HarmonyPrepare]
	private static bool Prepare() => !SharedHost.HasInput;

	private static bool Prefix()
	{
		// Naming performs its own pause/resume; suppress the native toggle for that frame.
		return !FlightBindings.Consumed && (!FlightSession.Enabled || !WaypointNameInput.ConsumePauseKey());
	}
}

[HarmonyPatch(typeof(LevelManager), "OnNormalTimeBtnPressed", new System.Type[] { })]
internal static class PatchLevelManagerNormalTimeKey
{
	[HarmonyPrepare]
	private static bool Prepare() => !SharedHost.HasInput;

	private static bool Prefix()
	{
		return !RealisticAirwaysCompatibilityApi.IsFlightInputBlocked;
	}
}

[HarmonyPatch(typeof(LevelManager), "OnFastTimeBtnPressed", new System.Type[] { })]
internal static class PatchLevelManagerFastTimeKey
{
	[HarmonyPrepare]
	private static bool Prepare() => !SharedHost.HasInput;

	private static bool Prefix()
	{
		return !RealisticAirwaysCompatibilityApi.IsFlightInputBlocked;
	}
}

[HarmonyPatch(typeof(LevelManager), "OnEscPressed", new System.Type[] { })]
internal static class PatchLevelManagerEscKey
{
	[HarmonyPrepare]
	private static bool Prepare() => !SharedHost.HasInput;

	private static bool Prefix()
	{
		return !FlightBindings.Consumed && (!FlightSession.Enabled || !WaypointNameInput.AnyActive);
	}
}
