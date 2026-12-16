"""Rebuild the seven cumulative loads, fitted blocking and tied cover."""
from pathlib import Path
import json, subprocess, sys
import numpy as np
from scipy.ndimage import gaussian_filter
root=Path(__file__).resolve().parents[1]
path=root/'validation/data/layout.json'
data=json.loads(path.read_text())
items=data['items']=[]
data['sizes']['P']=[.345,.217,.339]
def place(kind,stage,x,y,z,pitch=0,yaw=0):
    h=data['sizes'][kind][2 if pitch else 1]
    items.append(dict(kind=kind,stage=stage,position=[round(x,5),round(y+h/2,5),round(z,5)],angles=[pitch,yaw,0]))
    return round(y+h,5)

# A spine of sea chests. Two shoulders on fitted chocks; keep heavy goods low.
for i,z in enumerate([-1.24,-.25,.74]):
    h=place('C0',[1,0,1][i],0,2.015,z)
    h=place('C1',2,0,h,z,0,[3,-4,1][i])
    for j,s in enumerate([-1,1]):
        for k,dz in enumerate([-.23,.23]):
            top=place('C3',3+i%2,s*.18,h,z+dz,0,0)
            if i!=1:
                place('P',5 if i else 4,s*.186,top,z+dz+.018*s,0,90*((i+k+j)%2)+(j-k)*3)
        if i==1:place('B2',5,s*.244,3.725,z,90)
        x=s*.925
        bottom=place('C1',2 if i==1 else 3,x,2.54,z,0,90)
        bay=2*i+j
        if bay in [1,2]:
            place('B1',4,x,bottom,z,90)
        elif bay==4:
            top=place('C2',3,x,bottom,z,0,6)
            place('B2',5,x,top,z)
        elif bay==3:
            for off in [-.239,.239]:place('B2',4,x,bottom,z+off)
        else:
            for off in [-.181,.181]:
                for dz in [-.226,.226]:
                    top=place('C3',4,x+off,bottom,z+dz)
                    if off*s<0 or bay==5:place('P',5,x+off,top,z+dz+.012*s,0,90*(off>0)+2)
# Longitudinal hogsheads sit astride two transverse pairs of chests.
for s in [-1,1]:
    for z in [1.63,2.39]:
        top=place('C1',1,s*.395,2.145,z)
    place('B0',3,s*.572,top,2.01,90)
    for k,z in enumerate([1.53,1.995,2.46]):
        top=place('C3',2,s*1.329,2.79,z)
        top=place('C3',4,s*1.329,top,z)
        if k==1 or (k==0 and s==1):place('P',5,s*1.329,top,z+.02*s,0,90*k+3*s)
# One small cask nested in the saddle between the large barrels.
place('B2',6,0,3.295+np.sqrt(.79**2-.572**2)-.23,2.04,90)
items.sort(key=lambda q:q['stage'])
print(len(items),[sum(q['stage']<=i for q in items) for i in range(7)])
path.write_text(json.dumps(data,indent=2)+'\n')
p=root/'src/CargoLayout.cs'
s=p.read_text()
def vec(v):return 'new Vector3('+','.join(f'{x:.7f}f' for x in v)+')'
s=s[:s.index('case "')]+''.join(f'case "{k}":return {vec(v)};\n' for k,v in data['sizes'].items())+s[s.index('default:'):]
s=s[:s.index('new Item("')]+''.join('new Item("%s",%d,%s,%s),\n'%(i['kind'],i['stage'],vec(i['position']),vec(i['angles'])) for i in items)+s[s.index('};',s.index('new Item("')):]
# Keep original tied silhouette as a guide; drape down to the new load.
cover=s.split('CoverHeights={')[1].split('}')[0]
x,z=np.meshgrid(np.linspace(-1.62,1.62,25),np.linspace(-1.73,2.86,49))
Y=3.06+0*x
for i in items:
    a,b,c=i['position'];w,h,d=data['sizes'][i['kind']]
    if i['angles'][0]:h,d=d,h
    if i['angles'][1]==90:w,d=d,w
    dx,dz=abs(x-a),abs(z-c)
    limit=b+h/2+.05-1.64*np.maximum(dx-w/2-.085,0)-1.12*np.maximum(dz-d/2-.058,0)
    if i['angles'][0]:
        r=w/2
        limit-=r*(1-np.sqrt(1-np.minimum(.84,np.maximum(0,dx-.05)/r)**2))
    Y=np.maximum(Y,limit)
# A tensioned hide bridges gaps. Relax the cloth against the load as an
# obstacle, with a slight gravitational sag between points of contact.
obstacle=Y.copy()
for _ in range(40):
    Y=np.maximum(obstacle,gaussian_filter(Y,(2.1,1.2),mode='nearest')-.014)
Y=np.maximum(obstacle,gaussian_filter(Y,(1.45,.85))+.009)
Y=np.maximum(Y,np.load(root/'validation/data/cover.npy')-.62)
p.write_text(s.replace(cover,'\n'+''.join(','.join(f'{v:.7f}f' for v in row)+',\n' for row in Y)))
subprocess.run([sys.executable,str(root/'scripts/generate_collision.py')],check=True)
