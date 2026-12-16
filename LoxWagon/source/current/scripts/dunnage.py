"""Cut short timber seats into gaps, in cargo coordinates. No changes to the tub."""
import struct
import numpy as np
from scipy.spatial import ConvexHull
from cargo_contact import shape
from cabin import part
from palette import finish_surfaces

def heights(v,xz):
    """Bottom and top intercepts. A miss has reversed limits."""
    e=ConvexHull(v).equations
    off=xz@e[:,[0,2]].T+e[:,3]
    flat=abs(e[:,1])<1e-8
    lo,hi=e[:,1]<-1e-8,e[:,1]>1e-8
    bottom=(-off[:,lo]/e[lo,1]).max(1)
    top=(-off[:,hi]/e[hi,1]).min(1)
    top[(off[:,flat]>1e-7).any(1)]=-np.inf
    return bottom,top

def seat(v,others,index,items):
    """Sample the true underside, rejecting landing sites occupied at later stages."""
    x,z=v[:,::2].min(0),v[:,::2].max(0)
    n,m=np.maximum(19,np.ceil((z-x)/.019).astype(int))
    grid=np.mgrid[0:n,0:m].reshape(2,-1).T
    xy=x+(z-x)*(.045+.91*grid/[n-1,m-1])
    low,high=heights(v,xy)
    c=v.mean(0)
    under=(low<=high)&(low<c[1]-.035)
    floor=np.interp(abs(xy[:,0]),[0,.504315,1.008629,1.38346,1.692595],
                    [1.888802,1.970892,2.21477,2.569429,3.018836])
    target=np.full(len(xy),-1)
    for j,w in enumerate(others):
        if j==index or w[:,1].min()>c[1] or (w[:,::2].min(0)>z).any() or (w[:,::2].max(0)<x).any():continue
        a,b=heights(w,xy)
        mask=(b>=a)&(b<=low+.0001)&(b>floor)
        floor[mask]=b[mask]
        target[mask]=j if items[j]['stage']<=items[index]['stage'] else -2
    gap=low-floor
    valid=under&(target!=-2)
    close=valid&(gap<.006)
    bearing=grid[close]
    centre=np.array([n-1,m-1])*.5
    if len(bearing)>2 and np.linalg.matrix_rank(bearing-bearing[0])==2:
        h=ConvexHull(bearing).equations
        if (h[:,:2]@centre+h[:,2]).max()<-1.2 and close.sum()>.08*under.sum():return
    # Search for a broad seat near the centre of gravity. A flat top over a
    # curved surface gets a shaped underside rather than a corner contact.
    dist=(grid-centre)/centre
    # Allow a longer foot only over the bare, deep part of the curved tub.
    candidates=valid&(gap>.005)&(gap<np.where(target==-1,.46,.365))
    scores=(1.2-(dist**2).sum(1)-gap*.68).reshape(n,m)
    ids=np.where(candidates,target,-3).reshape(n,m)
    # One short bearing across the load, or two shorter ones on either side.
    for count in range(2):
        best=0
        pick=None
        for a in range(n-3):
            end=min(n,a+int(.78*n)+1)
            mask=ids[a]!=-3
            for b in range(a+1,end):
                mask &= ids[b]==ids[a]
                if mask.sum()<4:break
                if b-a<3:continue
                cuts=np.flatnonzero(np.r_[True,ids[a,1:]!=ids[a,:-1]]|~mask|np.r_[False,~mask[:-1]])
                for start in cuts[mask[cuts]]:
                    stop=start
                    while stop+1<m and mask[stop+1] and ids[a,stop+1]==ids[a,start]:stop+=1
                    if stop-start<3:continue
                    if stop-start>int(.76*m):
                        start=max(start,min(stop-int(.76*m),round(.12*m)));stop=start+int(.76*m)
                    if min((b-a)/(n-1),(stop-start)/(m-1))>.48:continue
                    # Favour contact under the centre and some purchase on both sides.
                    centreScore=scores[(a+b)//2,(start+stop)//2]
                    score=centreScore*np.sqrt((b-a)*(stop-start))
                    if score>best:
                        best=score
                        pick=(a,b,start,stop)
        if pick is None:break
        a,b,start,stop=pick
        def stations(i,j):return np.rint(np.linspace(i,j,1+int(np.ceil((j-i)/3)))).astype(int)
        rect=stations(a,b)[:,None]*m+stations(start,stop)
        yield xy[rect],floor[rect],low[rect],target[rect[0,0]]
        ids[max(0,a-2):b+3,max(0,start-2):stop+3]=-3
        bearing=np.vstack([bearing,grid.reshape(n,m,2)[a:b+1,start:stop+1].reshape(-1,2)])
        h=ConvexHull(bearing).equations
        # A broad overhang above another crate can carry a second foot.
        if (h[:,:2]@centre+h[:,2]).max()<-1 and len(bearing)>.12*under.sum():break

def seats(data):
    items=data['items']
    hulls=[shape(q,data['sizes']) for q in items]
    for i,v in enumerate(hulls):
        yield from ((i,*s) for s in seat(v,hulls,i,items))

def blocks(data):
    pieces=[]
    for k,(i,xz,bot,top,base) in enumerate(seats(data)):
        # Slight embed at both ends for mesh rounding. All dimensions in metres.
        xyz=np.stack([np.stack([-xz[...,0],y,xz[...,1]],-1) for y in [bot-.002,top+.003]])
        p=np.arange(xyz.size//3).reshape(xyz.shape[:-1])
        faces=[]
        def sheet(g):
            a,b,c,d=(q.ravel() for q in (g[:-1,:-1],g[1:,:-1],g[1:,1:],g[:-1,1:]))
            faces.extend(np.stack([a,b,c,a,c,d],1).reshape(-1,3))
        sheet(p[1]);sheet(p[0,::-1])
        sheet(p[:,::-1,0]);sheet(p[:,:,-1])
        sheet(p[:,0,:]);sheet(p[:,-1,::-1])
        pieces.append(part(f'Seat {i}:{k}','cargo','blocking',xyz,faces,
                           stage=data['items'][i]['stage'],cargo=True))
    finish_surfaces(pieces)
    return pieces

def bake(path,data):
    batches={}
    for q in blocks(data):
        ix=np.reshape(q['indices'],(-1,3))[:,::-1].ravel()
        points=np.reshape(q['positions'],(-1,3))[ix]*[-1,1,1]
        uv=np.reshape(q['uv'],(-1,2))[ix]
        batches.setdefault((q['stage'],q['material']),[]).append(np.c_[points,uv])
    with path.open('wb') as f:
        f.write(struct.pack('<i',len(batches)))
        for (stage,m),vs in batches.items():
            a=np.vstack(vs).astype('<f4')
            assert 0<len(a)<65536 and np.isfinite(a).all()
            f.write(struct.pack('<iii',stage,int(m[-1]),len(a)))
            f.write(a.tobytes())
