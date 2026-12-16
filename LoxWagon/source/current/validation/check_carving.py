"""Check the embedded visual pass, including the load envelope and moving ties."""
from pathlib import Path
from io import BytesIO
import json
import struct
import sys
import numpy as np

root = Path(__file__).resolve().parents[1]
sys.path.insert(0,str(root/'scripts'))
from carving import cargo_shapes, load_ropes

dll = (root/'LoxWagon.dll').read_bytes()
assert (root/'assets/runtime-layout.json').read_bytes()==(root/'build/runtime-layout.json').read_bytes()


def embedded(name):
    payload = (root/'build'/name).read_bytes()
    assert payload in dll, name+' is missing or stale'
    return BytesIO(payload)


def ints(f,n):
    return struct.unpack('<'+'i'*n,f.read(4*n))


def string(f):
    count,shift = 0,0
    while True:
        c = f.read(1)[0]
        count |= (c&127)<<shift
        if c<128:
            return f.read(count).decode()
        shift += 7


def mesh(f,width):
    n,t = ints(f,2)
    assert 0<n<1000000 and 0<t<3000000 and t%3==0
    v = np.frombuffer(f.read(n*width*4),'<f4').reshape(n,width)
    ix = np.frombuffer(f.read(t*4),'<i4').reshape(-1,3)
    assert np.isfinite(v).all() and ix.min()>=0 and ix.max()<n
    return v,ix


f = embedded('packing.bin')
for _ in range(ints(f,1)[0]):
    stage,kind,n=ints(f,3)
    assert 0<=stage<7 and kind in (0,4) and 0<n<65536 and n%3==0
    a=np.frombuffer(f.read(20*n),'<f4').reshape(n,5)
    assert np.isfinite(a).all()
    u,v,w=a[:,:3].reshape(-1,3,3).transpose(1,0,2)
    assert np.all(np.linalg.norm(np.cross(v-u,w-u),axis=1)>1e-8)
assert not f.read(1)
print('PASS: fitted timber supports, no invalid faces.')

f = embedded('carving.bin')
assert f.read(4)==b'LOX2'
for index in range(3):
    v,t = mesh(f,5)
    assert len(v)<65536 and v[:,3:].min()>=0 and v[:,4].max()<=1
    a,b,c = v[t,:3].transpose(1,0,2)
    assert np.all(np.linalg.norm(np.cross(b-a,c-a),axis=1)>1e-8)
assert not f.read(1)
print('PASS: three embedded load lashings, no invalid faces.')

f = embedded('nomad-geometry.bin')
magic,version,size = ints(f,3)
assert magic==0x4e4f4d41 and version==4
f.seek(size,1)
vertices,triangles=0,0
lines=[]
for i in range(ints(f,1)[0]):
    name,material,assembly = [string(f) for _ in range(3)]
    stage,donor = ints(f,2)
    v,t = mesh(f,8)
    vertices += len(v)
    triangles += len(t)
    assert np.allclose(np.linalg.norm(v[:,3:6],axis=1),1,atol=.001),name
    if assembly=='wheelReturn':
        lines.append(v)
    if material=='loxTips' and assembly=='cover':
        x,y,z = v[:,:3].T
        r = np.hypot(y-3.039,z-.46)
        overlap = (r<1.035)&(r>.58)
        # Plane of the inner face of the tilted wheel at its widest.
        clearance = 2.064-.126-(y-3.039)*.122+x
        assert clearance[overlap].min()>.015
assert not f.read(1)
pins=np.concatenate(lines)[:,6]
assert pins.min()==0 and pins.max()==1 and np.any((pins>0)&(pins<1))
print(f'PASS: Nomad {vertices} vertices, {triangles} triangles. Unit normals, spoke pins and static fur clearance.')

data = json.loads((root/'validation/data/layout.json').read_text())
shapes = list(cargo_shapes(data))
for level in range(3,6):
    paths = list(load_ropes(shapes,level))
    assert len(paths)==4
    edges = np.vstack([e for stage,e in shapes if stage<=level])
    for path in paths:
        span = path[18:-18]
        assert np.all(np.diff(span[:,0])>0)
        for z in span[0,2]+np.linspace(-.022,.022,13):
            a,b = edges[(edges[:,0,2]<z)!=(edges[:,1,2]<z)].transpose(1,0,2)
            q = a + (b-a)*((z-a[:,2])/(b[:,2]-a[:,2]))[:,None]
            gap = np.interp(q[:,0],span[:,0],span[:,1])-q[:,1]
            assert gap.min()>=.022, (level,z,gap.min())
print('PASS: twelve rope spans clear their oriented loads across the rope width.')
