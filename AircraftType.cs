using System;
using System.Collections;
using UnityEngine;

namespace MiniRealisticAirways;

public class AircraftType : BaseAircraftType
{
	private RendererTint emergencyAPTint_;
	private RendererTint emergencyPanelTint_;
	public Aircraft aircraft_;

	public bool windChecked_ = false;

	public Vector3 initScale_;

	public const float LIGHT_TURN_FACTOR = 1.5f;

	public float takeoffLandingStartTime_ = 0f;

	public int percentFuelLeft_ = -1;

	public const int LOW_FUEL_WARNING_PERCENT = 40;

	private FuelGauge fuelGauge_;

	private const float ON_GROUND_THRES = 0.5f;

	private const float INIT_TAKEOFF_SCALE = 0.57f;

	private const float finalLandingScale_ = 0.5f;

	private Vector3 lastAppliedScale_;

	private bool hasAppliedScale_;

	private bool fuelStarted_;
	private bool emergencyVisible_;
	private IncidentKind kind_;
	private FuelClock fuelClock_;
	private bool fuelCritical_;
	private Coroutine emergencyFlash_;
	private static readonly Color Amber = new Color(1f, .55f, .08f);
	// The original TMP material expects linear vertex colours.
	private static readonly Color AmberText = Amber.linear;

	internal void StartFuel()
	{
		if (fuelStarted_) return;
		fuelStarted_ = true;
		StartCoroutine(FuelManagementCoroutine());
	}

	private bool ShowIncident => fuelCritical_ || kind_ != IncidentKind.None;

	internal void RefreshIncident()
	{
		if (aircraft_ == null || !AircraftState.GetAircraftState(aircraft_, out var state)) return;
		kind_ = state.incident;
		// A new incident can cap the fuel between ticks. Re-anchor once at
		// that instant, never on an ordinary HUD refresh or a percentage drop.
		if (percentFuelLeft_ < 0) fuelClock_ = default;
		else if (!fuelClock_.Running || fuelClock_.Percent != percentFuelLeft_)
			fuelClock_.Set(percentFuelLeft_, GetFuelTime(), Time.timeAsDouble);
		fuelCritical_ = IncidentRules.CriticalFuel(percentFuelLeft_);
		if (fuelGauge_ != null && fuelGauge_.spriteRenderer_ != null)
		{
			var slot = fuelGauge_.spriteRenderer_;
			if (kind_ == IncidentKind.Engine || MiniAirways.Presentation.AircraftLabels.EngineLoss(aircraft_))
			{
				slot.sprite = EngineIndicator.GetSprite();
				slot.color = Color.white; // The engine asset is red at every fuel level.
				slot.enabled = !IsTouchedDown();
			}
			else if (percentFuelLeft_ >= 0)
			{
				slot.color = fuelCritical_ ? Color.red :
					percentFuelLeft_ <= LOW_FUEL_WARNING_PERCENT ? Amber : Color.white;
				var frame = FuelGaugeTextures.GetSprite(percentFuelLeft_);
				if (frame != null) slot.sprite = frame;
			}
		}
		if (!fuelCritical_ || IsTouchedDown()) StopEmergencyFlash();
		if (!ShowIncident || IsTouchedDown()) return;
		emergencyVisible_ = true;
		SetIncidentLabel();
		if (fuelCritical_ && emergencyFlash_ == null)
			emergencyFlash_ = StartCoroutine(EmergencyCoroutine(aircraft_));
	}

	public IEnumerator FuelManagementCoroutine()
	{
		while (aircraft_ == null && this != null) yield return new WaitForFixedUpdate();
		if (aircraft_ == null) yield break;
		fuelGauge_ = aircraft_.GetComponent<FuelGauge>() ?? aircraft_.gameObject.AddComponent<FuelGauge>();
		fuelGauge_.aircraft_ = aircraft_;
		RefreshIncident();
		while (aircraft_ != null && !IsTouchedDown() && fuelClock_.Running)
		{
			double delay = fuelClock_.NextChange - Time.timeAsDouble;
			if (delay > 0) yield return new WaitForSeconds((float)delay);
			else yield return null;
			if (aircraft_ == null || IsTouchedDown() || !fuelClock_.Running) yield break;
			bool exhausted = fuelClock_.Advance(Time.timeAsDouble);
			percentFuelLeft_ = fuelClock_.Percent;
			if (exhausted)
			{
				if (LevelManager.Instance != null) FuelFailure.End(aircraft_);
				yield break;
			}
			RefreshIncident();
		}
	}

	public bool IsTakingOff()
	{
		return aircraft_ != null && aircraft_.state == Aircraft.State.TakingOff;
	}

	public bool IsTouchedDown()
	{
		return aircraft_ != null && aircraft_.state == Aircraft.State.TouchedDown;
	}

	public void UpdateSprite()
	{
		if (aircraft_ == null || aircraft_.AP == null)
		{
			return;
		}
		if (weight_ == Weight.Heavy && EventManager.b747Sprite_ != null)
		{
			SpriteRenderer spriteRenderer = aircraft_.AP.GetComponent<SpriteRenderer>();
			if (!(spriteRenderer == null))
			{
				spriteRenderer.sprite = EventManager.b747Sprite_;
			}
		}
		else if (weight_ == Weight.Light && EventManager.f16Sprite_ != null)
		{
			SpriteRenderer spriteRenderer2 = aircraft_.AP.GetComponent<SpriteRenderer>();
			if (!(spriteRenderer2 == null))
			{
				spriteRenderer2.sprite = EventManager.f16Sprite_;
			}
		}
	}

	public override float GetScaleFactor()
	{
		switch (weight_)
		{
		case Weight.Light:
			if (aircraft_.direction == Aircraft.Direction.Inbound)
			{
				return 0.5f;
			}
			return 0.7f;
		case Weight.Medium:
			if (aircraft_.direction == Aircraft.Direction.Inbound)
			{
				return 0.9f;
			}
			return 1.1f;
		case Weight.Heavy:
			if (aircraft_.direction == Aircraft.Direction.Inbound)
			{
				return 1.5f;
			}
			return 1.7f;
		default:
			return 1f;
		}
	}

	private IncidentLabel incidentLabel_;

	private void SetIncidentLabel()
	{
		// Keep the native event text. The gauge and critical fuel flash still run.
		if (FlightIncidents.IsScripted(aircraft_)) return;
		if (incidentLabel_ == null)
		{
			if (aircraft_.callsignStatText == null || aircraft_.callsignText == null) return;
			incidentLabel_ = new IncidentLabel(aircraft_.callsignStatText);
		}
		bool engine = kind_ == IncidentKind.Engine;
		string code = engine ? "EG" : kind_ == IncidentKind.Emergency || aircraft_.isEmergency ? "EM" : "FU";
		incidentLabel_.Show(code, code == "FU" && !fuelCritical_ ? AmberText : Color.red);
	}

	private void LateUpdate()
	{
		if (!emergencyVisible_ || aircraft_ == null) return;
		if (!IsTouchedDown() && ShowIncident) { SetIncidentLabel(); return; }
		emergencyVisible_ = false;
		StopEmergencyFlash();
		incidentLabel_?.Restore();
		incidentLabel_ = null;
	}

	private void StopEmergencyFlash()
	{
		if (emergencyFlash_ == null) return;
		StopCoroutine(emergencyFlash_);
		emergencyFlash_ = null;
		emergencyAPTint_?.Restore();
		emergencyPanelTint_?.Restore();
	}

	private IEnumerator EmergencyCoroutine(Aircraft aircraft)
	{
		if (aircraft == null || aircraft.AP == null || aircraft.Panel == null) yield break;
		var apRenderer = aircraft.AP.GetComponent<Renderer>();
		var panelRenderer = aircraft.Panel.GetComponent<Renderer>();
		if (apRenderer == null || panelRenderer == null) yield break;
		emergencyAPTint_ = new RendererTint(apRenderer);
		emergencyPanelTint_ = new RendererTint(panelRenderer);
		var halfCycle = new WaitForSecondsRealtime(.2f);
		while (aircraft != null && !IsTouchedDown() && fuelCritical_)
		{
			emergencyAPTint_.Set(Color.red);
			emergencyPanelTint_.Set(Color.red);
			yield return halfCycle;
			emergencyAPTint_.Restore();
			emergencyPanelTint_.Restore();
			yield return halfCycle;
		}
		emergencyAPTint_.Restore();
		emergencyPanelTint_.Restore();
		emergencyFlash_ = null;
	}

	private float TakeoffLandingProgress()
	{
		float duration = Aircraft.TakeOffTime * Runway.MinimumRunwayLengthMultiplier;
		return duration > 0f ? Math.Min(1.5f, (Time.time - takeoffLandingStartTime_) / duration) : 1.5f;
	}

	private void UpdateSize()
	{
		if (aircraft_ == null || aircraft_.AP == null)
		{
			return;
		}
		if (IsTakingOff())
		{
			if (takeoffLandingStartTime_ == 0f)
			{
				takeoffLandingStartTime_ = Time.time;
				return;
			}
			Vector3 vector = new Vector3(initScale_.x, initScale_.y, initScale_.z);
			float num = TakeoffLandingProgress();
			if (num < 0.5f)
			{
				ApplyAircraftScale(vector * GetScaleFactor() * 0.57f);
			}
			else
			{
				ApplyAircraftScale(vector * GetScaleFactor() * (0.57f + 0.43f * (num - 0.5f)));
			}
		}
		else if (IsTouchedDown())
		{
			if (takeoffLandingStartTime_ == 0f)
			{
				takeoffLandingStartTime_ = Time.time;
				return;
			}
			Vector3 vector2 = new Vector3(initScale_.x, initScale_.y, initScale_.z);
			float num2 = TakeoffLandingProgress();
			if (num2 > 1f)
			{
				ApplyAircraftScale(vector2 * GetScaleFactor() * 0.5f);
			}
			else
			{
				ApplyAircraftScale(vector2 * GetScaleFactor() * (0.5f + 0.5f * (1f - num2)));
			}
		}
		else
		{
			takeoffLandingStartTime_ = 0f;
			Vector3 vector3 = new Vector3(initScale_.x, initScale_.y, initScale_.z);
			ApplyAircraftScale(vector3 * GetScaleFactor());
		}
	}

	private void ApplyAircraftScale(Vector3 targetScale)
	{
		if (aircraft_ == null || aircraft_.AP == null)
		{
			return;
		}
		Transform transform = aircraft_.AP.transform;
		if (!hasAppliedScale_ || (lastAppliedScale_ - targetScale).sqrMagnitude > 0.00000001f || (transform.localScale - targetScale).sqrMagnitude > 0.00000001f)
		{
			transform.localScale = targetScale;
			lastAppliedScale_ = targetScale;
			hasAppliedScale_ = true;
		}
	}

	public float GetFuelTime()
	{
		float num = 1f;
		switch (weight_)
		{
		case Weight.Light:
			num = 3f;
			break;
		case Weight.Medium:
			num = 3.5f;
			break;
		case Weight.Heavy:
			num = 4f;
			break;
		}
		return num * 300f;
	}

	public string GetFuelString()
	{
		return ModLocalization.GetFuelString(percentFuelLeft_);
	}

	private void OnDestroy()
	{
		StopAllCoroutines();
		incidentLabel_?.Restore();
		emergencyAPTint_?.Restore();
		emergencyPanelTint_?.Restore();
	}

	private void Start()
	{
		if (aircraft_ != null && aircraft_.AP != null)
		{
			initScale_ = aircraft_.AP.gameObject.transform.localScale;
		}
	}

	private void Update()
	{
		if (Time.timeScale == 0f)
		{
			return;
		}
		if (aircraft_ == null)
		{
			UnityEngine.Object.Destroy(base.gameObject);
			return;
		}
		UpdateSize();
		if (fuelGauge_ != null && fuelGauge_.spriteRenderer_ != null)
		{
			fuelGauge_.spriteRenderer_.enabled = !IsTouchedDown() && (kind_ == IncidentKind.Engine || percentFuelLeft_ >= 0);
		}
	}
}
