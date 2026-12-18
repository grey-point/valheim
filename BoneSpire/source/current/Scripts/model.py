from crown import *
from scipy.spatial import cKDTree
def tube(p,r,s=8,loop=False):
 p=np.array(p);u=unit(np.roll(p,-1,0)-np.roll(p,1,0)) if loop else unit(np.gradient(p,axis=0))
 x=unit(np.cross(u[0],np.eye(3)[np.argmin(abs(u[0]))]));xs=[]
 for d in u:
  x=unit(x-x.dot(d)*d);xs.append(x)
 a=T*np.arange(s)/s
 q=p[:,None]+r*(np.array(xs)[:,None]*np.cos(a)[None,:,None]+np.cross(u,xs)[:,None]*np.sin(a)[None,:,None])
 if loop:q=np.concatenate([q,q[:1]])
 b=np.roll(q,-1,axis=1)
 v=np.stack([q[:-1],b[:-1],b[1:],q[:-1],b[1:],q[1:]],2).reshape(-1,3,3)
 if loop:return v
 return np.vstack([v,*[np.stack([q[i],b[i],np.broadcast_to(p[i],q[i].shape)],1)[:,::direction] for i,direction in [(0,-1),(-1,1)]]])
def bone(rng,L,style,flip,sides=12):
 # Distal end, shaft, neck, proximal head. All dimensions in metres.
 a=T*np.arange(sides)/sides;c=np.cos(a);s=np.sin(a)
 width=rng.uniform(.94,1.045);bow=rng.uniform(-.016,.016)
 scale=[1.,.91,.97][style]
 hand=rng.choice([-1,1]);spin=rng.uniform(-.72,.72)
 def ring(y,w,d,x=0,lobe=0,ridge=0):
  h=y/L
  X=(w*c+x)*width*hand
  Z=d*s*(1+ridge*(abs(c)-.5))+.0025*np.cos(3*a+style)
  Y=y+lobe*(.65-abs(c))+.003*c
  return np.stack([X*np.cos(spin)-Z*np.sin(spin)+bow*np.sin(h*3.14),Y,Z*np.cos(spin)+X*np.sin(spin)+.004*np.sin(h*6.28)],1)
 neck=[.038,.012,-.006][style]
 rr=[ring(.021,.048,.031,0,.047,1.05),ring(.047,.061,.045,0,.027,.84),ring(.081,.05,.039,.002,.009,.42),ring(.134,.038,.032,.003),ring(L*.39,.0305*scale,.029,.003),ring(L*.61,.031*scale,.029,-.002),ring(L-.154,.036,.033,-.003),ring(L-.104,.045,.038,-.008),ring(L-.075,.055,.044,-.005,-.016),ring(L-.056,.041,.036,.004,-.022),ring(L-.039,.039,.038,neck*.84),ring(L-.014,.029,.027,neck),ring(L-.006,.016,.015,neck)]
 if style==2:rr[-3:]=[ring(L-.038,.056,.042,.002,-.009),ring(L-.014,.049,.036,.002,-.017,.5)]
 if style==1:
  rr[0]=ring(.012,.035,.031,-.008,.013)
  rr[-4:]=[ring(L-.057,.046,.04,-.002,-.015),ring(L-.031,.043,.04,.007,-.009),ring(L-.009,.031,.027,.011)]
 if style==0:
  rr[-5:]=[ring(L-.095,.052,.039,-.006,-.014),ring(L-.078,.043,.036,.003,-.014),ring(L-.065,.035,.033,.020),ring(L-.049,.041,.042,.029),ring(L-.026,.040,.041,.031),ring(L-.009,.028,.030,.034),ring(L-.002,.012,.015,.033)]
 if style==2:
  rr[-4:]=[ring(L-.082,.044,.037,.003),ring(L-.056,.053,.043,.004),ring(L-.035,.058,.043,.003,-.007),ring(L-.011,.049,.036,.001,-.015,.5)]
 shell=np.vstack([strip(i,j) for i,j in zip(rr,rr[1:])]+[np.stack([r,np.roll(r,-1,0),np.broadcast_to(r.mean(0),r.shape)],1)[:,::d] for r,d in [(rr[0],-1),(rr[-1],1)]])[:,::-1]
 shell[:,:,1]-=shell[:,:,1].min();shell[:,:,1]*=L/shell[:,:,1].max()
 if flip:shell[:,:,1]=L-shell[:,:,1]
 if flip != (hand<0):shell=shell[:,::-1]
 return shell
def lesser(seed=51):
 rng=np.random.default_rng(seed);rows=[];pieces=[]
 # Stagger next seam independently in each column, including the inner packing.
 for layer in range(2):
  for k in range(9):
   a=(k+.5*layer)*T/9
   y=rng.uniform(.035,.125);end=rng.uniform(11.68,12.0)
   n=int(rng.integers(15,18))
   ls=rng.uniform(.55,.96,n);ls[0]=rng.uniform(.45,1.02);ls*=((end-y)-.012*(n-1))/ls.sum()
   for i,L in enumerate(ls):
    style=rng.choice([0,1,2],p=[.46,.31,.23])
    p=bone(rng,L,style,rng.random()<.46)
    h=p[:,:,1]/L
    p[:,:,0]+=rng.uniform(-.014,.014)*(h-.5)+.022*np.sin((h*L+y)*4.1+a)
    p[:,:,1]+=y
    p[:,:,2]+=.139-np.min(p[:,:,2])
    if layer:
     # Seat the outer layer against the two adjacent inner columns.
     adjacent=[b for ang,b in pieces if abs(math.sin((ang-a)/2))<.22 and b[:,:,1].max()>y-.04 and b[:,:,1].min()<y+L+.04]
     q=np.vstack(adjacent).reshape(-1,3)@frame(-a)
     vv=np.unique(p.reshape(-1,3),axis=0);q=np.unique(q,axis=0)
     d,idx=cKDTree(q[:,:2]).query(vv[:,:2])
     dr=q[idx,2]-vv[:,2]-.6*d
     p[:,:,2]+=max(.055,dr.max()-.004)
    if not layer:
     p[:,:,2]-=np.linalg.norm(p[:,:,::2],axis=2).min()-.137
    p=p@frame(a)
    if not layer:pieces.append((a,p))
    t=min(20,max(1,int((y+.44*L)/.60)+1))
    rows.append((t,int(rng.choice([4,5,6],p=[.54,.26,.2])),2,p))
    y+=L+.012
 # Section points through the shaft, used to lay the binding around the outer envelope
 pts=np.vstack([p for _,_,_,p in rows]);low=pts[:,:,1].min(1);high=pts[:,:,1].max(1)
 for i in range(20):
  level=i*.60+rng.uniform(.235,.38)-(.15 if i==19 else .05);phi=rng.uniform(0,T);slope=rng.uniform(.042,.105)
  def section(h):
   cut=pts[(low<h)&(high>=h)]
   b=np.roll(cut,-1,1);a=(cut[:,:,1]<h)!=(b[:,:,1]<h);v=cut[a];w=b[a]
   return (v+(w-v)*((h-v[:,1])/(w[:,1]-v[:,1]))[:,None])[:,::2]
  def track(start,finish,pitch,offset=0):
   angles=np.linspace(start,finish,round(32*abs(finish-start)/T)+1)
   out=[]
   for a in angles:
    d=np.array([math.sin(a),math.cos(a)])
    h=level+slope*math.sin(a-phi)+.012*math.sin(2*a+phi)+pitch*(a-phi)/T
    q=section(h);v=q@d;u=q@np.array([d[1],-d[0]])
    rad=max(v-.45*np.abs(u))+.023+offset
    out.append([rad*d[0],h,rad*d[1]])
   from scipy.ndimage import gaussian_filter1d
   p=np.array(out);p[:,::2]=gaussian_filter1d(p[:,::2],.67,axis=0,mode='nearest')*1.01
   return p
  pitch=.055 if i%4!=2 else -.065
  p=track(phi-.18,phi+T*(1 if i%4 in (1,2) else 2)+.18,pitch)
  v=[tube(p,.0245,8)]
  if i%4==2:
   b=track(phi,phi+T,-pitch*2.6,.014);b[:,1]-=.12
   v.append(tube(b,.023,8))
  center=(p[0]+p[-1])/2
  normal=frame(phi)[2];tan=frame(phi)[0];tie=.087 if i%4 in (0,3) else .061
  for shift in [-.02,.019]:
   a=T*np.arange(16)/16
   v.append(tube(center+tan*shift+normal*(.041*np.cos(a)[:,None]+.012)+np.array([0,1,0])*tie*np.sin(a)[:,None],.018,7,True))
  v.append(tube([center+normal*.041,center+normal*.056+tan*.04+[0,-.067,0],center+tan*.066+normal*.045+[0,-.14,0]],.017))
  rows.append((i+1,3,1,np.vstack(v)))
 return rows
def infill(occupied,extra):
 # Find unoccupied sites in the existing skull courses. Reuse original skulls.
 layout=list(heads());rows=defaultdict(list)
 for t,c,R,m,style in layout:
  if t<=5:rows[round((c[1]-.1826)/.332)].append((math.atan2(c[0],c[2]),c))
 out=[];rng=np.random.default_rng(211)
 for i in range(15):
  angles=sorted(rows[i],key=lambda v:v[0])
  for j,(a,c) in enumerate(angles):
   b,q=angles[(j+1)%len(angles)]
   gap=(b-a)%T;r=radius(c[1])+.37; n=round(gap*r/.343)
   for k in range(1,n):
    f=k/n;ang=a+f*gap
    h=(i+.55)*.332+.045*math.sin(5*ang+i*.28)+.04*math.sin(3*ang-i*.31)
    if not i:h=max(h,.19)
    center=frame(ang)[2]*(radius(h)+.34+rng.uniform(-.04,.04))+[0,h,0]
    turn=rng.uniform(-.24,.24)
    rot=frame(ang+turn)*rng.uniform(.13,.146)
    rot=np.array([[math.cos(turn),math.sin(turn),0],[-math.sin(turn),math.cos(turn),0],[0,0,1]])@rot
    v=skull(0,int(rng.integers(3)))
    if recess(np.vstack(list(v.values()))@rot+center).any():continue
    occupied.append(center);extra.append(center)
    for key,p in v.items():out.append((1+i//3,dict(bone=int(rng.choice([4,5,6])),shade=6,dark=7)[key],3,p@rot+center))
 print(len(out)//3,'added skulls')
 return out

def hanger():
 # Local scene centred at the lantern socket, x runs outwards along the beam.
 out=[]
 def part(c,p):out.append((0,c,4,p))
 d=unit(np.array([1,.35/1.35,0]))
 up=np.array([-d[1],d[0],0]);z=np.array([0,0,1])
 base=np.array([0,.07755,0])
 part(0,tube([base-d*.98,base+d*.0775],.075,10))
 part(2,tube([base+d*.0776,base+d*.078],.063,10))
 a=np.linspace(0,T*2,49)
 wrap=base+np.outer(np.linspace(-.049,.012,49),d)-.091*np.outer(np.cos(a),up)+.091*np.outer(np.sin(a),z)
 part(3,tube(wrap,.020,8))
 part(3,tube([wrap[0],[-.019,-.049,-.023],[0,-.091,0],[0,-.293,0],[0,-.345,.011],[0,-.412,.048],[0,-.46,.019],[0,-.46,-.026],[0,-.409,-.052],[0,-.327,-.016]],.0235))
 part(3,tube([wrap[-1],[.026,-.039,0],[.015,-.084,0],[-.009,-.112,0]],.019))
 for h in [-.047,-.333]:
  a=np.linspace(0,T*2,49)
  part(3,tube(np.stack([.035*np.cos(a),h+.029*(a/T-1),.035*np.sin(a)],1),.016))
 # Simplified proxy for the runtime prop. No chain or metal extension.
 a=np.arange(20)*T/20
 part(9,tube(np.stack([.065*np.cos(a),-.457+.057*np.sin(a),a*0],1),.013,8,True))
 def plate(y0,r0,y1,r1,c):
  a=np.arange(4)*T/4+T/8
  def disk(h,r):return np.stack([r*np.cos(a),a*0+h,r*np.sin(a)],1)
  p,q=disk(y0,r0),disk(y1,r1)
  part(c,np.vstack([strip(p,q),p[[0,1,2,0,2,3]].reshape(2,3,3),q[[0,2,1,0,3,2]].reshape(2,3,3)]))
 plate(-.49,.064,-.58,.203,9);plate(-.58,.206,-.61,.206,11)
 plate(-.61,.166,-.894,.166,10);plate(-.894,.193,-.92,.193,11);plate(-.92,.193,-.975,.066,9)
 for x in [-.127,.127]:
  for z in [-.127,.127]:part(9,tube([[x,-.61,z],[x,-.90,z]],.022,6))
 return out
def timber():
 out=[]
 def beam(p,q,r):out.append((0,0,0,tube([p,q],r,10)))
 def at(a,h):return frame(a)[2]*(radius(h)-.1)+[0,h,0]
 for i in range(8):
  a=.13+i*T/8
  for j in range(5):
   beam(at(a,4*j),at(a,(j+1)*4-(.28*(i%3) if j==4 else 0)),.15-.055*j/4)
   h=1.8+4*j
   beam(at(a,h),at(a+T/8,h),.055)
   if i%2==0:beam(at(a,h),at(a+T/8,h+1.6),.065)
  if i%2==0:
   y=4.2+1.8*i;center=at(a,y)+frame(a)[2]*1.025+[0,.253,0]
   for t,m,k,p in hanger():
    # Replace proxy beam with exact span
    if m==0:beam(at(a,y)-frame(a)[2]*.25,at(a,y)+frame(a)[2]*1.1+[0,.35,0],.075)
    else:out.append((0,m,4,p@frame(a-T/4)+center))
 for i in range(4):
  a=T*(i+.5)/4
  def inside(j):return frame(a)[2]*(1.05-.17*j)+[0,4*j if j<5 else 19.45-.12*i,0]
  for j in range(5):beam(inside(j),inside(j+1),.085)
 return out

def posts(occupied,extra):
 rng=np.random.default_rng(441)
 out=[];n=0
 for i in range(4):
  a=.13+i*T/4
  y=4.2+3.6*i
  local=np.array(occupied)@frame(-a)
  for row in range(round((y-1.23)/.332),round((y+.33)/.332)+1):
   h=(row+.55)*.332
   if abs(h-y-.17)<.215:continue
   near=local[(local[:,2]>0)&(abs(local[:,1]-h)<.151)]
   left=max([x for x in near[:,0] if x<0]+[-.55])
   right=min([x for x in near[:,0] if x>=0]+[.55])
   for j in range(1,round((right-left)/.30)):
    x=left+j*(right-left)/round((right-left)/.30)
    if abs(x)>.43:continue
    H=h+rng.uniform(-.022,.022)
    c=np.array([x,H,radius(H)+rng.uniform(.282,.325)])@frame(a)
    if np.linalg.norm(np.array(occupied)-c,axis=1).min()<.245:continue
    roll=rng.uniform(-.24,.24)
    R=np.array([[math.cos(roll),math.sin(roll),0],[-math.sin(roll),math.cos(roll),0],[0,0,1]])@frame(a+rng.uniform(-.18,.18))*rng.uniform(.131,.145)
    face=skull(0,int(rng.choice([0,0,1,2])))
    if recess(np.vstack(list(face.values()))@R+c).any():continue
    occupied.append(c);extra.append(c)
    for key,v in face.items():out.append((row//3+1,dict(bone=int(rng.choice([4,5,4,6])),shade=6,dark=7)[key],3,v@R+c))
    n+=1
 # Short broken courses behind the post opening, kept inside the hanger clearance.
 for i,x,dy in [(1,.095,-1.30),(1,-.11,-.99),(1,.085,-.01),(2,-.092,-.94),(2,.114,.016),(3,.071,.092)]:
  h=4.2+3.6*i+dy
  R=frame(.13+i*T/4)
  c=np.array([x,h,radius(h)+.254])@R
  if abs(dy-.17)<.19 or np.linalg.norm(np.array(occupied)-c,axis=1).min()<.238:continue
  v=skull(0,(i+int(dy*10))%3)
  rot=frame(.13+i*T/4+x)*.133
  if recess(np.vstack(list(v.values()))@rot+c).any():continue
  for key,p in v.items():out.append((int(h/.996)+1,dict(bone=4,shade=6,dark=7)[key],3,p@rot+c))
  n+=1;occupied.append(c);extra.append(c)
 print(n,'skulls at posts')
 return out

def patch_courses(occupied,extra):
 rng=np.random.default_rng(981)
 out=[]
 # Only mend double-wide vacancies in the upper courses and conspicuous openings over timber.
 for row in range(15,59):
  height=(row+.55)*.332
  angles=sorted(math.atan2(v[0],v[2]) for v in occupied if abs(v[1]-height)<.16)
  for a,b in zip(angles,angles[1:]+[angles[0]+T]):
   d=radius(height)+.37;span=(b-a)*d
   ang=(a+b)/2
   near_pole=abs(math.sin(4*(ang-.13)))*d/4<.22
   if span<(.63 if near_pole else .98):continue
   for u in ([ang] if span<.93 else [a+.335/d,b-.335/d]):
    h=height+.043*math.sin(5*u+height*.84)+.04*math.sin(3*u-height*.93)
    if any(abs(h-(4.37+3.6*i))<.33 and d*abs(math.sin((u-.13-i*T/4)/2))*2<.355 for i in range(4)):continue
    c=frame(u)[2]*(radius(h)+rng.uniform(.296,.361))+[0,h,0]
    if np.linalg.norm(np.array(occupied)-c,axis=1).min()<.265:continue
    v=skull(0,int(rng.integers(3)));rot=frame(u+rng.uniform(-.24,.24))*rng.uniform(.135,.15)
    if recess(np.vstack(list(v.values()))@rot+c).any():continue
    for key,p in v.items():out.append((row//3+1,dict(bone=4,shade=6,dark=7)[key],3,p@rot+c))
    occupied.append(c);extra.append(c)
 print(len(out)//3,'other touchups')
 return out

@lru_cache(None)
def source03():
 out=[];occupied=[];extra=[]
 for t,c,R,m,style in heads():
  occupied.append(c)
  out.append((t,c,[(dict(bone=m,shade=6,dark=7)[name],p@R+c) for name,p in skull(0,style).items()]))
 more=infill(occupied,extra)+posts(occupied,extra)+patch_courses(occupied,extra)
 assert len(more)==len(extra)*3
 for j,c in enumerate(extra):
  parts=more[3*j:3*j+3]
  out.append((parts[0][0],c,[(m,p) for _,m,k,p in parts]))
 assert len(out)==2030
 return out

def angle(c):return math.atan2(c[0],c[2])
def row(c):return round((c[1]-.1826)/.332)
def unit_angle(a):return (a+T/2)%T-T/2
def edge(h,i):
 j=max(0,min(4,int(h/4)))
 y0=4*j;y1=y0+4-(.28*(i%3) if j==4 else 0.)
 return radius(y0)-.1+(radius(y1)-radius(y0))*(h-y0)/(y1-y0)+.15-.055*j/4

def fit(entry,shift):
 t,c,parts=entry;h=c[1];a=angle(c);u=frame(a)[2];side=frame(a)[0]
 if shift:
  rotation=frame(shift)
  parts=[(m,p@rotation) for m,p in parts]
  c=c@rotation;a+=shift;u=frame(a)[2];side=frame(a)[0]
 i=round((a-.13)*8/T)%8
 b=.13+i*T/8;axis=frame(b)[2]
 rad=edge(h,i)
 offset=np.linalg.norm(c[::2])-radius(h)-.398-.06*math.exp(-h)-.067*math.exp(-h*1.4)
 x=abs(unit_angle(a-b))*rad
 strength=math.exp(-(x/.23)**2)
 d=rad+.131+offset*(.72-.58*strength)+.022*math.exp(-h*1.4)
 # Reduce lateral overlap only where the old circumference has narrowed.
 w=np.clip((rad+.131)/(radius(h)+.398)*1.077,.79,1)
 def local(p):
  v=p-c
  return v+(v@side)[...,None]*side*(w-1)
 parts=[(m,local(p)) for m,p in parts]
 if x<.26:
  j=min(4,int(h/4));y=4*j;end=y+4-(.28*(i%3) if j==4 else 0.)
  bottom=axis*(radius(y)-.1)+[0,y,0]
  shaft=unit(axis*(radius(end)-radius(y))+[0,end-y,0])
  n=unit(axis-shaft*(axis@shaft));across=np.cross(shaft,n)
  pts=parts[0][1].reshape(-1,3)+u*d+[0,h,0]-bottom
  r=.15-.055*j/4-.016
  lat=pts@across
  ok=(abs(lat)<r)&(pts[:,1]+y<end)
  if ok.any():
   delta=(np.sqrt(r*r-lat[ok]**2)-pts[ok]@n).max()
   d+=np.clip(delta/(n@u),-.062,.039)
 dest=u*d+[0,h,0]
 return t,dest,[(m,p+dest) for m,p in parts]
@lru_cache(None)
def fitted():
 # Redistribute only around vacancies once occupied by long bones.
 shifts=np.zeros(len(source03()))
 courses=defaultdict(list)
 for idx,(_,c,_) in enumerate(source03()):courses[row(c)].append((angle(c),idx))
 for j,v in courses.items():
  a,idx=map(np.array,zip(*sorted(v)))
  r=edge((j+.55)*.332,0)+.131
  dist=(np.roll(a,-1)-a)%T*r
  if max(dist)<.43:continue
  limit=min(.389,max(.32,np.mean(dist)+.041))
  movable=np.ones(len(a))
  for k in range(4):
   if abs((j+.55)*.332-4.30-k*3.6)<.29:
    movable[np.abs([unit_angle(x-.13-k*T/4) for x in a])*r<.4]=0
  dx=np.zeros(len(a))
  for _ in range(14):
   span=dist+np.roll(dx,-1)-dx
   error=np.maximum(0,span-limit)+np.minimum(0,span-min(.286,np.mean(dist)*.92))
   dx+=.39*(error-np.roll(error,1))*movable
  # Keep the shoulders close to the beam at the three upper sockets.
  if j in (23,34,45):
   actual=a+dx/r
   rel=np.array([unit_angle(theta-.13-((j-12)//11)*T/4) for theta in actual])*r
   for sign in [-1,1]:
    near=np.argmin(np.where(sign*rel>0,abs(rel),10))
    goal=(.141 if j==45 and sign<0 else .157 if sign<0 else .214)
    dx[near]+=sign*min(0,goal-abs(rel[near]))
  shifts[idx]=np.clip(dx,-.133,.133)/r
 return [fit(q,d) for q,d in zip(source03(),shifts)]
@lru_cache(None)
def greater():
 g=defaultdict(list)
 for t,c,parts in fitted():
  for m,p in parts:g[t,m,3].append(p)
 return [(*k,np.vstack(p)) for k,p in sorted(g.items())]
