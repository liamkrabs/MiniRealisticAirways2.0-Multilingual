using System;
using BepInEx.Configuration;
using UnityEngine;

namespace MiniRealisticAirways;

internal enum FlightAction { AltitudeUp, AltitudeDown, SpeedUp, SpeedDown, Rename }

internal static class FlightBindings
{
    internal static readonly string[,] Defaults = { { "W", "WheelUp" }, { "S", "WheelDown" }, { "D", "" }, { "A", "" }, { "Space", "" } };
    private static readonly ConfigEntry<string>[,] entries = new ConfigEntry<string>[5, 2];
    private static readonly string[,] values = (string[,])Defaults.Clone();
    internal static int Revision { get; private set; }
    internal static bool Capturing { get; private set; }
    private static FlightAction captureAction;
    private static int captureSlot, captureFrame, consumedFrame = -1;
    internal static string MessageKey { get; private set; } = "";
    internal static bool Consumed => Capturing || consumedFrame == Time.frameCount ||
        (SharedHost.HasInput && SharedHost.InputBlocked("real"));

    internal static Func<string> ReadVoiceKey;
    internal static Func<bool> Transmitting;

    private static bool Overlaps(string chord, string key)
    {
        if (string.IsNullOrEmpty(chord) || string.IsNullOrEmpty(key)) return false;
        if (chord == key || chord.EndsWith("+" + key, StringComparison.Ordinal)) return true;
        return key switch
        {
            "LeftControl" or "RightControl" => chord.Contains("Ctrl+"),
            "LeftShift" or "RightShift" => chord.Contains("Shift+"),
            "LeftAlt" or "RightAlt" => chord.Contains("Alt+"),
            "LeftCommand" or "RightCommand" or "LeftApple" or "RightApple" => chord.Contains("Cmd+"),
            _ => false
        };
    }

    internal static bool UsesKey(string key)
    {
        foreach (var chord in values)
            if (Overlaps(chord, key)) return true;
        return false;
    }
    internal static void Initialize(ConfigFile config)
    {
        for (int a = 0; a < 5; a++) for (int s = 0; s < 2; s++)
        {
            entries[a,s] = config.Bind("Keybindings", ((FlightAction)a) + (s == 0 ? "Primary" : "Secondary"), Defaults[a,s], "Keyboard chord or WheelUp/WheelDown; blank disables this slot.");
            values[a,s] = Normalize(entries[a,s].Value, out bool valid);
            if (!valid || CheckBinding((FlightAction)a, values[a,s], loading: true) != 0) values[a,s] = Defaults[a,s];
        }
        // A malformed hand-edited duplicate cannot cause two commands on one press.
        for (int a = 0; a < 5; a++) for (int s = 0; s < 2; s++)
            for (int b = 0; b <= a; b++) for (int t = 0; t < 2; t++)
                if ((b < a || t < s) && values[a,s] != "" && values[a,s] == values[b,t]) values[a,s] = "";
        for(int a=0;a<5;a++)for(int s=0;s<2;s++)entries[a,s].Value=values[a,s];
        CacheBindings();
        if (SharedHost.HasInput)
            SharedHost.RegisterInput("real", UsesKey, () => RealisticAirwaysCompatibilityApi.IsEditingInput,
                () => RealisticAirwaysCompatibilityApi.IsFlightInputBlocked);
        Revision++;
    }
    internal static string Get(FlightAction a, int slot) => values[(int)a,slot];
    internal static string Display(FlightAction a) => Label(Get(a,0)) + (Get(a,1) == "" ? "" : " / " + Label(Get(a,1)));
    internal static string Label(string binding) => binding == "" ? ModLocalization.Get("controls.unbound") : binding.Replace("WheelUp", ModLocalization.Get("controls.wheelUp")).Replace("WheelDown", ModLocalization.Get("controls.wheelDown"));
    internal static bool Set(FlightAction action, int slot, string value)
    {
        string binding = Normalize(value, out bool valid);
        int reason = valid ? CheckBinding(action, binding) : 1;
        if (reason != 0) { MessageKey = reason == 2 ? "controls.conflict" : "controls.reserved"; Revision++; return false; }
        for (int a = 0; a < 5; a++) for (int s = 0; s < 2; s++)
            if ((a != (int)action || s != slot) && binding != "" && values[a,s] == binding) { MessageKey = "controls.conflict"; Revision++; return false; }
        values[(int)action,slot] = binding;
        if (entries[(int)action,slot] != null) entries[(int)action,slot].Value = binding;
        CacheBindings(); MessageKey = ""; Revision++; ModLocalization.RefreshSubscribers(); return true;
    }
    internal static void Reset()
    {
        CancelCapture();
        for (int a = 0; a < 5; a++) for (int slot = 0; slot < 2; slot++)
            if (CheckBinding((FlightAction)a, Defaults[a, slot]) == 2)
            {
                MessageKey = "controls.conflict";
                Revision++;
                return;
            }
        for (int a = 0; a < 5; a++) for (int s = 0; s < 2; s++)
        { values[a,s] = Defaults[a,s]; if (entries[a,s] != null) entries[a,s].Value = Defaults[a,s]; }
        CacheBindings(); MessageKey = ""; Revision++; ModLocalization.RefreshSubscribers();
    }
    internal static string TutorialText(string key,string value)
    {
        if(!key.StartsWith("tutorial.page.") || !key.EndsWith(".description")) return value;
        string Key(string label, FlightAction action) => ModLocalization.Get("controls." + label) + "  <b>" + Display(action) + "</b>";
        return key switch
        {
            "tutorial.page.altitude.description" => value + "\n" + Key("altitudeUp", FlightAction.AltitudeUp) + "\n" + Key("altitudeDown", FlightAction.AltitudeDown),
            "tutorial.page.speed.description" => value + "\n" + Key("speedUp", FlightAction.SpeedUp) + "\n" + Key("speedDown", FlightAction.SpeedDown),
            "tutorial.page.last.description" => value + "\n" + Key("rename", FlightAction.Rename),
            _ => value
        };
    }

    internal static string Normalize(string value, out bool valid)
    {
        valid = true; if (string.IsNullOrWhiteSpace(value)) return "";
        string[] parts = value.Trim().Split('+'); int mods = 0;
        for (int i = 0; i < parts.Length - 1; i++)
            switch (parts[i].Trim().ToLowerInvariant()) { case "ctrl": mods |= 1; break; case "shift": mods |= 2; break; case "alt": mods |= 4; break; case "cmd": mods |= 8; break; default: valid = false; break; }
        string key = parts[parts.Length-1].Trim();
        if (key != "WheelUp" && key != "WheelDown")
        {
            if (!Enum.TryParse(key, true, out KeyCode code) || !Enum.IsDefined(typeof(KeyCode), code) || code == KeyCode.None || IsModifier(code) || (int)code >= (int)KeyCode.Mouse0) valid = false;
            else key = code.ToString();
        }
        return valid ? ModPrefix(mods) + key : "";
    }
    private static int CheckBinding(FlightAction action, string binding, bool loading = false)
    {
        // Do not overwrite saved bindings on load. Check live PTT edits even
        // when running with only the voice plugin or with an older shared host.
        if (!loading && Overlaps(binding, ReadVoiceKey?.Invoke())) return 2;
        if (SharedHost.HasInput)
            return SharedHost.CheckBinding(action == FlightAction.Rename ? "rename" : "real", binding, loading);
        string[] parts = binding.Split('+'); string k = parts[parts.Length-1];
        return k == "Escape" || k == "Tab" || k == "Alpha1" || k == "Alpha2" || k == "Alpha3" || k == "Keypad1" || k == "Keypad2" || k == "Keypad3"
            // Existing Candidate7 bindings win over newly introduced time shortcuts.
            || (!loading && (k == "Alpha5" || k == "Keypad5" || k == "Z" || k == "X"))
            || (k == "Space" && (action != FlightAction.Rename || binding != "Space")) ? 1 : 0;
    }
    private static bool IsModifier(KeyCode k) => k == KeyCode.LeftControl || k == KeyCode.RightControl || k == KeyCode.LeftShift || k == KeyCode.RightShift || k == KeyCode.LeftAlt || k == KeyCode.RightAlt || k == KeyCode.LeftCommand || k == KeyCode.RightCommand;
    private static int Modifiers() => (Input.GetKey(KeyCode.LeftControl) || Input.GetKey(KeyCode.RightControl) ? 1 : 0) | (Input.GetKey(KeyCode.LeftShift) || Input.GetKey(KeyCode.RightShift) ? 2 : 0) | (Input.GetKey(KeyCode.LeftAlt) || Input.GetKey(KeyCode.RightAlt) ? 4 : 0) | (Input.GetKey(KeyCode.LeftCommand) || Input.GetKey(KeyCode.RightCommand) ? 8 : 0);
    private static string ModPrefix(int m) => ((m & 1) != 0 ? "Ctrl+" : "") + ((m & 2) != 0 ? "Shift+" : "") + ((m & 4) != 0 ? "Alt+" : "") + ((m & 8) != 0 ? "Cmd+" : "");
    // Parse normalized configuration on edit, not per aircraft/waypoint per frame.
    private static readonly KeyCode[] capturableKeys = (KeyCode[])Enum.GetValues(typeof(KeyCode));
    private static readonly (int Mods, KeyCode Key, int Wheel)[] keys = new (int, KeyCode, int)[10];
    private static int inputFrame = -1, pressedMask;
    private static void CacheBindings()
    {
        inputFrame = -1;
        for (int i = 0; i < keys.Length; i++)
        {
            string value = values[i / 2, i % 2];
            int mods = (value.Contains("Ctrl+") ? 1 : 0) | (value.Contains("Shift+") ? 2 : 0)
                | (value.Contains("Alt+") ? 4 : 0) | (value.Contains("Cmd+") ? 8 : 0);
            string key = value.Substring(value.LastIndexOf('+') + 1);
            int wheel = key == "WheelUp" ? 1 : key == "WheelDown" ? -1 : 0;
            Enum.TryParse(key, out KeyCode code);
            keys[i] = (mods, code, wheel);
        }
    }
    private static int PressedMask()
    {
        if (Consumed) return 0;
        if (inputFrame == Time.frameCount) return pressedMask;
        inputFrame = Time.frameCount;
        pressedMask = 0;
        int mods = Modifiers();
        float wheel = Input.GetAxis("Mouse ScrollWheel");
        if (wheel != 0f && CompanionMods.ClockOwnsWheel()) wheel = 0f;
        for (int i = 0; i < keys.Length; i++)
        {
            var key = keys[i];
            if (key.Mods == mods && (key.Wheel * wheel > 0 ||
                (key.Key != KeyCode.None && Input.GetKeyDown(key.Key))))
            {
                // Legacy settings may already overlap. A recording which owns
                // a held modifier wins only over chords using that same key.
                if (Transmitting?.Invoke() == true && Overlaps(values[i / 2, i % 2], ReadVoiceKey?.Invoke())) continue;
                pressedMask |= 1 << (i / 2);
            }
        }
        return pressedMask;
    }
    internal static bool Pressed(FlightAction a) => (PressedMask() & (1 << (int)a)) != 0;
    // Rename owns its key only when a waypoint is being edited (typically Space).
    internal static bool ShortcutPressed() => (PressedMask() & ~(1 << (int)FlightAction.Rename)) != 0;
    internal static void BeginCapture(FlightAction action, int slot)
    {
        if (SharedHost.HasInput) SharedHost.BeginCapture("real", AcceptCapture, EndCapture);
        captureAction = action;
        captureSlot = slot;
        captureFrame = Time.frameCount;
        Capturing = true;
        MessageKey = "controls.capture";
        Revision++;
    }

    internal static void CancelCapture()
    {
        if (SharedHost.HasInput) SharedHost.CancelCapture("real");
        if (Capturing) EndCapture();
    }

    private static void EndCapture()
    {
        Capturing = false;
        consumedFrame = Time.frameCount;
        MessageKey = "";
        Revision++;
    }

    private static bool AcceptCapture(string binding)
    {
        bool saved = Set(captureAction, captureSlot, binding);
        consumedFrame = Time.frameCount;
        if (saved) Capturing = false;
        Revision++;
        return saved;
    }

    internal static void PollCapture()
    {
        if (!Capturing || SharedHost.HasInput || captureFrame == Time.frameCount) return;
        if (Input.GetKeyDown(KeyCode.Escape)) { CancelCapture(); return; }
        string key = Input.GetAxis("Mouse ScrollWheel") > 0 ? "WheelUp" : Input.GetAxis("Mouse ScrollWheel") < 0 ? "WheelDown" : null;
        if (key == null) foreach (KeyCode k in capturableKeys)
            if ((int)k < (int)KeyCode.Mouse0 && k != KeyCode.None && !IsModifier(k) && Input.GetKeyDown(k)) { key = k.ToString(); break; }
        if (key == null) return;
        AcceptCapture(ModPrefix(Modifiers()) + key);
    }
}

internal static class FlightInputContext
{
    internal static bool MenuBlocked => FlightBindings.Consumed || LevelManager.Instance == null
        || LevelManager.Instance.ShowingPauseMenu || LevelManager.Instance.ShowingOptions
        || (GameOverManager.Instance != null && GameOverManager.Instance.GameOverFlag)
        || (UpgradeManager.Instance != null && UpgradeManager.Instance.HasShowingUpgradePanel);
    internal static bool CanFly => !MenuBlocked && !WaypointNameInput.AnyActive;
}
