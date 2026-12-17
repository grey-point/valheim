"""Visual finishing in designer space. Keep the measured contact rig independent."""
import numpy as np
from carving import X,Y,Z,unit,tube


def points(part):
    return np.asarray(part['positions'],dtype=float).reshape(-1,3)


def put(part, v):
    part['positions'] = v.ravel().tolist()


def cord(name, path, radius, assembly='', stage=-1, material='rope', sides=6):
    moving = assembly in ('wheelReturn','cargoReturn')
    v,n,uv,tri = tube(path,radius,sides,moving)
    return dict(name=name,group='rope',material=material,stage=stage,donor=-1,
                assembly=assembly,positions=v.ravel().tolist(),indices=tri.ravel().tolist(),
                normals=n.ravel().tolist(),uv=uv.ravel().tolist())


def curve(a,b,c,d,count=9):
    t = np.linspace(0,1,count)[:,None]
    return (1-t)**3*a+3*t*(1-t)**2*b+3*t*t*(1-t)*c+t**3*d


def rail_turn(side,z,turns=1,width=.034):
    # The rail is an angled lip running from (1.69,3.02) to (1.78,3.00).
    a = np.linspace(0,turns*2*np.pi,16*turns+1)
    x = side*(1.711+.092*np.cos(a)+.026*np.sin(a))
    y = 2.971+.071*np.sin(a)
    return np.stack([x,y,z+np.linspace(-width/2,width/2,len(a))],1)


def spoke_bindings(parts):
    # Fit the middle pair of spokes on the native wheel, not the outer rim.
    # Each wrap moves with the spare, each hitch stays on the rail, and only
    # the two short spans interpolate. Their longitudinal UV encodes that pin.
    wheel = next(p for p in parts if p['name'].endswith('spare wheel spokes'))
    v = points(wheel)
    centre = (v.max(0)+v.min(0))/2
    for side in (-1,1):
        z = centre[2]+side*.402
        a = np.linspace(np.pi*.57,4.57*np.pi,37)
        wrap = np.stack([centre[0]+.072*np.cos(a),centre[1]+.071*np.sin(a)-.009*np.cos(a),
                         z+np.linspace(-.046,.046,len(a))],axis=1)
        hitch = rail_turn(1,z,2,.09)
        # Rotate one end under the spoke, so the two strands hold against
        # opposite sides instead of tracing two coincident lines above it.
        a = np.linspace(4.57*np.pi,5.43*np.pi,10)[1:]
        wrap = np.vstack([wrap,np.stack([centre[0]+.072*np.cos(a),
                          centre[1]+.071*np.sin(a)-.009*np.cos(a),z+.046+0*a],1)])
        parts.append(cord('Spare wheel spoke binding',wrap,.021,'sparewheel'))
        parts.append(cord('Spare wheel rail turns',hitch,.021,'wheelHitch'))
        for end,sign in [(0,1),(-1,-1)]:
            start = wrap[end]
            stop = hitch[end]
            path = curve(start,start-.083*X-sign*.025*Y,stop+.065*X+sign*.034*Y,stop)
            parts.append(cord('Spare wheel tension line',path,.020,'wheelReturn'))
        # Frapping turn around the paired lines, tied off toward the rail.
        a = np.linspace(0,2*np.pi,15)
        whip = np.stack([1.808+.014*np.cos(a),2.973+.038*np.cos(a),z+.063*np.sin(a)],1)
        parts.append(cord('Spare wheel seizing',whip,.014,'wheelHitch'))


def compress_bindings(part):
    # Limit approximation error to 2.5 mm on the small crossed timber knots.
    rings = points(part).reshape(-1,part['tubeSides'],3)[:,:-1]
    line = rings.mean(axis=1)
    radius = np.linalg.norm(rings-line[:,None,:],axis=2).mean()
    def simplify(i,j):
        if j<=i+1:
            return [i]
        a = unit(line[j]-line[i])
        delta = line[i+1:j]-line[i]
        error = np.linalg.norm(delta-np.outer(delta@a,a),axis=1)
        if error.max()<=.0025:
            return [i]
        k = i+1+np.argmax(error)
        return simplify(i,k)+simplify(k,j)
    keep = simplify(0,len(line)-1)+[len(line)-1]
    return cord(part['name'],line[keep],radius,stage=part['stage'])


def rig(parts):
    # Derive the rail hitches from the return ends, irrespective of part order.
    returns = {}
    for p in parts:
        if p.get('assembly')=='cargoReturn':
            line = points(p).reshape(-1,p['tubeSides'],3)[:,:-1].mean(axis=1)
            returns[p['name']] = rail_turn(np.sign(line[0,0]),line[-1,2])
    for p in list(parts):
        if p['group']!='rope':
            continue
        name, assembly = p['name'],p.get('assembly','')
        if assembly in ('sparewheel','wheelHitch','wheelReturn'):
            parts.remove(p)
        elif name.startswith('Hoop ') and ' diag ' in name:
            p.update(compress_bindings(p))
        elif assembly=='cargoReturn':
            line = points(p).reshape(-1,p['tubeSides'],3)[:,:-1].mean(axis=1)
            start, end = line[0],line[-1]
            side = np.sign(start[0])
            turn = returns[name]
            stop = turn[0]
            path = curve(start,start+side*.048*X+(stop-start)*.26,
                         stop+side*.038*X+(start-stop)*.29,stop)
            p.update(cord(name,path,.016,assembly,p['stage']))
        elif assembly=='cargoHitch':
            p.update(cord(name,returns[name.removesuffix(' complete rail hitch')],.016,assembly,p['stage']))
        elif name.startswith('Cover rail hitch'):
            side = int(name.split()[-1])
            z = points(p)[:,2].mean()
            p.update(cord(name,rail_turn(side,z,2,.077),.019,'cover'))
    spoke_bindings(parts)

def surface_normals(v,tri,previous):
    faces = v[tri]
    cross = np.cross(faces[:,1]-faces[:,0],faces[:,2]-faces[:,0])
    n = np.zeros_like(v)
    for i in range(3):
        np.add.at(n,tri[:,i],cross)
    n = unit(n)
    alignment = (n*previous).sum(axis=1)
    n[alignment<0] *= -1
    n[np.abs(alignment)<.01] = previous[np.abs(alignment)<.01]
    return n


def shape(p, v):
    tri = np.array(p['indices']).reshape(-1,3)
    previous = np.asarray(p['normals']).reshape(-1,3)
    p['normals'] = surface_normals(v,tri,previous).ravel().tolist()
    put(p,v)


def roof(scene):
    # Continuous deformation on the *same* fitted frame, evaluated on all
    # layers. The ridge pole carries the crown; the cheeks sag between hoops.
    parts = scene['parts']
    ropes = np.asarray(scene['runtime']['coverRopeZ'])
    def folds(v,n):
        x,y,z = v.T
        phase = np.interp(z,ropes,np.arange(len(ropes)))
        belly = np.sin(np.pi*phase)**2
        side = 1-np.clip(n[:,1],0,1)
        eave = np.clip((3.77-y)/.82,0,1)**2
        bias = np.sin(z*4.13+1.3*x)
        roll = np.sin(7.5*y+2.4*z+.6*x)*.014 + np.sin(x*8+z*1.8)*.009
        pull = -.035*np.minimum(abs(x)*1.55,1)+roll+side*(.061+.017*bias)
        offset = belly[:,None]*pull[:,None]*n
        offset[:,1] -= belly*(.038+.069*eave+.015*bias)
        offset[:,2] += .024*np.sin(5*x+3*y)*np.clip((abs(z-.63)-2.08)/.52,0,1)
        return offset
    for p in parts:
        if p['group']!='tarp':
            continue
        v = points(p)
        x,y,z = v.T
        n = np.array(p['normals']).reshape(-1,3)
        if p['name'].startswith('Front hoop'):
            # Shallow inward pull near the lash points. Keep the fitted edge
            # in place and introduce loose vertical creasing inside the skin.
            r = np.r_[0,np.repeat(np.arange(1,15)/14,80)]
            v[:,2] += np.sin(np.pi*r)*(.019*np.cos(9*x+.9*y)+.011*np.sin(6*y-x)-.017)
            shape(p,v)
            continue
        d = np.min(abs(z[:,None]-ropes),axis=1)
        offset = folds(v,n)
        # Comb the tips down behind the spare, leaving the fitted backing alone.
        if p['material']=='loxTips':
            radial = np.hypot(y-3.039,z-.46)
            pressure = np.clip((1.17-radial)/.14,0,1)*np.clip((x-1.3)/.3,0,1)
            offset -= (.026*pressure*np.clip((d-.028)/.12,0,1))[:,None]*n
        if p['material']=='canopySnow':
            # Feather snow into the hide at the eaves and rope grooves.
            crown = np.clip((n[:,1]-.39)*2.25,0,1)
            pile = (.115+.008*np.sin(x*8+z*5))*crown*np.clip((d-.027)/.135,0,1)
            offset += (pile-.105)[:,None]*n
            mask = n[:,1]>.37+.095*np.sin(4*z+2*x)+.052*np.cos(9*z)
            tri = np.asarray(p['indices']).reshape(-1,3)
            p['indices'] = tri[mask[tri].sum(1)>=2].ravel().tolist()
        put(p,v+offset)
        # Differential normal update avoids a hard edge along the clipped
        # triangles of the separate full hides and their second fur shells.
        t = unit(np.cross(n,Z))
        eps = .004
        def bend(a):
            return a+(folds(v+eps*a,n)-folds(v-eps*a,n))/(2*eps)
        p['normals'] = unit(np.cross(bend(Z),bend(t))).ravel().tolist()
    for p in list(parts):
        if not p['name'].startswith('Over-cover tension'):
            continue
        rings = points(p).reshape(-1,p['tubeSides'],3)[:,:-1].mean(axis=1)
        path = rings[1:-1].copy()
        up = unit(np.cross(Z,np.gradient(path,axis=0)))
        path += .013*up+folds(path,up)
        # Round the run out into the rail instead of a right angle.
        for i,side in [(0,-1),(-1,1)]:
            path[i] = (1.804*side,2.974,path[i,2])
            path[i+1 if not i else -2,0] = side*1.831
        p.update(cord(p['name'],path,.026,'cover',sides=7))
        # Broad leather chafe guards over the shoulders. The rope proud
        # of the strap leaves a readable light/dark break at walking scale.
        for sl in [slice(9,15),slice(26,32)]:
            a = path[sl]-.022*up[sl]
            v = np.stack([a-.062*Z,a+.062*Z],axis=1).reshape(-1,3)
            uv = np.array([[u,w] for w in np.linspace(.13,.87,6) for u in (.32,.68)])
            idx = np.array([0,1,2,1,3,2])[None,:]+2*np.arange(5)[:,None]
            parts.append(dict(name='Hoop shoulder leather',group='fabric',material='leather',
                assembly='cover',stage=-1,donor=-1,positions=v.ravel().tolist(),
                indices=idx.ravel().tolist(),normals=np.repeat(up[sl],2,axis=0).ravel().tolist(),
                uv=uv.ravel().tolist()))


def books(parts):
    # One group tight to the left bookend, a second to the right.
    # Fit bottoms to the real, warped shelf top. Lean the outside volume
    # towards its neighbour, rather than tilting a whole row as one.
    for shelf,count in enumerate([5,4]):
        p = next(p for p in parts if p['name']=='Divider bookshelf '+str(shelf))
        board = points(p)
        top = board[board[:,1]>board[:,1].mean()+.02]
        side = 1-2*shelf
        edge = -.818 if not shelf else .756
        for i in range(count):
            labels = ('Book pages','Book leather board','Book bound spine')
            names = tuple(f'{label} {shelf} {i} ' for label in labels)
            group = [p for p in parts if (p['name']+' ').startswith(names)]
            assert len(group)==4
            all_v = np.vstack([points(p) for p in group])
            width = np.ptp(all_v[:,0])
            tilt = (.18 if i==count-1 else .015*np.sin(i*2+shelf))*side
            if i==count-1:
                edge += side*.046
            x = edge+side*width/2
            edge += side*(width+.006)
            # Sample the top of the board near this spine.
            y = top[np.argsort(abs(top[:,0]-x))[:8],1].max()-.006
            pivot = np.r_[.5*(all_v[:,0].min()+all_v[:,0].max()),all_v[:,1].min(),-1.68]
            rotation = np.array([[np.cos(tilt),np.sin(tilt),0],[-np.sin(tilt),np.cos(tilt),0],[0,0,1]])
            for p in group:
                v = (points(p)-pivot)@rotation
                v += [x,y+abs(np.sin(tilt))*width*.5,-1.683+.011*np.sin(i*2.5+.3)]
                put(p,v)
            spine = next(p for p in group if 'spine' in p['name'])
            v = points(spine)
            for level in (.20,.8):
                position = np.array([0,np.ptp(all_v[:,1])*level,.118])@rotation
                position += [x,y+abs(np.sin(tilt))*width*.5,v[:,2].max()-.118]
                half = rotation[0]*(width*.49)
                parts.append(cord('Raised spine band',[position-half,position+half],.007,
                                  stage=spine['stage'],material='leather',sides=5))


def charts(parts):
    # Three differently sized charts nested in a pyramid on the upper
    # shelf, held together with two cord turns. Close the exposed ends
    # with a separate cut surface instead of repeating the side texture.
    angle = np.linspace(0,2*np.pi,11)
    for i,(x,y,z,length,radius) in enumerate([
            (-.52,4.160,-1.732,.495,.054),(-.486,4.155,-1.624,.540,.049),
            (-.540,4.237,-1.669,.425,.044)]):
        mid = np.array([x,y,z])
        delta = np.array([length,-.005,.009*(i-1)])*.5
        q = cord('Chart '+str(i),[mid-delta,mid+delta],radius,material='paper',sides=10)
        q['uv'] = np.stack(np.meshgrid([.04,.96],angle/(2*np.pi),indexing='ij'),2).ravel().tolist()
        parts.append(q)
        for j in range(2):
            ring = points(q)[j*11:j*11+10]
            uv = .5 + .49*(ring-ring.mean(0))[:,1:]/radius
            indices = [[0,k,k+1] if j else [0,k+1,k] for k in range(1,9)]
            parts.append(dict(name='Chart end',group='interior',stage=-1,donor=-1,
                              material='rolledEnds',positions=ring.ravel().tolist(),
                              indices=np.ravel(indices).tolist(),uv=uv.ravel().tolist()))
    for x in (-.648,-.409):
        path = np.stack([x+.008*np.sin(angle),4.189+.096*np.cos(angle),
                         -1.675+.117*np.sin(angle)*(1-.25*np.cos(angle))],1)
        parts.append(cord('Chart wrap',path,.009,material='leather'))


def bedding(parts):
    for p in list(parts):
        if p['group']=='bedFur':
            # Turn the far edge down the side of the mattress rather than
            # projecting into the hull. Keep the broad overlapping skins.
            v = points(p)
            x,y,z = v.T
            x[:] = np.maximum(x,-1.306+.027*np.sin(z*5))
            z[:] = np.maximum(z,-1.833)
            fall = np.clip((x+.284)/.26,0,1)
            y += (.018*np.sin(11*x-3*z)+.019*np.cos(z*7+x*4)+.014*np.cos(16*z+x*7))*(1-fall)
            y -= .088*fall
            x -= .109*fall**2
            shape(p,v)
        elif p['name']=='Travel bed linen pillow':
            v = points(p)
            x,y,z = v.T
            y -= .046*np.exp(-((x+.79)**2/.031+(z+1.6)**2/.011))*np.clip((y-3.18)/.06,0,1)
            y += .009*np.sin(17*x+4*z)
            shape(p,v)
            seam = v.reshape(17,37,3)[8]
            parts.append(cord('Linen welting',seam,.009,material='cloth',sides=5))


def finish(scene):
    parts = scene['parts']
    rig(parts)
    roof(scene)
    books(parts)
    charts(parts)
    bedding(parts)
    return scene

