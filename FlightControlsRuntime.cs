using UnityEngine;

namespace MiniRealisticAirways;

internal sealed class FlightControlsRuntime : MonoBehaviour
{
    internal static void Ensure()
    {
        if (FindObjectOfType<FlightControlsRuntime>() != null) return;
        var root = new GameObject("MRA flight controls");
        DontDestroyOnLoad(root);
        root.AddComponent<FlightControlsRuntime>();
    }

    private void Update()
    {
        // Options remain available when the current flight uses stock physics.
        FlightBindings.PollCapture();
        if (FlightSession.Running) SafetyDirector.Tick();
    }
}
