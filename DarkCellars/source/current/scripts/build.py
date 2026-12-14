"""Compile DarkCellars using matching Valheim and BepInEx assemblies."""
from pathlib import Path
import argparse, subprocess
p=argparse.ArgumentParser()
p.add_argument('--game-managed',required=True)
p.add_argument('--bepinex-core',required=True)
p.add_argument('--csc',required=True)
p.add_argument('--dotnet',default='dotnet')
a=p.parse_args()
root=Path(__file__).resolve().parents[1]
managed=Path(a.game_managed).resolve()
core=Path(a.bepinex_core).resolve()
refs=list(managed.glob('*.dll'))+[core/n for n in ['BepInEx.dll','0Harmony.dll']]
assert refs and all(f.is_file() for f in refs), 'Missing dependencies'
out=root/'DarkCellars.dll'
args=['-nologo','-target:library','-nostdlib+','-optimize+','-deterministic+','-warnaserror+','-out:'+str(out)] + ['-r:'+str(f) for f in refs] + [str(f) for f in sorted((root/'src').glob('*.cs'))]
result = subprocess.run([a.dotnet,str(Path(a.csc).resolve())]+args)
if result.returncode:
    raise SystemExit(result.returncode)
print(out)
