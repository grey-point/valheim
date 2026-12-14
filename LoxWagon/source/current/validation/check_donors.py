"""Exercise the actual donor implementation; no native Unity assets/runtime."""
from pathlib import Path
import argparse,json,subprocess,tempfile
p=argparse.ArgumentParser();p.add_argument('--dotnet',required=True);a=p.parse_args()
n=Path(a.dotnet).resolve();root=Path(__file__).resolve().parents[1]
csc=next((n.parent/'sdk').glob('*/Roslyn/bincore/csc.dll'));refs=next((n.parent/'packs/Microsoft.NETCore.App.Ref').glob('*/ref/net*'));runtime=next((n.parent/'shared/Microsoft.NETCore.App').iterdir()).name
with tempfile.TemporaryDirectory() as temp:
 out=Path(temp)/'Donors.dll'
 subprocess.run([str(n),str(csc),'-nologo','-out:'+str(out)]+['-r:'+str(x) for x in refs.glob('*.dll')]+[str(root/'src/ExpeditionDonors.cs'),str(root/'validation/DonorHarness.cs')],check=True)
 out.with_suffix('.runtimeconfig.json').write_text(json.dumps({'runtimeOptions':{'tfm':'net8.0','framework':{'name':'Microsoft.NETCore.App','version':runtime}}}))
 subprocess.run([str(n),str(out)],check=True)
