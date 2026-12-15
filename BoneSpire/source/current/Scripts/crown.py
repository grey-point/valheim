"""Rebuild Greater from the three v0.1.10 Greater meshes. python Scripts/crown.py INPUT_ASSETS Assets"""
from carve import *
import sys
from scipy.spatial import ConvexHull

def radius(y):return 2.55*(1-.79*(max(0,min(1,y/20)))**.982)
def frame(a):
    return np.array([[math.cos(a),0,-math.sin(a)],[0.,1.,0.],[math.sin(a),0,math.cos(a)]])
@lru_cache(None)
def distant():
    # Broad cranium and jaw, dark recessed face markings simplified for 70+ m.
    p=np.array([[x*r,y,z*r] for r,y in [(.61,.94), (1.03,.12),(.73,-.59)] for x,z in [(-.65,.91),(.65,.91),(.98,-.20),(0,-.99),(-.98,-.20)]]+[[x,-1.14,z] for x,z in [(-.48,.87),(.48,.87),(0,-.14)]])
    h=ConvexHull(p);tri=p[h.simplices].copy()
    a,b,c=tri.transpose(1,0,2); flip=np.sum(np.cross(b-a,c-a)*h.equations[:,:3],axis=1)<0
    tri[flip]=tri[flip,::-1]
    eyes=[]
    for x in [-.46,.46]:
        eyes.extend(strip([[x-.316,-.28,.87],[x+.316,-.28,.87]],[[x-.316,.215,.955],[x+.316,.215,.955]],False))
    return dict(bone=tri,dark=np.array(eyes))
def recess(p):
    # Keep the projection of each lantern free through every growth stage.
    out=np.zeros(p.shape[:-1],bool)
    for i in range(0,8,2):
        y=4.2+i*1.8
        x,_,z=frame(i*T/8+.13)[2]*(radius(y)+.925)
        out|=(p[...,1]>y-1.13)&(p[...,1]<y+.29)&((p[...,0]-x)**2+(p[...,2]-z)**2<.375**2)
    return out

def heads():
    rng=np.random.default_rng(12801)
    for row in range(60):
        y=(row+.55)*.332
        r=radius(y)+.37+.06*math.exp(-y)
        n=round(T*r/.343)
        phase=rng.uniform(0,1)
        for col in range(n):
            a=T*(col+phase+rng.uniform(-.058,.058))/n
            # Linked crests of neighboring courses avoid a stack of level bands.
            h=y+.051*math.sin(5*a+y*.84)+.046*math.sin(3*a-y*.93)+rng.uniform(-.023,.023)
            if row==0:h=max(h,.189)
            if row==59:h=min(h+rng.uniform(-.057,.052),19.79)
            u=math.sin(8*a+y*2.1)+.71*math.sin(11*a-y*1.1)+.64*math.sin(4*a+y*1.7)
            if u>1.76 or rng.random()<.036:continue
            d=r+.028+.067*math.exp(-y*1.4)+rng.uniform(-.060,.062)+.042*math.sin(7*a+y*1.9)
            if any(abs(h-by)<.26 and abs(math.sin((a-ba)/2))*d*2<.22 for by,ba in [(4.2+i*1.8+.17,i*T/8+.13) for i in (0,2,4,6)]):continue
            center=np.array([math.sin(a)*d,h,math.cos(a)*d])
            turn=rng.uniform(-.31,.31)
            roll=rng.uniform(-.26,.26)
            nod=rng.uniform(-.32,.075)
            c,s=math.cos,math.sin
            rot=np.array([[1,0,0],[0,c(nod),-s(nod)],[0,s(nod),c(nod)]])@frame(a+turn)
            rot=np.array([[c(roll),s(roll),0],[-s(roll),c(roll),0],[0,0,1]])@rot
            scale=rng.uniform(.142,.159)
            rot*=scale*np.array([1,rng.uniform(.925,1.005),1.035])[:,None]
            m=int(rng.choice([4,5,6],p=[.52,.30,.18]))
            style=int(rng.choice([0,1,2],p=[.50,.22,.28]))
            if recess((np.vstack(list(skull(0,style).values()))@rot+center).reshape(-1,3)).any():continue
            yield row//3+1,center,rot,m,style
def build(src,dest):
    layout=list(heads())
    print(len(layout),'skulls',flush=True)
    keep={};ropeKeep={}
    allbones=[{key:v for key,v in records(src/('greater'+s+'.bsm')) if key[2]==2} for s in ('','_lod1','_lod2')]
    for lod,suffix in enumerate(['','_lod1','_lod2']):
        name='greater'+suffix+'.bsm'
        result={};masses=defaultdict(list)
        for t,center,R,m,style in layout:
            for key,tris in (distant() if lod==2 else skull(lod,style)).items():
                masses[t,dict(bone=m,shade=6,dark=7)[key],3,100].append(tris@R+center)
        for key,v in records(src/name):
            t,m,k,f=key
            if k==3:continue
            if k==2:
                pieces=v.reshape(-1,(160,70,28)[lod]*3,6)
                if lod==0:
                    pts=pieces[:,:,:3].mean(1)
                    dist=np.linalg.norm(pts[:,::2],axis=1)-np.array([radius(y) for y in pts[:,1]])
                    rng=np.random.default_rng(923+t*19+m)
                    keep[key]=rng.random(len(pieces))<np.where(dist>.42,.36,.70)
                    for level,tris in enumerate([160,70,28]):
                        verts=allbones[level][key].reshape(-1,tris*3,6)[:,:,:3]
                        keep[key]&=~np.any(recess(verts),axis=1)
                v=pieces[keep[key]].reshape(-1,6)
            if k==1 and lod!=2:
                ropes=v.reshape(-1,(270,162)[lod]*3,6)
                if lod==0:ropeKeep[key]=~recess(ropes[:,:,:3]).any(axis=1)
                v=ropes[ropeKeep[key]].reshape(-1,6)
            if len(v):result[key]=v
        for key,parts in masses.items():result[key]=bake(np.vstack(parts))
        print(name,sum(map(len,result.values()))//3,'triangles',sum(map(np.sum,keep.values())),'bones',flush=True)
        assert sum(map(len,result.values()))<=5000000
        write(dest/name,sorted(result.items()))
if __name__=='__main__':build(*map(Path,sys.argv[1:]))
