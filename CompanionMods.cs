using System;
using System.Reflection;
using HarmonyLib;
using UnityEngine;
using UnityEngine.Rendering;

namespace MiniRealisticAirways;

// Bind at scene entry so optional assemblies are not loaded by this plugin.
// Per-pair collision prediction calls typed delegates, never MethodInfo.Invoke.
internal static class CompanionMods
{
    private static Func<Aircraft, bool> cruising;
    private static Func<Aircraft, bool> nearDescent;
    private static Func<Waypoint, bool> transit;
    private static Func<bool> voice, speedWheel;
    private static Func<Component> corridorManager;
    private static SortingGroup corridorGroup;
    private static int originalCorridorLayer, originalCorridorOrder;

    internal static void Bind()
    {
        foreach (Assembly assembly in AppDomain.CurrentDomain.GetAssemblies())
        {
            string name = assembly.GetName().Name;
            if (BaseModIdentity.Matches(name) && cruising == null)
            {
                var api = BaseModIdentity.Api(assembly);
                CorridorName.Bind(assembly);
                SpecialFlights.Bind(assembly);
                var manager = assembly.GetType("MiniAirwaysBaseMod.AirCorridorManager") ??
                    assembly.GetType(name + ".AirCorridorManager");
                var instance = manager?.GetProperty("Instance", BindingFlags.Static | BindingFlags.Public | BindingFlags.NonPublic);
                var managerGetter = instance?.GetGetMethod(true);
                if (managerGetter != null && typeof(Component).IsAssignableFrom(managerGetter.ReturnType))
                    corridorManager = Delegate.CreateDelegate(typeof(Func<Component>), managerGetter, false) as Func<Component>;
                cruising = Query<Aircraft>(api, "IsCruising");
                if (cruising != null && corridorManager != null) BindCorridorFade(assembly, name);
                nearDescent = Query<Aircraft>(api, "IsNearDescent");
                transit = Query<Waypoint>(api, "IsTransitHandover");
                var wheel = api?.GetMethod("HandlesSpeedWheel", BindingFlags.Public | BindingFlags.Static, null, Type.EmptyTypes, null);
                if (wheel?.ReturnType == typeof(bool))
                    speedWheel = Delegate.CreateDelegate(typeof(Func<bool>), wheel, false) as Func<bool>;
            }
            if (name == "MiniAirwaysVoiceMod" && voice == null)
            {
                var mode = assembly.GetType("MiniAirwaysVoiceMod.Game.VoiceModeState");
                var getter = mode?.GetProperty("IsVoiceModeActive", BindingFlags.Public | BindingFlags.Static)?.GetGetMethod();
                if (getter?.ReturnType == typeof(bool))
                    voice = Delegate.CreateDelegate(typeof(Func<bool>), getter, false) as Func<bool>;
            }
        }
    }

    private static Func<T, bool> Query<T>(Type type, string name)
    {
        var method = type?.GetMethod(name, BindingFlags.Public | BindingFlags.Static, null, new[] { typeof(T) }, null);
        if (method == null || method.ReturnType != typeof(bool)) return null;
        return Delegate.CreateDelegate(typeof(Func<T, bool>), method, false) as Func<T, bool>;
    }

    // The Base Mod fades every renderer under Panel and AP during cruise.
    // Suppress only that write. The original aircraft colors, transparent
    // pixels, progress bar and transition animation stay under their owners.
    private static void BindCorridorFade(Assembly assembly, string name)
    {
        try
        {
            var hud = assembly.GetType("MiniAirwaysBaseMod.AirCorridorHudController") ??
                assembly.GetType(name + ".AirCorridorHudController");
            var fade = hud?.GetMethod("ApplyAlphaToAircraft", BindingFlags.Instance | BindingFlags.NonPublic,
                null, new[] { typeof(float) }, null);
            if (fade == null || fade.ReturnType != typeof(void))
            {
                Plugin.Log?.LogWarning("Base Mod corridor fade hook unavailable. Using its original opacity behavior.");
                return;
            }
            var harmony = new Harmony(PluginInfo.PLUGIN_GUID + ".corridor.opacity");
            harmony.Patch(fade, prefix: new HarmonyMethod(typeof(CompanionMods), nameof(AllowCorridorFade)));
        }
        catch (Exception ex)
        {
            Plugin.Log?.LogWarning("Could not bind optional corridor fade hook: " + ex.GetBaseException().Message);
        }
    }

    private static bool AllowCorridorFade() => !FlightSession.Running;

    internal static void UpdateCorridorSorting()
    {
        var manager = FlightSession.Running ? corridorManager?.Invoke() : null;
        if (corridorGroup != null && (manager == null || corridorGroup.gameObject != manager.gameObject))
        {
            corridorGroup.sortingLayerID = originalCorridorLayer;
            corridorGroup.sortingOrder = originalCorridorOrder;
            corridorGroup = null;
        }
        if (manager == null || corridorGroup != null) return;
        corridorGroup = manager.GetComponent<SortingGroup>();
        if (corridorGroup == null) return;
        originalCorridorLayer = corridorGroup.sortingLayerID;
        originalCorridorOrder = corridorGroup.sortingOrder;
        corridorGroup.sortingLayerID = SortingLayer.NameToID(FlightVisualOrder.LayerName);
        corridorGroup.sortingOrder = FlightVisualOrder.Corridor;
    }

    internal static bool ClockOwnsWheel() => speedWheel?.Invoke() == true;
    internal static bool? VoiceActive() => voice?.Invoke();
    internal static bool OwnsHandover(Waypoint point) => transit?.Invoke(point) == true;
    internal static bool IsCruising(Aircraft aircraft) => cruising?.Invoke(aircraft) == true;
    internal static bool AboveTerrain(Aircraft aircraft) => IsCruising(aircraft) && nearDescent?.Invoke(aircraft) == false;

    internal static bool Separated(Aircraft a, Aircraft b)
    {
        if (cruising == null || nearDescent == null) return false;
        bool ac = cruising(a);
        if (ac == cruising(b)) return false;
        return !nearDescent(ac ? a : b);
    }
}
