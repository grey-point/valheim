"""Compare accepted geometry and check wheel/tarp clearance across cargo sway."""
from pathlib import Path
import json,numpy as np
root=Path(__file__).resolve().parents[1]
fixture=json.loads((root/'validation/data/accepted-0.10.9-exterior.json').read_text())
scene=json.loads((root/'assets/nomad-scene.json').read_text())
new={p['name']:p for p in scene['parts']}
import hashlib
for name,digest in fixture['unchanged'].items():
 assert hashlib.sha256(json.dumps(new[name],sort_keys=True,separators=(',',':')).encode()).hexdigest()==digest,'tarp/shield changed: '+name
for name,positions in fixture['shifted'].items():
 a=np.array(positions).reshape(-1,3);b=np.array(new[name]['positions']).reshape(-1,3)
 assert np.allclose(b-a,[0,0,.16]),'cargo/tie shift: '+name
for d in scene['runtime']['donors']:
 before=next(q for q in fixture['donors'] if q['id']==d['id'])
 if d['stage'] in (4,7,8,11):assert np.allclose(np.array(d['center'])-before['center'],[0,0,.16])
 if d['kind']=='shield':assert d==before
wheel=next(d for d in scene['runtime']['donors'] if d['kind']=='sparewheel')
assert wheel['stage']==-1 and wheel['assembly']=='sparewheel' and wheel['angles']==[0,0,-7]
assert sum(p.get('assembly')=='wheelReturn' for p in scene['parts'])==2
assert sum(p.get('assembly')=='wheelHitch' for p in scene['parts'])==2
assert len([p for p in scene['parts'] if p['name'].startswith('Spare wheel rim cradle')])==2
for p in scene['parts']:
 if p.get('assembly')=='wheelReturn':
  uv=np.array(p['uv']).reshape(-1,2);assert abs(uv[:,0].min())<1e-8 and abs(uv[:,0].max()-1)<1e-8
# Project the actual fur triangles into YZ to obtain the outermost skin X.
faces=[]
for p in scene['parts']:
 if p.get('assembly')=='cover' and 'Lox' in p['material'] or p.get('assembly')=='cover' and p['material'] in ('loxFur','loxTips','hideBacking'):
  v=np.array(p['positions']).reshape(-1,3);t=v[np.array(p['indices'],dtype=int).reshape(-1,3)];faces.extend(t[t[:,:,0].mean(1)>0])
f=np.array(faces);a,b,c=f[:,0],f[:,1],f[:,2];den=(b[:,2]-c[:,2])*(a[:,1]-c[:,1])+(c[:,1]-b[:,1])*(a[:,2]-c[:,2]);keep=abs(den)>1e-10;a,b,c,den=a[keep],b[keep],c[keep],den[keep]
w=np.unique(np.concatenate([np.array(p['positions']).reshape(-1,3) for p in scene['parts'] if p['name'].startswith('Permanent starboard spare wheel')]),axis=0)
pivot=np.array(wheel['center'])+[0,.28,0]
def clearance(points):
 result=[]
 for pts in np.array_split(points,max(1,len(points)//128)):
  y,z=pts[:,1,None],pts[:,2,None]
  u=((b[:,2]-c[:,2])*(y-c[:,1])+(c[:,1]-b[:,1])*(z-c[:,2]))/den
  v=((c[:,2]-a[:,2])*(y-c[:,1])+(a[:,1]-c[:,1])*(z-c[:,2]))/den
  inside=(u>=0)&(v>=0)&(u+v<=1)
  x=u*a[:,0]+v*b[:,0]+(1-u-v)*c[:,0]
  envelope=np.where(inside,x,-np.inf).max(1)
  result.extend((pts[:,0]-envelope)[np.isfinite(envelope)])
 return min(result)
rest=clearance(w);minimum=rest
for x in (-5.915,0,5.915):
 for z in (-5.915,0,5.915):
  ax,az=np.radians([x,z]);rx=np.array([[1,0,0],[0,np.cos(ax),-np.sin(ax)],[0,np.sin(ax),np.cos(ax)]]);rz=np.array([[np.cos(az),-np.sin(az),0],[np.sin(az),np.cos(az),0],[0,0,1]])
  for bob in (-.026,.026):minimum=min(minimum,clearance((w-pivot)@(rx@rz).T+pivot+[0,bob,0]))
assert rest>.035,('resting wheel clips fur',rest)
assert minimum>.015,('wheel sway clips fur',minimum)
source=(root/'src/ExpeditionStructure.cs').read_text()
assert '"SpareWheelMotion",anchor,4.55f,32f,7.2f,.013f,-1f,1.3f' in source
assert '*Quaternion.Euler(0,180,0)' in source
print(f'PASS: unchanged tarp/shield placement; all starboard loads/ties shifted 0.16 m; permanent rounded wheel cradle with fixed hitches; matching cargo sway; fur clearance {rest:.3f} m at rest / {minimum:.3f} m over full tested sway and bob.')
