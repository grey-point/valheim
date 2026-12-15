namespace GreyPoint.BoneSpire;

internal static class LanternFit
{
    internal const int Links = 5;
    internal const float Pitch = .084f;
    internal const float Drop = (Links-1)*Pitch+.055f;
    internal const float MaxRadius = .335f;
    internal const float MaxHeight = .91f;

    // Item art is authored for a hand socket. A standing prop supplies the
    // exact native up axis even when the shared mesh is imported rotated.
    internal static int Axis(float x, float y, float z)
        => y>=x && y>=z ? 1 : z>=x ? 2 : 0;

    internal static float Scale(float x,float y,float z)
    {
        float radius=.5f*(float)System.Math.Sqrt(x*x+z*z);
        return System.Math.Min(1f,System.Math.Min(MaxHeight/System.Math.Max(.001f,y),
            MaxRadius/System.Math.Max(.001f,radius)));
    }
}
