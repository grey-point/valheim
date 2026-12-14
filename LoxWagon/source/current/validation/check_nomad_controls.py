from pathlib import Path
import argparse,json,subprocess,tempfile
p=argparse.ArgumentParser();p.add_argument('--dotnet',required=True);a=p.parse_args()
root=Path(__file__).resolve().parents[1];dotnet=Path(a.dotnet).resolve()
csc=next((dotnet.parent/'sdk').glob('*/Roslyn/bincore/csc.dll'))
refs=next((dotnet.parent/'packs/Microsoft.NETCore.App.Ref').glob('*/ref/net*'))
runtime=next((dotnet.parent/'shared/Microsoft.NETCore.App').iterdir()).name
with tempfile.TemporaryDirectory() as temp:
    out=Path(temp)/'Controls.dll'
    subprocess.run([str(dotnet),str(csc),'-nologo','-out:'+str(out)]+['-r:'+str(x) for x in refs.glob('*.dll')]+[str(root/'src/NomadCustomization.cs'),str(root/'validation/ControlHarness.cs')],check=True)
    out.with_suffix('.runtimeconfig.json').write_text(json.dumps({'runtimeOptions':{'tfm':'net8.0','framework':{'name':'Microsoft.NETCore.App','version':runtime}}}))
    subprocess.run([str(dotnet),str(out)],check=True)
