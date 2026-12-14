using System.Reflection;
using BepInEx.Configuration;
using GreyPoint.BoneSpire;
int checks=0;
void Check(bool ok,string reason){if(!ok)throw new Exception(reason);checks++;}
AppDomain.CurrentDomain.AssemblyResolve += (_,args) =>
{
    string name=new AssemblyName(args.Name).Name+".dll";
    foreach(string dir in Environment.GetCommandLineArgs().Skip(1))
    {
        string file=Path.Combine(dir,name);
        if(File.Exists(file))return Assembly.LoadFrom(file);
    }
    return null;
};
Run();
void Run()
{
    string path=Path.Combine(Path.GetTempPath(),"bs-settings-"+Guid.NewGuid()+".cfg");
    try
    {
        var file=new ConfigFile(path,false); file.SaveOnConfigSet=false;
        using var config=new SpireConfig(file);
        Check(file.Keys.Count==8,"Eight public settings");
        foreach(var key in file.Keys)
        {
            var tags=file[key].Description.Tags;
            Check(tags.Any(x=>x.GetType().GetFields().Any(f=>f.Name=="IsAdminOnly" && Equals(f.GetValue(x),true)) ||
                x.GetType().GetProperties().Any(p=>p.Name=="IsAdminOnly" && Equals(p.GetValue(x),true))),"Jotunn sync marker: "+key);
        }
        Check(SpireConfig.NightEnabled && SpireConfig.NightRadius==40 && SpireConfig.NightPreset=="Darklands_dark","Night defaults");
        Check(SpireRules.MinimumRadius==10 && SpireRules.MaximumRadius==100 && SpireRules.LinkRadius==100 && SpireRules.LesserBonus(0,200)==0,"Protection defaults");
        void Set(string name,float n)=>file[new ConfigDefinition("Protection",name)].BoxedValue=n;
        Set("Greater minimum radius",20);Set("Greater maximum radius",80);Set("Lesser minimum contribution",2);Set("Lesser maximum contribution",8);
        Check(SpireRules.Radius(450,900,SpireRules.LesserBonus(100,200))==55,"Proportional custom radii");
        Set("Greater maximum radius",1);Check(SpireRules.MaximumRadius==20,"Inverted pair");
        Set("Lesser linking distance",float.NaN);Check(SpireRules.LinkRadius==100,"NaN");
        Set("Lesser linking distance",-2);Check(SpireRules.LinkRadius==0,"Negative");
        Set("Lesser linking distance",float.PositiveInfinity);Check(SpireRules.LinkRadius==100,"Infinity");
        file[new ConfigDefinition("Atmosphere","NightAtmospherePreset")].BoxedValue="  ";Check(SpireConfig.NightPreset=="Darklands_dark","Empty preset");
    }
    finally {if(File.Exists(path))File.Delete(path);}
}
Console.WriteLine($"PASS {checks} BepInEx configuration and Jotunn synchronization metadata checks.");
namespace GreyPoint.BoneSpire
{
    internal static class SpawnProtection{internal static void Invalidate() {}}
    internal static class SpireAtmosphere{internal static void Invalidate() {}}
}
