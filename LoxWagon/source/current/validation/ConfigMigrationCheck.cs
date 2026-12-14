using System;
using System.IO;
using System.Reflection;
using System.Collections;
using BepInEx.Configuration;
class MigrationTest
{
 static void Main()
 {
  AppDomain.CurrentDomain.AssemblyResolve+=(s,e)=> { foreach(var dir in new[]{"deps/core/core","deps/managed/Managed"}) { var p=Path.GetFullPath(Path.Combine(dir,new AssemblyName(e.Name).Name+".dll"));if(File.Exists(p))return Assembly.LoadFrom(p); }return null;};
  Run();
 }
 [System.Runtime.CompilerServices.MethodImpl(System.Runtime.CompilerServices.MethodImplOptions.NoInlining)]
 static void Run()
 {
  var path=Path.Combine(Path.GetTempPath(),"loxwagon-migration-"+Guid.NewGuid()+".cfg");
  File.WriteAllText(path,"[Diagnostics]\nHumanPullTest = true\nArticulatedChassisTest = false\n[Wagon]\nEnableNomadWagon = false\nBaseChassisMass = 72\nCargoMassScale = 0.12\n");
  var config=new ConfigFile(path,false);
  var prop=typeof(ConfigFile).GetProperty("OrphanedEntries",BindingFlags.NonPublic|BindingFlags.Public|BindingFlags.Instance);
  if(prop==null)throw new Exception("OrphanedEntries not available");
  var orphans=(IDictionary)prop.GetValue(config);
  orphans.Remove(new ConfigDefinition("Diagnostics","HumanPullTest"));orphans.Remove(new ConfigDefinition("Diagnostics","ArticulatedChassisTest"));
  orphans.Remove(new ConfigDefinition("Wagon","EnableNomadWagon"));
  var human=config.Bind("Wagon","AllowHumanPulling",false,"");
  var mass=config.Bind("Wagon","BaseChassisMass",65f,"");var cargo=config.Bind("Wagon","CargoMassScale",.3f,"");config.Save();
  string output=File.ReadAllText(path);
  if(human.Value||mass.Value!=72f||Math.Abs(cargo.Value-.12f)>.0001||output.Contains("HumanPullTest")||output.Contains("ArticulatedChassisTest")||output.Contains("EnableNomadWagon"))throw new Exception("Migration failed");
  human.Value=true;config.Save();var reloaded=new ConfigFile(path,false);
  if(!reloaded.Bind("Wagon","AllowHumanPulling",false,"").Value)throw new Exception("Preference did not persist");
  File.Delete(path);Console.WriteLine("PASS: obsolete Nomad gate/test settings removed using real BepInEx config, human pulling defaults off, mass tuning preserved, preferences survive reload.");
 }
}
