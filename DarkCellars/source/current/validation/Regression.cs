using System;
using System.IO;
using System.Linq;
using System.Reflection;
using System.Runtime.CompilerServices;
using System.Runtime.Serialization;
using DarkCellars;
using UnityEngine;
using BepInEx;

internal static class Regression
{
    private static int _passed;
    static int Main(string[] args)
    {
        AppDomain.CurrentDomain.AssemblyResolve += (sender, e) => {
            string name = new AssemblyName(e.Name).Name + ".dll";
            foreach (string directory in args) {
                string path = Path.Combine(directory, name);
                if (File.Exists(path)) return Assembly.LoadFrom(path);
            }
            return null;
        };
        try { Run(); System.Console.WriteLine("PASS: " + _passed + " regression checks against the compiled plugin and supplied assemblies."); return 0; }
        catch (Exception ex) { System.Console.WriteLine("FAIL: " + ex); return 1; }
    }

    [MethodImpl(MethodImplOptions.NoInlining)]
    private static void Run()
    {
        var plugin = (BepInPlugin)Attribute.GetCustomAttribute(typeof(DarkCellarsPlugin), typeof(BepInPlugin));
        Check(plugin.GUID == "greypoint.darkcellars" && plugin.Version == new System.Version(0,1,1), "BepInEx metadata/version");
        var signature = new[] { typeof(EnvSetup), typeof(float), typeof(float), typeof(float), typeof(float), typeof(float) };
        Check(typeof(EnvMan).GetMethod("SetEnv", BindingFlags.NonPublic | BindingFlags.Instance, null, signature, null) != null, "exact Harmony target signature");
        Check(typeof(Heightmap).GetMethods().Any(m => m.Name == "GetHeight" && m.IsStatic && m.GetParameters().Length == 2 && m.GetParameters()[1].IsOut), "terrain API out parameter");

        EnvSetup source = MakeEnvironment();
        var fields = typeof(EnvSetup).GetFields(BindingFlags.Public | BindingFlags.Instance);
        object[] snapshot = fields.Select(f => f.GetValue(source)).ToArray();
        EnvSetup vanilla = LightingProfile.Create(source, default(LightingBlend), 0.45f, 0f);
        Check(!System.Object.ReferenceEquals(source, vanilla), "separate environment object");
        Check(fields.All(f => System.Object.Equals(f.GetValue(source), f.GetValue(vanilla))), "zero blend is exact passthrough");
        EnvSetup night = LightingProfile.Create(source, new LightingBlend { Night = 1f }, 0.45f, 0f);
        ColorNear(night.m_ambColorDay, source.m_ambColorNight, "night ambient target");
        Near(night.m_lightIntensityDay, source.m_lightIntensityNight, "night directional target");
        ColorNear(night.m_sunColorDay, source.m_sunColorNight, "night color target");
        EnvSetup cellar = LightingProfile.Create(source, new LightingBlend { Cellar = 1f }, 0.45f, 0f);
        ColorNear(cellar.m_ambColorDay, new Color(0.09f,0.135f,0.18f,1f), "full cellar ambient");
        ColorNear(cellar.m_ambColorNight, cellar.m_ambColorDay, "same full target day and night");
        Near(cellar.m_lightIntensityDay, 0f, "sun removed");
        Near(cellar.m_lightIntensityNight, 0f, "moon removed");
        EnvSetup quarter = LightingProfile.Create(source, new LightingBlend { Cellar = 1f }, 0.45f, 0.25f);
        Near(quarter.m_lightIntensityDay, source.m_lightIntensityNight * 0.25f, "celestial fraction applied once");
        ColorNear(quarter.m_sunColorDay, source.m_sunColorNight, "celestial color not double-scaled");
        var allowed = new[] { "m_ambColorDay", "m_ambColorNight", "m_sunColorMorning", "m_sunColorDay", "m_sunColorEvening", "m_sunColorNight", "m_lightIntensityDay", "m_lightIntensityNight" };
        Check(fields.Where(f => !allowed.Contains(f.Name)).All(f => System.Object.Equals(f.GetValue(source), f.GetValue(cellar))), "fog/weather/AO/audio/asset fields unchanged");
        for (int n = 0; n < 1000; n++) LightingProfile.Create(source, new LightingBlend { Cellar = 1f }, 0.45f, 0f);
        Check(fields.Select((f,i) => System.Object.Equals(f.GetValue(source), snapshot[i])).All(v => v), "no shared-state changes or cumulative darkening");
        try { LightingProfile.Create(source, new LightingBlend { Cellar = 1f }, 0f, 0f); throw new InvalidOperationException("simulated downstream exception"); }
        catch (InvalidOperationException) { }
        Check(fields.Select((f,i) => System.Object.Equals(f.GetValue(source), snapshot[i])).All(v => v), "source survives downstream failure");

        Near(Auto(1f,1f,0f,true,true), 0f, "single roof / no lower level stays normal");
        Near(Auto(1f,1f,CellarMath.LayerEvidence(2,2f),true,true), 1f, "enclosed close two-level stack qualifies");
        Near(Auto(1f,1f,1f,true,true), 1f, "sub-basement full strength");
        Near(Auto(0.2f,1f,1f,true,true), 0f, "open sky suppresses cellar");
        Near(Auto(1f,1f,1f,false,true), 0f, "shelter gate enforced");
        Near(Auto(1f,1f,1f,false,false), 1f, "optional shelter gate really optional");
        Check(!float.IsNaN(CellarMath.Factor(0.7f,0.8f,0.3f)), "inverted config thresholds stay finite");
        float last = 0f;
        for (int i=0;i<=100;i++) {
            float next = Auto(i/100f,1f,1f,true,true);
            if (next+0.00001f < last) throw new Exception("nonmonotonic sky response");
            last = next;
        }
        Check(true, "more overhead cover never lowers score");
        var blend = new LightingBlend();
        for(int i=0;i<75;i++) blend.MoveTo(0f,1f,0.01f,0.75f,0.6f);
        Near(blend.Cellar,1f,"fade-in reaches target");
        for(int i=0;i<60;i++) {
            blend.MoveTo(1f,0f,0.01f,0.75f,0.6f);
            if (blend.Total > 1.00001f || blend.Cellar < 0f || blend.Night < 0f) throw new Exception("invalid blend weights");
        }
        Near(blend.Night,1f,"smooth profile switch reaches night");
        for(int i=0;i<60;i++) blend.MoveTo(0f,0f,0.01f,0.75f,0.6f);
        Near(blend.Total,0f,"fade-out restores vanilla");
        blend.MoveTo(0f,1f,0f,0.75f,0.6f);
        Near(blend.Total,0f,"zero time causes no lighting jump");
    }

    private static float Auto(float overhead,float cover,float lower,bool sheltered,bool required)
        => CellarMath.Factor(CellarMath.Score(overhead,cover,lower,sheltered,required),0.62f,0.82f);
    private static EnvSetup MakeEnvironment()
    {
        // EnvSetup's normal constructor creates Unity-native Gradient objects. Avoid those in a headless test.
        var e = (EnvSetup)FormatterServices.GetUninitializedObject(typeof(EnvSetup));
        e.m_name = "RegressionEnvironment";
        e.m_ambColorDay = new Color(0.8f,0.7f,0.6f,1f);
        e.m_ambColorNight = new Color(0.2f,0.3f,0.4f,1f);
        e.m_sunColorDay = new Color(1f,0.9f,0.8f,1f);
        e.m_sunColorNight = new Color(0.4f,0.5f,0.6f,1f);
        e.m_sunColorMorning = new Color(0.9f,0.5f,0.3f,1f);
        e.m_sunColorEvening = new Color(0.9f,0.3f,0.2f,1f);
        e.m_lightIntensityDay = 1.5f;
        e.m_lightIntensityNight = 0.4f;
        e.m_isWet = true;
        e.m_fogDensityDay = 0.02f;
        e.m_fogColorDay = new Color(0.2f,0.8f,0.4f,1f);
        return e;
    }
    private static void Check(bool pass,string name) { if(!pass) throw new Exception(name); _passed++; }
    private static void Near(float a,float b,string name) => Check(Math.Abs(a-b)<0.0001f,name+" ("+a+" vs "+b+")");
    private static void ColorNear(Color a,Color b,string name) => Check(Math.Abs(a.r-b.r)<0.0001f&&Math.Abs(a.g-b.g)<0.0001f&&Math.Abs(a.b-b.b)<0.0001f&&Math.Abs(a.a-b.a)<0.0001f,name);
}
