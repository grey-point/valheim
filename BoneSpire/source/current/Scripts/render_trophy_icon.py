"""Render the bundled Trophy Spire Hammer thumbnail from the baked ornament and shaft."""
import math
import numpy as np
from PIL import Image,ImageDraw
from build_ornament import records,ROOT

def render():
    triangles=[];colors=[];assets=ROOT/'Assets'
    palette=np.array([[103,72,41],[116,79,55],[115,95,65],[110,77,44],[212,204,173],[197,186,156],[225,216,186],[106,94,70],[74,64,48]])
    def add(points,material):
        face=np.asarray(points).reshape(-1,3,3)
        normal=np.cross(face[:,1]-face[:,0],face[:,2]-face[:,0])
        normal/=np.maximum(np.linalg.norm(normal,axis=1)[:,None],1e-12)
        light=.78+.22*(normal@[-.35,.65,.67])
        triangles.append(face);colors.append(np.clip(palette[material]*light[:,None],0,255).astype('u1'))
    for (_,mat,_,_),v in records(assets/'lesser_lod1.bsm'):add(v[:,:3],mat)
    for (stage,mat,kind,_),v in records(assets/'trophy-halo.bsm'):
        if kind==1 and stage not in (0,5):continue
        add(v[:,:3]+[0,5.65,0],mat)
    shaft=[]
    for k in range(10):
        a,b=k*math.tau/10,(k+1)*math.tau/10
        x,z=.143*math.cos(a),.143*math.sin(a);u,v=.143*math.cos(b),.143*math.sin(b)
        shaft.extend([[x,0,z],[x,12,z],[u,12,v],[x,0,z],[u,12,v],[u,0,v]])
    add(shaft,0)
    pts=np.concatenate(triangles);rgb=np.concatenate(colors)
    az=.15;tilt=.075
    x=pts[:,:,0]*math.cos(az)-pts[:,:,2]*math.sin(az)
    z=pts[:,:,2]*math.cos(az)+pts[:,:,0]*math.sin(az)
    y=pts[:,:,1]*math.cos(tilt)-z*math.sin(tilt)
    depth=z*math.cos(tilt)+pts[:,:,1]*math.sin(tilt)
    pix=np.stack((512+x*77,979-y*77),axis=-1)
    im=Image.new('RGBA',(1024,1024));dr=ImageDraw.Draw(im)
    for i in np.argsort(depth.mean(axis=1)):dr.polygon([tuple(p) for p in pix[i]],fill=tuple(rgb[i])+(255,))
    im.resize((256,256),Image.Resampling.LANCZOS).save(assets/'trophy-icon.png')
if __name__=='__main__':render()
