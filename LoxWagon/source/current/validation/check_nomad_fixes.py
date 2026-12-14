"""Run production storage/visibility, Hammer registration and UV decoding code.
The harness supplies a component tree and UI/network boundaries, not Unity.
"""
from pathlib import Path
import argparse,json,subprocess,tempfile
p=argparse.ArgumentParser();p.add_argument('--dotnet',required=True);a=p.parse_args()
root=Path(__file__).resolve().parents[1];dotnet=Path(a.dotnet).resolve()
csc=next((dotnet.parent/'sdk').glob('*/Roslyn/bincore/csc.dll'))
refs=next((dotnet.parent/'packs/Microsoft.NETCore.App.Ref').glob('*/ref/net*'))
runtime=next((dotnet.parent/'shared/Microsoft.NETCore.App').iterdir()).name
plugin=(root/'src/LoxWagon.cs').read_text()
register=plugin[plugin.index('        private static void RegisterBuildPiece(ObjectDB db, GameObject prefab, bool expedition)'):plugin.index('        private static GameObject CreatePrefab')]
assert 'Config.Bind("Wagon", "EnableNomadWagon"' not in plugin
assert 'orphans.Remove(new BepInEx.Configuration.ConfigDefinition("Wagon", "EnableNomadWagon"));' in plugin
assert 'EnableNomadWagon' not in register
assert 'NomadStorage.Prepare(vagon,container)' in plugin
assert 'ExpeditionStructure.Build(wagon, cart, container)' in plugin
assert 'NomadChest.Connect(wagon,inventory,chest,Layout.chest)' in (root/'src/ExpeditionStructure.cs').read_text()
network=plugin[plugin.index('private static class RegisterNetworkPrefab'):plugin.index('// The source prefab')]
assert 'if (EnableNomadWagon' not in network and 'new[] { _prefab, _expeditionPrefab }' in network
wood=(root/'src/NomadWoodTexture.cs').read_text()
decoder=wood[wood.index('        internal static int Width'):wood.index('        internal static Texture2D Crop')]
harness=(root/'validation/NomadFixHarness.cs').read_text().replace('/* REGISTER */',register).replace('/* DECODE */',decoder)
with tempfile.TemporaryDirectory() as temp:
    d=Path(temp);cs=d/'Harness.cs';out=d/'Harness.dll';cs.write_text(harness)
    subprocess.run([str(dotnet),str(csc),'-nologo','-out:'+str(out)]+['-r:'+str(x) for x in refs.glob('*.dll')]+[str(cs),str(root/'src/NomadCargo.cs'),str(root/'src/NomadChest.cs')],check=True)
    out.with_suffix('.runtimeconfig.json').write_text(json.dumps({'runtimeOptions':{'tfm':'net8.0','framework':{'name':'Microsoft.NETCore.App','version':runtime}}}))
    subprocess.run([str(dotnet),str(out)],check=True)
