using System;

namespace DarkCellars
{
    // Pure detector/transition math, shared by the runtime and regression checks.
    internal static class CellarMath
    {
        internal static float Clamp01(float value) => Math.Max(0f, Math.Min(1f, value));

        internal static float Score(float occlusion, float cover, float lowerLevel, bool sheltered, bool requireShelter)
        {
            if (requireShelter && !sheltered) return 0f;
            float overhead = Clamp01((occlusion - 0.45f) / 0.50f);
            float score = (0.42f * overhead + 0.18f * Clamp01(cover) + 0.40f * Clamp01(lowerLevel))
                * (0.28f + 0.72f * overhead);
            // With RequireShelter disabled, geometry remains fully usable in modded rooms.
            return Clamp01(score);
        }

        internal static float Factor(float score, float start, float full)
        {
            start = Math.Max(0f, Math.Min(0.95f, start));
            full = Math.Max(start + 0.001f, Math.Min(1f, full));
            return Clamp01((score - start) / (full - start));
        }

        internal static float LayerEvidence(int layers, float firstDistance)
        {
            if (layers < 2) return 0f;
            float proximity = 1f - Clamp01((firstDistance - 3f) / 5f);
            return (layers >= 3 ? 1f : 0.72f) * (0.72f + 0.28f * proximity);
        }
    }

    internal struct LightingBlend
    {
        public float Night;
        public float Cellar;
        public float Total => Night + Cellar;

        internal void MoveTo(float night, float cellar, float deltaTime, float fadeIn, float fadeOut)
        {
            night = CellarMath.Clamp01(night);
            cellar = Math.Min(CellarMath.Clamp01(cellar), 1f - night);
            float n = night - Night, c = cellar - Cellar;
            float distance = Math.Max(Math.Abs(n), Math.Abs(c));
            if (distance < 0.00001f) { Night = night; Cellar = cellar; return; }
            float seconds = cellar + 0.5f * night > Cellar + 0.5f * Night + 0.00001f ? fadeIn : fadeOut;
            float step = Math.Min(1f, Math.Max(0f, deltaTime) / Math.Max(0.05f, seconds) / distance);
            // Move both weights together: switching profiles never exceeds 100% contribution.
            Night += n * step;
            Cellar += c * step;
        }
    }
}
