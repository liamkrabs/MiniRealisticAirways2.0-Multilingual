using System;
using System.Reflection;

namespace MiniRealisticAirways;

// Bind at scene entry so optional assemblies are not loaded by this plugin.
// Per-pair collision prediction calls typed delegates, never MethodInfo.Invoke.
internal static class CompanionMods
{
    private static Func<Aircraft, bool> cruising;
    private static Func<Aircraft, bool> nearDescent;
    private static Func<Waypoint, bool> transit;
    private static Func<bool> voice, speedWheel;

    internal static void Bind()
    {
        foreach (Assembly assembly in AppDomain.CurrentDomain.GetAssemblies())
        {
            string name = assembly.GetName().Name;
            if (BaseModIdentity.Matches(name) && cruising == null)
            {
                var api = BaseModIdentity.Api(assembly);
                CorridorName.Bind(assembly);
                cruising = Query<Aircraft>(api, "IsCruising");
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
