using UnityEngine;

namespace MiniRealisticAirways;

internal enum GoAroundReason { None, Wind, Altitude, Speed, RunwayClosed, RunwayTraffic }

// The warning's own visibility is authoritative, including pause and speed changes.
internal sealed class GoAroundNotice : MonoBehaviour
{
    private Aircraft aircraft;
    private GoAroundReason reason;
    private SpriteRenderer icon;
    private Texture2D ownedTexture;
    private Sprite ownedSprite;
    private GoAroundReason ownedReason;
    private float started, fallbackEnd;

    internal bool WarningActive => aircraft != null && (aircraft.GoAroundWarner != null
        ? aircraft.GoAroundWarner.activeInHierarchy : Time.time < fallbackEnd);

    internal static void Show(Aircraft aircraft, GoAroundReason reason)
    {
        if (aircraft == null || reason == GoAroundReason.None) return;
        var notice = aircraft.GetComponent<GoAroundNotice>();
        if (notice == null) notice = aircraft.gameObject.AddComponent<GoAroundNotice>();
        notice.aircraft = aircraft;
        notice.reason = reason;
        notice.started = Time.unscaledTime;
        notice.fallbackEnd = Time.time + PatchLandCoroutine.GoAroundWarningDuration;
    }

    private void LateUpdate()
    {
        if (aircraft == null) { Destroy(this); return; }
        if (!WarningActive) { if (icon != null) icon.enabled = false; return; }
        var fuel = aircraft.GetComponent<FuelGauge>()?.spriteRenderer_;
        if (fuel == null || fuel.sprite == null) return;
        Sprite sprite = reason == GoAroundReason.Wind ? Plugin.windsock_?.ArrowSprite : GaugeArrowTexture.GetSprite();
        if (reason == GoAroundReason.RunwayClosed || reason == GoAroundReason.RunwayTraffic) sprite = RunwaySprite();
        if (sprite == null) return;
        if (icon == null)
        {
            var go = new GameObject("Go-around reason icon");
            go.transform.SetParent(aircraft.transform, false);
            icon = go.AddComponent<SpriteRenderer>();
            icon.color = Color.white;
            AircraftVisualSortingController.GetOrCreate(aircraft)?.RegisterGaugeRenderers(new[] { icon });
        }
        icon.sprite = sprite;
        float angle = reason == GoAroundReason.Wind ? 90f - Plugin.windsock_.windDirection_
            : reason == GoAroundReason.Speed ? -90f : 0f;
        icon.transform.rotation = Quaternion.Euler(0, 0, angle);
        PlaceIcon(icon, fuel);
        icon.enabled = Mathf.Repeat(Time.unscaledTime - started, 0.8f) < 0.4f;
    }

    // All aircraft warning symbols share the same fuel-relative size and spacing.
    internal static void PlaceIcon(SpriteRenderer icon, SpriteRenderer fuel, int slot = 0)
    {
        var sprite = icon.sprite;
        // Departures have no fuel gauge. Reserve its normal world-sized canvas
        // so traffic warnings are still visible at the same HUD corner.
        var bounds = fuel != null && fuel.sprite != null ? fuel.bounds
            : new Bounds(icon.transform.parent.TransformPoint(new Vector3(1f, 1f, -5f))
                + new Vector3(0.175f, 0.175f, 0f), new Vector3(0.35f, 0.35f, 0f));
        float size = bounds.size.y;
        float unit = Mathf.Max(sprite.bounds.size.x, sprite.bounds.size.y);
        var parentScale = icon.transform.parent.lossyScale;
        icon.transform.localScale = new Vector3(size / unit / Mathf.Max(0.0001f, Mathf.Abs(parentScale.x)),
            size / unit / Mathf.Max(0.0001f, Mathf.Abs(parentScale.y)), 1f);
        var center = new Vector3(bounds.max.x + size * (0.75f + slot * 1.25f), bounds.center.y, bounds.center.z);
        // Gauge arrows have a corner pivot; center their visible bounds just like the wind sprite.
        icon.transform.position = center - icon.transform.TransformVector(sprite.bounds.center);
    }

    private Sprite RunwaySprite()
    {
        if (ownedSprite != null && ownedReason == reason) return ownedSprite;
        if (ownedSprite != null) Destroy(ownedSprite);
        if (ownedTexture != null) Destroy(ownedTexture);
        ownedReason = reason;
        const int size = 32;
        ownedTexture = new Texture2D(size, size, TextureFormat.RGBA32, false);
        ownedTexture.name = reason == GoAroundReason.RunwayClosed ? "Go-around runway closed" : "Go-around runway traffic";
        var pixels = new Color32[size * size];
        for (int y = 0; y < size; y++) for (int x = 0; x < size; x++)
        {
            int mirrored = x < 16 ? x : 31 - x;
            bool drawn = reason == GoAroundReason.RunwayClosed
                ? x >= 3 && x < 29 && y >= 3 && y < 29 && (System.Math.Abs(x - y) <= 2 || System.Math.Abs(x + y - 31) <= 2)
                : mirrored >= 3 && mirrored <= 14 && (System.Math.Abs(y - 16) <= 1 || (mirrored >= 9 && System.Math.Abs(y - 16) <= 14 - mirrored));
            pixels[y * size + x] = drawn ? new Color32(255, 255, 255, 255) : new Color32(0, 0, 0, 0);
        }
        ownedTexture.SetPixels32(pixels); ownedTexture.Apply(false, true);
        ownedSprite = Sprite.Create(ownedTexture, new Rect(0, 0, size, size), new Vector2(0.5f, 0.5f), 100f);
        return ownedSprite;
    }

    private void OnDestroy()
    {
        if (icon != null) Destroy(icon.gameObject);
        if (ownedSprite != null) Destroy(ownedSprite);
        if (ownedTexture != null) Destroy(ownedTexture);
    }
}

// Keep the original radio warning, but do not write a go-around subtitle.
[HarmonyLib.HarmonyPatch(typeof(SubtitlesManager), "SetFailedToLand")]
internal static class GoAroundSubtitles
{
    private static bool Prefix() => !FlightSession.Enabled;
}
