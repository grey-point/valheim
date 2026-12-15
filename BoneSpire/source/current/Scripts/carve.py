"""Bake the Greater and ordinary Lesser meshes. Requires Python 3 and NumPy."""
from common import *
from functools import lru_cache
T=math.tau
def unit(v):return v/np.linalg.norm(v,axis=-1,keepdims=True)
def bake(p):
    v=np.asarray(p,dtype='<f4').reshape(-1,3,3)
    n=np.cross(v[:,1]-v[:,0],v[:,2]-v[:,0])
    assert np.isfinite(v).all() and np.linalg.norm(n,axis=1).min()>1e-10
    return np.column_stack((v.reshape(-1,3),np.repeat(unit(n),3,axis=0)))
def strip(a,b,loop=True):
    a=np.asarray(a);b=np.asarray(b)
    if loop:a=np.concatenate((a,a[:1]));b=np.concatenate((b,b[:1]))
    return np.stack((a[:-1],a[1:],b[1:],a[:-1],b[1:],b[:-1]),1).reshape(-1,3,3)

@lru_cache(None)
def skull(lod,style):
    # Mirrored cranium, cheek and recessed orbit share edges.
    faces=defaultdict(list)
    def add(mat,tris):
        t=np.array(tris).reshape(-1,3,3)
        faces[mat].extend(t);faces[mat].extend(t[:,::-1]*[-1,1,1])
    brow=[(0,.40,.98),(.54,.48,.94),(.89,.32,.73),(.99,.015,.55),(.93,-.31,.65),(.69,-.46,.91),(.32,-.40,1.045),(0,-.24,1.085)]
    eye=[(.118,.088,1.032),(.46,.237,1.032),(.77,.182,.866),(.845,-.017,.797),(.757,-.228,.878),(.55,-.321,.987),(.265,-.30,1.01),(.146,-.184,1.04)]
    add('bone',strip(brow,eye)[:,::-1])
    center=np.array([.485,-.053,.61])
    inside=np.asarray(eye)*[.76,.78,.40]+[.112,-.028,.30]
    if lod==0:add('shade',strip(eye,inside)[:,::-1])
    else:inside=eye
    add('dark',[[v,center,inside[(i+1)%8]] for i,v in enumerate(inside)])
    rim=[(0,1.18,-.05),(.66,1.035,-.044),(1,.62,-.053),(1.09,.12,-.106),(.95,-.38,-.135),(.65,-.66,-.11),(.37,-.77,.04),(0,-.825,.12)]
    fore=[(0,.94,.68),(.607,.85,.63),(.995,.535,.391),(1.029,.077,.27),(.933,-.327,.30),(.618,-.578,.51),(.36,-.66,.59),(0,-.74,.64)]
    back=[(0,.94,-.77),(.56,.80,-.727),(.823,.47,-.71),(.895,.15,-.64),(.77,-.351,-.557),(.531,-.601,-.51),(.27,-.70,-.46),(0,-.717,-.41)]
    prev=brow
    for ring in ([fore,rim,back] if lod==0 else [rim,back]):
        add('bone',strip(ring,prev,False)[:10,::-1]);prev=ring
    add('shade',strip(back,rim,False)[10:,::-1])
    add('bone',[[back[i],back[i+1],(0,.07,-1.06)] for i in range(7)])
    root=[(0,-.24,1.085),(.32,-.4,1.045),(.69,-.46,.91)]
    base=[(0,-.793,1.08),(.263,-.806,1.019),(.53,-.749,.869)]
    n0=(0,-.312,1.116);n1=(.165,-.616,1.13);n2=(0,-.586,1.134)
    add('bone',[[root[0],n0,root[1]],[n0,n1,root[1]],[root[1],n1,base[1]],[base[1],n1,n2],[base[1],n2,base[0]]])
    add('dark',[[n0,n2,n1]])
    add('bone',strip(root[1:],base[1:],False)[:,::-1])
    add('shade',[[root[2],base[2],fore[5] if lod==0 else rim[5]]])
    if lod==0:add('shade',[[fore[5],base[2],rim[5]]])
    add('shade',[[base[2],rim[6],rim[5]],[base[2],base[1],rim[6]],[base[1],base[0],rim[7]],[base[1],rim[7],rim[6]]])
    if style!=2:
        jaw=[(0,-1.07,.936),(.28,-1.051,.91),(.54,-.992,.748),(.69,-.627,.182),(.77,-.365,.068)]
        chin=[(0,-1.295,.829),(.30,-1.266,.785),(.535,-1.16,.613),(.727,-.926,.073),(.77,-.417,-.101)]
        add('bone',strip(jaw,chin,False)[:,::-1])
        backjaw=(0,-.975,.21)
        add('shade',[[chin[i],backjaw,chin[i+1]] for i in range(4)])
        gum=[(0,-.748,1.002),(.227,-.76,.946),(.477,-.71,.811)]
        add('dark',strip(gum,jaw[:3],False)[:,::-1])
        add('shade',[[gum[0],gum[1],backjaw],[gum[1],gum[2],backjaw],[gum[2],jaw[2],backjaw],
                     [jaw[2],jaw[3],backjaw],[jaw[3],jaw[4],backjaw],[jaw[4],chin[4],backjaw]])
    if lod==0:
        for i,x in enumerate([.089,.26,.417]):
            if style==1 and i==2:continue
            y=-.742+.044*i;z=1.028-.51*x*x;w=.075-.007*i
            end=y-([.32,.295,.236][i] if style!=2 else [.207,.178,.148][i])
            a=np.array([[x-w,y,z+.06+(.035*i)],[x+w,y,z+.06-(.035*i)],[x+w,y,z-.11],[x-w,y,z-.11]])
            add('bone',[[a[0],a[1],a[2]],[a[2],a[3],a[0]]])
            b=(a-[x,y,z])*[.82,1,.93]+[x,end,z-.05]
            add('bone',strip(b,a));add('bone',[[b[2],b[1],b[0]],[b[0],b[3],b[2]]])
    else:
        top=[(0,-.764,1.09),(.251,-.769,1.05),(.501,-.73,.902)]
        tips=[(0,-1.038,1.009),(.243,-1.005,.988),(.492,-.938,.815)]
        heel=(0,-.806,.663)
        add('bone',strip(top,tips,False)[:,::-1])
        add('shade',[[top[0],top[1],heel],[top[1],top[2],heel],[top[2],tips[2],heel],
                     [tips[2],tips[1],heel],[tips[1],tips[0],heel]])
    return {k:np.array(v) for k,v in faces.items()}

def sculpt(rows,lod):
    result=defaultdict(list)
    for t in range(1,20):
        orbits=rows[t,7,3,100][:,:3].reshape(-1,132,3,3)
        a,b=[x.mean((1,2)) for x in np.split(orbits,[48,96],axis=1)[:2]]
        x=unit(b-a);y=np.tile([0,1,0],(len(x),1));z=np.cross(x,y)
        width=np.linalg.norm(b-a,axis=1)
        centers=(a+b)/2+width[:,None]*(.06*y-.981*z)
        assert np.min((centers*z).sum(1))>0
        colors=np.full(len(x),6)
        for m in (4,5):
            src=rows[t,m,3,100][:,:3].reshape(-1,168,3,3)[:,:120].mean((1,2))
            distances=np.linalg.norm(centers[None]-src[:,None],axis=2)
            picks=distances.argmin(1)
            assert len(set(picks))==len(src) and np.max(distances.min(1))<.005 and np.all(colors[picks]==6)
            colors[picks]=m
        rng=np.random.default_rng(1782+t)
        for right,up,front,cen,size,m in zip(x,y,z,centers,width,colors):
            style=int(rng.choice([0,1,2],p=[.50,.24,.26]))
            roll,turn,nod=rng.uniform([-.21,-.22,-.205],[.21,.22,.085])
            c,s=math.cos,math.sin
            R=np.array([right,up,front])
            R=np.array([[c(turn),0,-s(turn)],[0,1,0],[s(turn),0,c(turn)]])@R
            R=np.array([[1,0,0],[0,c(nod),-s(nod)],[0,s(nod),c(nod)]])@R
            R=np.array([[c(roll),s(roll),0],[-s(roll),c(roll),0],[0,0,1]])@R
            R*=size*np.array([rng.uniform(.976,1.065),rng.uniform(.989,1.07),1.0])[:,None]
            for key,tris in skull(lod,style).items():
                mat={'bone':m,'shade':6,'dark':7}[key]
                result[t,mat,3,100].append(tris@R+cen)
    return {h:bake(np.concatenate(v)) for h,v in result.items()}

def bones(v,lod,less,t,m):
    a=v[:,:3].reshape(-1,176,3,3)
    p=a[:,2,0].astype(float);q=a[:,75,0].astype(float)
    u=unit(q-p);r=np.linalg.norm(a[:,2,1]-p,axis=1)[:,None]
    x=unit(a[:,2,1]-p);z=np.cross(u,x)
    rng=np.random.default_rng(513+54*t+m)
    if less:
        tangent=unit(np.cross(np.array([0.,1.,0.]),p))
        tilt=rng.uniform(-.014,.014,(len(p),1))*np.where(r>.03,1.,.48)
        p=p+tilt*tangent;q=q-tilt*tangent
        u=unit(q-p);z=unit(np.cross(u,x));x=np.cross(z,u)
    angle=rng.uniform(-.62,.62,size=(len(x),1))
    x,z=x*np.cos(angle)+z*np.sin(angle),z*np.cos(angle)-x*np.sin(angle)
    L=np.linalg.norm(q-p,axis=1)[:,None]
    h=np.minimum(L*.155,r*1.44)
    bow=rng.uniform(-.21,.21,(len(x),1))*r
    sides=8 if lod==0 else 5
    ang=T*np.arange(sides)/sides
    c=np.cos(ang)[None,:,None];s=np.sin(ang)[None,:,None]
    def loop(pos,rx,rz,offset=0,lobe=0,bulge=0):
        return pos[:,None,:]+r[:,None,:]*((rx*c+offset)*x[:,None,:]+rz*s*z[:,None,:]*(1+bulge*c**2)+lobe*(abs(c)-.45)*u[:,None,:])
    core=.759 if less else .538
    rings=[loop(p-u*r*.65,.82,.46,-.052,-.43,.50),loop(p,1.17,.73,0,-.09,.47),
        loop(p+u*h*.41,.97,.739,.07),loop(p+u*h,.69,.664,.04),
        loop(p+(q-p)*.47+bow*x,core,core*.94,.055),loop(q-u*h*1.16,.687,.664,-.045),
        loop(q-u*h*.47,.84,.754,-.12),loop(q,.998,.823,-.103,.21,.17),
        loop(q+u*r*.52,.76,.67,-.26,.264),loop(q+u*r*.778,.459,.414,-.36,.149)]
    if lod:rings=[rings[i] for i in [0,1,3,4,5,7,8]]
    shell=np.stack(rings,axis=1);b=np.roll(shell,-1,axis=2)
    faces=np.stack([shell[:,:-1],b[:,:-1],b[:,1:],shell[:,:-1],b[:,1:],shell[:,1:]],3).reshape(-1,3,3)
    def cap(row,center):
        return np.stack([row,np.roll(row,-1,axis=1),np.broadcast_to(center[:,None,:],row.shape)],axis=2).reshape(-1,3,3)
    return bake(np.concatenate([a.reshape(len(p),-1,3,3) for a in [faces,cap(rings[0],p-.492*r*u)[:,::-1],cap(rings[-1],q+.884*r*u-.38*r*x)]],axis=1))

def cord(path,r,sides,closed=False):
    path=np.asarray(path);d=unit(np.roll(path,-1,axis=0)-np.roll(path,1,axis=0))
    if not closed:d[0]=unit(path[1]-path[0]);d[-1]=unit(path[-1]-path[-2])
    ref=np.tile([0.,1.,0.],(len(d),1))
    if np.abs(d[:,1]).max()>.9:ref=np.broadcast_to(unit(path.mean(0)*[1,0,1]),d.shape)
    x=unit(np.cross(d,ref));y=np.cross(d,x)
    a=T*np.arange(sides)/sides
    ring=path[:,None]+r*(x[:,None]*np.cos(a)[None,:,None]+y[:,None]*np.sin(a)[None,:,None])
    other=np.roll(ring,-1,axis=1)
    if closed:
        ring=np.concatenate((ring,ring[:1]));other=np.concatenate((other,other[:1]))
    body=np.stack([ring[:-1],other[:-1],other[1:],ring[:-1],other[1:],ring[1:]],2).reshape(-1,3,3)
    if closed:return body
    return np.vstack([body,*[np.stack([ring[i],other[i],np.broadcast_to(path[i],ring[i].shape)],1)[:,::direction] for i,direction in [(0,-1),(-1,1)]]])

def bindings(v,lod,less,t,variant):
    if not less:
        whorls=v[:,:3].reshape(-1,26,20,3,3)
        return bake(np.vstack([cord(np.vstack((w[:,2,0],w[-1,3,0])),np.linalg.norm(w[0,0,0]-w[0,2,0]),5 if not lod else 3) for w in whorls]))
    ctr=v[:,:3].reshape(-1,20,3,3)[:,2,0]
    seed=variant*57+t
    a=np.arange(48)*T/48;phi=(seed*2.4+1.83)%T
    rad=np.linalg.norm(ctr[:,::2],axis=1)
    def warp(angle,dy,dr=0):
        rr=.301+.30*(np.interp(angle,a,rad,period=T)-.307)+dr
        height=np.interp(angle,a,ctr[:,1],period=T)+dy
        return np.stack((rr*np.sin(angle),height,rr*np.cos(angle)),axis=-1)
    n=28 if not lod else 18
    b=np.arange(n)*T/n+phi
    pitch=.048+.012*np.sin(b-phi)+.005*np.sin(2*b+phi)
    crossed=seed%3==1
    if crossed:pitch=.172*np.sin(b-phi)+.03
    out=[]
    for sign in [-1,1]:
        out.append(cord(warp(b,pitch*.5*sign,sign*.015*np.cos(b-phi) if crossed else .001),.0158 if not lod else .017,5 if not lod else 3,True))
    if not lod:
        for offset in [-.035,.037]:
            u=np.arange(12)*T/12
            out.append(cord(warp(phi+offset+.029*np.sin(u),.045*np.sin(u),.03*np.cos(u)+.006),.012,4,True))
        for sgn in [-1,1]:
            out.append(cord(warp(phi+np.array([0,.053,.099,.126])*sgn,np.array([.012,-.035,-.087,-.145 if sgn==1 else -.105]),np.array([.042,.032,.023,.012])),.011,4))
    return bake(np.vstack(out))

def make(name,base,out):
    original=dict(records(base/(name+'.bsm')))
    lesser=name.startswith('lesser')
    variant=int(name[-1]) if name[-1].isdigit() else 0
    for lod,ext in enumerate(['','_lod1','_lod2']):
        filename=name+ext+'.bsm'
        prev=original if lod==0 else dict(records(base/filename))
        carved={} if lesser or lod==2 else sculpt(original,lod)
        rows=[]
        for key,v in prev.items():
            t,m,k,p=key
            if lod==2:result=v
            elif k==3:result=carved[key]
            elif k==2:result=bones(original[key],lod,lesser,t,m)
            else:result=bindings(original[key],lod,lesser,t,variant)
            rows.append((key,result))
        print(filename,sum(len(v)//3 for v in prev.values()),sum(len(v)//3 for h,v in rows),flush=True)
        if lod==2:(out/filename).write_bytes((base/filename).read_bytes())
        else:write(out/filename,rows)
if __name__=='__main__':
    parser=argparse.ArgumentParser(description=__doc__)
    parser.add_argument('input',type=Path);parser.add_argument('output',type=Path)
    args=parser.parse_args()
    assert args.input.resolve()!=args.output.resolve()
    args.output.mkdir(parents=True,exist_ok=True)
    for name in ['lesser','lesser_v1','lesser_v2','greater']:make(name,args.input,args.output)
