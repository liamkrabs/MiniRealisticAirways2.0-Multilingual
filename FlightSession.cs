namespace MiniRealisticAirways;

// Decisions are made in the menu, before a map starts creating aircraft. Hook
// installation stays constant: changing modes never rewrites another mod's IL.
internal static class FlightSession
{
    private static bool? selection;
    private static bool voice;
    private static bool inFlight;

    internal static bool Enabled { get; private set; } = true;
    internal static bool Running => inFlight && Enabled;

    internal static bool Select(bool enabled)
    {
        if (inFlight) return false;
        selection = enabled;
        Enabled = enabled;
        return true;
    }

    // An explicit choice from the startup screen always wins. Older menus
    // have no such choice, so they retain the standalone mod's original rules.
    internal static void SetVoice(bool active)
    {
        if (inFlight) return;
        voice = active;
        Enabled = selection ?? !active;
    }

    internal static void StartFlight(bool? activeVoice)
    {
        if (inFlight) return; // Restart and next airport belong to this session.
        Enabled = selection ?? !(activeVoice ?? voice);
        inFlight = true;
    }

    internal static void ReturnToMenu()
    {
        selection = null;
        voice = inFlight = false;
        Enabled = true;
    }
}
