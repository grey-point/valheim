"""Check reflected field/method ownership against supplied real assemblies, not mocks."""
from pathlib import Path
import argparse,json,re,subprocess,tempfile
p=argparse.ArgumentParser();p.add_argument('--dotnet',required=True);p.add_argument('--game-managed',required=True);p.add_argument('--bepinex-core',required=True);a=p.parse_args()
dotnet=Path(a.dotnet).resolve();sdk=sorted((dotnet.parent/'sdk').glob('*/Roslyn/bincore/csc.dll'))[-1]
refs=sorted((dotnet.parent/'packs/Microsoft.NETCore.App.Ref').glob('*/ref/net*'))[-1]
runtime=sorted((dotnet.parent/'shared/Microsoft.NETCore.App').iterdir())[-1].name
root=Path(__file__).resolve().parents[1]
source='\n'.join(x.read_text() for x in (root/'src').glob('*.cs'))
members=sorted(set(re.findall(r'AccessTools\.(Field|Method|Property)\(typeof\(([^)]+)\),\s*"([^"]+)"',source)))
# Mod-owned members are compiler-local; this check targets external API assumptions.
modtypes=set(re.findall(r'\bclass\s+(\w+)',source))
checks=[x for x in members if x[1] not in modtypes]
checks.append(('Field','ZDOVars','s_attachJointHash'))
# Harmony field injections must be checked against the game, too.
checks += [('Field','Player',f) for f in ['m_coverPercentage','m_underRoof','m_updateCoverTimer']]
checks += [('Method','Player',m) for m in ['UpdateCover','GetAttachPoint','AttachStart','AttachStop']]
checks += [('Method','EnvMan','CanSleep')]
checks += [('Method','MapTable',m) for m in ['Start','OnRead','OnWrite','RPC_MapData']]
checks += [('Field','MapTable',f) for f in ['m_readSwitch','m_writeSwitch','m_writeEffects','m_nview']]
checks += [('Field','ZDOVars',f) for f in ['s_data','s_items']]
checks += [('Method','Heightmap','FindBiome')]
checks += [('Method','Container',m) for m in ['Load','OnContainerChanged']]
checks += [('Field','Container','m_loading')]
checks += [('Method','Player','SetLookDir')]
checks += [('Field','Character',f) for f in ['m_lastGroundBody','m_lastGroundCollider','m_body','m_moveDir','m_lastGroundNormal','m_groundForceTimer']]
checks += [('Method','Character','ApplyGroundForce')]
checks += [('Method','Inventory',m) for m in ['GetAllItems','GetWidth','SetHeight']]
checks += [('Method','Vagon','UpdateLoadVisualization')]
checks += [('Method','CraftingStation',m) for m in ['Start','CheckUsable','Interact','GetLevel','GetHoverText']]
checks += [('Method','EffectArea',m) for m in ['Awake','OnEnable','OnDisable']]
rows=','.join('new string[]{'+','.join(json.dumps(x) for x in row)+'}' for row in checks)
cs='''using System;using System.IO;using System.Linq;using System.Reflection;
class Check {static void Main(string[] args){
var dirs=args;AppDomain.CurrentDomain.AssemblyResolve+=(s,e)=>{var n=new AssemblyName(e.Name).Name+".dll";foreach(var d in dirs){var p=Path.Combine(d,n);if(File.Exists(p))return Assembly.LoadFrom(p);}return null;};
var assemblies=new[]{Assembly.LoadFrom(Path.Combine(dirs[0],"assembly_valheim.dll")),Assembly.LoadFrom(Path.Combine(dirs[1],"BepInEx.dll")),Assembly.LoadFrom(Path.Combine(dirs[0],"UnityEngine.PhysicsModule.dll")),Assembly.LoadFrom(Path.Combine(dirs[0],"UnityEngine.CoreModule.dll"))};
var flags=BindingFlags.Public|BindingFlags.NonPublic|BindingFlags.Instance|BindingFlags.Static|BindingFlags.FlattenHierarchy;
var checks=new string[][]{ROWS};
foreach(var c in checks){var t=assemblies.Select(x=>x.GetType(c[1]) ?? x.GetType("UnityEngine."+c[1])).FirstOrDefault(x=>x!=null);if(t==null)throw new Exception("Missing type "+c[1]);
bool found=c[0]=="Field"?t.GetField(c[2],flags)!=null:c[0]=="Property"?t.GetProperty(c[2],flags)!=null:t.GetMethods(flags).Any(m=>m.Name==c[2]);
if(!found)throw new Exception("Missing "+string.Join(" ",c));}
var v=assemblies[0].GetType("Vagon");if(v.GetField("s_attachJointHash",flags)!=null)throw new Exception("Regression fixture no longer matches game layout");
Console.WriteLine("PASS: "+checks.Length+" reflected/direct members resolved against real assemblies; attachment hash belongs to ZDOVars, not Vagon.");}}
'''.replace('ROWS',rows)
with tempfile.TemporaryDirectory() as d:
 out=Path(d)/'Check.dll';src=Path(d)/'Check.cs';src.write_text(cs)
 subprocess.run([str(dotnet),str(sdk),'-nologo','-target:exe','-out:'+str(out)]+['-r:'+str(x) for x in refs.glob('*.dll')]+[str(src)],check=True)
 out.with_suffix('.runtimeconfig.json').write_text(json.dumps({'runtimeOptions':{'tfm':'net8.0','framework':{'name':'Microsoft.NETCore.App','version':runtime}}}))
 subprocess.run([str(dotnet),str(out),str(Path(a.game_managed).resolve()),str(Path(a.bepinex_core).resolve())],check=True)
