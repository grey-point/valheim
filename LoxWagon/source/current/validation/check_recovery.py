"""Verify the recovery matches the delivered baseline, without executing Valheim."""
from pathlib import Path
import argparse, hashlib, json, shutil, subprocess, tempfile, zipfile

p = argparse.ArgumentParser()
p.add_argument('--baseline-source', required=True)
p.add_argument('--baseline-dll', required=True)
p.add_argument('--game-managed', required=True)
p.add_argument('--bepinex-core', required=True)
p.add_argument('--dotnet', required=True)
a = p.parse_args()
r = Path(__file__).resolve().parents[1]
baseline = Path(a.baseline_source)
assert hashlib.sha256(baseline.read_bytes()).hexdigest() == 'd0064b8748745c5d303da45528f5dd6ffc3f9770e2f5df3c8f67e6bf048c97d2'
assert hashlib.sha256(Path(a.baseline_dll).read_bytes()).hexdigest() == 'fa50d67ae31b52835e6b44dc7cc988271a4431687109f473e88863e4e9964bf6'
with zipfile.ZipFile(baseline) as z:
    names = [n for n in z.namelist() if n.startswith(('src/', 'assets/', 'authoring/', 'scripts/')) or n in ('icon.png', 'preview/dimensions.json')]
    for name in names:
        expected = z.read(name)
        if name == 'src/LoxWagon.cs':
            old = b'BepInPlugin("greypoint.loxwagon", "LoxWagon", "0.11.0")'
            assert expected.count(old) == 1
            expected = expected.replace(old, old.replace(b'0.11.0', b'0.11.3'))
        assert (r / name).read_bytes() == expected, 'Baseline difference: ' + name
    assert {str(f.relative_to(r)) for f in (r/'src').rglob('*.cs')} == {n for n in z.namelist() if n.startswith('src/') and n.endswith('.cs')}
print(f'PASS: {len(names)} runtime source, asset, authoring, build-script and icon files match the baseline except the plugin version.')
assert json.loads((r/'manifest.json').read_text())['version_number'] == '0.11.3'
dotnet = Path(a.dotnet).resolve()
sdk = dotnet.parent
csc = next((sdk/'sdk').glob('*/Roslyn/bincore/csc.dll'))
refs = next((sdk/'packs/Microsoft.NETCore.App.Ref').glob('*/ref/net*'))
runtime = next((sdk/'shared/Microsoft.NETCore.App').iterdir()).name
core = Path(a.bepinex_core).resolve()
with tempfile.TemporaryDirectory() as td:
    out = Path(td)/'RecoveryAudit.dll'
    shutil.copy2(core/'Mono.Cecil.dll', Path(td)/'Mono.Cecil.dll')
    subprocess.run([str(dotnet), str(csc), '-nologo', '-out:'+str(out), '-r:'+str(core/'Mono.Cecil.dll')] + ['-r:'+str(f) for f in refs.glob('*.dll')] + [str(r/'validation/RecoveryAudit.cs')], check=True)
    out.with_suffix('.runtimeconfig.json').write_text(json.dumps({'runtimeOptions': {'tfm':'net8.0', 'framework': {'name':'Microsoft.NETCore.App', 'version':runtime}}}))
    subprocess.run([str(dotnet), str(out), str(Path(a.baseline_dll).resolve()), str(r/'LoxWagon.dll'), str(Path(a.game_managed).resolve()/'assembly_valheim.dll'), str(core/'0Harmony.dll')], check=True)
