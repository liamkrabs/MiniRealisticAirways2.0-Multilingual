namespace MiniRealisticAirways;

// Keep the second aircraft slot and existing type identity for saved setups.
public class LowFuelArrival : Event
{
    public override bool Trigger() => FlightIncidents.RequestTimed();
}
