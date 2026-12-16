"""Fitted blocks and bound linen bales shared by the viewer and runtime."""
import numpy as np
from cabin import board,solid,tub_planes,grid
from nomad_finish import cord,points
from palette import finish_surfaces
from scipy.spatial.transform import Rotation
import struct

def packing(scene,data):
    planes=tub_planes(scene['parts'])
    parts=[]
    for i,it in enumerate(data['items']):
        x,y,z=it['position']
        x=-x
        stage=it['stage']
        k=it['kind']
        if k=='P':
            a,b=np.meshgrid(np.linspace(0,2*np.pi,17),[-1,-.81,-.46,0,.46,.81,1])
            def box(u):return np.sign(u)*abs(u)**.31
            # Broad folds and compressed edges around two ties.
            leather=(x<0 and z<0) or (x>.6 and z>0) or (x>0 and z<-.9 and z>-1.23)
            r=1-.12*b**6-.022*np.cos(4*a+z*7)*(1-b*b)
            v=np.stack([r*.172*box(np.cos(a)),.108*b,r*.169*box(np.sin(a))],2)
            uv=np.stack([a/np.pi,(b+1)/2],2)
            q=grid('Bale','cargo','leather' if leather else 'cloth',v,uv,True,False,stage=stage)
            for j in range(1,15):q['indices']+=[0,j,j+1,102,103+j,102+j]
            qs=[q]
            for side in [-1,1]:
                t=np.linspace(0,2*np.pi,25)
                qs.append(cord('Bale tie',np.stack([side*.077+0*t,.113*box(np.sin(t)),.174*box(np.cos(t))],1),.009,stage=stage))
            for q in qs:
                q.update(positions=(Rotation.from_euler('y',-it['angles'][1],degrees=True).apply(points(q))+[x,y,z]).ravel().tolist())
                parts.append(q)
        elif (k=='C1' and y<3) or (k=='C3' and stage==2) or k=='C0':
            w,h,d=data['sizes'][k]
            if it['angles'][1]==90:w,d=d,w
            top=y-h/2
            for off in [-.32,.32]:
                xyz=[[x+u,y0,z+off*d+dz] for u in [-w*.47,w*.47] for y0 in [1.88,top] for dz in [-.068,.068]]
                parts.append(solid(f'Chock {i}:{off}','cargo',xyz,planes,'blocking',stage=stage))
    finish_surfaces(parts)
    for q in parts:q['cargo']=True
    return parts

def bake(path,scene,data):
    batches={}
    for q in packing(scene,data):
        ix=np.reshape(q['indices'],(-1,3))[:,::-1].ravel()
        batches.setdefault((q['stage'],q['material']),[]).append(np.c_[points(q)[ix]*[-1,1,1],np.reshape(q['uv'],(-1,2))[ix]])
    with path.open('wb') as f:
        f.write(struct.pack('<i',len(batches)))
        for (stage,m),vs in batches.items():
            a=np.vstack(vs).astype('<f4')
            f.write(struct.pack('<iii',stage,-1 if m=='rope' else int(m[-1]),len(a)))
            f.write(a.tobytes())
