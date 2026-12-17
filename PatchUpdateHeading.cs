using System;
using HarmonyLib;

namespace MiniRealisticAirways;

[HarmonyPatch(typeof(Aircraft), "UpdateHeading", new Type[] { })]
internal class PatchUpdateHeading
{
	private static void Prefix(Aircraft __instance, PlaceableWaypoint ____HARWCurWP, out TurnSpeedScope __state)
	{
		__state = TurnSpeedScope.Enter(__instance);

	}

	private static void Postfix(ref TurnSpeedScope __state) => __state.Dispose();

	private static Exception Finalizer(ref TurnSpeedScope __state, Exception __exception)
	{
		__state.Dispose();
		return __exception;
	}
}
