using System.Collections;
using UnityEngine;

namespace MiniRealisticAirways;

public class AircraftAltitudeGauge : Gauge
{
	public Aircraft aircraft_;

	public IEnumerator GetTransitioningCoroutine(AltitudeLevel altitude, AltitudeLevel targetAltitude)
	{
		return TransitioningCoroutine((int)altitude, (int)targetAltitude);
	}

	public void UpdateGauge(AltitudeLevel altitude)
	{
		UpdateGaugeSpriteRenderers((int)(altitude - 1));
	}

	internal static bool ArrowVisible(int level, AltitudeLevel current, AltitudeLevel target, bool blink)
	{
		return level <= Mathf.Min((int)current, (int)target)
			|| (level <= Mathf.Max((int)current, (int)target) && blink);
	}

	private void LateUpdate()
	{
		if (aircraft_ == null || !TryInitialize() || !AircraftState.GetAircraftState(aircraft_, out var state)) return;
		var altitude = state.aircraftAltitude_;
		if (altitude == null) return;
		bool visible = !AircraftState.DisableStateOnTouchedDown(aircraft_) && (altitude.altitude_ >= AltitudeLevel.Low || altitude.IsDeparturePending);
		bool blink = Mathf.Repeat(Time.unscaledTime, 0.8f) < 0.4f;
		float scale = AircraftGaugeLayout.DepartureScale(aircraft_);
		for (int i = 0; i < 3; i++)
		{
			AircraftGaugeLayout.Place(gameObjects_[i].transform, false, i, scale);
			spriteRenderers_[i].enabled = visible && (altitude.IsDeparturePending
				? i < (int)altitude.targetAltitude_ : ArrowVisible(i + 1, altitude.altitude_, altitude.targetAltitude_, blink));
		}
	}

	private void Start()
	{
		if (aircraft_ != null)
		{
			TryInitialize();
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
			AircraftGaugeLayout.Place(gameObjects_[i].transform, false, i, AircraftGaugeLayout.DepartureScale(aircraft_));
		}
		AircraftVisualSortingController sorting = AircraftVisualSortingController.GetOrCreate(aircraft_);
		if (sorting != null)
		{
			sorting.RegisterGaugeRenderers(spriteRenderers_);
		}
	}
}
