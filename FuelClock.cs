namespace MiniRealisticAirways;

// Scaled game time. At 0% the aircraft can still land for one normal burn
// interval. The displayed value never becomes -1 (unlimited fuel).
internal struct FuelClock
{
    private double interval;
    internal int Percent { get; private set; }
    internal bool Running => interval > 0;
    internal double FailureAt { get; private set; }
    internal double NextChange => FailureAt - Percent * interval;

    internal void Set(int percent, double fullSeconds, double now)
    {
        Percent = percent;
        interval = fullSeconds / 100d;
        FailureAt = now + (percent + 1) * interval;
    }

    // A late frame can cross a percentage boundary, but never postpones the
    // next one. Return true only after the full grace interval has elapsed.
    internal bool Advance(double now)
    {
        while (Percent > 0 && now >= NextChange) Percent--;
        return Running && now >= FailureAt;
    }
}
