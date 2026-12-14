"""Compile using the installed game's assemblies and a local .NET SDK compiler."""
from pathlib import Path
import argparse,subprocess
p=argparse.ArgumentParser();p.add_argument('--game-managed',required=True);p.add_argument('--bepinex-core',required=True);p.add_argument('--csc',required=True);p.add_argument('--dotnet',default='dotnet');a=p.parse_args()
root=Path(__file__).resolve().parents[1]
refs=list(Path(a.game_managed).resolve().glob('*.dll'))+[Path(a.bepinex_core).resolve()/n for n in ['BepInEx.dll','0Harmony.dll']]
assert refs and all(f.is_file() for f in refs),'Missing dependencies'
resource=root/'assets/nomad-geometry.bin'
assert resource.is_file(),'Run scripts/bake_nomad.py first'
args=['-resource:'+str(resource)+',LoxWagon.NomadGeometry','-nologo','-target:library','-nostdlib+','-optimize+','-out:'+str(root/'LoxWagon.dll')]+['-r:'+str(f) for f in refs]+[str(f) for f in sorted((root/'src').glob('*.cs'))]
subprocess.run([a.dotnet,str(Path(a.csc).resolve())]+args,check=True)
