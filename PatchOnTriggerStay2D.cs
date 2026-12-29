using System;
using HarmonyLib;
using UnityEngine;

namespace MiniRealisticAirways;

[HarmonyPatch(typeof(Aircraft), "OnTriggerStay2D", new Type[] { typeof(Collider2D) })]
internal class PatchOnTriggerStay2D
{
	private static readonly int AircraftSafetyLayer = LayerMask.NameToLayer("AircraftSafety");

	// Camera.main 每次调用都做场景查找；GPWS 判定在每物理帧触发，跨帧缓存。
	private static Camera cachedMainCamera_;

	internal static void ResetCameraCache()
	{
		cachedMainCamera_ = null;
	}

	// HarmonyX can run later prefixes after another owner has already
	// resolved the call. Keep its result, including a pre-descent alert.
	[HarmonyAfter(BaseModIdentity.PluginId, BaseModIdentity.PreviousId)]
	private static bool Prefix(bool __runOriginal, Collider2D other, ref bool ___mainMenuMode, ref Aircraft __instance)
	{
		if (!__runOriginal) return false;
		if (!FlightSession.Enabled) return true;
		if (other == null || __instance == null || ___mainMenuMode || !other.CompareTag("CollideCheck"))
		{
			return false;
		}
		AircraftSpeed aircraftSpeed;
		AircraftType aircraftType;
		AircraftRef aircraftRef = other.GetComponent<AircraftRef>();
		if (aircraftRef != null)
		{
			Aircraft aircraft = aircraftRef.aircraft;
			if (aircraft == null)
			{
				return false;
			}
			if (other.name == "TCAS") return false; // SafetyDirector owns paired traffic prediction and notices.

		}
		else if (other.gameObject.layer == AircraftSafetyLayer)
		{
			if (CompanionMods.IsCruising(__instance)) return false;
			Camera camera = cachedMainCamera_ == null ? (cachedMainCamera_ = Camera.main) : cachedMainCamera_;
			Vector2 vector = camera == null ? new Vector2(-1f, -1f) : camera.WorldToViewportPoint(__instance.gameObject.transform.position);
			bool flag = vector.x >= 0f && vector.x <= 1f && vector.y >= 0f && vector.y <= 1f;
			if (!AircraftState.GetAircraftStates(__instance, out var aircraftAltitude3, out aircraftSpeed, out aircraftType))
			{
				return true;
			}
			if (flag && aircraftAltitude3.altitude_ < AltitudeLevel.High && LevelManager.Instance != null)
			{
				LevelManager.Instance.CrashGameOver(__instance, null);
				return false;
			}
			if (flag)
			{
				// A level crossing at High is already safe. The stock trigger
				// has no altitude, so passing it through can raise a false alarm.
				if (aircraftAltitude3.altitude_ == AltitudeLevel.High && aircraftAltitude3.targetAltitude_ != AltitudeLevel.High)
					SafetyDirector.TerrainWarning(__instance, other.gameObject);
				return false;
			}
		}
		return true;
	}
}
