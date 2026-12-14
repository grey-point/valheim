using System;
using System.Collections.Generic;
using HarmonyLib;
using UnityEngine;

namespace GreyPoint.BoneSpire;

// SetEnv applies the local presentation. Weather selection and GetCurrentEnvironment keep their native values.
[HarmonyPatch(typeof(EnvMan), "SetEnv", new[] {typeof(EnvSetup),typeof(float),typeof(float),typeof(float),typeof(float),typeof(float)})]
internal static class SpireAtmosphere
{
    private static readonly HashSet<SpireBehaviour> Greaters = new HashSet<SpireBehaviour>();
    private static readonly Func<EnvMan,string,EnvSetup> Lookup = AccessTools.MethodDelegate<Func<EnvMan,string,EnvSetup>>(
        AccessTools.Method(typeof(EnvMan),"GetEnv", new[] {typeof(string)}));
    private static readonly Func<EnvMan,EnvSetup,EnvSetup,float,EnvSetup> Transition =
        AccessTools.MethodDelegate<Func<EnvMan,EnvSetup,EnvSetup,float,EnvSetup>>(AccessTools.Method(typeof(EnvMan),
            "InterpolateEnvironment",new[] {typeof(EnvSetup),typeof(EnvSetup),typeof(float)}));
    private static EnvMan world;
    private static Player viewer;
    private static EnvSetup dark, last, from;
    private static string presetName;
    private static float checkAt, progress;
    private static bool inside, showingDark;

    internal static void Register(SpireBehaviour spire)
    {
        if (spire != null && spire.IsGreater) { Greaters.Add(spire); Invalidate(); }
    }
    internal static void Unregister(SpireBehaviour spire) { Greaters.Remove(spire); Invalidate(); }
    internal static void Invalidate() => checkAt = 0f;
    internal static void Reset() { Greaters.Clear(); ResetView(null,null); }
    private static void ResetView(EnvMan manager, Player player)
    {
        world = manager; viewer = player; dark = last = from = null;
        presetName = null; checkAt = 0f; progress = 1f; inside = showingDark = false;
    }

    [HarmonyPriority(Priority.Last)]
    private static void Prefix(EnvMan __instance, ref EnvSetup __0, float __5, string ___m_forceEnv)
    {
        var player = Player.m_localPlayer;
        if (world != __instance || viewer != player) ResetView(__instance, player);
        if (player == null || __0 == null || !string.IsNullOrEmpty(___m_forceEnv))
        {
            if (last != null || showingDark) ResetView(__instance, player);
            return;
        }
        bool active = SpireConfig.NightEnabled && SpireConfig.NightRadius > 0f && EnvMan.IsNight();
        if (active && Time.unscaledTime >= checkAt)
        {
            checkAt = Time.unscaledTime + .2f;
            inside = false;
            var here = player.transform.position;
            foreach (var spire in Greaters)
            {
                if (spire == null || !spire.isActiveAndEnabled) continue;
                var center = spire.transform.position;
                if (SpireRules.Within(here.x, here.z, center.x, center.z, SpireConfig.NightRadius)) { inside = true; break; }
            }
        }
        if (!active) { inside = false; checkAt = 0; }
        bool changed = inside && presetName != SpireConfig.NightPreset;
        if (changed)
        {
            presetName = SpireConfig.NightPreset;
            dark = Lookup(__instance, presetName);
            if (dark == null) BoneSpirePlugin.Log.LogWarning("Night environment unavailable: " + presetName);
        }
        bool want = active && inside && dark != null;
        if (want != showingDark || (want && changed))
        {
            from = last ?? __0;
            progress = 0f;
            showingDark = want;
        }
        if (!want && progress >= 1f) { last = from = null; return; }
        var end = want ? dark : __0;
        progress = Mathf.Min(1f, progress + Mathf.Max(0f, __5) / 3f);
        last = progress < 1f ? Transition(__instance, from, end, progress) : end;
        __0 = last;
        if (progress >= 1f) from = null;
    }
}
