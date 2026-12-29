// Shared by standalone mods. Canonical source: Base Mod Rendering.
// Update with tools/sync_aircraft_labels.py. Do not edit the generated copies.
using HarmonyLib;
using TMPro;
using UnityEngine;

namespace MiniAirways.Presentation;

// A single owner no matter which subset or load order is in use. Bind to
// the existing name object. A hidden label does not need a layout tick.
[DefaultExecutionOrder(12000)]
internal sealed class AircraftLabels : MonoBehaviour
{
    private const string Owner = "com.miniairways.presentation.aircraft-labels";
    private Aircraft plane;
    private TMP_Text nameText, status;
    private SpriteRenderer panel;
    private Renderer nameMesh, statusMesh;
    private Sprite outlineSprite;
    private Vector2[] outline;
    private float axisX, axisY, topOffset;
    private Vector3 nameOrigin, statusOrigin;
    private bool originalHidden, originalAuto, badge, nativeEmergency, styled;
    private float originalSize, originalNameSize, nameSpacing, wordSpacing, statusSpacing, halfWidth, compact;
    private string lastName, lastCode;

    internal static void Install()
    {
        if (Harmony.HasAnyPatches(Owner)) return;
        var h = new Harmony(Owner);
        h.Patch(AccessTools.Method(typeof(Aircraft), "InitCallSign"),
            postfix: new HarmonyMethod(typeof(AircraftLabels), nameof(Attach)));
        h.Patch(AccessTools.Method(typeof(Aircraft), "ProcessEVText"),
            postfix: new HarmonyMethod(typeof(AircraftLabels), nameof(NativeReward)));
    }

    internal static bool IsSupporter(Aircraft a) =>
        a.isVIP || a.aircraftVoiceAndSubtitles is SPVoiceANdSubtitlesController;

    internal static bool IsStoryFlight(Aircraft a) =>
        a is AirForceOneEVAircraft ||
        a.aircraftVoiceAndSubtitles is MU919VoiceAndSubtitlesController or AWE1549VoiceAndSubtitlesController;

    internal static bool HasFixedCallsign(Aircraft a) => IsSupporter(a) || IsStoryFlight(a);

    // The scripted Hudson landing is a dual engine loss. Classify only its
    // active controller, never a string match or a pre-event reservation.
    internal static bool EngineLoss(Aircraft a) =>
        a.aircraftVoiceAndSubtitles is AWE1549VoiceAndSubtitlesController;

    private static void Attach(Aircraft __instance) => Bind(__instance);

    private static AircraftLabels Bind(Aircraft a)
    {
        if (a == null || a.mainMenuMode || a.Panel == null || a.callsignText == null)
            return null;
        var host = a.callsignText.gameObject;
        var view = host.GetComponent<AircraftLabels>();
        if (view != null) return view;
        view = host.AddComponent<AircraftLabels>();
        view.plane = a;
        view.nameText = a.callsignText;
        view.status = a.callsignStatText;
        view.panel = a.Panel.GetComponent<SpriteRenderer>();
        view.nameMesh = a.callsignText.GetComponent<Renderer>();
        if (view.status != null) view.statusMesh = view.status.GetComponent<Renderer>();
        return view;
    }

    // Stock emergency turnbacks write a rich-text EM + reward into the name
    // mesh. Wait for that reveal so the departure is not marked prematurely.
    private static void NativeReward(Aircraft __instance, ref string __result)
    {
        if (!__instance.isEmergency || __instance.isVIP) return;
        var view = Bind(__instance);
        if (view == null || view.statusMesh == null) return;
        view.nativeEmergency = true;
        view.status.text = "EM";
        view.status.color = Color.red;
        if (!view.nameText.gameObject.activeSelf) view.nameText.gameObject.SetActive(true);
        if (!view.status.gameObject.activeSelf) view.status.gameObject.SetActive(true);
        // ProcessEVText only supplies the stock TMP string. Do not change
        // the reward countdown or the actual flight number.
        __result = __instance.callsign;
    }

    private void LateUpdate()
    {
        if (plane == null || panel == null || nameMesh == null) return;
        if (nativeEmergency && status != null && (!plane.isEmergency || plane.state == Aircraft.State.TouchedDown))
        {
            nativeEmergency = false;
            status.gameObject.SetActive(false);
        }
        var bounds = panel.bounds;
        string code = statusMesh != null && status != null && status.isActiveAndEnabled ? status.text : null;
        if (string.IsNullOrEmpty(code))
        {
            Restore();
            if (!nameMesh.forceRenderingOff && !string.IsNullOrEmpty(nameText.text)) LayoutRow(bounds, false);
            return;
        }
        if (code == "EM" && EngineLoss(plane))
            status.text = code = "EG";
        bool wasChanged = !styled || lastName != nameText.text || lastCode != code;
        if (wasChanged) Style(code);
        if (badge)
        {
            var point = AircraftLabelRules.IncidentAnchor(bounds.center, bounds.size.x, code == "EG", out float span);
            float next = span * .5f / Mathf.Max(.001f, Mathf.Abs(status.transform.lossyScale.x));
            if (wasChanged || Mathf.Abs(next - halfWidth) > .00001f)
            {
                halfWidth = next;
                status.ForceMeshUpdate();
            }
            bool hide = !HasFixedCallsign(plane);
            if (nameMesh.forceRenderingOff != hide) nameMesh.forceRenderingOff = hide;
            if (!hide) LayoutRow(bounds, false);
            // The status object is parented to the name, so place it last.
            Move(status.transform, point.x, point.y);
        }
        else LayoutRow(bounds, true);
    }

    private float FrameTop(Bounds frame)
    {
        // Sliced frames resize the authored mesh. Their renderer already
        // includes the live size and rotation. Simple sprites can have a
        // tight mesh inside a larger transparent rectangle.
        if (panel.drawMode != SpriteDrawMode.Simple) return frame.max.y;
        var sprite = panel.sprite;
        if (sprite == null) return frame.max.y;
        var m = panel.localToWorldMatrix;
        float x = panel.flipX ? -m.m10 : m.m10;
        float y = panel.flipY ? -m.m11 : m.m11;
        bool changed = sprite != outlineSprite;
        if (changed)
        {
            outlineSprite = sprite;
            outline = sprite.vertices;
        }
        if (outline == null || outline.Length == 0) return frame.max.y;
        if (changed || x != axisX || y != axisY)
        {
            axisX = x;
            axisY = y;
            topOffset = AircraftLabelRules.OutlineTop(outline, x, y);
        }
        return m.m13 + topOffset;
    }

    private void LayoutRow(Bounds frame, bool paired)
    {
        var name = nameMesh.bounds;
        var prefix = paired ? statusMesh.bounds.size : Vector3.zero;
        if (name.size.y <= 0 || name.size.x <= 0 || (paired && prefix.x <= 0)) return;
        var row = AircraftLabelRules.Row(frame.center.x, FrameTop(frame), name.size, prefix, compact);
        Center(nameMesh, name.center, row.nameX, row.y);
        // Child bounds must be read after moving the parent.
        if (paired) Center(statusMesh, statusMesh.bounds.center, row.prefixX, row.y);
    }

    private void Style(string code)
    {
        Restore();
        nameOrigin = nameText.transform.localPosition;
        statusOrigin = status.transform.localPosition;
        originalHidden = nameMesh.forceRenderingOff;
        originalAuto = status.enableAutoSizing;
        originalSize = status.fontSize;
        originalNameSize = nameText.fontSize;
        nameSpacing = nameText.characterSpacing;
        wordSpacing = nameText.wordSpacing;
        statusSpacing = status.characterSpacing;
        lastCode = code;
        lastName = nameText.text ?? "";
        badge = AircraftLabelRules.IsIncident(code);
        styled = true;
        if (badge)
        {
            status.enableAutoSizing = false;
            status.fontSize = AircraftLabelRules.BadgeSize;
            status.OnPreRenderText += FitBadge;
        }
        else
        {
            compact = AircraftLabelRules.Compactness(code.Length + lastName.Length);
            float scale = 1f - .055f * compact;
            nameText.characterSpacing = nameSpacing - 2.5f * compact;
            nameText.wordSpacing = wordSpacing - 4f * compact;
            status.characterSpacing = statusSpacing - 2.5f * compact;
            nameText.fontSize = originalNameSize * scale;
            status.fontSize = originalSize * scale;
            status.ForceMeshUpdate();
        }
        nameText.ForceMeshUpdate();
    }

    private void OnDisable() => Restore();

    private void Restore()
    {
        if (!styled) return;
        styled = false;
        if (status != null)
        {
            if (badge) status.OnPreRenderText -= FitBadge;
            status.transform.localPosition = statusOrigin;
            status.enableAutoSizing = originalAuto;
            status.fontSize = originalSize;
            status.characterSpacing = statusSpacing;
        }
        if (nameMesh != null) nameMesh.forceRenderingOff = originalHidden;
        if (nameText != null)
        {
            nameText.transform.localPosition = nameOrigin;
            nameText.characterSpacing = nameSpacing;
            nameText.wordSpacing = wordSpacing;
            nameText.fontSize = originalNameSize;
        }
    }

    private static void Center(Renderer r, Vector3 center, float x, float y)
    {
        var delta = new Vector3(x - center.x, y - center.y, 0f);
        if (delta.sqrMagnitude > 1e-10f) r.transform.position += delta;
    }

    private static void Move(Transform t, float x, float y)
    {
        var pos = t.position;
        if (Mathf.Abs(x - pos.x) > .00001f || Mathf.Abs(y - pos.y) > .00001f)
            t.position = new Vector3(x, y, pos.z);
    }

    private void FitBadge(TMP_TextInfo info)
    {
        if (halfWidth <= 0 || info.characterCount != 2) return;
        ref var a = ref info.characterInfo[0];
        ref var b = ref info.characterInfo[1];
        if (!a.isVisible || !b.isVisible) return;
        const float inset = AircraftLabelRules.BadgeSize * .0003f;
        float edge = Mathf.Max(halfWidth + inset,
            (a.topRight.x - a.bottomLeft.x + b.topRight.x - b.bottomLeft.x) * .5f + .0025f);
        float y = -.5f * (Mathf.Max(a.topRight.y, b.topRight.y) + Mathf.Min(a.bottomLeft.y, b.bottomLeft.y));
        Shift(info, ref a, new Vector3(-edge - a.bottomLeft.x, y, 0));
        Shift(info, ref b, new Vector3(edge - b.topRight.x, y, 0));
    }

    private static void Shift(TMP_TextInfo text, ref TMP_CharacterInfo c, Vector3 delta)
    {
        var vertices = text.meshInfo[c.materialReferenceIndex].vertices;
        for (int k = c.vertexIndex; k < c.vertexIndex + 4; ++k) vertices[k] += delta;
        c.bottomLeft += delta;
        c.bottomRight += delta;
        c.topLeft += delta;
        c.topRight += delta;
        c.origin += delta.x;
        c.xAdvance += delta.x;
        c.baseLine += delta.y;
        c.ascender += delta.y;
        c.descender += delta.y;
    }
}
