using System;

namespace GreyPoint.BoneSpire;

public static class SpireRules
{
    public const int GreaterWidth = 6;
    public const int GreaterHeight = 3;
    public const int LesserWidth = 2;
    public const int LesserRows = 2;
    public const int GreaterCapacity = GreaterWidth * GreaterHeight * 50;
    public const int LesserCapacity = LesserWidth * LesserRows * 50;
    internal static ProtectionValues Protection = new ProtectionValues(10, 100, 0, 5, 100);
    public static float MinimumRadius => Protection.GreaterMin;
    public static float MaximumRadius => Protection.GreaterMax;
    public static float LinkRadius => Protection.Link;
    public static float SatelliteBonus => Protection.LesserMax;

    internal static int OrnamentStage(float coveredHeight, float mountHeight)
    {
        double amount = coveredHeight - (mountHeight - .1f);
        return amount <= 0 ? 0 : (int)Math.Min(5, Math.Ceiling(amount * 2d));
    }

    public static int Width(bool greater) => greater ? GreaterWidth : LesserWidth;
    public static int Rows(bool greater) => greater ? GreaterHeight : LesserRows;

    public static int Capacity(bool greater, int stackSize) =>
        (int)Math.Min(int.MaxValue, (long)Width(greater) * Rows(greater) * Math.Max(1, stackSize));

    public static int RecoveryRows(bool greater, int itemCount)
    {
        int width = Width(greater);
        return (int)Math.Max(Rows(greater), ((long)Math.Max(0, itemCount) + width - 1) / width);
    }

    public static int Stage(int stored, bool greater, int capacity = 0)
    {
        if (capacity <= 0) capacity = greater ? GreaterCapacity : LesserCapacity;
        int stage = (int)((long)Math.Max(0, Math.Min(capacity, stored)) * 20 / capacity);
        return !greater && stored > 0 ? Math.Max(1, stage) : stage;
    }

    public static float LesserHeight(int stage) => stage < 4 ? 4f : stage < 11 ? 8f : 12f;
    public static bool Full(int stored, int capacity) => capacity > 0 && stored >= capacity;
    public static float Fill(int stored, int capacity) =>
        capacity <= 0 ? 0f : (float)Math.Max(0d, Math.Min(1d, (double)stored / capacity));
    public static float LesserBonus(int stored, int capacity) => Protection.Lerp(Protection.LesserMin, SatelliteBonus, Fill(stored, capacity));
    public static float Radius(int stored, int capacity, float lesserBonus) =>
        (float)Math.Min(float.MaxValue, (double)Protection.Lerp(MinimumRadius, MaximumRadius, Fill(stored, capacity)) + Math.Max(0f, lesserBonus));

    public static bool Within(float ax, float az, float bx, float bz, float radius)
    {
        double dx = (double)ax - bx;
        double dz = (double)az - bz;
        return dx * dx + dz * dz <= (double)radius * radius;
    }

    public static bool CanDeposit(bool bone, int stored, int amount, int capacity) =>
        bone && amount > 0 && stored >= 0 && (long)stored + amount <= capacity;

    public static bool ShouldSuppressSpawn(bool protectedPosition, bool hostileFaction, bool raid) =>
        protectedPosition && (hostileFaction || raid);
}

internal sealed class ProtectionValues
{
    internal readonly float GreaterMin, GreaterMax, LesserMin, LesserMax, Link;
    internal ProtectionValues(float greaterMin, float greaterMax, float lesserMin, float lesserMax, float link)
    {
        GreaterMin = Distance(greaterMin, 10f);
        GreaterMax = Math.Max(GreaterMin, Distance(greaterMax, 100f));
        LesserMin = Distance(lesserMin, 0f);
        LesserMax = Math.Max(LesserMin, Distance(lesserMax, 5f));
        Link = Distance(link, 100f);
    }

    internal static float Distance(float value, float fallback) =>
        float.IsInfinity(value) || float.IsNaN(value) ? fallback : Math.Max(0f, value);
    internal float Lerp(float min, float max, float fill) => (float)(min + ((double)max - min) * fill);
}
