"""Validate the baked runtime resource and retained wagon behavior, without Unity.
Pass --dotnet to also confirm the compiled DLL embeds the exact resource bytes.
"""
from pathlib import Path
import argparse, hashlib, io, json, struct, subprocess, tempfile
import numpy as np

args=argparse.ArgumentParser();args.add_argument('--dotnet');a=args.parse_args()
root=Path(__file__).resolve().parents[1]
payload=(root/'assets/nomad-geometry.bin').read_bytes();f=io.BytesIO(payload)
def integer():return struct.unpack('<i',f.read(4))[0]
def string():
    length=shift=0
    while True:
        b=f.read(1)[0];length|=(b&127)<<shift;shift+=7
        if b<128:break
        assert shift<35
    return f.read(length).decode('utf-8')
assert integer()==0x4E4F4D41 and integer()==4
metadata_bytes=integer();assert 0<metadata_bytes<1048576
assert len(f.read(metadata_bytes))==metadata_bytes
# check_nomad_resource.py executes the production reader and compares each
# metadata field. This separate check verifies the complete mesh payload.
layout=json.loads((root/'assets/runtime-layout.json').read_text())
assert [s['slots'] for s in layout['stages']]==[1,3,5,7,9,11,13,15,17,19,22,24]
assert [s['id'] for s in layout['stages'][:3]]==['rear_lower_box','rear_barrel','rear_upper_box']
assert {l['id'] for l in layout['lights']}=={'rear','interior'}
assert sum(l['swing'] for l in layout['lights'])==1
assert sum(c['name'].startswith('RearOpenTread') for c in layout['colliders'])==2
for c in layout['colliders']:
    assert min(c['size'])>0 and np.isfinite(c['center']+c['size']+c['angles']).all(),c['name']
# Independent cross-section containment of the actual Unity convex contacts.
from collections import Counter
from scipy.spatial import ConvexHull
section=np.array([[0,1.888802],[.504315,1.970892],[1.008629,2.214770],[1.383460,2.569429],[1.692595,3.018836]])
solid_hulls=[h for h in layout['hulls'] if not h['name'].startswith('CoverContact')]
cover_hulls=[h for h in layout['hulls'] if h['name'].startswith('CoverContact')]
assert len(solid_hulls)==6 and len(cover_hulls)==37 and len(layout['hulls'])<=64
for hull in layout['hulls']:
    vv=np.array(hull['vertices']);tt=np.array(hull['triangles']).reshape(-1,3)
    edges=Counter(tuple(sorted((int(face[i]),int(face[(i+1)%3])))) for face in tt for i in range(3))
    assert set(edges.values())=={2},hull['name']
    assert 4<=len(vv)<=256 and len(tt)<=255 and np.isfinite(vv).all(),hull['name']
    if hull['name'].startswith('CoverContact'):continue
    height=np.interp(np.abs(vv[:,0]),section[:,0],section[:,1])
    assert (vv[:,1]>=height+.0059).all(),hull['name']
    assert (vv[:,2]>=-1.890396).all() and (vv[:,2]<=3.288681).all(),hull['name']
# Independent ray/convex-volume intersections check the cabin's intended
# camera boundaries and preserve the open rear entrance.
cover_planes=[ConvexHull(np.array(h['vertices'])).equations for h in cover_hulls]
def hits_cover(origin,direction):
    for planes in cover_planes:
        enter,leave=0.,20.
        for plane in planes:
            distance=np.dot(plane[:3],origin)+plane[3];rate=np.dot(plane[:3],direction)
            if abs(rate)<1e-9:
                if distance>1e-7:break
            elif rate<0:enter=max(enter,-distance/rate)
            else:leave=min(leave,-distance/rate)
            if enter>leave:break
        else:
            if leave>=enter and leave>=0:return True
    return False
for x in (-.9,0,.9):
    for z in (-1.3,.5,2.8):assert hits_cover([x,3.8,z],[0,1,0]),'roof ray gap'
for direction in ([1,0,0],[-1,0,0],[0,0,-1]):assert hits_cover([0,3.8,.5],direction),'cover boundary gap'
assert not hits_cover([0,3.8,.5],[0,0,1]),'rear entrance blocked by cover contact'
count=integer();vertices=0;seen=set()
for _ in range(count):
    name,material,assembly=string(),string(),string();stage,donor,nv,nt=[integer() for _ in range(4)]
    assert -1<=stage<len(layout['stages']) and -1<=donor<len(layout['donors']),name
    assert 0<nv<1000000 and 0<nt<3000000 and nt%3==0,name
    verts=np.frombuffer(f.read(nv*32),dtype='<f4').reshape(nv,8)
    indices=np.frombuffer(f.read(nt*4),dtype='<i4')
    assert np.isfinite(verts).all() and indices.min()>=0 and indices.max()<nv,name
    assert np.allclose(np.linalg.norm(verts[:,3:6],axis=1),1,atol=.001),name
    if material in {'loxFur','loxTips','frontLoxFur','frontLoxTips','rollLoxFur','rollLoxTips','bedFur'}:
        faces={}
        for triangle in verts.reshape(-1,3,8):
            ordered=sorted(triangle.tolist(),key=lambda row:tuple(row[:3]+row[6:]))
            key=tuple(value for row in ordered for value in row[:3]+row[6:])
            normals=np.array([row[3:6] for row in ordered])
            if key in faces:
                prior=faces.pop(key)
                assert np.allclose(normals,prior,atol=1e-6),'fur back face has opposing normals: '+name
            else:faces[key]=normals
        assert not faces,'unpaired fur triangles: '+name
    seen.add(material);vertices+=nv
assert f.tell()==len(payload)
assert {'woodLog','woodPlank','fineWood','workbenchWood','rope','hideBacking','loxFur','loxTips','rolledEnds','bedFur','book0','book1','book2','book3'}|{'floorWood'+str(i) for i in range(6)}<=seen

src=(root/'src/LoxWagon.cs').read_text();camp=(root/'src/ExpeditionCamp.cs').read_text()
lamp=(root/'src/ExpeditionLantern.cs').read_text();bench=(root/'src/NomadWorkbench.cs').read_text()
assert 'NomadStorage.Prepare(vagon,container);' in src
assert 'DestroyImmediate(rearSeat.gameObject)' in src and 'container.m_width = expedition ? 6 : 8;' in src
assert 'SetCustomSpawnPoint(' not in camp and '___m_updateCoverTimer=2' in camp
assert layout['bed']['angles']==[0,0,0]
assert 'new Vector3(-.90f,-.65f,-.12f)' in camp # Preserve the previous world-space aisle exit after the half turn.
assert 'lw_expedition_lantern_interior_on' in lamp and 'peer.GetZDO().GetOwner()!=sender' in lamp
assert 'light.range=donorLight.range;light.intensity=donorLight.intensity' in lamp
assert 'AddComponent<Rigidbody>' not in lamp and 'GetPointVelocity' in lamp
assert 'AddComponent<CraftingStation>' in bench and 'm_canRepair=donor.m_canRepair' in bench
assert 'AddComponent<ZNetView>' not in bench and 'AddComponent<Piece>' not in bench
retained=json.loads((root/'validation/data/base-0.8.3-hashes.json').read_text())
retained.pop('VisualWheels.cs') # Intentionally widened and verified against the v7 preview.
retained.pop('WagonRecovery.cs') # 0.10.8 relaxes recovery tolerances; check_collision verifies retained guards/reset geometry.
# Keep the historical bench implementation byte-for-byte apart from the added
# layer assignment and contact. This protects its mesh selection and placement.
bench_digest=retained.pop('WagonBench.cs')
bench_source=(root/'src/WagonBench.cs').read_text()
bench_source='\n'.join(line for line in bench_source.split('\n') if not line.strip().startswith(('go.layer=','var contact=go.AddComponent<BoxCollider>()')))
assert hashlib.sha256(bench_source.replace('.LogDebug(', '.LogInfo(').encode()).hexdigest()==bench_digest,'bench geometry changed'
# Allow diagnostic verbosity cleanup while protecting shared behavior and geometry.
for name,digest in retained.items():
    assert hashlib.sha256((root/'src'/name).read_text().replace('.LogDebug(', '.LogInfo(').encode()).hexdigest()==digest,name
print(f'PASS: {count} runtime batches, {vertices:,} finite vertices, fitted contacts, independent lights, sleep-only bed, native station and {len(retained)} shared modules unchanged except diagnostic log levels.')

if a.dotnet:
    dotnet=Path(a.dotnet).resolve();csc=next((dotnet.parent/'sdk').glob('*/Roslyn/bincore/csc.dll'))
    refs=next((dotnet.parent/'packs/Microsoft.NETCore.App.Ref').glob('*/ref/net*'))
    runtime=next((dotnet.parent/'shared/Microsoft.NETCore.App').iterdir()).name
    code='''using System;using System.IO;using System.Reflection;using System.Security.Cryptography;
class Check {static void Main(string[] args){using(var s=Assembly.LoadFile(args[0]).GetManifestResourceStream("LoxWagon.NomadGeometry"))
using(var h=SHA256.Create()){if(s==null)throw new Exception("Missing Nomad resource");
var actual=Convert.ToHexString(h.ComputeHash(s)).ToLowerInvariant();if(actual!=args[1])throw new Exception("Stale embedded Nomad geometry");
Console.WriteLine("PASS: compiled DLL embeds the exact current Nomad geometry resource.");}}}'''
    with tempfile.TemporaryDirectory() as temp:
        d=Path(temp);cs=d/'Check.cs';out=d/'Check.dll';cs.write_text(code)
        subprocess.run([str(dotnet),str(csc),'-nologo','-target:exe','-out:'+str(out)]+['-r:'+str(p) for p in refs.glob('*.dll')]+[str(cs)],check=True)
        out.with_suffix('.runtimeconfig.json').write_text(json.dumps({'runtimeOptions':{'tfm':'net8.0','framework':{'name':'Microsoft.NETCore.App','version':runtime}}}))
        subprocess.run([str(dotnet),str(out),str(root/'LoxWagon.dll'),hashlib.sha256(payload).hexdigest()],check=True)
