"""Nomad visual conversion. Metres, right handed, +Z aft. Physics stays in the source layout."""
import numpy as np
from scipy.spatial import ConvexHull
from carving import unit
from nomad_finish import points,cord

def part(name,group,material,v,t,uv=None,**opts):
    q=dict(name=name,group=group,material=material,positions=np.ravel(v).tolist(),
           indices=np.ravel(t).tolist(),stage=-1,donor=-1)
    if uv is not None:q['uv']=np.ravel(uv).tolist()
    q.update(opts)
    return q

def tub_planes(parts):
    tub=parts[0]
    a,b,c=points(tub)[np.reshape(tub['indices'],(-1,3))].transpose(1,0,2)
    n=-unit(np.cross(b-a,c-a))
    faces=np.stack([a,b,c])
    ok=(np.ptp(faces[:,:,2],axis=0)>4.5)&(faces[:,:,1].min(0)>1.8)&(faces[:,:,1].max(0)<3.1)&(n[:,1]>.3)&(faces[:,:,0].mean(0)*n[:,0]<0)
    planes=np.unique(np.round(np.c_[n,(n*a).sum(1)+.004][ok],6),axis=0)
    assert len(planes)==8
    return planes

def solid(name,group,xyz,planes=(),mat='floorWood',**kw):
    v=np.array(xyz)
    for plane in planes:
        d=v@plane[:3]-plane[3]
        if min(d)>=-1e-7:continue
        faces=ConvexHull(v).simplices
        i,j=np.stack([faces,np.roll(faces,1,axis=1)]).reshape(2,-1)
        # Intersect only real edges. The hull discards points on face diagonals.
        k=(d[i]<0)&(d[j]>0)
        i,j=i[k],j[k]
        v=np.vstack([v[d>=0],v[i]+(v[j]-v[i])*(d[i]/(d[i]-d[j]))[:,None]])
        v=v[ConvexHull(v).vertices]
    h=ConvexHull(v)
    t=h.simplices.copy()
    a,b,c=v[t].transpose(1,0,2)
    flip=(np.cross(b-a,c-a)*h.equations[:,:3]).sum(1)<0
    t[flip]=t[flip,::-1]
    return part(name,group,mat,v,t,**kw)

def board(name,group,center,size,planes=(),mat='floorWood',bevel=.009,**kw):
    axis=np.argmax(size)
    b,c=np.roll(np.arange(3),-axis)[1:]
    w,h=size[b]/2,size[c]/2
    r=min(w*.24,h*.24,bevel)
    profile=[(-w+r,-h),(w-r,-h),(w,-h+r),(w,h-r),(w-r,h),(-w+r,h),(-w,h-r),(-w,-h+r)]
    v=np.roll([[u*size[axis]/2,x,y] for u in (-1,1) for x,y in profile],axis,axis=1)
    return solid(name,group,v+center,planes,mat,**kw)

def fit_floor(scene,planes):
    p=scene['parts']
    # Use the actual tub, rather than a box hidden behind corner blocks.
    cuts=np.linspace(-1.94,3.42,13)
    cuts[1:-1]+=.018*np.sin(np.arange(11)*2.4)
    for i,(a,b) in enumerate(zip(cuts,cuts[1:])):
        p.append(board(f'Deck {i}','floor',[0,2.305,(a+b)/2],[2.38,.15,b-a-.004],planes))
    for sign in [-1,1]:
        # Continuous timber with a single flush cut at the sill.
        profile=[(1.138,2.357),(1.15,2.35),(1.48,2.35),(1.76,2.995),
                 (1.758,3.048),(1.728,3.077),(1.355,3.077),(1.327,3.047)]
        xyz=[[sign*x,y,z] for x,y in profile for z in [-2.038,3.312]]
        p.append(solid(f'Scribed runner {sign}','filler',xyz,planes))
    p.append(board('Sill riser','filler',[0,2.11,3.246],[2.36,.52,.132],planes))
    for i,y in enumerate(scene['measurements']['stepTop']):
        for j in range(2):
            p.append(board(f'Tread {i}:{j}','steps',[0,y-.07,3.72+i*.6+(j-.5)*.28],[1.84,.14,.275],bevel=.014))
    for sign in [-1,1]:
        # Sawtooth stringers bear directly on the underside of each tread.
        edge=[(3.26,2.23),(3.43,2.23),(3.43,1.68),(4.02,1.68),(4.02,1.12),(4.53,1.12),(4.53,.81),(4.29,.81),(3.26,1.86)]
        v=[[sign*.72+w,y,z] for w in [-.093,.093] for z,y in edge]
        from scipy.spatial import Delaunay
        e=np.array(edge)
        t=Delaunay(e).simplices
        t=t[e[t].mean(1)[:,1] <= np.interp(e[t].mean(1)[:,0],e[:6,0],e[:6,1])]
        tri=list(t)+list(t[:,::-1]+9)
        for i in range(9):
            j=(i+1)%9
            tri.extend([[i,j,j+9],[i,j+9,i+9]])
        p.append(part(f'Stair cheek {sign}','steps','floorWood',v,tri))
    p.append(board('Step bearer','steps',[0,2.136,3.36],[1.68,.18,.15]))


def grid(name,group,mat,v,uv,reverse=False,smooth=True,**kw):
    rows,cols=v.shape[:2]
    i=np.arange(rows*cols).reshape(rows,cols)[:-1,:-1].ravel()
    t=(i[:,None]+[0,1,cols,cols,1,cols+1]).reshape(-1,3)
    if reverse:t=t[:,::-1]
    q=part(name,group,mat,v,t,uv,**kw)
    if smooth:
        normals=np.zeros((rows*cols,3))
        a,b,c=v.reshape(-1,3)[t].transpose(1,0,2)
        for j in range(3):np.add.at(normals,t[:,j],np.cross(b-a,c-a))
        q['normals']=unit(normals).ravel().tolist()
    return q

def cushion(p,name,center,scale,pillow=False):
    # Squared linen sack with a tucked waist seam, pinched corners and soft crown.
    a,h=np.meshgrid(np.linspace(0,2*np.pi,33),np.linspace(-1,1,13))
    def power(x,k):return np.sign(x)*np.abs(x)**k
    f=(1-.997*np.abs(h)**3)**.26
    x=f*power(np.cos(a),.42)
    z=f*power(np.sin(a),.42)
    y=h-.06*np.cos(8*x+3*z)*np.sin(5*z)*h
    if pillow:
        y-=.31*np.maximum(h,0)*np.exp(-4*x*x-3*z*z)
        y+=.09*np.cos(8*a)*(1-h*h)
        x,z=x+.08*z,z-.15*x
    v=center+np.stack([x,y,z],2)*scale
    q=grid(name,'interior','cloth',v,np.stack([a/np.pi,(h+1)/2],2),True)
    # Close both short polar openings.
    for k in range(1,31):q['indices'] += [0,k,k+1,396,397+k,396+k]
    p.append(q)
    p.append(cord(name+' seam',v[6],.007 if pillow else .009,material='cloth',sides=5))

def bunk(p,planes):
    for j in range(2):
        y=2.5+.239*j
        for x in [-1.25,-.292]:
            p.append(board(f'Bunk rail {x}:{j}','bedWood',[x,y,-.66],[.10,.237,2.28],planes))
        for z in [-1.845,.525]:
            p.append(board(f'Bunk end {z}:{j}','bedWood',[-.77,y,z],[1.06,.236,.09],planes))
    for j in range(2):
        p.append(board('Head plank '+str(j),'bedWood',[-.77,2.975+.22*j,-1.85],[1.035,.217,.088],planes))
    for j,z in enumerate(np.linspace(-1.654,.334,7)):
        p.append(board('Bunk slat '+str(j),'bedWood',[-.77,2.862,z],[.928,.055,.242],planes))
    cushion(p,'Tick',[-.77,2.984,-.66],[.51,.107,1.14])
    cushion(p,'Pillow',[-.79,3.189,-1.55],[.355,.127,.219],True)
    # Drape three distinct hides through the same rounded mattress edge.
    u,v=np.meshgrid(np.linspace(0,1,29),np.linspace(0,1,33))
    for i,(cx,cz,angle) in enumerate([(-.76,-.976,-.24),(-.68,-.087,.26),(-.78,-.489,-.13)]):
        a=(u-.5)*1.41*(.94+.065*np.sin(15*v+i)+.035*np.sin(37*v+2*i))
        b=(v-.5)*1.39+.043*np.sin(16*u+i)
        x=cx+np.cos(angle)*a-np.sin(angle)*b
        z=cz+np.sin(angle)*a+np.cos(angle)*b
        z=np.maximum(z,-1.405+.027*np.sin(x*13)+.15*(z+1.4))
        # Integrated arc length around the exposed edge, then vertical fall.
        def fold(d):
            r=.105
            t=np.clip(d/r,0,np.pi/2)
            return np.minimum(d,0)+r*np.sin(t),r*(1-np.cos(t))+np.maximum(0,d-r*np.pi/2)
        dx,fall=fold(x+.324)
        dz,end=fold(z-.427)
        y=3.1+.022*i-np.hypot(fall,end)+.015*np.sin(12*x+z*6)+.009*np.cos(z*19-7*x)
        x=np.maximum(-1.265+.11*(x+1.265),dx-.324)+fall*.08*np.cos(z*24)
        z=.427+dz+end*.07*np.sin(x*24)
        p.append(grid('Wolf pelt '+str(i),'bedFur','bedFur',np.stack([x,y,z],2),np.stack([u,v],2),True))

def bench(p,planes):
    for i in range(3):
        p.append(board(f'Working plank {i}','workbench',[.883+.207*i,3.239,0],[.204,.142,1.87-.009*i],mat='workbenchWood'))
    for z in [-.716,.716]:
        for x in [.877,1.30]:
            p.append(board(f'Bench leg {x}:{z}','workbench',[x,2.774,z],[.111,.795,.114],planes))
        p.append(board(f'Trestle {z}','workbench',[1.09,3.106,z],[.61,.125,.144],planes))
    p.append(board('Tool rail','workbench',[.875,2.61,0],[.085,.101,1.36]))
    p.append(board('Bench back','workbench',[1.302,2.93,0],[.087,.107,1.36],planes))


def roll(p,rear):
    length,radius,center,axis,up,side,knots=(2.41,.251,[0,4.6072,3.42],0,1,2,[-.69,0,.69]) if rear else (2.1574,.26,[-1.83,2.64,-.59],2,1,0,[-.5826,.5826])
    opts=dict(stage=-1 if rear else 3,assembly='roll' if rear else '')
    # Order around the section is chosen to give the exterior its outward winding.
    u,a=np.meshgrid(np.linspace(0,1,65),np.linspace(0,2*np.pi,21))
    d=(u-.5)*length
    squeeze=np.exp(-(np.min([abs(d-k) for k in knots],axis=0)/.064)**2)
    r=radius+.013*abs(2*u-1)**9-.028*squeeze
    r+=.004*np.sin(3*a+d*5)+.004*np.cos(5*a-d*2)
    delta=np.zeros((*r.shape,3))
    delta[:,:,up]=np.sin(a)
    delta[:,:,side]=np.cos(a)*(1 if rear else -1)
    xyz=np.zeros_like(delta)+center
    xyz[:,:,axis]+=d+.01*np.cos(a*3+.2)*abs(2*u-1)**12
    xyz[:,:,up]-=.009*np.cos(5*d)*(1-squeeze)
    uv=np.stack([u,a/(2*np.pi)],2)
    for mat,offset in [('hideBacking',-.004),('rollLoxFur',0),('rollLoxTips',.018)]:
        v=xyz+delta*(r+offset*(1-.78*squeeze))[:,:,None]
        if mat=='rollLoxTips':v[:,:,axis]-=.013*(2*u-1)**9
        p.append(grid(('Rear ' if rear else 'Port ')+mat,'fabric',mat,v,uv,**opts))
    for j in [0,-1]:
        rim=xyz[:,j]+delta[:,j]*(r[:,j,None]-.003)
        c=xyz[:-1,j].mean(0)
        v=[]
        for f,offset in [(1,0),(.935,-.004),(.905,-.015),(.69,-.009),(.655,-.019),(.39,-.014),(.35,-.026),(.115,-.026),(.07,-.042)]:
            ring=c+(rim-c)*f
            ring[:,axis]+=(1 if j else -1)*(offset+.003*np.sin(3*a[:,j]+8*f))
            v.append(ring)
        v=np.array(v)
        uv=.5+(v-c)[:,:,[side,up]]/(radius*2.22)
        q=grid('Hide section','fabric','rolledEnds',v,uv,j==-1,False,**opts)
        base=v.size//3-len(rim)
        for k in range(1,len(rim)-2):
            tri=[base,base+k,base+k+1]
            q['indices']+=tri[::-1] if j else tri
        # Keep the same recessed profile, but roll the shading over its lips
        # instead of drawing a hard black ring around each change in slope.
        outward=np.eye(3)[axis]*(1 if j else -1)
        verts=v.reshape(-1,3)
        t=np.reshape(q['indices'],(-1,3))
        a0,b0,c0=verts[t].transpose(1,0,2)
        n=np.zeros_like(verts)
        for col in t.T:np.add.at(n,col,np.cross(b0-a0,c0-a0))
        for seam in range(0,len(n),len(rim)):
            n[seam]=n[seam+len(rim)-1]=n[seam]+n[seam+len(rim)-1]
        q['normals']=unit(.53*unit(n)+.47*outward).ravel().tolist()
        p.append(q)

def pantry(p,cord):
    x,z=1.28,-.68
    a=np.linspace(0,np.pi,15)
    p.append(cord('Pot bail',np.stack([x+0*a,4.036+.184*np.sin(a),z+.162*np.cos(a)],1),.012,'pot',material='iron'))
    t=np.linspace(0,4*np.pi,31)
    p.append(cord('Beam wrap',np.stack([x+.078*np.sin(t),4.56-.078*np.cos(t),z-.024+.048*t/(4*np.pi)],1),.014))
    p.append(cord('Pot hanger',[[x-.013,4.486,z],[x-.013,4.215,z],[x,4.196,z],[x+.013,4.215,z],[x+.013,4.486,z]],.011,'pot'))
    # Render-only bowl in native iron. A shallow bowl fits below the pole without a cooking station frame.
    profile=np.array([[.001,-.18],[.10,-.16],[.177,-.096],[.19,-.027],[.2,-.012],[.198,0],[.173,0],[.169,-.07],[.09,-.14],[.001,-.15]])
    a,r=np.meshgrid(np.linspace(0,2*np.pi,17),profile[:,0])
    v=np.stack([x+.85*r*np.cos(a),4.055+.84*profile[:,1,None]+a*0,z+.85*r*np.sin(a)],2)
    p.append(grid('Camp pot','interior','iron',v,None,True,False,assembly='pot'))
    for i in range(3):
        p.append(board('Bound provisions '+str(i),'interior',[-.86,3.50+i*.047,2.23],[.35,.045,.256],mat='cloth',stage=2))
    for x in [-.965,-.755]:
        p.append(cord('Parcel tie',[[x,y,z] for y,z in [(3.48,2.105),(3.614,2.097),(3.623,2.119),(3.623,2.34),(3.614,2.363),(3.48,2.354)]],.008,stage=2))

def refit(scene):
    p=scene['parts']
    planes=tub_planes(p)
    p[:]=[q for q in p if q['group'] not in ('floor','filler','bedWood','bedFur','workbench') and not q['name'].startswith('Fitted side mounting rail')
          and not q['name'].startswith(('Travel bed','Workbench rear','Rear tread','Rear floor underside','Notched rectangular','Left exterior rolled','Rear roll rolled','Rear roll lox','Loose rear weather','Rear roll opaque'))]
    for q in p:
        if q['name'].startswith('Book '):q['stage']=1 if q['name'].startswith(('Book pages 0','Book leather board 0','Book bound spine 0')) else 2
        if q['name'].startswith('Chart'):q['stage']=2
        if q['name'] in ('Workbench hammer','Workbench knife'):
            v=points(q);v[:,1]+=3.31-v[:,1].min()
            q['positions']=v.ravel().tolist()
        if q['name'].startswith('Rolled fabric lashing barrel wrap'):
            v=points(q);v[:,:2]=[-1.83,2.64]+.96*(v[:,:2]-[-1.83,2.64])
            q['positions']=v.ravel().tolist()
    fit_floor(scene,planes)
    bunk(p,planes)
    bench(p,planes)
    roll(p,True)
    roll(p,False)
    pantry(p,cord)
    from palette import finish_surfaces
    finish_surfaces(p)


