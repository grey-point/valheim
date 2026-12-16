"""Load lashings and shared tube geometry. Designer axes: metres, Y up, rear +Z."""
import struct
import numpy as np
X,Y,Z=np.eye(3)
LANES = -1.73 + np.array([3,17,32,45])*4.59/48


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
    from scipy.spatial.transform import Rotation
    from scipy.spatial import ConvexHull
    for item in data['items']:
        kind = item['kind']
        if kind[0] in 'CP':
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


def model_sets(data):
    shapes=list(cargo_shapes(data))
    for stage in range(3,6):
        vertices,faces=[],[]
        for path in load_ropes(shapes,stage):
            v,_,uv,t=tube(path,.022)
            faces.append(t+sum(map(len,vertices)))
            vertices.append(np.c_[v,uv])
        yield np.vstack(vertices).astype('<f4'),np.vstack(faces).astype('<i4')


def write_details(out, data):
    with out.open('wb') as f:
        f.write(b'LOX2')
        for v,t in model_sets(data):
            v[:,0] *= -1
            f.write(struct.pack('<ii',len(v),t.size))
            f.write(v.tobytes())
            f.write(t[:,[0,2,1]].tobytes())


