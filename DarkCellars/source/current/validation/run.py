"""Execute the compiled plugin's pure math/profile checks against real game references.
This does not run Unity physics or render a Valheim scene.
"""
from pathlib import Path
import argparse, json, subprocess
p=argparse.ArgumentParser()
p.add_argument('--game-managed',required=True)
p.add_argument('--bepinex-core',required=True)
p.add_argument('--csc',required=True)
p.add_argument('--dotnet',default='dotnet')
p.add_argument('--runtime-version',default='8.0.15')
a=p.parse_args()
root=Path(__file__).resolve().parents[1]
managed=Path(a.game_managed).resolve(); core=Path(a.bepinex_core).resolve()
out=root/'validation/bin';out.mkdir(parents=True,exist_ok=True)
refs=list(managed.glob('*.dll'))+[core/'BepInEx.dll',core/'0Harmony.dll',root/'DarkCellars.dll']
assembly=out/'DarkCellars.Tests.dll'
cmd=[a.dotnet,str(Path(a.csc).resolve()),'-nologo','-target:exe','-out:'+str(assembly)]
cmd += ['-nostdlib+']+['-r:'+str(f) for f in refs]+[str(root/'validation/Regression.cs')]
result=subprocess.run(cmd)
if result.returncode: raise SystemExit(result.returncode)
assembly.with_suffix('.runtimeconfig.json').write_text(json.dumps({'runtimeOptions':{'tfm':'net8.0','framework':{'name':'Microsoft.NETCore.App','version':a.runtime_version}}}))
result=subprocess.run([a.dotnet,str(assembly),str(root),str(managed),str(core)])
raise SystemExit(result.returncode)
