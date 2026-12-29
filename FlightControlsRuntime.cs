using UnityEngine;

namespace MiniRealisticAirways;

internal sealed class FlightControlsRuntime : MonoBehaviour
{
    private float nextReport;
    private bool wasFlying;
    private double previousSafetyMs;
    private long previousUpdate;
    private float heldSince = -1f;

    // The simulation can stop while the HUD continues to render. Do not
    // resume it here: a pause may belong to the player, a modal or another mod.
    private void CheckClock(float now, bool active)
    {
        var level = LevelManager.Instance;
        if (!active || level == null || level.ShowingPauseMenu || level.ShowingOptions ||
            (GameOverManager.Instance != null && GameOverManager.Instance.GameOverFlag))
        {
            heldSince = -1f;
            return;
        }
        if (Time.timeScale <= 0f)
        {
            if (heldSince < 0f) heldSince = now;
            return;
        }
        if (heldSince >= 0f && now - heldSince >= .75f)
            Plugin.Log?.LogInfo($"Flight clock resumed after {now - heldSince:F2}s at zero scale, timeScale {Time.timeScale:F2}");
        heldSince = -1f;
    }

    internal static void Ensure()
    {
        if (FindObjectOfType<FlightControlsRuntime>() != null) return;
        var root = new GameObject("MRA flight controls");
        DontDestroyOnLoad(root);
        root.AddComponent<FlightControlsRuntime>();
    }

    private void LateUpdate() => CompanionMods.UpdateCorridorSorting();

    private void Update()
    {
        // Options remain available when the current flight uses stock physics.
        FlightBindings.PollCapture();
        long started = System.Diagnostics.Stopwatch.GetTimestamp();
        bool active = FlightSession.Running && Application.isFocused;
        bool flying = active && Time.timeScale > 0f;
        float now = Time.unscaledTime;
        CheckClock(now, active);
        double wallMs = (started - previousUpdate) * 1000.0 / System.Diagnostics.Stopwatch.Frequency;
        previousUpdate = started;
        // unscaledDeltaTime describes the previous frame. Ignore menu transitions,
        // the first frame after a pause and background throttling.
        if (flying && wasFlying && wallMs >= 100 && (now >= nextReport || wallMs >= 750))
        {
            nextReport = now + 10f;
            var manager = AircraftManager.Instance;
            if (manager != null)
            {
                int count = (manager.inboundAircraft?.Count ?? 0) + (manager.outboundAircraft?.Count ?? 0);
                Plugin.Log?.LogWarning($"Slow flight frame {wallMs:F0} ms, Unity delta {Time.unscaledDeltaTime * 1000:F0} ms, " +
                    $"incident and safety update {previousSafetyMs:F2} ms, aircraft {count}, timeScale {Time.timeScale:F2}");
            }
        }
        wasFlying = flying;
        if (FlightSession.Running)
        {
            long start = System.Diagnostics.Stopwatch.GetTimestamp();
            FlightIncidents.Tick();
            SafetyDirector.Tick();
            previousSafetyMs = (System.Diagnostics.Stopwatch.GetTimestamp() - start)
                * 1000.0 / System.Diagnostics.Stopwatch.Frequency;
        }
    }
}
