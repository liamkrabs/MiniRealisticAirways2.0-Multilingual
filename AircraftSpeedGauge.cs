using System.Collections;
using UnityEngine;

namespace MiniRealisticAirways;

public class AircraftSpeedGauge : Gauge
{
	public Aircraft aircraft_;

	public IEnumerator GetTransitioningCoroutine(SpeedLevel speed, SpeedLevel targetSpeed)
	{
		return TransitioningCoroutine((int)speed, (int)targetSpeed);
	}

	public void UpdateGauge(SpeedLevel speed)
	{
		UpdateGaugeSpriteRenderers((int)(speed - 1));
	}

	private void Start()
	{
		if (aircraft_ != null)
		{
			TryInitialize();
		}
	}

	private void LateUpdate()
	{
		if (aircraft_ == null || !TryInitialize()) return;
		float scale = AircraftGaugeLayout.DepartureScale(aircraft_);
		bool pending = TakeoffOrders.Pending(aircraft_);
		int preset = pending && AircraftState.GetAircraftState(aircraft_, out var state) && state.aircraftSpeed_ != null
			? (int)state.aircraftSpeed_.RequestedSpeed : 0;
		for (int i = 0; i < 3; i++)
		{
			AircraftGaugeLayout.Place(gameObjects_[i].transform, true, i, scale);
			if (pending) spriteRenderers_[i].enabled = i < preset;
		}
	}

	protected override void ConfigureRenderers()
	{
		if (aircraft_ == null)
		{
			throw new System.InvalidOperationException("仪表所属对象不可用。");
		}
		for (int i = 0; i < 3; i++)
		{
			gameObjects_[i].transform.SetParent(aircraft_.transform);
			AircraftGaugeLayout.Place(gameObjects_[i].transform, true, i, AircraftGaugeLayout.DepartureScale(aircraft_));
			gameObjects_[i].transform.rotation = Quaternion.AngleAxis(90f, Vector3.back);
		}
		AircraftVisualSortingController sorting = AircraftVisualSortingController.GetOrCreate(aircraft_);
		if (sorting != null)
		{
			sorting.RegisterGaugeRenderers(spriteRenderers_);
		}
	}
}
