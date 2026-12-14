"""Check the shipped fixed-size cargo layout, rotated bounds, support and cover clearance.
Requires numpy/scipy. Native render meshes and PhysX must still be checked in game.
"""
from pathlib import Path
import json,re
import numpy as np
from scipy.spatial.transform import Rotation
root=Path(__file__).resolve().parents[1]
data=json.loads((root/'validation/data/layout.json').read_text());H=np.load(root/'validation/data/cover.npy')
src=(root/'src/CargoLayout.cs').read_text();runtime=(root/'src/WagonCargo.cs').read_text()
assert 'shape.localScale=scale' in runtime and 'prop.transform.localScale' not in runtime
corners=np.array([[x,y,z] for x in [-.5,.5] for y in [-.5,.5] for z in [-.5,.5]])
def floor(x):return np.interp(abs(x),[0,.5044,1.0087,1.3835,1.6927],[1.91,1.995,2.245,2.605,3.065])
def roof(v):
 fx=np.clip((v[:,0]+1.62)/3.24*24,0,24);fz=np.clip((v[:,2]+1.73)/4.59*48,0,48);x=np.minimum(fx.astype(int),23);z=np.minimum(fz.astype(int),47);a=fx-x;b=fz-z
 return np.where(a+b<=1,H[z,x]*(1-a-b)+H[z,x+1]*a+H[z+1,x]*b,H[z+1,x+1]*(a+b-1)+H[z+1,x]*(1-a)+H[z,x+1]*(1-b))
def axes(v):
 e=np.array([v[4]-v[0],v[2]-v[0],v[1]-v[0]])
 return e/np.linalg.norm(e,axis=1)[:,None]
def separation(a,b):
 ea,eb=axes(a),axes(b);directions=np.concatenate([ea,eb,np.cross(ea[:,None,:],eb[None,:,:]).reshape(-1,3)]);directions=directions[np.linalg.norm(directions,axis=1)>1e-8];directions/=np.linalg.norm(directions,axis=1)[:,None]
 pa,pb=a@directions.T,b@directions.T
 return max(np.maximum(pa.min(0)-pb.max(0),pb.min(0)-pa.max(0)))
# Compare data directly with generated C# source to prevent testing stale fixtures.
rows=re.findall(r'new Item\("(\w+)",(\d+),new Vector3\(([^)]+)\),new Vector3\(([^)]+)\)\)',src)
assert len(rows)==len(data['items'])
for row,it in zip(rows,data['items']):
 assert row[:2]==(it['kind'],str(it['stage']))
 for text,key in zip(row[2:],['position','angles']):assert np.allclose([float(v.rstrip('f')) for v in text.split(',')],it[key],atol=1e-7)
for kind,size in data['sizes'].items():
 text=re.search(r'case "'+kind+r'":return new Vector3\(([^)]+)\)',src)[1]
 assert np.allclose([float(v.rstrip('f')) for v in text.split(',')],size,atol=1e-7)
text=src.split('CoverHeights={')[1].split('};')[0]
assert np.allclose([float(v.strip().rstrip('f')) for v in text.split(',') if v.strip()],H.ravel(),atol=1e-7)
volumes=[];minimum_clearance=100;support_gaps=[]
for i,it in enumerate(data['items']):
 pitch,yaw,roll=it['angles'];matrix=Rotation.from_euler('YXZ',[yaw,pitch,roll],degrees=True).as_matrix();v=corners*np.array(data['sizes'][it['kind']])@matrix.T+it['position'];volumes.append(v)
 assert v[:,0].min()>=-1.551 and v[:,0].max()<=1.551 and v[:,2].min()>=-1.841 and v[:,2].max()<=3.101,(i,'wall')
 gap=np.min(v[:,1]-floor(v[:,0]));assert gap>=.0119,(i,'floor',gap)
 for j,a in enumerate(volumes[:-1]):assert separation(v,a)>=-1e-5,(i,j,'intersection')
 support=it['support']
 if support>=0:
  assert support<i and data['items'][support]['stage']<=it['stage'],(i,'support order')
  gap=separation(v,volumes[support]);assert gap<=.0061,(i,'floating',gap)
 else:assert gap<=.0121,(i,'floating floor',gap)
 support_gaps.append(gap)
 # Dense samples across every face, not only corners.
 samples=[]
 for axis in range(3):
  for side in [-.5,.5]:
   for u in np.linspace(-.5,.5,9):
    for w in np.linspace(-.5,.5,9):
     p=np.empty(3);p[axis]=side;p[(axis+1)%3]=u;p[(axis+2)%3]=w;samples.append(p)
 q=np.array(samples)*data['sizes'][it['kind']]@matrix.T+it['position'];clearance=np.min(roof(q)-q[:,1]);minimum_clearance=min(minimum_clearance,clearance);assert clearance>.085,(i,'cover',clearance)
print('PASS:',len(volumes),'fixed-size cargo pieces; all rotated bounds disjoint and inside curved bed.')
print('PASS: all supports present at every loading stage; floor clearance 12mm, support gaps <=6mm.')
print('PASS: sampled cover clearance %.3fm; frozen cover and layout match compiled source.'%minimum_clearance)
for stage in range(7):
 items=[it for it in data['items'] if it['stage']<=stage];weights=[np.prod(data['sizes'][it['kind']]) for it in items];centre=np.average([it['position'] for it in items],axis=0,weights=weights)
 print('Stage',stage+1,'pieces',len(items),'volume centre x/z',np.round(centre[[0,2]],3))
print('LIMIT: mesh-bounds contact is conservative; native barrel contours and appearance need in-game confirmation.')

assert not any(it['kind'].startswith('S') for it in data['items'])
rear=[it for it in data['items'] if it['kind']=='B0']
assert len(rear)==2 and all(it['angles'][0]==90 and abs(it['angles'][1])<=10 and it['position'][2]>1.7 for it in rear)
assert rear[0]['stage']==rear[1]['stage']
print('PASS: no sacks; two large horizontal rear barrels enter together with earlier supports.')

assert abs(rear[0]["position"][1]-rear[1]["position"][1])>.08
assert abs(rear[0]["position"][2]-rear[1]["position"][2])>.25
assert sum(i["kind"].startswith("B") for i in data["items"])>=16

# 0.8.1 was accepted and is immutable during this additive pass.
locked=json.loads((root/'validation/data/locked_0.8.1_layout.json').read_text())
assert data['sizes']==locked['sizes']
assert data['items'][:len(locked['items'])]==locked['items']
assert len(data['items'])>len(locked['items'])
print(f"PASS: all {len(locked['items'])} accepted placements/stages/dimensions unchanged; only fillers appended.")
