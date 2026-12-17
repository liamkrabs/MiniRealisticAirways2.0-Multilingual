using System.Collections;
using UnityEngine;

namespace MiniRealisticAirways;

public class AircraftAltitude : Altitude
{
	public Aircraft aircraft_;

	public AltitudeLevel altitude_;

	public AltitudeLevel targetAltitude_;

	public TCASAction tcasAction_ = TCASAction.None;

	public bool altitudeDisabled_ = false;

	public IEnumerator enableAltitudeGaugeCoroutine_ = null;

	private AircraftAltitudeGauge altitudeGauge_;

	private const float TRANSITION_TIME = 5f;

	private float stepElapsed_;
	internal const float StepDuration = TRANSITION_TIME;
	internal float StepElapsed => stepElapsed_;
	internal bool ApproachCommand;
	private Camera mainCamera_;

	private bool flightStateInitialized_;

	internal void RestoreFlightState(AltitudeLevel altitude, AltitudeLevel target)
	{
		flightStateInitialized_ = true;
		altitude_ = altitude;
		targetAltitude_ = target;
		tcasAction_ = TCASAction.Disabled;
	}

	public override string ToString() => Altitude.ToString(altitude_);

	public bool CanLand()
	{
		// 建立进近只看指令，允许飞机在进近途中完成下降。
		return targetAltitude_ <= AltitudeLevel.Low;
	}

	public bool CanTouchDown()
	{
		return altitude_ == AltitudeLevel.Low && CanLand();
	}

	internal void CompleteTouchdown()
	{
		CancelAltitudeTransition();
		if (enableAltitudeGaugeCoroutine_ != null) StopCoroutine(enableAltitudeGaugeCoroutine_);
		enableAltitudeGaugeCoroutine_ = null;
		ApproachCommand = false;
		altitude_ = AltitudeLevel.Ground;
		targetAltitude_ = AltitudeLevel.Ground;
		tcasAction_ = TCASAction.Disabled;
		altitudeGauge_?.DisableSpriteRenderer();
	}

	public IEnumerator EnableAltitudeGauge(AltitudeLevel altitude)
	{
		if (altitudeGauge_ == null)
		{
			yield break;
		}
		while (this != null && aircraft_ != null && altitudeGauge_ != null && !altitudeGauge_.Ready())
		{
			altitudeGauge_.TryInitialize();
			if (altitudeGauge_.InitializationFailed())
			{
				yield break;
			}
			yield return new WaitForFixedUpdate();
		}
		if (this != null && aircraft_ != null && altitudeGauge_ != null)
		{
			altitudeGauge_.UpdateGauge(altitude);
		}
	}

	internal bool CanReceiveAltitudeCommand => aircraft_ != null && !altitudeDisabled_
		&& altitude_ >= AltitudeLevel.Low && !aircraft_.OnTheGround
		&& aircraft_.state != Aircraft.State.TakingOff;

	internal bool IsDeparturePending => aircraft_ != null && aircraft_.direction == Aircraft.Direction.Outbound
		&& (aircraft_.state == Aircraft.State.TakingOff || altitude_ == AltitudeLevel.Ground)
		&& !AircraftState.DisableStateOnTouchedDown(aircraft_);

	public void AircraftClimb() => SetManualTarget((AltitudeLevel)Mathf.Min((int)AltitudeLevel.High, Mathf.Max(1, (int)targetAltitude_) + 1));
	public void AircraftDescend() => SetManualTarget((AltitudeLevel)Mathf.Max(1, (int)targetAltitude_ - 1));

	internal void SetManualTarget(AltitudeLevel target)
	{
		SafetyDirector.ManualOverride(aircraft_);
		if (IsDeparturePending) TakeoffOrders.Get(aircraft_);
		SetTargetAltitude(target);
	}

	internal bool SetTargetAltitude(AltitudeLevel target)
	{
		if (aircraft_ == null || altitudeDisabled_ || (!CanReceiveAltitudeCommand && !IsDeparturePending)) return false;
		ApproachCommand = false;
		return ReplaceAltitudeCommand(target, false);
	}

	public void EmergencyClimb(bool priority = false) => EmergencySetTargetAltitude((AltitudeLevel)Mathf.Min(3, (int)altitude_ + 1), priority);
	public void EmergencyDescend() => EmergencySetTargetAltitude((AltitudeLevel)Mathf.Max(1, (int)altitude_ - 1));

	internal void EmergencySetTargetAltitude(AltitudeLevel target, bool priority = false)
	{
		if (Settings.DISABLE_TCAS || !CanReceiveAltitudeCommand || tcasAction_ == TCASAction.Disabled) return;
		ReplaceAltitudeCommand(target, true);
	}

	private bool ReplaceAltitudeCommand(AltitudeLevel target, bool emergency)
	{
		if (target < AltitudeLevel.Low || target > AltitudeLevel.High) return false;
		int previousDirection = System.Math.Sign((int)targetAltitude_ - (int)altitude_);
		int nextDirection = System.Math.Sign((int)target - (int)altitude_);
		if (previousDirection != nextDirection || nextDirection == 0) stepElapsed_ = 0;
		targetAltitude_ = target;
		if (tcasAction_ != TCASAction.Disabled)
			tcasAction_ = emergency && nextDirection != 0 ? (nextDirection > 0 ? TCASAction.Climb : TCASAction.Descend) : TCASAction.None;
		return true;
	}

	private void CancelAltitudeTransition()
	{
		stepElapsed_ = 0;
		if (tcasAction_ != TCASAction.Disabled) tcasAction_ = TCASAction.None;
	}

	// One clock, shared by all command sources. Displays and safety prediction read this state.
	internal void AdvanceAltitude(float delta)
	{
		if (!CanReceiveAltitudeCommand || altitude_ == targetAltitude_) return;
		stepElapsed_ += Mathf.Max(0, delta);
		while (stepElapsed_ >= TRANSITION_TIME && altitude_ != targetAltitude_)
		{
			stepElapsed_ -= TRANSITION_TIME;
			altitude_ += targetAltitude_ > altitude_ ? 1 : -1;
		}
		if (altitude_ == targetAltitude_) CancelAltitudeTransition();
	}

	internal AltitudeLevel PredictAltitude(float seconds, AltitudeLevel? candidate = null)
	{
		AltitudeLevel target = candidate ?? targetAltitude_;
		int direction = System.Math.Sign((int)target - (int)altitude_);
		float progress = !candidate.HasValue || direction == System.Math.Sign((int)targetAltitude_ - (int)altitude_) ? stepElapsed_ : 0;
		int steps = Mathf.FloorToInt((Mathf.Max(0, seconds) + progress) / TRANSITION_TIME);
		return (AltitudeLevel)((int)altitude_ + direction * Mathf.Min(steps, System.Math.Abs((int)target - (int)altitude_)));
	}

	public bool IsLanding()
	{
		return aircraft_ != null && aircraft_.state == Aircraft.State.Landing;
	}

	private void Start()
	{
		if (aircraft_ == null)
		{
			return;
		}
		mainCamera_ = Camera.main;
		altitudeGauge_ = aircraft_.GetComponent<AircraftAltitudeGauge>();
		if (altitudeGauge_ == null)
		{
			altitudeGauge_ = aircraft_.gameObject.AddComponent<AircraftAltitudeGauge>();
		}
		altitudeGauge_.aircraft_ = aircraft_;
		if (flightStateInitialized_)
		{
			
			return;
		}
		flightStateInitialized_ = true;
		if (aircraft_.direction == Aircraft.Direction.Outbound)
		{
			altitude_ = AltitudeLevel.Ground;
			if (targetAltitude_ < AltitudeLevel.Low) targetAltitude_ = AltitudeLevel.Low;
		}
		if (aircraft_.direction == Aircraft.Direction.Inbound)
		{
			if (aircraft_ is AirForceOneEVAircraft)
			{
				altitude_ = AltitudeLevel.Low;
				targetAltitude_ = AltitudeLevel.Low;
			}
			else
			{
				altitude_ = AltitudeLevel.High;
				targetAltitude_ = AltitudeLevel.High;
			}
		}
	}

	private void Update()
	{
		if (aircraft_ == null)
		{
			Object.Destroy(base.gameObject);
			return;
		}
		TakeoffTouchdownArrivalProcess();
		AdvanceAltitude(Time.deltaTime);
	}

	private void TakeoffTouchdownArrivalProcess()
	{
		if (altitude_ == AltitudeLevel.Ground && aircraft_.direction == Aircraft.Direction.Outbound && (aircraft_.state == Aircraft.State.Flying || aircraft_.state == Aircraft.State.HeadingAfterReachingWaypoint))
		{
			CancelAltitudeTransition();
			altitude_ = AltitudeLevel.Low;
			if (targetAltitude_ < AltitudeLevel.Low) targetAltitude_ = AltitudeLevel.Low;
			bool hasPresetRoute = aircraft_.GetComponent<TakeoffOrders>()?.HasRoute == true;
			TakeoffOrders.Apply(aircraft_);
			if (!hasPresetRoute) aircraft_.ShowFlyingPath();
			if (enableAltitudeGaugeCoroutine_ == null)
			{
				enableAltitudeGaugeCoroutine_ = EnableAltitudeGauge(altitude_);
				StartCoroutine(enableAltitudeGaugeCoroutine_);
			}
		}
		if (altitude_ != AltitudeLevel.Ground && AircraftState.DisableStateOnTouchedDown(aircraft_))
		{
			CompleteTouchdown();
		}
		if (mainCamera_ == null)
		{
			mainCamera_ = Camera.main;
		}
		bool flag = AircraftViewport.IsVisible(aircraft_, mainCamera_);
		if (aircraft_.direction == Aircraft.Direction.Inbound && flag && enableAltitudeGaugeCoroutine_ == null)
		{
			enableAltitudeGaugeCoroutine_ = EnableAltitudeGauge(altitude_);
			StartCoroutine(enableAltitudeGaugeCoroutine_);
		}
	}

	private void OnDestroy()
	{
		SafetyDirector.Remove(aircraft_);
		altitudeGauge_ = null;
		aircraft_ = null;
	}
}
