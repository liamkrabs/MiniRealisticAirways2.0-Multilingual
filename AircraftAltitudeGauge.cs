using System.Collections;
using UnityEngine;

namespace MiniRealisticAirways;

public class AircraftAltitudeGauge : Gauge
{
	public Aircraft aircraft_;
	private SpriteRenderer panel_;

	protected override Sprite AcquireSprite() => GaugeArrowTexture.AircraftChevron();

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
		return AircraftGaugeLayout.IsLit(level, (int)current, (int)target, blink);
	}

	protected override int SymbolCount => 4;
	private SpriteRenderer corridorBadge_;

	private void HideCorridorBadge()
	{
		if (!CorridorForecast.Assigned(aircraft_)) return;
		// The Base Mod owns phase animation, opacity and the transition bar.
		// Only suppress its duplicate symbol on aircraft with a working gauge.
		if (corridorBadge_ == null)
			corridorBadge_ = aircraft_.transform.Find("AirCorridorHud/AirStateIcon")?.GetComponent<SpriteRenderer>();
		if (corridorBadge_ == null) return;
		if (corridorBadge_.enabled) corridorBadge_.enabled = false;
	}

	private void LateUpdate()
	{
		if (aircraft_ == null || !TryInitialize() || !AircraftState.GetAircraftState(aircraft_, out var state)) return;
		var altitude = state.aircraftAltitude_;
		if (altitude == null) return;
		bool pending = altitude.IsDeparturePending;
		bool visible = !AircraftState.DisableStateOnTouchedDown(aircraft_) && (altitude.altitude_ >= AltitudeLevel.Low || pending);
		HideCorridorBadge();
		bool corridor = visible && !pending && CompanionMods.IsCruising(aircraft_);
		bool blink = Mathf.Repeat(Time.unscaledTime, 0.8f) < 0.4f;
		AircraftGaugeLayout.PanelFrame(aircraft_, ref panel_, out var center, out float width);
		int mask = (visible ? 16 : 0) | (corridor ? 32 : 0);
		for (int i = 0; i < SymbolCount; i++)
			if (corridor || (pending ? i < (int)altitude.targetAltitude_ :
				ArrowVisible(i + 1, altitude.altitude_, altitude.targetAltitude_, blink))) mask |= 1 << i;
		if (!NeedsDraw(center, width, mask)) return;
		for (int i = 0; i < SymbolCount; i++)
		{
			bool lit = (mask & (1 << i)) != 0;
			AircraftGaugeLayout.Render(gameObjects_[i].transform, spriteRenderers_[i], center,
				width, false, i, visible && (i < 3 || corridor), lit, corridor);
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
		for (int i = 0; i < SymbolCount; i++)
		{
			gameObjects_[i].transform.SetParent(aircraft_.transform);
			gameObjects_[i].name = "FlightHudAltitude" + (i + 1);
		}
		AircraftVisualSortingController sorting = AircraftVisualSortingController.GetOrCreate(aircraft_);
		if (sorting != null)
		{
			sorting.RegisterGaugeRenderers(spriteRenderers_);
		}
	}
}
