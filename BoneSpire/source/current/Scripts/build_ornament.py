"""Bake the close-mounted Trophy Spire wreath and its eight rope-bound bundles from Lesser shaft geometry."""
import argparse
from collections import defaultdict
import gzip
import math
from pathlib import Path
import struct
import numpy as np

ROOT = Path(__file__).resolve().parents[1]
TAU = math.tau
ARMS, LAYERS = 8, 5

def records(path):
    raw = gzip.decompress(path.read_bytes())
    assert raw[:5] == b'BSMD\x01'
    pos = 12
    for _ in range(struct.unpack_from('<I',raw,8)[0]):
        tier,material,kind,fill,count=struct.unpack_from('<BBBBI',raw,pos)
        start=pos+8;pos=start+count*24
        yield (tier,material,kind,fill),np.frombuffer(raw[start:pos],'<f4').reshape(-1,6)
    assert pos==len(raw)

def write(path, rows):
    stream=bytearray(b'BSMD\x01\0\0\0'+struct.pack('<I',len(rows)))
    for header,vertices in rows:
        stream.extend(struct.pack('<BBBBI',*header,len(vertices)))
        stream.extend(np.asarray(vertices,'<f4').tobytes())
    path.write_bytes(gzip.compress(bytes(stream),compresslevel=7,mtime=0))

def thicken(source,assets):
    for name in ('lesser','lesser_v1','lesser_v2'):
        for suffix in ('','_lod1'):
            file=name+suffix+'.bsm'
            output=[]
            for header,vertices in records(source/file):
                if header[1:3]==(3,1):
                    vertices=vertices.copy()
                    wedges=vertices[:,:3].reshape(-1,12,3)
                    prior=wedges.copy()
                    for i in range(12):
                        first=(prior[:,i,None,:]==prior[:,6:9,:]).all(axis=-1).any(axis=-1)
                        center=np.where(first[:,None],prior[:,6,:],prior[:,9,:])
                        wedges[:,i,:]=center+1.5*(prior[:,i,:]-center)
                output.append((header,vertices))
            write(assets/file,output)

def unit(x):
    return x/np.linalg.norm(x)

def faces(points):
    tri=np.asarray(points).reshape(-1,3,3)
    normals=np.cross(tri[:,1]-tri[:,0],tri[:,2]-tri[:,0])
    normals/=np.linalg.norm(normals,axis=1)[:,None]
    return np.column_stack((tri.reshape(-1,3),np.repeat(normals,3,axis=0))).astype('<f4')

def rope(points,radius):
    points=np.array(points);rings=[];tri=[]
    plane=unit(np.cross(points[1]-points[0],points[len(points)//2]-points[0]))
    for i,p in enumerate(points):
        axis=unit(points[(i+1)%len(points)]-points[i-1]); side=unit(np.cross(axis,plane))
        other=np.cross(side,axis)
        rings.append([p+radius*(side*math.cos(a)+other*math.sin(a)) for a in np.arange(5)*TAU/5])
    for i,row in enumerate(rings):
        nextrow=rings[(i+1)%len(rings)]
        for j in range(5):
            k=(j+1)%5
            tri.extend((row[j],nextrow[j],nextrow[k],row[j],nextrow[k],row[k]))
    return faces(tri)

def build(assets):
    # Each complete, connected long bone occupies 288 vertices in this native shaft record.
    template=next(v[:288,:3].copy() for h,v in records(assets/'lesser_lod1.bsm') if h[2]==2)
    t=(template[:,1]-template[:,1].min())/np.ptp(template[:,1])
    low=template[t<.06].mean(axis=0);high=template[t>.94].mean(axis=0)
    cross=template-(low[None,:]+t[:,None]*(high-low)[None,:])
    cross/=max(np.ptp(cross[:,0]),np.ptp(cross[:,2]))
    rng=np.random.default_rng(280119); geometry=defaultdict(list)
    def add(tier,mat,kind,data):geometry[(tier,mat,kind,100)].append(data)
    def bone(tier,material,a,b,width,roll):
        axis=unit(b-a);side=unit(np.cross(axis,[0,0,1]));front=np.cross(side,axis)
        rolled=side*math.cos(roll)+front*math.sin(roll);other=front*math.cos(roll)-side*math.sin(roll)
        pts=a+t[:,None]*(b-a)+width*(cross[:,0,None]*rolled+cross[:,2,None]*other)
        add(tier,material,2,faces(pts))
    for y in (-.105,.105):
        loop=[[.155*math.cos(a),y+.026*math.sin(2*a),.182*math.sin(a)+.027] for a in np.arange(24)*TAU/24]
        add(0,3,1,rope(loop,.018))
    for stage in range(1,LAYERS+1):
        for j in range(6):
            angle=(j+(stage-1)*.31)*TAU/6+rng.uniform(-.05,.05)
            r=.285+rng.uniform(-.035,.035)
            mid=np.array([r*math.sin(angle),r*math.cos(angle),.206+rng.uniform(-.018,.028)])
            tangent=np.array([math.cos(angle),-math.sin(angle),rng.uniform(-.08,.08)])
            bone(stage,4+(j+stage)%3,mid-tangent*.165,mid+tangent*.165,.055+rng.uniform(0,.017),angle)
    depth=np.array([0,0,1])
    for index in range(ARMS):
        angle=index*TAU/8+rng.uniform(-.026,.026)
        axis=np.array([math.sin(angle),math.cos(angle),0]);side=np.array([math.cos(angle),-math.sin(angle),0])
        root=axis*.226+depth*.206;length=rng.uniform(.67,.83)
        offsets=[(-.021,0),(.022,0),(0,.038),(.045,.036),(-.046,.034),(0,-.035)]
        shafts=[]
        for j,(x,z) in enumerate(offsets):
            delta=side*x+depth*z
            a=root+delta-axis*rng.uniform(.015,.065)
            b=root+delta+axis*(length+rng.uniform(-.075,.065))+side*rng.uniform(-.011,.011)+depth*rng.uniform(-.012,.012)
            bone(max(1,j),4+(index+j)%3,a,b,.072+rng.uniform(-.006,.006),rng.uniform(-.3,.3))
            shafts.append((a,b))
        for stage in range(1,LAYERS+1):
            for band in (.23,.52,.75):
                centers=np.stack([a+(b-a)*band for a,b in shafts[:stage+1]])
                x,z=centers@side,centers@depth
                center=side*((x.max()+x.min())/2)+depth*((z.max()+z.min())/2)+axis*np.mean(centers@axis)
                rx=np.ptp(x)*.58+.028;rz=np.ptp(z)*.58+.028
                for pair in (-.009,.009):
                    loop=[center+side*rx*math.cos(a)+depth*rz*math.sin(a)+axis*(pair+.008*math.cos(a+index)) for a in np.arange(16)*TAU/16]
                    add(stage,3,1,rope(loop,.012))
    write(assets/'trophy-halo.bsm',[(header,np.vstack(parts)) for header,parts in sorted(geometry.items())])

if __name__=='__main__':
    parser=argparse.ArgumentParser(description=__doc__)
    parser.add_argument('--original-assets',type=Path)
    parser.add_argument('--assets',type=Path,default=ROOT/'Assets')
    args=parser.parse_args()
    if args.original_assets:thicken(args.original_assets,args.assets)
    build(args.assets)
