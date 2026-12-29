namespace MiniRealisticAirways;

internal enum IncidentKind { None, Emergency, Engine, Fuel }

// One lottery per opportunity, never one lottery per aircraft.
internal static class IncidentRules
{
    internal const float Cooldown = 75f;

    internal static IncidentKind Draw(int ticket, bool emergencyUnlocked)
    {
        if (emergencyUnlocked && ticket < 50) return IncidentKind.Emergency;
        return ticket < (emergencyUnlocked ? 80 : 60) ? IncidentKind.Fuel : IncidentKind.Engine;
    }

    internal static int CapFuel(int current, IncidentKind kind)
    {
        int cap = kind == IncidentKind.Engine ? 20 : kind == IncidentKind.Fuel ? 40 : 99;
        return current < 0 ? cap : System.Math.Min(current, cap);
    }

    // Landing priority and the final visual alarm deliberately use different thresholds.
    internal static bool LowFuel(int percent) => percent >= 0 && percent <= 20;
    internal static bool CriticalFuel(int percent) => percent >= 0 && percent <= 5;

    internal static bool Urgent(IncidentKind kind, int fuel, bool native) =>
        native || kind != IncidentKind.None || LowFuel(fuel);

    internal static bool NeedsStopover(IncidentKind kind, bool outbound, bool transit) =>
        kind == IncidentKind.Fuel && (outbound || transit);
}
