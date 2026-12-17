"""Low-poly, render-only wagon joinery. Designer axes: metres, Y up, rear +Z.

One small point-filtered atlas per pair of wagons. Each timber or forging
follows its own grain, with separate UVs for the end grain and bevels.
"""
import struct
import numpy as np

OAK, TAR, OXIDE, GOLD, IRON, EDGE, END, CORD = range(8)
X, Y, Z = np.eye(3)


def atlas():
    # The strips are padded in UV space; dark heartwood, rubbed corners,
    # chipped red ochre and hammered iron share a deliberately small palette.
    rng = np.random.default_rng(141)
    strips = []
    v, u = np.mgrid[:16, :128]
    for k, rgb in enumerate(((157, 99, 54), (85, 50, 35), (153, 61, 35),
                             (213, 155, 81), (60, 58, 57), (122, 116, 101),
                             (172, 113, 64), (160, 135, 95))):
        noise = rng.normal(0, 1, u.shape)
        grain = v + .7*np.sin(.084*u+k) + .5*np.cos(.14*u + .8*v)
        if k in (IRON, EDGE):
            value = 1 + .09*noise + .14*np.cos(v*.8) + .21*(v < 3)
        elif k == END:
            value = .98 + .1*noise + .18*np.sin(np.hypot(u%16-6, v-9)*2)
        elif k == CORD:
            value = .93 + .08*noise + .21*np.sin((u-v)*1.55)
        else:
            ring = np.hypot((u-38-6*k)*.36, v-7)
            lines = np.sin(grain*2.55+ring*.32+2*np.exp(-.09*ring**2))
            value = 1 + .065*noise + .11*lines + .06*np.sin(grain*.9)
            value -= .22*((lines < -.7) & (np.sin(.21*u+v) > .3)) + .44*(ring < 1.4)
            value += .13*(v < 3) - .15*(v > 12)
        col = value[..., None]*rgb
        if k == OXIDE:
            col[(noise > 1.3) & ((v < 4) | (v > 11))] = [182, 120, 68]
        strips.append(np.clip(np.round(col/7)*7, 0, 255).astype('uint8'))
    return np.concatenate(strips)


def unit(a):
    return a / np.linalg.norm(a, axis=-1, keepdims=True).clip(1e-10)


def frame(axis, up):
    u = unit(np.cross(up, axis))
    assert np.linalg.norm(u) > .9
    return u, np.cross(axis, u)


class Carving:
    """Build a single indexed, flat-shaded mesh, with no collision proxies."""
    def __init__(self):
        self.points, self.tris, self.swatches = [], [], []
        self.seed = 0

    def face(self, points, color, uv):
        start = len(self.points)
        self.points.extend(np.column_stack([points, uv]))
        self.swatches.extend([color]*len(points))
        for i in range(1, len(points)-1):
            self.tris.append([start, start+i, start+i+1])

    def profile(self, a, b, outline, color, up, trims=None, taper=1, end=None):
        a, b = np.asarray(a), np.asarray(b)
        axis = unit(b-a)
        u, v = frame(axis, up)
        xy = np.asarray(outline)
        edge = xy @ np.stack([u, v])
        front, back = a+edge, b+edge*taper
        length = np.linalg.norm(b-a)
        # Vary the starting point, without stretching short tenons over a board.
        self.seed += 1
        for i in range(len(edge)):
            j = (i+1) % len(edge)
            l = min(.94, max(.055, length*.52))
            off = .025 + (.95-l)*((self.seed*29+i*11)%41)/41
            h = min(.36, np.linalg.norm(edge[j]-edge[i])*2+.07)
            c = trims.get(i, color) if trims else color
            self.face([front[i], front[j], back[j], back[i]], c,
                      [(off,.5-h),(off,.5+h),(off+l,.5+h),(off+l,.5-h)])
        cap = (END if color in (TAR, OAK) else color) if end is None else end
        uv = .5 + (.088 if cap == END else .35)*xy/np.max(abs(xy))
        if cap == END:
            uv[:, 0] = .563 + .61*(uv[:, 0]-.5)
            uv[:, 1] = .5 + 4*(uv[:, 1]-.5)
        self.face(front[::-1], cap, uv[::-1])
        self.face(back, cap, uv)

    def beam(self, a, b, w, h, color=OAK, up=Y, bevel=.012, taper=1, wear=None, end=None):
        x, y = w/2, h/2
        k = min(bevel, x*.54, y*.54)
        outline = [(-x+k,-y),(x-k,-y),(x,-y+k),(x,y-k),(x-k,y),(-x+k,y),(-x,y-k),(-x,-y+k)]
        if wear is None:
            wear = {TAR:OAK, IRON:EDGE, OXIDE:OAK}.get(color,color)
        self.profile(a,b,outline,color,up,{3:wear,5:wear},taper,end)

    def pin(self, p, axis, radius=.038, cap=EDGE, sides=6):
        a = np.asarray(p)
        angle = (np.arange(sides)+.5)*2*np.pi/sides
        outline = radius*np.stack([np.cos(angle),np.sin(angle)],1)
        up = Z if abs(axis[1])>.95 else Y
        self.profile(a-axis*.012, a+axis*radius*.44, outline, IRON, up, taper=.76, end=cap)

    def mark(self, p, along, side, size=1, color=GOLD):
        # A split lozenge, just two broad knife cuts and a punched centre.
        p = np.asarray(p)
        for s in (-1,1):
            for h in (-1,1):
                a = p + along*(s*.135*size)
                b = p + (along*(s*.028)+Y*(h*.066))*size
                self.beam(a,b,.016*size,.027*size,color,up=side,bevel=.003,taper=.76)
        self.pin(p,side,.029*size,GOLD,4)

    def finish(self):
        m = np.asarray(self.points)
        m[:,4] = (np.array(self.swatches)+m[:,4])/8
        return m.astype('<f4'),np.array(self.tris,dtype='<i4')


def front_bench(m):
    # The seat rises 51 cm above the existing footboard. Two splayed
    # trestles carry the load; keep the foot space between them clear.
    m.beam([-1.19,2.438,-2.682],[1.19,2.438,-2.682],.115,.18,TAR,bevel=.022)
    m.beam([-1.13,2.433,-2.739],[1.13,2.433,-2.739],.024,.11,OXIDE)
    m.mark([0,2.435,-2.753],X,-Z,.72)
    for s in (-1,1):
        x = s*1.074
        m.beam([x,2.127,-2.76],[x,2.127,-2.193],.23,.094,TAR)
        m.beam([x,2.138,-2.488],[x*.965,2.551,-2.488],.405,.166,OAK,up=X,taper=1.21)
        m.beam([x*.955,2.493,-2.744],[x*.955,2.493,-2.165],.224,.106,TAR)
        m.beam([x,2.163,-2.612],[x*.67,2.425,-2.612],.11,.12,OAK,up=Z)
        m.beam([x*.964,2.317,-2.744],[x*.964,2.546,-2.744],.1,.04,IRON,up=Z,taper=1.35)
        m.pin([x*.964,2.437,-2.766],-Z,.04)
        for i in (-1,1):
            m.pin([x+s*.089,2.345,-2.48+i*.119],s*X,.034)

# The outer tub is flared, not vertical. Seat the straps on its measured
# chines, so a light gap doesn't open up at the bottom of the rail.
RIB = np.array([[1.043,2.090],[1.414,2.459],[1.780,2.999]])
LANES = -1.73 + np.array([3,17,32,45])*4.59/48


def cargo_rails(m):
    for s in (-1,1):
        # A pair of rubbed strakes, with a break for each strap.
        up = np.array([-s*.828,.561,0])
        normal = np.array([s*.828,-.561,0])
        for h, width, color in [(.917,.117,TAR),(.734,.091,OXIDE)]:
            x,y = RIB[1]*(1-h)+RIB[2]*h
            m.beam([s*x,y,-2.104],[s*x,y,3.314],width,.074,color,up=up,bevel=.013)
        for i,z in enumerate([ -1.995, *LANES, 3.191 ]):
            if 0 < i < 5:
                # Shallow oak battens inside the sheer, flush with the load.
                inner = [(0,1.889),(.504,1.971),(1.009,2.215),(1.383,2.569),(1.693,3.019)]
                for a,b in zip(inner,inner[1:]):
                    start = np.r_[s*a[0],a[1],z]
                    stop = np.r_[s*b[0],b[1],z]
                    normal_in = unit(np.cross(Z,stop-start))*s
                    m.beam(start,stop,.105,.019,TAR,up=normal_in,bevel=.005)
                m.pin(stop*.81+start*.19+normal_in*.010,normal_in,.026)
            for k,(a,b) in enumerate(zip(RIB,RIB[1:])):
                n = unit(np.array([s*(b[1]-a[1]),a[0]-b[0],0]))
                axis = unit(np.array([s*(b[0]-a[0]),b[1]-a[1],0]))
                start = np.r_[s*a[0],a[1],z] - axis*.035
                stop = np.r_[s*b[0],b[1],z] + axis*.018
                m.beam(start+n*.014,stop+n*.014,.102,.046,IRON,up=n,bevel=.009)
                t = .25 if not k else .45
                m.pin(start*(1-t)+stop*t+n*.039,n,.035)
            # Blocks keep the lashings from sliding down the weather rail.
            if 0 < i < 5:
                for d in (-1,1):
                    pos = np.array([s*1.746,2.949,z+d*.109])+normal*.037
                    m.beam(pos-Z*.035,pos+Z*.035,.165,.077,OAK,up=up)
                    m.pin(pos+normal*.04,normal,.024)
            else:
                pos = np.array([s*1.745,2.962,z])
                m.beam(pos+normal*.003,pos+normal*.056,.158,.162,IRON,up=Y)
                m.pin(pos+normal*.058,normal,.052,GOLD)
        # A short clasp on the stern, outboard of the open loading bay.
        m.beam([s*1.412,2.52,3.319],[s*1.721,2.987,3.319],.095,.041,IRON,up=Z)
        m.pin([s*1.67,2.912,3.338],Z,.028)


def nomad_joinery(m):
    # The stringers carry the steps. Return the iron shoes around each
    # nosing instead of running a metal bar the whole width of a tread.
    for i in range(2):
        y, z = 1.75-i*.56, 4.00+i*.60
        m.beam([-.91,y-.012,z],[.91,y-.012,z],.046,.093,TAR,bevel=.009)
        for s in (-1,1):
            x = s*.719
            m.beam([x,y-.081,z+.01],[x,y+.069,z+.01],.13,.049,IRON,up=Z)
            m.beam([x,y+.063,z-.176],[x,y+.063,z+.015],.128,.026,IRON)
            m.pin([x,y-.008,z+.035],Z,.036)
            m.pin([x,y+.075,z-.108],Y,.027)
            m.beam([x,y-.115,z-.43],[x,y-.115,z-.129],.26,.095,TAR)
            m.pin([x+s*.129,y-.119,z-.214],s*X,.037)
    # Sill and matching scarfs on the fitted sloping sidewall ends.
    m.beam([-1.148,2.296,3.406],[1.148,2.296,3.406],.112,.14,TAR)
    m.beam([-1.1,2.291,3.461],[1.1,2.291,3.461],.02,.082,OXIDE)
    m.mark([0,2.292,3.474],X,Z,.64)
    for s in (-1,1):
        x = 1.096*s
        m.beam([x,2.265,3.378],[s*1.634,2.97,3.307],.131,.114,TAR,up=Z)
        m.beam([x,2.265,3.435],[s*1.634,2.97,3.365],.062,.021,OXIDE,up=Z)
        for t in (.13,.81):
            m.pin([s*(1.096+.538*t),2.265+.705*t,3.446-.07*t],Z,.041,GOLD)
        m.pin([s*.731,2.29,3.471],Z,.038)
    # The ridge beam ends in a small forged ferrule beyond the lantern.
    m.beam([0,5.047,4.466],[0,5.047,4.547],.314,.249,IRON,bevel=.025,end=END)
    m.pin([0,5.047,4.549],Z,.068,GOLD,4)
    # Mortised panels and a toe rail on the aisle-facing side of the bed.
    m.beam([-.243,2.445,-1.783],[-.243,2.445,.5],.077,.102,TAR)
    m.beam([-.235,2.765,-1.775],[-.235,2.765,.51],.068,.101,OXIDE)
    for z in (-1.729,-.687,.435):
        m.beam([-.234,2.42,z],[-.234,2.811,z],.098,.08,TAR,up=X)
        for y in (2.479,2.746):
            m.pin([-.192,y,z],X,.028)
    for z in (-1.211,-.128):
        m.mark([-.229,2.611,z],Z,X,.86)
    m.beam([ -1.224,2.887,.596],[-.314,2.887,.596],.053,.122,TAR)
    m.mark([-.77,2.89,.625],X,Z,.79)
    for x in (-1.233,-.315):
        m.pin([x,2.895,.615],Z,.04,GOLD)
    # Low case secured behind the retaining cord, opposite the lower
    # books. Match the local slope of the warped shelf, including its lid.
    a = np.array([.211,3.595,-1.672])
    b = np.array([.651,3.578,-1.672])
    m.beam(a,b,.203,.155,TAR,bevel=.021)
    m.beam(a+Y*.084,b+Y*.084,.214,.05,OXIDE,bevel=.014)
    for t in (.16,.84):
        c = a*(1-t)+b*t
        m.beam(c-Z*.107+Y*.106,c+Z*.107+Y*.106,.034,.019,IRON)
        m.beam(c+Z*.106-Y*.067,c+Z*.106+Y*.111,.034,.016,IRON,up=Z)
    m.pin([.43,3.631,-1.567],Z,.028,GOLD,4)


def tube(path, radius, sides=6, moving=False):
    """Parallel transport the section. No flips at a vertical tangent."""
    p = np.array(path)
    delta = np.diff(p,axis=0)
    distance = np.r_[0,np.cumsum(np.linalg.norm(delta,axis=1))]
    direction = unit(delta)
    tangents = unit(np.vstack([direction[0],direction[:-1]+direction[1:],direction[-1]]))
    u = np.zeros_like(tangents)
    v = np.eye(3)[np.argmin(abs(tangents[0]))]
    for i,t in enumerate(tangents):
        v = unit(v-t*np.dot(t,v))
        u[i] = v
    j = np.linspace(0,1,sides+1)
    a = 2*np.pi*j
    n = u[:,None,:]*np.cos(a)[None,:,None]+np.cross(tangents,u)[:,None,:]*np.sin(a)[None,:,None]
    xyz = p[:,None,:] + radius*n
    uv = np.stack(np.meshgrid(distance/distance[-1] if moving else distance*6,j,indexing='ij'),2)
    i = np.arange(len(p)*(sides+1)).reshape(-1,sides+1)[:-1,:-1].ravel()
    tri = i[:,None]+np.array([0,1,sides+1,1,sides+2,sides+1])
    return xyz.reshape(-1,3),n.reshape(-1,3),uv.reshape(-1,2),tri.reshape(-1,3)


def cargo_shapes(data):
    from scipy.spatial.transform import Rotation
    from scipy.spatial import ConvexHull
    for item in data['items']:
        kind = item['kind']
        if kind[0] == 'C':
            p = np.array(list(np.ndindex((2,2,2))))-.5
        else:
            # Circumscribed, so a taut run clears native barrel hoops.
            t = 2*np.pi*np.arange(14)/14
            p = np.array([[np.cos(a)*.514,y,np.sin(a)*.514] for a in t for y in (-.5,.5)])
        pitch,yaw,roll = item['angles']
        rot = Rotation.from_euler('YXZ',[yaw,pitch,roll],degrees=True)
        points = rot.apply(p*data['sizes'][kind])+item['position']
        points[:,0] *= -1
        tri = ConvexHull(points).simplices
        edges = np.vstack([tri[:,[0,1]],tri[:,[0,2]],tri[:,[1,2]]])
        yield item['stage'],points[edges]


def load_ropes(shapes, stage):
    """Cut the load with a narrow slab, then trace its upper convex chain."""
    edges = np.vstack([edges for level,edges in shapes if level<=stage])
    for z in LANES:
        points = [(-1.756,3.056),(1.756,3.056)]
        for plane in (z-.046,z,z+.046):
            cross = edges[(edges[:,0,2]<plane)!=(edges[:,1,2]<plane)]
            a,b = cross[:,0],cross[:,1]
            q = a+(b-a)*((plane-a[:,2])/(b[:,2]-a[:,2]))[:,None]
            points.extend((x,y+.047) for x,y,_ in q)
        hull = []
        for x,y in sorted(set(points)):
            while len(hull)>=2:
                a,b = hull[-2:]
                if (b[0]-a[0])*(y-b[1]) < (b[1]-a[1])*(x-b[0]) - 1e-7:
                    break
                hull.pop()
            hull.append((x,y))
        if max(y for x,y in hull)<3.18:
            continue
        path = [np.array([x,y,z]) for x,y in hull]
        # Turn the line back around each rail. Ends emerge on the outer
        # face and tuck under the standing part, inside the two rope stops.
        ends = []
        for side in (-1,1):
            angle = np.linspace(.54,2.12*np.pi,18)
            ends.append(np.stack([side*(1.722+.135*np.sin(angle)),2.968+.09*np.cos(angle),
                                  z+.055*angle/(2*np.pi)],axis=1))
        yield np.vstack([ends[0][::-1],path,ends[1]])


def stage_lashings(m, paths):
    for path in paths:
        v,n,uv,t = tube(path,.022)
        uv[:,0] = np.mod(uv[:,0],1)
        i = len(m.points)
        m.points.extend(np.column_stack([v,uv]))
        m.swatches.extend([CORD]*len(v))
        m.tris.extend(t+i)


def wheel_iron(m):
    # Same 20 facets as the wheelwright's rim. The hoop is on the cheek,
    # below the tread, with a second collar where the hub tapers to its pin.
    angles = np.arange(21)*np.pi/10
    radial = np.outer(np.sin(angles),Y)+np.outer(np.cos(angles),Z)
    for i,(a,b) in enumerate(zip(radial,radial[1:])):
        # Work across the section towards the tread, then turn back into
        # the wood. Match its slope (.074 at r=.59, .126 at r=1).
        for (x,r),(xx,rr),swatch in [
                ((.098,.844),(.126,.854),EDGE),((.126,.854),(.134,.932),IRON),
                ((.134,.932),(.113,.937),EDGE),
                ((.112,.214),(.118,.242),IRON),((.118,.242),(.205,.238),IRON),
                ((.205,.238),(.211,.224),EDGE)]:
            face = [x*X+r*a,x*X+r*b,xx*X+rr*b,xx*X+rr*a]
            # The hub collar runs out along the axle; the cheek band
            # runs up the wheel face. Their outward windings are opposite.
            m.face(face if r>.5 else face[::-1],swatch,
                   [(.12,.19),(.62,.19),(.62,.81),(.12,.81)])
        if i%2==0:
            m.pin(.129*X+.448*(a+b),X,.032,EDGE,5)
    m.pin(.418*X,X,.083,IRON,8)


def drawbar_cuffs(m):
    for side in (-1,1):
        for z in (-6.36,-5.951,-4.705):
            y = np.interp(z,[-6.485,-5.847,-4.535],[1.657,1.444,1.254])
            p = np.array([1.65*side,y,z])
            d = np.array([0,-.334 if z < -5.847 else -.145,1])
            m.beam(p-d*.057,p+d*.057,.192,.31,IRON,bevel=.021,end=IRON)
            m.pin(p+side*.095*X,side*X,.039)


def model_sets(data):
    cargo,nomad = Carving(),Carving()
    for m in (cargo,nomad):
        front_bench(m)
    cargo_rails(cargo)
    nomad_joinery(nomad)
    shapes = list(cargo_shapes(data))
    models = [cargo,nomad]
    for stage in range(3,6):
        ropes = Carving()
        stage_lashings(ropes,load_ropes(shapes,stage))
        models.append(ropes)
    for builder in (wheel_iron,drawbar_cuffs):
        model = Carving()
        builder(model)
        models.append(model)
    return [m.finish() for m in models]


def write_details(out, data):
    with out.open('wb') as f:
        f.write(b'LOX1')
        f.write(atlas().tobytes())
        for v,t in model_sets(data):
            v[:,0] *= -1
            f.write(struct.pack('<ii',len(v),t.size))
            f.write(v.tobytes())
            f.write(t[:,[0,2,1]].tobytes())

