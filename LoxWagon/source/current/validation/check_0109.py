"""Check new fixture clearance, actual canopy coverage, and compiled runtime policies."""
from pathlib import Path
import argparse,json,subprocess,tempfile,sys
import numpy as np
p=argparse.ArgumentParser();p.add_argument('--dotnet',required=True);p.add_argument('--game-managed',required=True);p.add_argument('--bepinex-core',required=True);a=p.parse_args()
root=Path(__file__).resolve().parents[1];sys.path.insert(0,str(root/'scripts'))
from weather_mesh import CanopyExposure
scene=json.loads((root/'assets/nomad-scene.json').read_text());layout=json.loads((root/'assets/runtime-layout.json').read_text())
fixtures={d['kind']:d for d in layout['donors'] if d['kind'] in ('cartography','sparewheel')}
assert set(fixtures)=={'cartography','sparewheel'} and all(d['stage']==-1 for d in fixtures.values())
wheel=fixtures['sparewheel'];table=fixtures['cartography'];assert wheel['center'][0]<0<table['center'][0]
assert wheel['size'][1:]==[2,2]
assert abs(table['center'][1]-table['size'][1]/2-scene['params']['floorHeight'])<1e-8
assert table['center'][0]-table['size'][0]/2>.4,'map table narrows centre aisle'
assert table['center'][2]-table['size'][2]/2>layout['bed']['center'][2]+layout['bed']['size'][2]/2+.08,'table overlaps bed'
for d in layout['donors']:
 if d['id'] in ('Right exterior box','Right exterior box 2'):
  assert d['center'][2]+d['size'][2]/2<wheel['center'][2]-1-.08,'crate overlaps wheel'
  assert d['center'][2]<-.9,'crate not moved forward'
assert len([p for p in scene['parts'] if p.get('assembly')=='wheelReturn'])==2
exposure=CanopyExposure(scene)
points=np.array([[0,2.5,0],[-.83,3.30,1.25],[0,2.7,2.8],[0,5.7,0],[0,1.9,4.1],[1.9,3.1,.3],[0,2.7,-3.]])
assert exposure.sheltered(points).tolist()==[True,True,True,False,False,False,False]
snow=next(p for p in scene['parts'] if p['material']=='canopySnow');assert snow['assembly']=='cover' and len(snow['indices'])>100
v=np.array(snow['positions']).reshape(-1,3);normal=np.array(snow['normals']).reshape(-1,3);tri=np.array(snow['indices']).reshape(-1,3)
assert (normal[tri][:,:,1].mean(1)>.28).all()
camp=(root/'src/ExpeditionCamp.cs').read_text();assert 'if(sleep&&!Parked())' in camp and 'Register<ZDOID,bool>' in camp and 'BedError(p,sleep)==null' in camp
boarding=camp[camp.index('if(Kind==Action.Board)\n'):];assert 'camp.Parked' not in boarding and 'GetPointVelocity(Anchor.position)' in boarding
weather=(root/'src/NomadWeather.cs').read_text();assert 'else block.SetFloat("_SnowLevel",snow?.65f:0)' in weather,'cover removal does not restore snow'
print('PASS: permanent wheel/table, forward crate clearance, floor/bed/aisle fit, actual canopy footprint, upward snow surface and hitched access guards.')
dotnet=Path(a.dotnet).resolve();managed=Path(a.game_managed).resolve();bep=Path(a.bepinex_core).resolve()
csc=next((dotnet.parent/'sdk').glob('*/Roslyn/bincore/csc.dll'));refs=next((dotnet.parent/'packs/Microsoft.NETCore.App.Ref').glob('*/ref/net*'));runtime=next((dotnet.parent/'shared/Microsoft.NETCore.App').iterdir()).name
with tempfile.TemporaryDirectory() as temp:
 d=Path(temp);out=d/'Revision109.dll'
 subprocess.run([str(dotnet),str(csc),'-nologo','-out:'+str(out)]+['-r:'+str(x) for x in refs.glob('*.dll')]+[str(root/'validation/Revision109Harness.cs')],check=True)
 out.with_suffix('.runtimeconfig.json').write_text(json.dumps({'runtimeOptions':{'tfm':'net8.0','framework':{'name':'Microsoft.NETCore.App','version':runtime}}}))
 subprocess.run([str(dotnet),str(out),str(root/'LoxWagon.dll'),str(managed),str(bep)],check=True)
