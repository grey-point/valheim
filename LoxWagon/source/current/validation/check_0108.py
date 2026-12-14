"""Focused release checks for non-repeating plank samples and rolled fur assemblies."""
from pathlib import Path
import json,sys
import numpy as np

root=Path(__file__).resolve().parents[1]
sys.path.insert(0,str(root/'scripts'))
from timber_uv import map_board

scene=json.loads((root/'assets/nomad-scene.json').read_text())
parts={p['name']:p for p in scene['parts']}
boards=[p for p in parts.values() if p['material']=='floorWood']
signatures=[]
for p in boards:
    v=np.array(p['positions']).reshape(-1,3);tri=np.array(p['indices']).reshape(-1,3)
    normal=np.cross(v[tri[:,1]]-v[tri[:,0]],v[tri[:,2]]-v[tri[:,0]])
    normal/=np.linalg.norm(normal,axis=1)[:,None]
    material,uv=map_board(p['name'],v,tri,normal)
    assert np.isfinite(uv).all() and uv.min()>=.0099 and uv.max()<=.9901,p['name']
    assert np.all(np.ptp(uv,axis=0)<.96),'repeated tile within '+p['name']
    assert np.array_equal(map_board(p['name'],v,tri,normal)[1],uv),'unstable saved appearance'
    signatures.append((material,tuple(np.round(uv.min(0),5)),tuple(np.round(uv.max(0),5))))
assert len(set(signatures))==len(boards),'identical board sampling'
assert len({s[0] for s in signatures})==6,'missing timber material variants'
assert sum(p['name'].startswith('Front passenger divider ') for p in boards)==5
assert not any('Exterior travel rope coil' in n or 'Rear hide loose hanging edge' in n for n in parts)
for body,tip in [('Loose rear weather hide roll','Rear roll lox fur tips'),('Front hoop animal hide','Front hoop animal hide fur tips'),('Rear interior box fur','Rear interior box fur fur tips')]:
    assert parts[body]['material'].endswith(('loxFur','LoxFur')) and parts[tip]['material'].endswith(('loxTips','LoxTips'))
    assert parts[body]['indices']==parts[tip]['indices']
    assert parts[body]['assembly']==parts[tip]['assembly']
for name in ['Rear roll rolled hide ends','Left exterior rolled fabric rolled ends']:
    p=parts[name];assert p['material']=='rolledEnds' and len(p['indices'])==192
    assert len(p['uv'])==len(p['positions'])//3*2
assert parts['Left exterior rolled fabric rolled ends']['stage']==3
assert parts['Rear roll rolled hide ends']['assembly']=='roll'
print(f'PASS: {len(boards)} individually varied continuous plank samples; 6 wood variants; matched native fur shells; both textured roll ends; no loose flap or travel coil.')
