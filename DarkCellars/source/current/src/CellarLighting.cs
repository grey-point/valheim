using System;
using HarmonyLib;
using UnityEngine;

namespace DarkCellars
{
    internal static class LightingProfile
    {
        internal static EnvSetup Create(EnvSetup source, LightingBlend blend, float ambient, float celestial)
        {
            EnvSetup copy = source.Clone();
            float night = CellarMath.Clamp01(blend.Night);
            float cellar = Math.Min(CellarMath.Clamp01(blend.Cellar), 1f - night);
            float vanilla = 1f - night - cellar;
            float ambientWeight = night + cellar * Math.Max(0f, ambient);
            float lightWeight = night + cellar * CellarMath.Clamp01(celestial);

            copy.m_ambColorDay = Mix(source.m_ambColorDay, source.m_ambColorNight, vanilla, ambientWeight);
            copy.m_ambColorNight = Mix(source.m_ambColorNight, source.m_ambColorNight, vanilla, ambientWeight);
            // Celestial strength is applied to intensity ONCE, not also to RGB.
            copy.m_sunColorMorning = Mix(source.m_sunColorMorning, source.m_sunColorNight, vanilla, night + cellar);
            copy.m_sunColorDay = Mix(source.m_sunColorDay, source.m_sunColorNight, vanilla, night + cellar);
            copy.m_sunColorEvening = Mix(source.m_sunColorEvening, source.m_sunColorNight, vanilla, night + cellar);
            copy.m_sunColorNight = source.m_sunColorNight;
            copy.m_lightIntensityDay = source.m_lightIntensityDay * vanilla + source.m_lightIntensityNight * lightWeight;
            copy.m_lightIntensityNight = source.m_lightIntensityNight * (vanilla + lightWeight);
            return copy;
        }

        private static Color Mix(Color current, Color night, float currentWeight, float nightWeight)
        {
            return new Color(current.r * currentWeight + night.r * nightWeight,
                current.g * currentWeight + night.g * nightWeight,
                current.b * currentWeight + night.b * nightWeight, current.a);
        }
    }

    // SetEnv is private in Valheim 1.0.16, so nameof(EnvMan.SetEnv) cannot compile.
    [HarmonyPatch(typeof(EnvMan), "SetEnv", new[] { typeof(EnvSetup), typeof(float), typeof(float), typeof(float), typeof(float), typeof(float) })]
    internal static class CellarLightingPatch
    {
        [HarmonyPriority(Priority.Last)]
        private static void Prefix(ref EnvSetup __0, out EnvSetup __state)
        {
            __state = null;
            if (__0 == null || !DarkCellarsPlugin.CanApplyLighting || DarkCellarsPlugin.Blend.Total < 0.0001f)
                return;
            try
            {
                // EnvSetup.Clone is a MemberwiseClone in the supplied game assembly.
                // Only value fields are changed; shared environments and referenced assets stay intact.
                EnvSetup copy = LightingProfile.Create(__0, DarkCellarsPlugin.Blend,
                    DarkCellarsPlugin.AmbientNightMultiplier.Value, DarkCellarsPlugin.CelestialLightMultiplier.Value);
                __state = __0;
                __0 = copy;
            }
            catch (Exception ex)
            {
                DarkCellarsPlugin.FailSoft("lighting", ex);
            }
        }

        [HarmonyPriority(Priority.First)]
        private static void Postfix(ref EnvSetup __0, EnvSetup __state)
        {
            if (__state != null) __0 = __state;
        }

        [HarmonyPriority(Priority.First)]
        private static void Finalizer(ref EnvSetup __0, EnvSetup __state)
        {
            // Also restore the argument when the game or another patch throws.
            // Never suppress an exception from the game or another mod.
            if (__state != null) __0 = __state;
        }
    }
}
