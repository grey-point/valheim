"""Compare mesh detail, occlusion and projected shadows in one deterministic offscreen scene (Mesa EGL)."""
import argparse
import ctypes as c
import os
from pathlib import Path
import sys
import numpy as np
sys.path.insert(0,str(Path(__file__).resolve().parents[2]/'Scripts'))
from build_ornament import records

W,H=720,420
def bind(lib,name,result,*params):
    fn=getattr(lib,name);fn.restype=result;fn.argtypes=params;return fn

class Renderer:
    def __init__(self):
        os.environ.setdefault('EGL_PLATFORM','surfaceless')
        egl=c.CDLL('libEGL.so.1');gl=c.CDLL('libGL.so.1');self.libs=(egl,gl)
        ptr,u,i=c.c_void_p,c.c_uint,c.c_int;pi=c.POINTER(i)
        display=bind(egl,'eglGetDisplay',ptr,ptr)(None)
        major,minor=i(),i()
        assert bind(egl,'eglInitialize',u,ptr,pi,pi)(display,c.byref(major),c.byref(minor))
        assert bind(egl,'eglBindAPI',u,u)(0x30a2)
        def attrs(*v):return (i*(len(v)+1))(*v,0x3038)
        config,num=ptr(),i()
        assert bind(egl,'eglChooseConfig',u,ptr,pi,c.POINTER(ptr),i,pi)(display,attrs(0x3033,1,0x3040,8,0x3024,8,0x3023,8,0x3022,8,0x3025,24),c.byref(config),1,c.byref(num)) and num.value
        surface=bind(egl,'eglCreatePbufferSurface',ptr,ptr,ptr,pi)(display,config,attrs(0x3057,W,0x3056,H))
        context=bind(egl,'eglCreateContext',ptr,ptr,ptr,ptr,pi)(display,config,None,attrs())
        assert surface and context and bind(egl,'eglMakeCurrent',u,ptr,ptr,ptr,ptr)(display,surface,surface,context)
        bind(gl,'glViewport',None,i,i,i,i)(0,0,W,H)
        bind(gl,'glEnable',None,u)(0xb71);bind(gl,'glDisable',None,u)(0xbd0);bind(gl,'glEnableClientState',None,u)(0x8074)
        self.clear=bind(gl,'glClear',None,u);self.set=bind(gl,'glColor3ub',None,*([c.c_ubyte]*3))
        self.points=bind(gl,'glVertexPointer',None,i,u,i,ptr);self.draw=bind(gl,'glDrawArrays',None,u,i,i)
        self.read=bind(gl,'glReadPixels',None,i,i,i,i,u,u,ptr)
    def render(self,points,color,kind=4):
        self.set(*color);self.points(3,0x1406,0,points.ctypes.data);self.draw(kind,0,len(points))
    def image(self):
        a=np.empty((H,W,3),'u1');self.read(0,0,W,H,0x1907,0x1401,a.ctypes.data);return a

def camera(p):
    x,y,z=p.T
    return np.ascontiguousarray(np.stack((x/25,(y*.96+z*.28-4)/15,(z*.96-y*.28)/48),axis=1),'f4')

def scene(assets,suffix):
    parts=[]
    for name,offset in [('greater',(0,0,0)),('lesser',(-5,0,2)),('lesser_v1',(5.5,0,1)),('lesser_v2',(2,0,-5))]:
        for _,v in records(assets/(name+suffix+'.bsm')):parts.append(v[:,:3]+np.asarray(offset,'f4'))
    return np.concatenate(parts)

def compare(assets):
    rng=np.random.default_rng(196);n=26000
    floor=np.column_stack((rng.uniform(-25,25,n),np.zeros(n),rng.uniform(-24,24,n))).astype('f4')
    a,b,t=floor.copy(),floor.copy(),floor.copy();a[:,0]-=.035;b[:,0]+=.035;t[:,0]+=.02;t[:,1]=rng.uniform(.18,.5,n)
    grass=camera(np.stack((a,b,t),axis=1).reshape(-1,3)).reshape(-1,3,3)
    angles=np.linspace(0,2*np.pi,121);p=np.column_stack((10*np.cos(angles),np.full(len(angles),.04),10*np.sin(angles)))
    ring=camera(np.stack((p[:-1],p[1:]),axis=1).reshape(-1,3))
    camera_centers=camera(floor);px=np.clip(((camera_centers[:,0]+1)*W*.5).astype(int),0,W-1);py=np.clip(((camera_centers[:,1]+1)*H*.5).astype(int),0,H-1)
    renderer=Renderer();baseline=None
    for label,detail,spire,markers,shadow in [('normal','_lod1',1,1,1),('full','',1,1,1),('no markers','_lod1',1,0,1),('no shadows','_lod1',1,1,0),('no spires','',0,0,0)]:
        renderer.clear(0x4100); shaded=np.zeros(n,bool)
        geometry=scene(assets,detail) if spire else None
        if spire and shadow:
            flat=geometry.copy();flat[:,0]-=flat[:,1]*.62;flat[:,2]-=flat[:,1]*.26;flat[:,1]=.01
            renderer.render(camera(flat),(130,0,0))
            shaded=renderer.image()[py,px,0]!=0;renderer.clear(0x4100)
        renderer.render(np.ascontiguousarray(grass[~shaded].reshape(-1,3)),(20,180,15))
        renderer.render(np.ascontiguousarray(grass[shaded].reshape(-1,3)),(10,95,8))
        if spire:renderer.render(camera(geometry),(135,115,95))
        if markers:renderer.render(ring,(240,135,25),1)
        rgb=renderer.image()
        if baseline is None:baseline=rgb.copy()
        vegetation=rgb[:,:,1]>rgb[:,:,0];was=baseline[:,:,1]>baseline[:,:,0]
        print(label,int(vegetation.sum()),int((was!=vegetation).sum()),int((vegetation & was & (baseline[:,:,1]!=rgb[:,:,1])).sum()))
if __name__=='__main__':
    parser=argparse.ArgumentParser(description=__doc__);parser.add_argument('assets',type=Path);compare(parser.parse_args().assets)
