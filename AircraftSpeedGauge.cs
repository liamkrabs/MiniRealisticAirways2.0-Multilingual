using System.Collections;
using UnityEngine;

namespace MiniRealisticAirways;

public class AircraftSpeedGauge : Gauge
{
	public Aircraft aircraft_;
	private SpriteRenderer panel_;

	protected override Sprite AcquireSprite() => GaugeArrowTexture.AircraftChevron();

	public IEnumerator GetTransitioningCoroutine(SpeedLevel speed, SpeedLevel targetSpeed)
	{
		return TransitioningCoroutine((int)speed, (int)targetSpeed);
	}

	public void UpdateGauge(SpeedLevel speed)
	{
		Draw(speed, speed, true);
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
		if (aircraft_ == null || !TryInitialize() || !AircraftState.GetAircraftState(aircraft_, out var state)
			|| state.aircraftSpeed_ == null) return;
		bool pending = TakeoffOrders.Pending(aircraft_);
		var target = state.aircraftSpeed_.RequestedSpeed;
		var current = pending ? target : state.aircraftSpeed_.GetSpeed();
		Draw(current, target, (pending || state.IsAirborne()) && !AircraftState.DisableStateOnTouchedDown(aircraft_));
	}

	private void Draw(SpeedLevel current, SpeedLevel target, bool visible)
	{
		if (aircraft_ == null || !Ready()) return;
		bool blink = Mathf.Repeat(Time.unscaledTime, .8f) < .4f;
		AircraftGaugeLayout.PanelFrame(aircraft_, ref panel_, out var center, out float width);
		int mask = visible ? 16 : 0;
		for (int i = 0; i < SymbolCount; i++)
			if (AircraftGaugeLayout.IsLit(i + 1, (int)current, (int)target, blink)) mask |= 1 << i;
		if (!NeedsDraw(center, width, mask)) return;
		for (int i = 0; i < SymbolCount; i++)
		{
			bool lit = (mask & (1 << i)) != 0;
			AircraftGaugeLayout.Render(gameObjects_[i].transform, spriteRenderers_[i], center,
				width, true, i, visible, lit);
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
			gameObjects_[i].name = "FlightHudSpeed" + (i + 1);
			gameObjects_[i].transform.rotation = Quaternion.AngleAxis(90f, Vector3.back);
		}
		AircraftVisualSortingController sorting = AircraftVisualSortingController.GetOrCreate(aircraft_);
		if (sorting != null)
		{
			sorting.RegisterGaugeRenderers(spriteRenderers_);
		}
	}
}
