"""Compile actual network controller with deterministic fake boundaries using a .NET SDK."""
from pathlib import Path
import argparse,json,subprocess,tempfile
p=argparse.ArgumentParser();p.add_argument('--dotnet',required=True);a=p.parse_args()
dotnet=Path(a.dotnet).resolve();sdk=sorted((dotnet.parent/'sdk').glob('*/Roslyn/bincore/csc.dll'))[-1]
refs=sorted((dotnet.parent/'packs/Microsoft.NETCore.App.Ref').glob('*/ref/net*'))[-1]
runtime=sorted((dotnet.parent/'shared/Microsoft.NETCore.App').iterdir())[-1].name
root=Path(__file__).resolve().parents[1]
with tempfile.TemporaryDirectory() as d:
 out=Path(d)/'Harness.dll'
 subprocess.run([str(dotnet),str(sdk),'-nologo','-target:exe','-out:'+str(out)]+['-r:'+str(x) for x in refs.glob('*.dll')]+[str(root/'src/WagonNetworkHitch.cs'),str(root/'src/WagonMount.cs'),str(root/'validation/NetworkHitchHarness.cs')],check=True)
 out.with_suffix('.runtimeconfig.json').write_text(json.dumps({'runtimeOptions':{'tfm':'net8.0','framework':{'name':'Microsoft.NETCore.App','version':runtime}}}))
 subprocess.run([str(dotnet),str(out)],check=True)
