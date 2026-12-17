namespace MiniRealisticAirways;

/// <summary>
/// Small, optional integration surface for map mods. Consumers may discover
/// this type by reflection and remain independent of this assembly at compile
/// time.
/// </summary>
public static class RealisticAirwaysCompatibilityApi
{
	public const int ApiVersion = 1;

	/// <summary>Preference for the next non-realistic startup card, never a live physics switch.</summary>
	public static bool EnabledInOtherModes => Settings.EnabledInOtherModes;

	public static UnityEngine.GameObject ShowFirstFlightGuide() => Tutorial.ShowFirstFlight();

	/// <summary>Commit the chosen rules before loading the flight.</summary>
	public static bool TrySetSessionEnabled(bool enabled) => FlightSession.Select(enabled);

	public static bool IsSessionEnabled => FlightSession.Enabled;

	/// <summary>Fallback for voice mode entered without a startup card.</summary>
	public static void SetVoiceModeActive(bool active) => FlightSession.SetVoice(active);

	public static bool IsEditingInput => FlightBindings.Consumed || (FlightSession.Enabled && WaypointNameInput.AnyActive);

	public static bool IsFlightInputBlocked => IsEditingInput || (FlightSession.Enabled && FlightBindings.ShortcutPressed());

	/// <summary>Call only after another navigation system accepts an aircraft.</summary>
	public static void CancelLandingClearance(Aircraft aircraft) => LandingClearance.Cancel(aircraft);

	public const bool SupportsAircraftVisualSorting = true;

	public const bool SupportsAircraftHudLayout = true;

	public const bool SupportsStrictStockTypography = true;

	public const bool SupportsRunwayClosedQuery = true;

	/// <summary>Gets the currently closed runway, or null when no runway event is active.</summary>
	public static Runway ClosedRunway => IsSessionEnabled ? EventManager.closedRunway_ : null;

	public static bool IsRunwayClosed(Runway runway)
	{
		return IsSessionEnabled && RunwayClose.IsRunwayClosed(runway);
	}

	public static bool TryGetClosedRunway(out Runway runway)
	{
		runway = ClosedRunway;
		return runway != null;
	}

	public static bool RefreshAircraftVisualSorting(Aircraft aircraft)
	{
		AircraftVisualSortingController controller = aircraft == null ? null : aircraft.GetComponent<AircraftVisualSortingController>();
		if (controller == null)
		{
			return false;
		}
		controller.RefreshVisualGroup();
		return true;
	}
}
