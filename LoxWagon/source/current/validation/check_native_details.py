"""Exercise production mesh math with the real Unity vector/bounds types, without a Unity scene."""
from pathlib import Path
import argparse,json,subprocess,tempfile
p=argparse.ArgumentParser();p.add_argument('--dotnet',required=True);p.add_argument('--game-managed',required=True);p.add_argument('--roll-preview');a=p.parse_args()
dotnet=Path(a.dotnet).resolve();root=Path(__file__).resolve().parents[1];managed=Path(a.game_managed).resolve()
csc=next((dotnet.parent/'sdk').glob('*/Roslyn/bincore/csc.dll'));refs=next((dotnet.parent/'packs/Microsoft.NETCore.App.Ref').glob('*/ref/net*'));runtime=next((dotnet.parent/'shared/Microsoft.NETCore.App').iterdir()).name
with tempfile.TemporaryDirectory() as temp:
 d=Path(temp);out=d/'NativeDetails.dll'
 units=[root/'src'/s for s in ['NomadNativeMesh.cs','NomadBanner.cs','NomadSpiceStrands.cs','NomadPropOrientation.cs','NomadRollEndsTexture.cs']]+[root/'validation/NativeDetailHarness.cs']
 unity=[managed/n for n in ['UnityEngine.CoreModule.dll','UnityEngine.PhysicsModule.dll']]
 subprocess.run([str(dotnet),str(csc),'-nologo','-out:'+str(out)]+['-r:'+str(x) for x in list(refs.glob('*.dll'))+unity]+list(map(str,units)),check=True)
 for lib in unity:(d/lib.name).symlink_to(lib)
 out.with_suffix('.runtimeconfig.json').write_text(json.dumps({'runtimeOptions':{'tfm':'net8.0','framework':{'name':'Microsoft.NETCore.App','version':runtime}}}))
 subprocess.run([str(dotnet),str(out)]+([str(Path(a.roll_preview).resolve())] if a.roll_preview else []),check=True)
