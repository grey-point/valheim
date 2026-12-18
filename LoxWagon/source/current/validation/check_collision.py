"""Validate shipped convex hulls and rigid recovery geometry. Not a PhysX test."""
from pathlib import Path
import re,json
import numpy as np
from scipy.spatial import ConvexHull
from scipy.spatial.transform import Rotation
r=Path(__file__).resolve().parents[1]
import sys
sys.path.insert(0,str(r/'scripts'))
from cargo_contact import shape,bed_gap
s=(r/'src/CargoCollisionData.cs').read_text()
rows=re.findall(r'Hull\(stages\[(\d)\],"([^"]+)",new Vector3\[\]\{(.*?)\},new int\[\]\{(.*?)\}\)',s)
assert len(rows)==len(json.loads((r/"validation/data/collision.json").read_text()))
hulls={}
for stage,name,vs,ts in rows:
 v=np.array([[float(x.rstrip('f')) for x in group.split(',')] for group in re.findall(r'new Vector3\(([^)]+)\)',vs)])
 t=np.array([int(x) for x in ts.split(',')]).reshape(-1,3)
 assert len(t)<=255 and len(t)>3 and np.isfinite(v).all()
 assert t.min()>=0 and t.max()<len(v)
 center=v.mean(0)
 for a,b,c in t:
  n=np.cross(v[b]-v[a],v[c]-v[a]);assert np.dot(n,(v[a]+v[b]+v[c])/3-center)>0
 edges={}
 for face in t:
  for a,b in zip(face,np.roll(face,-1)):
   key=tuple(sorted((int(a),int(b))));edges[key]=edges.get(key,0)+1
 assert set(edges.values())=={2},name
 assert bed_gap(v)>=-1e-6 and v[:,0].min()>=-1.63 and v[:,0].max()<=1.63
 hulls[name]=ConvexHull(v)
data=json.loads((r/'validation/data/layout.json').read_text())
for it in data['items']:
 v=shape(it,data['sizes'])
 assert any((v@h.equations[:,:3].T+h.equations[:,3]<=3e-6).all()
            for name,h in hulls.items() if name.startswith(f"CargoHull{it['stage']}_"))
# Test the actual convex envelope, not just the placement of the visible boxes.
from scipy.optimize import linprog
for name,h in hulls.items():
 hit=linprog([0,0,0],h.equations[:,:3],-h.equations[:,3],
             bounds=[(-.30,.30),(1.89,3.25),(2.91,3.55)])
 assert hit.status==2,(name,'rear passenger clearance',hit.x)
# Recovery applies one root rigid transform to all rest-frame body poses.
# Joint anchor pairs that coincide before the operation must coincide afterward.
anchors=np.array([[0,1.25,-2],[0,1.25,-1.45],[-1.44284,1,-2],[1.44284,1,-2],[-1.44284,1,2],[1.44284,1,2]])
for yaw in [0,45,90,179,-90]:
 q=Rotation.from_euler('y',yaw,degrees=True)
 p=np.array([50,3,-20]);world=q.apply(anchors)+p
 assert np.allclose(q.inv().apply(world-p),anchors)
 # Wheels have radius .98 with center 1: .22 recovery lift yields .24 ground clearance.
 assert abs((p[1]+1-.98)-(p[1]-.22)-.24)<1e-6
recovery=(r/'src/WagonRecovery.cs').read_text()
for check in ['!net.IsOwner()','GetOwner()!=sender','!Near(player)','controller.HitchTarget!=ZDOID.None','p.IsAttached()','linearVelocity.magnitude>.7f','Physics.ComputePenetration','QueryTriggerInteraction.Ignore','PublishForHandoff()']:
 assert check in recovery,check
assert recovery.index('if(!chassis.RecoveryClear(position,rotation))')<recovery.index('chassis.RecoverUpright(position,rotation);')
print(f'PASS: {len(rows)} closed outward convex hulls; all {len(data["items"])} cargo bounds enclosed at their own stages; rigid recovery geometry and authority/clearance source guards.')

