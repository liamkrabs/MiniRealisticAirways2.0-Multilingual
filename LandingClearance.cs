namespace MiniRealisticAirways;

internal static class LandingClearance
{
    internal static void Cancel(Aircraft aircraft)
    {
        if (!FlightSession.Enabled) return;
        // A heading/waypoint change also invalidates the previous TCAS route
        // when no landing clearance was active.
        SafetyDirector.InvalidatePath(aircraft);
        if (!AircraftState.GetAircraftStates(aircraft, out var altitude, out var speed, out var type) || !altitude.ApproachCommand) return;
        altitude.SetTargetAltitude(altitude.altitude_);
        speed.SetTargetSpeed(speed.GetSpeed());
        type.windChecked_ = false;
        ApproachConflictProtection.Remove(aircraft);
    }

    internal static void Issue(Aircraft aircraft)
    {
        if (!FlightSession.Enabled || !AircraftState.GetAircraftStates(aircraft, out var altitude, out var speed, out var type)) return;
        ApproachConflictProtection.Record(aircraft);
        // A cached pass belongs to this approach only, never to the aircraft's lifetime.
        type.windChecked_ = false;
        altitude.SetTargetAltitude(AltitudeLevel.Low);
        speed.SetTargetSpeed(type.weight_ == Weight.Light ? SpeedLevel.Slow : SpeedLevel.Normal);
        altitude.ApproachCommand = true;
    }
}
