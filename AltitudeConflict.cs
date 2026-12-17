using System;

namespace MiniRealisticAirways;

internal static class AltitudeConflict
{
    // A two-step climb passes through Normal even when neither endpoint is
    // Normal. Only disjoint intervals are safe to reject before timed sampling.
    internal static bool MayConflict(AltitudeLevel a, AltitudeLevel aTarget, AltitudeLevel b, AltitudeLevel bTarget)
    {
        return Math.Max((int)a, (int)aTarget) >= Math.Min((int)b, (int)bTarget)
            && Math.Max((int)b, (int)bTarget) >= Math.Min((int)a, (int)aTarget);
    }
}
