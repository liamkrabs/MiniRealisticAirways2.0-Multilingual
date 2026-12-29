using HarmonyLib;
using TMPro;
using UIComponents.GameOverScreens;
using UnityEngine;

namespace MiniRealisticAirways;

// The engine glyph and the fuel can use the same renderer, pivot and footprint.
internal static class EngineIndicator
{
    private static Texture2D texture;
    private static Sprite sprite;

    internal static Sprite GetSprite()
    {
        if (sprite != null) return sprite;
        sprite = StatusIconSprite.Solid("Engine fault", StatusIconGeometry.Engine(), 48, .35f,
            Vector2.zero, new Color32(255,60,45,255), out texture);
        return sprite;
    }

    internal static void Reset()
    {
        if (sprite != null) Object.Destroy(sprite);
        if (texture != null) Object.Destroy(texture);
        sprite = null;
        texture = null;
    }
}

[HarmonyPatch(typeof(GameOverScreen), "SetGameOverEvent")]
internal static class FuelFailure
{
    internal const string Key = "mra_fuel_exhausted";
    private static string callsign;
    internal static void Reset() => callsign = null;

    internal static void End(Aircraft aircraft)
    {
        if (GameOverManager.Instance == null || GameOverManager.Instance.GameOverFlag) return;
        if (MapManager.gameMode == GameMode.SandBox)
        {
            LevelManager.Instance.CrashGameOver(aircraft, null);
            return;
        }
        callsign = aircraft.callsign;
        GameOverManager.Instance.GameOver(aircraft, Key);
    }

    private static void Postfix(GameOverScreen __instance, string gameOverEvent)
    {
        var existing = __instance.transform.Find("Fuel exhausted");
        if (existing != null) existing.gameObject.SetActive(gameOverEvent == Key);
        if (gameOverEvent != Key || existing != null) return;
        var go = new GameObject("Fuel exhausted",typeof(RectTransform),typeof(TextMeshProUGUI));
        go.transform.SetParent(__instance.transform,false);
        var text = go.GetComponent<TextMeshProUGUI>();
        text.rectTransform.anchorMin = new Vector2(.1f,.84f);
        text.rectTransform.anchorMax = new Vector2(.9f,.94f);
        text.rectTransform.offsetMin = text.rectTransform.offsetMax = Vector2.zero;
        text.enableAutoSizing=true;
        text.fontSizeMin=14; text.fontSizeMax=32;
        text.alignment=TextAlignmentOptions.Center;
        text.color=new Color(1f,.4f,.2f);
        text.raycastTarget=false;
        var message = ModLocalization.Format("incident.empty", callsign);
        ChineseTypography.SetHudText(text,message,"Fuel exhausted");
        ArabicTextFormatter.SetText(text,message);
    }
}
