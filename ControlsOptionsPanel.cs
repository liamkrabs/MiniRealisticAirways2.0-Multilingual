using System;
using System.Collections.Generic;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace MiniRealisticAirways;

internal sealed class ControlsOptionsPanel : MonoBehaviour
{
    private TMP_Text template, status;
    private RectTransform content;
    private ScrollRect scroll;
    private readonly List<(TMP_Text text, string key)> localized = new();
    private readonly List<TMP_Text> ownedLabels = new();
    private readonly List<(TMP_Text text, FlightAction action, int slot)> bindings = new();
    private readonly List<RectTransform> rows = new();
    private int localeRevision=-1, bindingRevision=-1;
    private float y;
    private static bool _registeredWithCoordinator;
    private bool _hostedMode;
    // A shared section supplies its own text and toggles. Register before
    // constructing the standalone controls so there is only one locale owner.
    internal static bool TryEnsureHosted(Button subtitles)
    {
        if (!BaseModOptionsBridge.IsAvailable) return false;
        RegisterWithCoordinator();
        if (!_registeredWithCoordinator) return false;
        HideRawSettingsClones(); // A late host may inherit a standalone setup.
        var hostRoot = subtitles.transform.parent.parent as RectTransform;
        if (hostRoot != null)
        {
            var panel = hostRoot.GetComponent<ControlsOptionsPanel>();
            if (panel == null) panel = hostRoot.gameObject.AddComponent<ControlsOptionsPanel>();
            panel._hostedMode = true;
            panel.bindingRevision = FlightBindings.Revision;
        }
        return true;
    }
    internal static void EnsureStandalone(Button subtitles,TMP_Text font)
    {
        if(subtitles==null||font==null||subtitles.transform.parent==null)return;
        if(subtitles.GetComponentInParent<ControlsOptionsPanel>()!=null)return;
        var root=subtitles.transform.parent.parent as RectTransform;
        if(root==null||root.GetComponent<ControlsOptionsPanel>()!=null)return;
        var standalone=root.gameObject.AddComponent<ControlsOptionsPanel>();standalone.Build(root,font);
    }
    private static void HideRawSettingsClones()
    {
        static void Hide(Component c) { if (c != null && c.gameObject.activeSelf) c.gameObject.SetActive(false); }
        Hide(Settings.windToggle); Hide(Settings.eventToggle); Hide(Settings.tcasToggle);
        Hide(Settings.windText); Hide(Settings.eventText); Hide(Settings.tcasText);
    }
    private static void RegisterWithCoordinator()
    {
        if(_registeredWithCoordinator)return;
        bool gameplay = BaseModOptionsBridge.RegisterSection("com.minirealisticairways.gameplay",200,()=>ModLocalization.Get("controls.mod"),builder=>
        {
            BaseModOptionsBridge.AddToggle(builder,"otherModes",()=>ModLocalization.Get("settings.otherModes"),
                ()=>Settings.EnabledInOtherModes, Settings.SetEnabledInOtherModes);
            BaseModOptionsBridge.AddToggle(builder,"wind",()=>ModLocalization.Get("settings.wind"),()=>!Settings.DISABLE_WIND,_=>Settings.OnWindButtonClick());
            BaseModOptionsBridge.AddToggle(builder,"events",()=>ModLocalization.Get("settings.events"),()=>!Settings.DISABLE_EVENTS,_=>Settings.OnEventButtonClick());
            BaseModOptionsBridge.AddToggle(builder,"tcas",()=>ModLocalization.Get("settings.tcas"),()=>!Settings.DISABLE_TCAS,_=>Settings.OnTCASButtonClick());
        });
        bool shortcuts = BaseModOptionsBridge.RegisterSection("com.minirealisticairways.bindings",210,()=>ModLocalization.Get("controls.bindings"),builder=>
        {
            BaseModOptionsBridge.AddReadonlyBinding(builder,"pause",()=>ModLocalization.Get("controls.pause"),"Space",()=>ModLocalization.Get("controls.locked"));
            BaseModOptionsBridge.AddReadonlyBinding(builder,"details",()=>ModLocalization.Get("controls.details"),"Tab",()=>ModLocalization.Get("controls.locked"));
            string[] names={"altitudeUp","altitudeDown","speedUp","speedDown","rename"};
            for(int a=0;a<5;a++)
            {
                FlightAction action=(FlightAction)a;
                string keyName="controls."+names[a];
                BaseModOptionsBridge.AddKeybindRow(
                    builder,
                    names[a],
                    ()=>ModLocalization.Get(keyName),
                    ()=>FlightBindings.Label(FlightBindings.Get(action,0)),
                    ()=>FlightBindings.BeginCapture(action,0),
                    ()=>{FlightBindings.CancelCapture();FlightBindings.Set(action,0,"");},
                    ()=>FlightBindings.Label(FlightBindings.Get(action,1)),
                    ()=>FlightBindings.BeginCapture(action,1),
                    ()=>{FlightBindings.CancelCapture();FlightBindings.Set(action,1,"");});
            }
            BaseModOptionsBridge.AddReadonlyBinding(builder,"menu",()=>ModLocalization.Get("controls.menu"),"Esc",()=>ModLocalization.Get("controls.locked"));
            BaseModOptionsBridge.AddButton(builder,"reset",()=>"",()=>ModLocalization.Get("controls.reset"),FlightBindings.Reset);
            BaseModOptionsBridge.AddNote(builder,"status",()=>FlightBindings.MessageKey==""?"":ModLocalization.Get(FlightBindings.MessageKey));
        });
        _registeredWithCoordinator = gameplay && shortcuts;
    }
    private static RectTransform Rect(string name,Transform parent)
    {var go=new GameObject(name,typeof(RectTransform));var r=go.GetComponent<RectTransform>();r.SetParent(parent,false);return r;}
    private static void Place(RectTransform r,float x,float y,float w,float h)
    {r.anchorMin=r.anchorMax=new Vector2(0,1);r.pivot=new Vector2(0,1);r.anchoredPosition=new Vector2(x,-y);r.sizeDelta=new Vector2(w,h);}
    private RectTransform Row(string name,float height=86)
    {var row=Rect(name,content);Place(row,0,y,1760,height);y+=height;rows.Add(row);return row;}
    private TMP_Text Label(Transform parent,string key,float x,float w)
    {
        var go=new GameObject(key,typeof(RectTransform));go.transform.SetParent(parent,false);
        TMP_Text text=go.AddComponent<TextMeshProUGUI>();ChineseTypography.CopyStockTypography(text,template);text.enableAutoSizing=false;text.fontSize=36;text.enableWordWrapping=true;text.overflowMode=TextOverflowModes.Overflow;text.raycastTarget=false;
        text.alignment=TextAlignmentOptions.MidlineRight;Place(text.rectTransform,x,0,w,80);
        ownedLabels.Add(text);if(key!="")localized.Add((text,key));return text;
    }
    private void Section(string key,bool gap)
    {
        if(gap)y+=74;
        var row=Row(key,100);var title=Label(row,key,20,1700);title.fontStyle=FontStyles.Bold;title.alignment=TextAlignmentOptions.MidlineLeft;
        var line=Rect("Divider",row);Place(line,20,82,1720,2);line.gameObject.AddComponent<Image>().color=new Color(1,1,1,0.5f);
    }
    private Button ActionButton(Transform row,float x,float width,string label,UnityEngine.Events.UnityAction action,out TMP_Text text)
    {
        var rect=Rect("Binding",row);Place(rect,x,10,width,62);
        var image=rect.gameObject.AddComponent<Image>();image.color=new Color(0.12f,0.16f,0.2f,0.95f);
        var button=rect.gameObject.AddComponent<Button>();button.targetGraphic=image;button.onClick.AddListener(action);
        text=Label(rect,label,10,width-20);Place(text.rectTransform,10,0,width-20,62);text.alignment=TextAlignmentOptions.Center;
        return button;
    }
    private void Locked(string key,string value)
    {var row=Row(key);Label(row,key,20,780);var t=Label(row,"",860,560);t.text=value;t.alignment=TextAlignmentOptions.Center;Label(row,"controls.locked",1460,270);locked.Add((t,value));}
    private readonly List<(TMP_Text text,string value)> locked=new();
    private void Build(RectTransform root,TMP_Text source)
    {
        // Copy typography onto fresh TMP components, never clone cached fallback submeshes.
        template=source;
        var canvas=root.GetComponentInParent<Canvas>();if(canvas!=null){canvas.overrideSorting=true;canvas.sortingLayerName="Text";canvas.sortingOrder=32760;}
        var original=new List<RectTransform>();foreach(Transform child in root)if(child!=template.transform&&child is RectTransform r)original.Add(r);
        foreach(var group in root.GetComponents<LayoutGroup>())group.enabled=false;
        var fitter=root.GetComponent<ContentSizeFitter>();if(fitter!=null)fitter.enabled=false;
        root.anchorMin=Vector2.zero;root.anchorMax=Vector2.one;root.offsetMin=new Vector2(400,140);root.offsetMax=new Vector2(-400,-120);
        var viewport=Rect("MRA_OptionsViewport",root);viewport.anchorMin=Vector2.zero;viewport.anchorMax=Vector2.one;viewport.offsetMin=Vector2.zero;viewport.offsetMax=Vector2.zero;
        viewport.gameObject.AddComponent<RectMask2D>();viewport.gameObject.AddComponent<Image>().color=new Color(0.05f,0.065f,0.08f,0.78f);
        content=Rect("MRA_OptionsContent",viewport);content.anchorMin=new Vector2(0,1);content.anchorMax=new Vector2(1,1);content.pivot=new Vector2(0.5f,1);content.anchoredPosition=Vector2.zero;content.sizeDelta=Vector2.zero;
        scroll=root.gameObject.AddComponent<ScrollRect>();scroll.viewport=viewport;scroll.content=content;scroll.horizontal=false;scroll.vertical=true;scroll.movementType=ScrollRect.MovementType.Clamped;scroll.scrollSensitivity=65;
        var barRect=Rect("Scroll bar",root);barRect.anchorMin=new Vector2(1,0);barRect.anchorMax=new Vector2(1,1);barRect.pivot=new Vector2(1,0.5f);barRect.sizeDelta=new Vector2(12,0);barRect.anchoredPosition=Vector2.zero;
        barRect.gameObject.AddComponent<Image>().color=new Color(1,1,1,.1f);var bar=barRect.gameObject.AddComponent<Scrollbar>();
        var handle=Rect("Handle",barRect);handle.anchorMin=Vector2.zero;handle.anchorMax=Vector2.one;handle.sizeDelta=Vector2.zero;handle.gameObject.AddComponent<Image>().color=new Color(1,1,1,.6f);bar.handleRect=handle;bar.targetGraphic=handle.GetComponent<Image>();bar.direction=Scrollbar.Direction.BottomToTop;scroll.verticalScrollbar=bar;
        Section("controls.general",false);
        foreach(var row in original)
        {
            row.SetParent(content,false);Place(row,0,y,1760,74);if(row.name!="Zoom")y+=74;rows.Add(row);
            // Native scene callbacks hide these rows; the new full options view owns their visibility.
            if(row.name!="Zoom")row.gameObject.SetActive(true);
        }
        Section("controls.mod",true);
        ModRow("settings.wind",Settings.windToggle,Settings.windText);
        ModRow("settings.events",Settings.eventToggle,Settings.eventText);
        ModRow("settings.tcas",Settings.tcasToggle,Settings.tcasText);
        Section("controls.bindings",true);
        Locked("controls.pause","Space");Locked("controls.details","Tab");
        string[] names={"altitudeUp","altitudeDown","speedUp","speedDown","rename"};
        for(int a=0;a<5;a++)
        {
            var row=Row("controls."+names[a]);Label(row,"controls."+names[a],20,780);
            for(int s=0;s<2;s++)
            {
                FlightAction action=(FlightAction)a;int slot=s;float x=840+s*450;
                ActionButton(row,x,340,"",()=>FlightBindings.BeginCapture(action,slot),out var t);bindings.Add((t,action,slot));
                ActionButton(row,x+346,80,"",()=>{FlightBindings.CancelCapture();FlightBindings.Set(action,slot,"");},out var clear);clear.text="×";
            }
        }
        Locked("controls.menu","Esc");
        var reset=Row("Reset");ActionButton(reset,1040,680,"controls.reset",FlightBindings.Reset,out _);
        status=Label(Row("Status",110),"",20,1700);
        status.alignment=TextAlignmentOptions.MidlineLeft;
        content.sizeDelta=new Vector2(0,y);scroll.verticalNormalizedPosition=1;
        Refresh();
    }
    private void ModRow(string key,Button button,TMP_Text text)
    {
        var row=Row(key);button.transform.SetParent(row,false);Place(button.GetComponent<RectTransform>(),1120,26,28,28);
        text.transform.SetParent(row,false);Place(text.rectTransform,20,0,780,80);text.alignment=TextAlignmentOptions.MidlineRight;
    }
    private static void SetBindingLabel(TMP_Text text,string value)
    {
        foreach (char c in value)
            if (c > 127)
            {
                ChineseTypography.SetText(text, value, ChineseTypography.StockTextRole.SettingsLabel);
                return;
            }
        ArabicTextFormatter.SetText(text, value);
        LocalizedFontRegistry.ApplyKeycap(text, value);
    }
    private void Refresh()
    {
        foreach(var pair in localized)
        {
            pair.text.gameObject.SetActive(true);
            ChineseTypography.SetText(pair.text,ModLocalization.Get(pair.key),ChineseTypography.StockTextRole.SettingsLabel);
        }
        foreach(var pair in bindings){pair.text.gameObject.SetActive(true);SetBindingLabel(pair.text, FlightBindings.Label(FlightBindings.Get(pair.action,pair.slot)));}
        foreach(var pair in locked){pair.text.gameObject.SetActive(true);SetBindingLabel(pair.text,pair.value);}
        if(status!=null){status.gameObject.SetActive(true);ChineseTypography.SetText(status,FlightBindings.MessageKey==""?"":ModLocalization.Get(FlightBindings.MessageKey),ChineseTypography.StockTextRole.SettingsLabel);}
        foreach(var pair in new[]{Settings.windText,Settings.eventText,Settings.tcasText})if(pair!=null){Place(pair.rectTransform,20,0,780,80);pair.alignment=TextAlignmentOptions.MidlineRight;}
        localeRevision=ModLocalization.Revision;bindingRevision=FlightBindings.Revision;
    }
    private void LateUpdate()
    {
        if(_hostedMode)
        {
            // Locale commits go through Settings.OnLocaleChanged. Only a
            // key capture can change without a committed locale notification.
            if(bindingRevision!=FlightBindings.Revision)
            {
                bindingRevision=FlightBindings.Revision;
                BaseModOptionsBridge.RequestRefresh();
            }
            return;
        }
        if(content==null)return;
        foreach(var row in rows)
            if (row != null && !row.gameObject.activeSelf && row.name != "Zoom") row.gameObject.SetActive(true);
        if(localeRevision!=ModLocalization.Revision||bindingRevision!=FlightBindings.Revision)Refresh();
        scroll.vertical=!FlightBindings.Capturing;
        // Stock locale switching may set TMP's RTL flag after our formatter. These labels
        // already contain visual-order Arabic; a second RTL pass reverses key names too.
        static void KeepVisualOrder(TMP_Text text) { if (text != null && text.isRightToLeftText) text.isRightToLeftText = false; }
        foreach(var text in ownedLabels) KeepVisualOrder(text);
        KeepVisualOrder(Settings.windText); KeepVisualOrder(Settings.eventText); KeepVisualOrder(Settings.tcasText);
    }
    private void OnDisable(){if(FlightBindings.Capturing)FlightBindings.CancelCapture();}
}
