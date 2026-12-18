"""Load lashings and shared tube geometry. Designer axes: metres, Y up, rear +Z."""
import struct
import numpy as np
X,Y,Z=np.eye(3)
# Land the ties across broad faces and barrel crowns, away from end caps.
LANES = {3: (-1.04,-.12,.85,2.08), 4: (-1.16,-.18,.76,2.43),
         5: (-1.02,-.14,.64,2.34)}
TIED_ROWS = (7,17,28,42)
GRID_X = np.linspace(-1.62,1.62,25)
GRID_Z = np.linspace(-1.73,2.86,49)


def unit(a):
    return a / np.linalg.norm(a, axis=-1, keepdims=True).clip(1e-10)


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
    from cargo_contact import shape
    from scipy.spatial import ConvexHull
    for item in data['items']:
        points = shape(item,data['sizes'])
        points[:,0] *= -1
        tri = ConvexHull(points).simplices
        edges = np.vstack([tri[:,[0,1]],tri[:,[0,2]],tri[:,[1,2]]])
        yield item['stage'],points[edges]


def section(edges,z,width):
    """All extrema in a finite slice, including vertices between the cuts."""
    v = edges.reshape(-1,3)
    out = [v[abs(v[:,2]-z)<=width]]
    for plane in (z-width,z+width):
        a,b = edges[(edges[:,0,2]<plane)!=(edges[:,1,2]<plane)].transpose(1,0,2)
        out.append(a+(b-a)*((plane-a[:,2])/(b[:,2]-a[:,2]))[:,None])
    return np.unique(np.vstack(out)[:,:2],axis=0)


def tension(points,x,sag):
    # Relax unsupported spans as shallow parabolas. The upper chain in
    # transformed coordinates cannot sag through an intervening obstacle.
    hull = []
    for u,y in sorted({(u,y-sag*u*u) for u,y in points}):
        while len(hull)>=2:
            a,b = hull[-2:]
            if (b[0]-a[0])*(y-b[1]) < (b[1]-a[1])*(u-b[0])-1e-10:
                break
            hull.pop()
        hull.append((u,y))
    return np.interp(x,*np.array(hull).T)+sag*x*x


def wrap(span):
    # Continue the span around the upper rail and return beside the lead.
    ends=[]
    for side,p in zip((-1,1),[span[0],span[-1]]):
        angle=np.linspace(0,2*np.pi+.42,19)[1:]
        ends.append(np.stack([side*(1.722+.099*np.sin(angle)),2.968+.09*np.cos(angle),
                              p[2]+.060*angle/(2*np.pi)],axis=1))
    return np.vstack([ends[0][::-1],span,ends[1]])


def load_ropes(shapes,stage):
    from scipy.ndimage import gaussian_filter1d
    edges=np.vstack([e for level,e in shapes if level<=stage])
    x=np.linspace(-1.722,1.722,145)
    for z in LANES[stage]:
        points=section(edges,z,.03)
        # Round the line around corners by expanding the section by the
        # radius of the hemp, not by lifting the entire run vertically.
        a=np.linspace(0,np.pi,13)
        offset=.032*np.stack([np.cos(a),np.sin(a)],1)
        rim=(points[:,None,:]+offset).reshape(-1,2)
        anchors=[[-1.722,3.058],[1.722,3.058]]
        y=tension(np.vstack([anchors,rim]),x,.053)
        y=np.maximum(y-.005,gaussian_filter1d(y,1.45,mode='nearest'))
        y[[0,-1]]=3.058
        yield wrap(np.stack([x,y,np.full_like(x,z)],1))


def covered_ropes(heights):
    for row in TIED_ROWS:
        # Follow the same triangles as the hide, offset along its section
        # normal so the cord stays visible on a steep shoulder.
        y=heights[row,::-1]
        p=np.stack([GRID_X,y,np.full_like(y,GRID_Z[row])],1)
        n=unit(np.stack([-np.gradient(y,GRID_X),np.ones_like(y),np.zeros_like(y)],1))
        p+=.046*n
        yield wrap(np.vstack([[-1.722,3.058,GRID_Z[row]],p,[1.722,3.058,GRID_Z[row]]]))


def model_sets(data):
    shapes=list(cargo_shapes(data))
    from drape import surface
    for stage in range(3,7):
        vertices,faces=[],[]
        paths=covered_ropes(surface(data)) if stage==6 else load_ropes(shapes,stage)
        for path in paths:
            v,_,uv,t=tube(path,.027 if stage==6 else .022,8)
            faces.append(t+sum(map(len,vertices)))
            vertices.append(np.c_[v,uv])
        yield np.vstack(vertices).astype('<f4'),np.vstack(faces).astype('<i4')


def write_details(out, data):
    with out.open('wb') as f:
        f.write(b'LOX3')
        for v,t in model_sets(data):
            v[:,0] *= -1
            f.write(struct.pack('<ii',len(v),t.size))
            f.write(v.tobytes())
            f.write(t[:,[0,2,1]].tobytes())
