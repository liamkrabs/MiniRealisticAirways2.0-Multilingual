using System;
using System.Reflection;
using BepInEx.Bootstrap;
using TMPro;
using UnityEngine;

namespace MiniRealisticAirways;

// A missing, legacy or incompletely initialized host keeps the standalone paths.
internal static class SharedHost
{
    private static readonly Type Services = FindHost();

    private static Type FindHost()
    {
        if (!Chainloader.PluginInfos.TryGetValue(BaseModIdentity.PluginId, out var info) ||
            ReferenceEquals(info.Instance, null)) return null;
        var type = info.Instance.GetType().Assembly.GetType("MiniAirwaysBaseMod.ModUi.SharedModServices");
        return type?.GetProperty("Ready")?.GetValue(null) is true ? type : null;
    }

    private static T Bind<T>(string name) where T : Delegate
    {
        var method = Services?.GetMethod(name, BindingFlags.Static | BindingFlags.Public);
        return method == null ? null : Delegate.CreateDelegate(typeof(T), method, false) as T;
    }

    internal static readonly Action<string, Func<string, bool>, Func<bool>, Func<bool>> RegisterInput =
        Bind<Action<string, Func<string, bool>, Func<bool>, Func<bool>>>("RegisterInput");
    internal static readonly Func<string, string, bool, int> CheckBinding = Bind<Func<string, string, bool, int>>("CheckBinding");
    internal static readonly Action<string, Func<string, bool>, Action> BeginCapture =
        Bind<Action<string, Func<string, bool>, Action>>("BeginCapture");
    internal static readonly Action<string> CancelCapture = Bind<Action<string>>("CancelCapture");
    internal static readonly Func<string, bool> InputBlocked = Bind<Func<string, bool>>("InputBlocked");
    internal static bool HasInput => RegisterInput != null && CheckBinding != null && BeginCapture != null &&
        CancelCapture != null && InputBlocked != null;

    internal static readonly Action<Action<string>> SubscribeLocale = Bind<Action<Action<string>>>("SubscribeLocale");
    internal static readonly Func<string, string> ShapeArabic = Bind<Func<string, string>>("ShapeArabic");
    internal static readonly Func<TMP_Text, string, bool, bool> ApplyFace =
        Bind<Func<TMP_Text, string, bool, bool>>("ApplyFace");
}
