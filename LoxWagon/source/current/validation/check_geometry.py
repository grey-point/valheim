"""Check the shipped fixed-size cargo layout, rotated bounds, support and cover clearance.
Requires numpy/scipy. Native render meshes and PhysX must still be checked in game.
"""
from pathlib import Path
import json,re
import numpy as np
from scipy.spatial.transform import Rotation
root=Path(__file__).resolve().parents[1]
import sys
sys.path.insert(0,str(root/'scripts'))
from cargo_contact import shape,bed_gap,gap as vertical_gap
data=json.loads((root/'validation/data/layout.json').read_text())
from drape import surface
H=surface(data)
src=(root/'src/CargoLayout.cs').read_text();runtime=(root/'src/WagonCargo.cs').read_text()
assert 'shape.localScale=scale' in runtime and 'prop.transform.localScale' not in runtime
corners=np.array([[x,y,z] for x in [-.5,.5] for y in [-.5,.5] for z in [-.5,.5]])
def roof(v):
 fx=np.clip((v[:,0]+1.62)/3.24*24,0,24);fz=np.clip((v[:,2]+1.73)/4.59*48,0,48);x=np.minimum(fx.astype(int),23);z=np.minimum(fz.astype(int),47);a=fx-x;b=fz-z
 return np.where(a+b<=1,H[z,x]*(1-a-b)+H[z,x+1]*a+H[z+1,x]*b,H[z+1,x+1]*(a+b-1)+H[z+1,x]*(1-a)+H[z,x+1]*(1-b))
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
 pitch,yaw,roll=it['angles'];matrix=Rotation.from_euler('YXZ',[yaw,pitch,roll],degrees=True).as_matrix();v=corners*np.array(data['sizes'][it['kind']])@matrix.T+it['position'];body=shape(it,data["sizes"]);volumes.append(body)
 assert v[:,0].min()>=-1.551 and v[:,0].max()<=1.551 and v[:,2].min()>=-1.841 and v[:,2].max()<=3.101,(i,'wall')
 gap=bed_gap(body)
 assert gap>=0,(i,'floor',gap)
 for j,a in enumerate(volumes[:-1]):
  if (np.minimum(a.max(0),body.max(0))<=np.maximum(a.min(0),body.min(0))).any():continue
  assert max(vertical_gap(body,a), vertical_gap(a,body))>=-1e-5,(i,j,'intersection')
 support=it['support']
 if support>=0:
  assert support<i and data['items'][support]['stage']<=it['stage'],(i,'support order')
  gap=vertical_gap(body,volumes[support])
 assert 0<=gap<=.002,(i,'vertical gap',gap)
 support_gaps.append(gap)
 # Dense samples across every face, not only corners.
 samples=[]
 for axis in range(3):
  for side in [-.5,.5]:
   for u in np.linspace(-.5,.5,9):
    for w in np.linspace(-.5,.5,9):
     p=np.empty(3);p[axis]=side;p[(axis+1)%3]=u;p[(axis+2)%3]=w;samples.append(p)
 q=np.array(samples)*data['sizes'][it['kind']]@matrix.T+it['position'];clearance=np.min(roof(q)-q[:,1]);minimum_clearance=min(minimum_clearance,clearance);assert clearance>.085,(i,'cover',clearance)
print('PASS:',len(volumes),'fixed-size cargo pieces; all oriented contact shapes disjoint and inside curved bed.')
print('PASS: all supports present at every loading stage; vertical seating gaps <=2mm.')
print('PASS: sampled cover clearance %.3fm; fitted cover and layout match compiled source.'%minimum_clearance)
for stage in range(7):
 items=[it for it in data['items'] if it['stage']<=stage];weights=[np.prod(data['sizes'][it['kind']]) for it in items];centre=np.average([it['position'] for it in items],axis=0,weights=weights)
 print('Stage',stage+1,'pieces',len(items),'volume centre x/z',np.round(centre[[0,2]],3))
print('LIMIT: contacts use the measured tub and a faceted barrel proxy; native barrel contours and appearance need in-game confirmation.')

assert not any(it['kind'].startswith('S') for it in data['items'])
rear=[it for it in data['items'] if it['kind'] in ('B0','B3')]
assert len(rear)==2 and all(it['angles'][0]==90 and abs(it['angles'][1])<=10 and it['position'][2]>1.7 for it in rear)
assert rear[0]['stage']==rear[1]['stage']
print('PASS: no sacks; two large horizontal rear barrels enter together with earlier supports.')

assert abs(rear[0]["position"][1]-rear[1]["position"][1])>.08
assert abs(rear[0]["position"][2]-rear[1]["position"][2])>.25
assert sum(i["kind"].startswith("B") for i in data["items"])>=16

# Lock the original stack except for specific items reseated on the curved
# floor or neighbouring cargo. Only the three rear barrels are shortened.
locked=json.loads((root/'validation/data/locked_0.8.1_layout.json').read_text())
assert all(data['sizes'][k]==v for k,v in locked['sizes'].items())
for small,old in [('B3','B0'),('B4','B2')]:
 assert data['sizes'][small][::2]==locked['sizes'][old][::2]
 assert .75*locked['sizes'][old][1]<data['sizes'][small][1]<locked['sizes'][old][1]
assert len(data['items'])>len(locked['items'])
shifted={1,14,31,5,6,9,16,21,23,27,37,41,42,44,45,49,59,61,62,63,71,74,75,77,81,85,86}
turned={5,6,9,10,16,20,23,24,25,27,30,37,41,42,44,55,59,61,63,71,74,85,86}
for i,old in enumerate(locked['items']):
 new=data['items'][i]
 assert {1:'B4',14:'B4',31:'B3'}.get(i,old['kind'])==new['kind'] and old['stage']==new['stage']
 dx,dy,dz=np.subtract(new['position'],old['position'])
 if i in shifted:
  assert np.hypot(dx,dz)<(.26 if i==23 else .16),i
 else:
  assert dx==dz==0,i
 assert abs(dy)<{59:.23,63:.31}.get(i,.20),i
 if i not in turned:
  assert new['angles']==old['angles'],i
 elif new['kind']!='C3':
  assert max(abs(np.subtract(old['angles'],new['angles']))) <= (16 if i==42 else 5),i
print('PASS: original load stages, cask diameters and stack retained.')
# Keep the seat clear through the torso, from the rim to above the shoulders.
for i,v in enumerate(volumes):
 if v[:,0].min()<.30 and v[:,0].max()>-.30 and v[:,1].min()<3.25:
  assert v[:,2].max()<=2.91,(i,'rear seat')
print('PASS: central 60 cm of rear seat has at least 31 cm behind the anchor.')

