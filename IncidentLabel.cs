using TMPro;
using UnityEngine;

namespace MiniRealisticAirways;

// Realistic mode supplies content and color only. All active status lines,
// including the stock emergency, use the shared AircraftLabels presenter.
internal sealed class IncidentLabel
{
    private readonly TMP_Text text;
    private readonly Color savedColor;
    private readonly string savedText;
    private readonly bool wasActive;

    internal IncidentLabel(TMP_Text label)
    {
        text = label;
        savedColor = text.color;
        savedText = text.text;
        wasActive = text.gameObject.activeSelf;
    }

    internal void Show(string code, Color color)
    {
        if (text == null) return;
        var parent = text.transform.parent;
        if (parent != null && !parent.gameObject.activeSelf) parent.gameObject.SetActive(true);
        if (text.text != code) text.text = code;
        if (text.color != color) text.color = color;
        if (!text.gameObject.activeSelf) text.gameObject.SetActive(true);
    }

    internal void Restore()
    {
        if (text == null) return;
        text.color = savedColor;
        text.text = savedText;
        text.gameObject.SetActive(wasActive);
    }
}
