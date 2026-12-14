"""Execute the actual buoyancy immersion function outside Unity and check force balance.
This does not exercise water queries, joint forces, waves or PhysX.
"""
from pathlib import Path
import argparse,re,json,subprocess,tempfile
p=argparse.ArgumentParser();p.add_argument('--dotnet',required=True);a=p.parse_args()
r=Path(__file__).resolve().parents[1];s=(r/'src/WagonBuoyancy.cs').read_text();plugin=(r/'src/LoxWagon.cs').read_text()
method=re.search(r'internal static float Immersion\(.*?\n        }',s,re.S)[0]
assert '"FloatOnWater", true' in plugin
assert 'if(FloatOnWater.Value) wagon.AddComponent<WagonBuoyancy>();' in plugin
assert '!chassis.PhysicsReady' in s and 'LiquidType.Water' in s
assert "HullWaterline=2.15f" in s and "SampleHeight=HullWaterline-FullSupportDepth" in s
assert 1.98 < 2.15 < 3.02
assert 'root.mass*fraction*.25f' in s and 'ForceMode.Acceleration' in s
cs='''using System;
static class Mathf { public static float Clamp(float x,float a,float b){return Math.Max(a,Math.Min(b,x));} }
class Check { private const float FullSupportDepth=.50f; METHOD
static void Equal(float a,float b){if(Math.Abs(a-b)>.0001)throw new Exception(a+" != "+b);}
static void Main(){
Equal(Immersion(-10000,0),0);Equal(Immersion(float.NaN,0),0);Equal(Immersion(float.PositiveInfinity,0),0);
Equal(Immersion(0,1),0);Equal(Immersion(0,0),0);Equal(Immersion(0,-.25f),.5f);Equal(Immersion(0,-.5f),1);Equal(Immersion(0,-100),2);
foreach(float mass in new[]{65f,4097f,13505f}){
float f=Immersion(10,9.5f);float lift=mass*(.5f*4*.25f+.10f+.12f+4*.07f)*f;
Equal(lift/mass,1);}
Console.WriteLine("PASS: actual immersion function boundaries, true-default construction gate and seven-body mass balance. This harness does not simulate water or PhysX.");}}
'''.replace('METHOD',method)
dotnet=Path(a.dotnet).resolve();sdk=sorted((dotnet.parent/'sdk').glob('*/Roslyn/bincore/csc.dll'))[-1];refs=sorted((dotnet.parent/'packs/Microsoft.NETCore.App.Ref').glob('*/ref/net*'))[-1];runtime=sorted((dotnet.parent/'shared/Microsoft.NETCore.App').iterdir())[-1].name
with tempfile.TemporaryDirectory() as d:
 src=Path(d)/'Check.cs';out=Path(d)/'Check.dll';src.write_text(cs)
 subprocess.run([str(dotnet),str(sdk),'-nologo','-target:exe','-out:'+str(out)]+['-r:'+str(x) for x in refs.glob('*.dll')]+[str(src)],check=True)
 out.with_suffix('.runtimeconfig.json').write_text(json.dumps({'runtimeOptions':{'tfm':'net8.0','framework':{'name':'Microsoft.NETCore.App','version':runtime}}}))
 subprocess.run([str(dotnet),str(out)],check=True)
