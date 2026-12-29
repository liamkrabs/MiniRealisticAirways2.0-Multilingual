using UnityEngine;

namespace MiniRealisticAirways;

public class FuelGauge : MonoBehaviour
{
	public Aircraft aircraft_;

	private GameObject gameObject_;
	private SpriteRenderer panel_;
	private bool engineLoss_;

	public SpriteRenderer spriteRenderer_;

	private void Start()
	{
		if (aircraft_ != null && FuelGaugeTextures.fuelTextures_ != null && FuelGaugeTextures.fuelTextures_.Count > 100)
		{
			gameObject_ = new GameObject();
			gameObject_.transform.SetParent(aircraft_.transform);
			gameObject_.name = "FlightHudFuelOrEngine";
			spriteRenderer_ = gameObject_.AddComponent<SpriteRenderer>();
			spriteRenderer_.sprite = FuelGaugeTextures.GetSprite(100);
			AircraftVisualSortingController.GetOrCreate(aircraft_)?.RegisterGaugeRenderers(new[] { spriteRenderer_ });
			aircraft_.GetComponent<AircraftType>()?.RefreshIncident();
			if (spriteRenderer_.sprite == null)
			{
				Object.Destroy(gameObject_);
				gameObject_ = null;
				spriteRenderer_ = null;
			}
		}
	}

	private void LateUpdate()
	{
		if (aircraft_ == null || spriteRenderer_ == null || spriteRenderer_.sprite == null) return;
		// The story takes over an existing aircraft between fuel ticks.
		// Refresh only the artwork, leaving the incident and fuel clock alone.
		bool engineLoss = MiniAirways.Presentation.AircraftLabels.EngineLoss(aircraft_);
		if (engineLoss_ != engineLoss)
		{
			engineLoss_ = engineLoss;
			aircraft_.GetComponent<AircraftType>()?.RefreshIncident();
		}
		AircraftGaugeLayout.PanelFrame(aircraft_, ref panel_, out var center, out float width);
		AircraftGaugeLayout.PlaceStatusIcon(gameObject_.transform, center, width,
			spriteRenderer_.sprite == EngineIndicator.GetSprite());
	}

	private void OnDestroy()
	{
		if (gameObject_ != null)
		{
			Object.Destroy(gameObject_);
		}
		spriteRenderer_ = null;
		gameObject_ = null;
	}
}
