using System;
using TMPro;
using UIComponents.Modals;
using UnityEngine;

namespace MiniRealisticAirways;

// The first flight and manual use identical text, including the player's
// current bindings. Reading a single topic never consumes the first flight.
public static class Tutorial
{
    internal static readonly string[] Topics = { "altitude", "speed", "type", "events", "wind", "last" };
    private const string Seen = "MiniRealisticAirways.FirstFlightGuide.v1";
    private static ModalWithButton modal;
    private static int index;
    private static NextButton next;
    private static RectTransform close;
    private static Vector2 closeAtEnd, closeWithNext;

    internal static string Heading(int page) => ModLocalization.Get("tutorial.page." + Topics[page] + ".heading");
    internal static bool Visible => modal != null;

    internal static GameObject ShowFirstFlight()
    {
        if (PlayerPrefs.GetInt(Seen, 0) != 0) return null;
        var guide = Open(0);
        if (guide != null)
        {
            PlayerPrefs.SetInt(Seen, 1);
            PlayerPrefs.Save();
        }
        return guide;
    }

    internal static GameObject Open(int page)
    {
        if (modal != null || ModalManager.Instance == null) return null;
        modal = ModalManager.NewModalWithButtonStatic("MiniRealisticAirways.Guide");
        if (modal == null) return null;
        // The game's ModalManager is under the sliding home panel.
        // Keep the dialog in menu canvas coordinates while Manual/Maps is open.
        var menu = UnityEngine.Object.FindObjectOfType<MainMenuManager>();
        var home = HarmonyLib.AccessTools.Field(typeof(MainMenuManager), "MainRT").GetValue(menu) as RectTransform;
        modal.transform.SetParent(home.parent, false);
        modal.transform.SetAsLastSibling();
        var body = modal.description.rectTransform;
        body.anchorMin = body.anchorMax = body.pivot = new Vector2(.5f, .5f);
        body.anchoredPosition = new Vector2(0, -16);
        body.sizeDelta = new Vector2(1340, 420);
        modal.heading.gameObject.SetActive(false);
        modal.description.enableWordWrapping = true;
        modal.description.lineSpacing = 6;
        index = page;
        // Keep the stock close handler and borrow the actual manual's Next
        // control. The hidden centre action must never take focus.
        modal.button.gameObject.SetActive(false);
        close = (RectTransform)modal.GetComponentInChildren<CloseButton>(true).transform;
        closeAtEnd = close.anchoredPosition;
        // The inactive mobile table is also loaded on Windows. Resolve the
        // button from the live PC manual instead of the first serialized table.
        var book = home.parent.GetComponentInChildren<UIComponents.Modals.TutorialModal>(true);
        // Match the existing grey bar and its physical sizes. Only this
        // text-only page gets more space for paragraphs instead of a video.
        float barWidth = book != null ? ((RectTransform)book.title.transform.parent).rect.width : 1007.4f;
        ((RectTransform)modal.title.transform.parent).SetSizeWithCurrentAnchors(RectTransform.Axis.Horizontal, barWidth);
        modal.title.rectTransform.SetSizeWithCurrentAnchors(RectTransform.Axis.Horizontal, barWidth);
        modal.title.enableAutoSizing = false;
        modal.title.fontSize = book != null ? book.title.fontSize : 34.5f;
        modal.description.enableAutoSizing = false;
        modal.description.fontSize = book != null ? book.description.fontSize : 26.9f;
        var template = book != null ? book.GetComponentInChildren<NextButton>(true) : null;
        next = null;
        if (template != null)
        {
            next = UnityEngine.Object.Instantiate(template, close.parent, false);
            next.name = "Next";
            var prev = book.GetComponentInChildren<PrevButton>(true);
            closeWithNext = prev != null ? ((RectTransform)prev.transform).anchoredPosition
                : closeAtEnd - Vector2.right * (close.rect.width + 30);
            next.gameObject.SetActive(true);
            next.onClick.AddListener(Advance);
        }
        var toggle = modal.GetComponentInChildren<DontShowAgainToggle>(true);
        if (toggle != null) toggle.gameObject.SetActive(false);
        Render();
        modal.Show();
        if (!modal.GetComponent<CanvasGroup>().interactable)
        {
            modal.PostHide();
            modal = null;
            return null;
        }
        ModalTypographyController.Attach(modal)?.ScheduleRefresh(ModLocalization.Revision);
        return modal.gameObject;
    }

    private static bool HasNext => next != null && index + 1 < Topics.Length;

    private static void Advance()
    {
        if (!HasNext) return;
        index++;
        Render();
    }

    internal static void Close()
    {
        if (modal != null && modal.GetComponent<CanvasGroup>().interactable)
            modal.GetComponentInChildren<CloseButton>(true).onClick.Invoke();
    }

    private static void Render()
    {
        if (modal == null) return;
        modal.SetTitle(ModLocalization.Get("tutorial.title") + "-" + Heading(index));
        modal.SetDescription(ModLocalization.Get("tutorial.page." + Topics[index] + ".description").Trim());
        modal.SetDescriptionTextAlign(ModLocalization.IsRtl ? TextAlignmentOptions.Right : TextAlignmentOptions.Left);
        if (next != null) next.gameObject.SetActive(HasNext);
        // The current host lays out the visible footer from the right edge.
        // Standalone and older hosts retain the stock right-anchored offsets.
        if (close.parent is RectTransform line && line.TryGetComponent<UnityEngine.UI.HorizontalLayoutGroup>(out _))
            UnityEngine.UI.LayoutRebuilder.ForceRebuildLayoutImmediate(line);
        else
            close.anchoredPosition = HasNext ? closeWithNext : closeAtEnd;
        ModalTypographyController.Attach(modal)?.ApplyNow();
    }

    public static void SubscribeLocaleChanges()
    {
        ModLocalization.LocaleChanged -= OnLocaleChanged;
        ModLocalization.LocaleChanged += OnLocaleChanged;
    }

    internal static void ResetSceneState()
    {
        modal = null;
        next = null;
        close = null;
        ModLocalization.LocaleChanged -= OnLocaleChanged;
    }

    private static void OnLocaleChanged(string code)
    {
        if (Plugin.windsock_ != null) Plugin.windsock_.RefreshText();
        Render();
    }

    public static bool ShowEnLocale() =>
        string.Equals(ModLocalization.CurrentLocaleCode, "en", StringComparison.OrdinalIgnoreCase);
}
