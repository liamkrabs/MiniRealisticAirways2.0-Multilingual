using System;
using HarmonyLib;
using TMPro;
using UnityEngine;
using UnityEngine.UI;
using Object = UnityEngine.Object;
using Table = Tutorial.TutorialTableRenderer;

namespace MiniRealisticAirways;

[HarmonyPatch]
internal static class MainMenuManagerPatch
{
    [HarmonyPostfix, HarmonyPriority(Priority.Last)]
    [HarmonyPatch(typeof(MainMenuManager), "OnManualButtonClick")]
    private static void Mount(RectTransform ___ManualRT)
    {
        foreach (var table in ___ManualRT.GetComponentsInChildren<Table>())
        {
            if (table.name.IndexOf("AdvTutorialGroup", StringComparison.OrdinalIgnoreCase) < 0 &&
                table.name.IndexOf("Advanced", StringComparison.OrdinalIgnoreCase) < 0) continue;
            var content = (RectTransform)table.transform.parent;
            if (content.GetComponent<RealismManual>() != null) return;
            var heading = content.Find("AdvHeading");
            if (heading == null && table.transform.GetSiblingIndex() > 0)
                heading = content.GetChild(table.transform.GetSiblingIndex() - 1);
            if (heading == null || heading.GetComponentInChildren<TMP_Text>(true) == null) continue;
            content.gameObject.AddComponent<RealismManual>().Build(table, heading);
            return;
        }
    }

    [HarmonyPrefix, HarmonyPriority(Priority.First)]
    [HarmonyPatch(typeof(MainMenuManager), "Update")]
    private static bool Escape()
    {
        if (!Tutorial.Visible || !Input.GetKeyDown(KeyCode.Escape)) return true;
        Tutorial.Close();
        return false;
    }
}

// A separate, text-only group avoids creating video loaders for the six
// topics. Reuse the native heading, band height and content margins.
internal sealed class RealismManual : MonoBehaviour
{
    private TMP_Text heading;
    private Image originalBand;
    private RectTransform topics;
    private RectOffset padding;
    private float bandHeight;
    private readonly TMP_Text[] labels = new TMP_Text[Tutorial.Topics.Length];

    internal void Build(Table advanced, Transform source)
    {
        var title = Object.Instantiate(source.gameObject, transform);
        title.name = "RealismHeading";
        title.transform.SetSiblingIndex(advanced.transform.GetSiblingIndex() + 1);
        StockLocalizationUtility.Detach(title);
        heading = title.GetComponentInChildren<TMP_Text>(true);

        var group = new GameObject("RealismTopics", typeof(RectTransform));
        topics = (RectTransform)group.transform;
        topics.SetParent(transform, false);
        topics.SetSiblingIndex(title.transform.GetSiblingIndex() + 1);
        padding = advanced.GetComponent<GridLayoutGroup>().padding;
        var sample = advanced.GetComponentInChildren<global::Tutorial.TutorialContainer>(true);
        var band = sample != null ? sample.transform.Find("Background/Container/Title") as RectTransform : null;
        originalBand = band != null ? band.GetComponent<Image>() : null;
        var nativeTitle = band != null ? band.GetComponentInChildren<TMP_Text>(true) : null;
        bandHeight = band != null ? band.rect.height : 39f;
        var content = (RectTransform)transform;
        topics.SetSizeWithCurrentAnchors(RectTransform.Axis.Horizontal, ((RectTransform)advanced.transform).rect.width);
        for (int i = 0; i < labels.Length; i++)
        {
            int page = i;
            var cell = new GameObject("Topic_" + Tutorial.Topics[i], typeof(RectTransform), typeof(Image), typeof(Button));
            cell.transform.SetParent(topics, false);
            var rt = (RectTransform)cell.transform;
            rt.anchorMin = rt.anchorMax = rt.pivot = new Vector2(0,1);
            var button = cell.GetComponent<Button>();
            button.targetGraphic = cell.GetComponent<Image>();
            if (originalBand != null) button.image.sprite = originalBand.sprite;
            button.onClick.AddListener(() => Tutorial.Open(page));
            var label = new GameObject("Title", typeof(RectTransform), typeof(TextMeshProUGUI)).GetComponent<TMP_Text>();
            label.rectTransform.SetParent(cell.transform, false);
            label.rectTransform.anchorMin = Vector2.zero;
            label.rectTransform.anchorMax = Vector2.one;
            label.rectTransform.offsetMin = new Vector2(4, 0);
            label.rectTransform.offsetMax = new Vector2(-4, 0);
            label.font = heading.font;
            label.alignment = TextAlignmentOptions.Center;
            label.enableAutoSizing = false;
            label.fontSize = nativeTitle != null ? nativeTitle.fontSize : 20f;
            label.enableWordWrapping = false;
            label.raycastTarget = false;
            labels[i] = label;
        }
        ModLocalization.LocaleChanged += Refresh;
        Refresh(ModLocalization.CurrentLocaleCode);
        var stack = content.GetComponent<VerticalLayoutGroup>();
        if (stack != null) stack.childControlHeight = false;
        var fitter = content.GetComponent<ContentSizeFitter>() ?? content.gameObject.AddComponent<ContentSizeFitter>();
        fitter.verticalFit = ContentSizeFitter.FitMode.PreferredSize;
        LayoutRebuilder.ForceRebuildLayoutImmediate(content);
    }

    private void Refresh(string code)
    {
        ChineseTypography.SetText(heading, ModLocalization.Get("tutorial.title"), ChineseTypography.StockTextRole.ModalTitle);
        float x = padding.left, y = padding.top;
        const float gap = 24f;
        for (int i = 0; i < labels.Length; i++)
        {
            var label = labels[i];
            label.color = heading.color;
            label.transform.parent.GetComponent<Image>().color = originalBand != null ? originalBand.color : new Color32(86,86,90,255);
            ChineseTypography.SetText(label, Tutorial.Heading(i), ChineseTypography.StockTextRole.ManualButton);
            float width = Mathf.Ceil(label.GetPreferredValues(label.text, Mathf.Infinity, Mathf.Infinity).x) + 48;
            if (x>padding.left && x+width>topics.rect.width-padding.right)
            {
                x=padding.left;
                y+=bandHeight+gap;
            }
            var rt=(RectTransform)label.transform.parent;
            rt.sizeDelta=new Vector2(width,bandHeight);
            rt.anchoredPosition=new Vector2(x,-y);
            x+=width+gap;
        }
        topics.SetSizeWithCurrentAnchors(RectTransform.Axis.Vertical,y+bandHeight+padding.bottom);
        LayoutRebuilder.MarkLayoutForRebuild((RectTransform)transform);
    }

    private void OnDestroy() => ModLocalization.LocaleChanged -= Refresh;
}
