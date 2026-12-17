using UnityEngine;

namespace MiniRealisticAirways;

internal static class AircraftGaugeLayout
{
    internal static float DepartureScale(Aircraft aircraft)
    {
        if (!TakeoffOrders.Pending(aircraft) || aircraft.AP == null
            || !AircraftState.GetAircraftState(aircraft, out var state) || state.aircraftType_ == null) return 1f;
        var type = state.aircraftType_;
        return ScaleRatio(aircraft.AP.transform.localScale.y, type.initScale_.y * type.GetScaleFactor());
    }

    internal static float ScaleRatio(float current, float fullSize)
    {
        if (float.IsNaN(current) || float.IsInfinity(current) || float.IsNaN(fullSize)
            || float.IsInfinity(fullSize) || System.Math.Abs(fullSize) < 0.0001f) return 1f;
        return System.Math.Abs(current / fullSize);
    }

    internal static void Place(Transform target, bool speed, int level, float scale)
    {
        target.localScale = new Vector3(1.5f * scale, 1.5f * scale, 1f);
        target.localPosition = speed
            ? new Vector3((1.5f + level * 0.5f) * scale, -0.5f * scale, -9f)
            : new Vector3(-2.8f * scale, (-1.5f + level * 0.5f) * scale, -9f);
    }
}
