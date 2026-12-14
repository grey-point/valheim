"""Exercise upgrade cleanup and retained preferences using the supplied BepInEx."""
from pathlib import Path
import argparse,json,subprocess,tempfile
p=argparse.ArgumentParser()
p.add_argument('--dotnet',required=True)
p.add_argument('--dependency-root',required=True,help='Directory containing deps/core/core and deps/managed/Managed')
a=p.parse_args();root=Path(__file__).resolve().parents[1];dotnet=Path(a.dotnet).resolve();deps=Path(a.dependency_root).resolve()
csc=next((dotnet.parent/'sdk').glob('*/Roslyn/bincore/csc.dll'))
refs=next((dotnet.parent/'packs/Microsoft.NETCore.App.Ref').glob('*/ref/net*'))
runtime=next((dotnet.parent/'shared/Microsoft.NETCore.App').iterdir()).name
source=(root/'src/LoxWagon.cs').read_text()
assert 'Config.Bind("Wagon", "EnableNomadWagon"' not in source
assert 'orphans.Remove(new BepInEx.Configuration.ConfigDefinition("Wagon", "EnableNomadWagon"));' in source
with tempfile.TemporaryDirectory() as temp:
    out=Path(temp)/'Migration.dll'
    subprocess.run([str(dotnet),str(csc),'-nologo','-out:'+str(out)]+['-r:'+str(x) for x in refs.glob('*.dll')]+[
        '-r:'+str(deps/'deps/core/core/BepInEx.dll'),str(root/'validation/ConfigMigrationCheck.cs')],check=True)
    out.with_suffix('.runtimeconfig.json').write_text(json.dumps({'runtimeOptions':{'tfm':'net8.0','framework':{'name':'Microsoft.NETCore.App','version':runtime}}}))
    subprocess.run([str(dotnet),str(out)],cwd=deps,check=True)
