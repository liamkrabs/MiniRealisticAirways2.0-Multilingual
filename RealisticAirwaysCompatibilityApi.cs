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

	/// <summary>Optional keyboard arbitration for installations without the Base Mod.</summary>
	public static void RegisterVoiceKey(System.Func<string> readKey, System.Func<bool> transmitting)
	{
		FlightBindings.ReadVoiceKey = readKey;
		FlightBindings.Transmitting = transmitting;
	}

	public static bool UsesFlightKey(string key) => FlightBindings.UsesKey(key);

	/// <summary>Includes station-keeping points, which do not derive from PlaceableWaypoint.</summary>
	public static string GetWaypointName(Waypoint point, out bool displayed)
	{
		displayed = false;
		if (!FlightSession.Running || point == null) return null;
		var input = point.GetComponent<WaypointNameInput>();
		if (input == null || !input.isActiveAndEnabled) return null;
		displayed = input.Visible && (Plugin.showText_ || input.active);
		return input.text;
	}

	/// <summary>Only a soft direction restriction can be waived. Always check the runway too.</summary>
	public static bool CanUseRestrictedLanding(Aircraft aircraft) => FlightIncidents.Urgent(aircraft);

	public static bool CanUseRestrictedTakeoff(TakeoffTask task) => EmergencyRunways.Reserved(task);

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
		return IsSessionEnabled && EmergencyRunways.Closed(runway);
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
