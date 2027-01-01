using System;
using HarmonyLib;

namespace MiniRealisticAirways;

[HarmonyPatch(typeof(Aircraft), "Start", new Type[] { })]
internal class PatchAircraftStart
{
	[HarmonyPriority(Priority.Last)]
	private static void Postfix(ref Aircraft __instance)
	{
		if (!FlightSession.Enabled) return;
		if (__instance == null)
		{
			return;
		}
		AircraftAltitude aircraftAltitude;
		AircraftSpeed aircraftSpeed;
		AircraftType aircraftType;
		if (__instance.direction == Aircraft.Direction.Inbound)
		{
			AircraftState aircraftState = __instance.GetComponent<AircraftState>();
			if (aircraftState == null)
			{
				aircraftState = __instance.gameObject.AddComponent<AircraftState>();
			}
			aircraftState.aircraft_ = __instance;
			aircraftState.Initialize();
			AircraftType aircraftType_ = aircraftState.aircraftType_;
			if (!(__instance is AirForceOneEVAircraft) && aircraftType_ != null)
			{
				ReturnFlightState returning = __instance.GetComponent<ReturnFlightState>();
				if (returning != null) { returning.Apply(aircraftState); aircraftState.incident = IncidentKind.Engine; }
				else
				{
					// An ordinary stock arrival starts at its assigned cruise speed.
					// Don't carry an out-of-range spawn impulse from a different
					// ruleset into an official map. Custom maps own their profile.
					if (!__instance.mainMenuMode && !__instance.aircraftEverInView &&
						__instance.state == Aircraft.State.Flying &&
						__instance.targetSpeed == Aircraft.StandardFlyingSpeed &&
						__instance.speed > Speed.ToGameSpeed(SpeedLevel.Fast) &&
						!MiniAirways.Presentation.AircraftLabels.HasFixedCallsign(__instance) &&
						__instance.gameObject.scene.name is "London" or "MapPlayer")
						__instance.speed = __instance.targetSpeed;
					aircraftType_.weight_ = BaseAircraftType.RandomWeight();
					aircraftType_.percentFuelLeft_ = 99;
				}
				// 燃油与其闪烁子协程由同一个组件拥有。
				aircraftType_.StartFuel();
				if (returning != null) UnityEngine.Object.Destroy(returning);
				aircraftType_.UpdateSprite();
			}
		}
		else if (AircraftState.GetAircraftStates(__instance, out aircraftAltitude, out aircraftSpeed, out aircraftType))
		{
			aircraftType.UpdateSprite();
		}
	}
}
