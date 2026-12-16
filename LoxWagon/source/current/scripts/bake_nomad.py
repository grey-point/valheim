"""Bake the shared offline authoring geometry into a deterministic DLL resource.
The DLL resource contains only generated additions, with no chassis or mannequin.
Native game meshes and textures are resolved from the running game.
"""
from pathlib import Path
from collections import defaultdict
import io,json,struct,math
import numpy as np
from scipy.spatial import ConvexHull
from timber_uv import map_board
from weather_mesh import CanopyExposure
from carving import write_details
from nomad_finish import finish

root=Path(__file__).resolve().parents[1]
out_dir=root/'build'
out_dir.mkdir(exist_ok=True)
write_details(out_dir/'carving.bin', json.loads((root/'validation/data/layout.json').read_text()))
scene=json.loads((root/'assets/nomad-scene.json').read_text())
from palette import pixels
from packing import bake
(out_dir/'palette.bin').write_bytes(b''.join(q.tobytes() for q in pixels()))
bake(out_dir/'packing.bin',scene,json.loads((root/'validation/data/layout.json').read_text()))
params=scene['params'];layout=scene['runtime'];batches={};exposure=CanopyExposure(scene)
def collider(name,center,size,angles=(0,0,0)):
    return dict(name=name,center=list(center),size=list(size),angles=list(angles))
colliders=[collider('FlatCabinFloor',layout['floor']['center'],layout['floor']['size'])]
# Convex contacts are generated from the already clipped sideboards/caps.
# Full rotated boxes would protrude below the stock bed again.
layout['hulls']=[]
for part in scene['parts']:
    if not part.get('coverContact') and (not part.get('hullFitted') or (part.get('furnitureFitted') and not part.get('platformContact'))):continue
    v=np.unique(np.array(part['positions']).reshape(-1,3),axis=0)
    hull=ConvexHull(v);tri=hull.simplices.copy()
    for i,face in enumerate(tri):
        if np.dot(np.cross(v[face[1]]-v[face[0]],v[face[2]]-v[face[0]]),hull.equations[i,:3])<0:tri[i]=face[[0,2,1]]
    assert len(tri)<=255,part['name']
    layout['hulls'].append(dict(name=part['name']+'Contact',vertices=v.tolist(),triangles=tri.flatten().tolist()))
assert len(layout['hulls'])<=64
for i,y in enumerate(scene['measurements']['stepTop']):
    colliders.append(collider('RearOpenTread'+str(i+1),[0,y-params['stepThickness']/2,3.42+.30+i*.60+params['stepOffset']],[params['stepWidth'],params['stepThickness'],.56]))
for h,profile in enumerate(scene['authoring']['profiles']):
    for i,(a,b) in enumerate(zip(profile,profile[1:])):
        a=np.array(a);b=np.array(b);d=b-a
        colliders.append(collider(f'HoopContact{h}_{i}',(a+b)/2,[np.linalg.norm(d)+.03,.18,.18],[0,0,math.degrees(math.atan2(d[1],d[0]))]))
for part in scene['parts']:
    if part['name'].startswith('Front passenger divider ') or part['name'].startswith('Workbench top plank '):
        v=np.array(part['positions']).reshape(-1,3);lo=v.min(0);hi=v.max(0)
        colliders.append(collider(part['name']+'Contact',(lo+hi)/2,hi-lo))
layout['colliders']=colliders
# Author the render pass only after contacts and shelter have been measured.
finish(scene)
# WebGL/glTF is right handed. Unity's rear camera reverses screen X at the
# same +Z viewpoint. Convert only the authored additions, including metadata,
# normals and triangle winding. Never negative-scale or mirror the base wagon.
def reflect(record):
    for field in ('center','anchor','roof','connection','usePoint'):
        if field in record:record[field][0]*=-1
    if 'angles' in record:
        record['angles'][1]*=-1;record['angles'][2]*=-1
for record in [layout['bed'],layout['workbench'],layout['floor'],layout['chest']]+layout['donors']+layout['lights']+colliders:reflect(record)
for field in ('boarding','bannerAnchor','bannerTop','rollAnchor','rollCenter','rollPivot','rollBeamAttachment'):layout[field][0]*=-1
for point in layout['rollSupports']:point[0]*=-1
for herb in layout['herbs']:herb['anchor'][0]*=-1
for hull in layout['hulls']:
    for point in hull['vertices']:point[0]*=-1
    hull['triangles']=np.array(hull['triangles']).reshape(-1,3)[:,[0,2,1]].flatten().tolist()
layout['coordinateSystem']='Unity: X reflected from right-handed designer; +Z rear'


double_sided={'hideBacking','loxFur','loxTips','frontLoxFur','frontLoxTips','rollLoxFur','rollLoxTips','bedFur','bedBacking'}
sling_index=0
for part in scene['parts']:
    if part['group'] in ['base','avatar','placeholder']:continue
    v=np.asarray(part['positions'],dtype=np.float64).reshape(-1,3)
    tri=np.asarray(part['indices'],dtype=np.int32).reshape(-1,3)
    cross=np.cross(v[tri[:,1]]-v[tri[:,0]],v[tri[:,2]]-v[tri[:,0]])
    area=np.linalg.norm(cross,axis=1);tri=tri[area>1e-9];cross=cross[area>1e-9];area=area[area>1e-9]
    normals=cross/area[:,None]
    vv=v[tri].reshape(-1,3)
    # Smooth authored fur normals; faceted wood retains its hewn edge shading.
    if 'normals' in part:nn=np.asarray(part['normals']).reshape(-1,3)[tri].reshape(-1,3)
    else:nn=np.repeat(normals,3,axis=0)
    if 'uv' in part:uv=np.asarray(part['uv']).reshape(-1,2)[tri].reshape(-1,2)
    else:
        # Metre-based grain coordinates for small rectangular fallback parts.
        axes=np.argmax(np.abs(normals),axis=1)
        uv=np.empty((len(vv),2));faces=v[tri]
        for i,axis in enumerate(axes):
            ij=([2,1] if axis==0 else [0,2] if axis==1 else [0,1])
            uv[i*3:i*3+3]=faces[i][:,ij]/2
    if part['name'] in {'Loose rear weather hide roll','Rear roll opaque lox underlay'}:
        # Cylindrical side normals stay smooth; end caps have flat outward
        # normals and a full disc of UVs rather than sampling an atlas edge.
        caps=np.abs(normals[:,0])>.99
        nn=nn.reshape(-1,3,3);nn[caps]=normals[caps,None,:];nn=nn.reshape(-1,3)
        uv=uv.reshape(-1,3,2);uv[caps]=.5+(v[tri[caps]][:,:,1:3]-np.array(scene['runtime']['rollCenter'][1:3]))/params['rearRollDiameter'];uv=uv.reshape(-1,2)
    verts=np.concatenate([vv,nn,uv],axis=1).astype('<f4')
    if part['material'] in double_sided:
        back=verts.reshape(-1,3,8)[:,[2,1,0],:].copy()
        # Match the working Cargo fur path: both windings retain outward
        # normals. An inward-normal copy can shade the exterior dark when
        # the native rug material renders both triangle orientations.
        if part['material'] not in {'loxFur','loxTips','frontLoxFur','frontLoxTips','rollLoxFur','rollLoxTips','bedFur'}:back[:,:,3:6]*=-1
        verts=np.concatenate([verts,back.reshape(-1,8)])
    assert np.isfinite(verts).all(),part['name']
    # Reflect and reverse each triangle without changing UV handedness.
    verts[:,0]*=-1;verts[:,3]*=-1
    verts=verts.reshape(-1,3,8)[:,[0,2,1],:].reshape(-1,8)
    assembly=part.get('assembly','')
    if part.get('suspension'):
        assembly='sling'+str(sling_index);sling_index+=1
    if part['material'] in {'workbenchWood','book0','book1','book2','book3'}:
        # Each cover/plank gets a coherent atlas rectangle; never repeat the full
        # native structure atlas across a furniture surface.
        axes=np.argmax(np.abs(normals),axis=1)
        face_uv=np.empty((len(vv),2));lo=v.min(0);span=np.maximum(v.max(0)-lo,.0001)
        for i,axis in enumerate(axes):
            ij=([2,1] if axis==0 else [0,2] if axis==1 else [0,1])
            face_uv[i*3:i*3+3]=(v[tri[i]][:,ij]-lo[ij])/span[ij]
        verts[:,6:8]=face_uv.reshape(-1,3,2)[:,[0,2,1],:].reshape(-1,2)
    material=part['material']
    if material=='workbenchWood':
        _,face_uv=map_board(part['name'],v,tri,normals)
        verts[:,6:8]=face_uv[:,::-1].reshape(-1,3,2)[:,[0,2,1],:].reshape(-1,2)
    if material=='floorWood':
        material,face_uv=map_board(part['name'],v,tri,normals)
        verts[:,6:8]=face_uv.reshape(-1,3,2)[:,[0,2,1],:].reshape(-1,2)
    centres=verts.reshape(-1,3,8)[:,:,:3].mean(1);centres[:,0]*=-1
    sheltered=exposure.sheltered(centres) if assembly!='cover' else np.zeros(len(centres),bool)
    for inside in (False,True):
        selected=verts.reshape(-1,3,8)[sheltered==inside].reshape(-1,8)
        if len(selected):batches.setdefault((material,part['stage'],part['donor'],assembly,inside),[]).append(selected)

def string(f,text):
    data=text.encode();n=len(data)
    while n>=128:f.write(bytes([(n&127)|128]));n>>=7
    f.write(bytes([n]));f.write(data)
def vector(f,values):
    assert len(values)==3 and np.isfinite(values).all()
    f.write(struct.pack('<3f',*values))

# Format 4: explicit layout fields, independent of Unity's JSON serializer.
# Keep this order paired with the production NomadResource.ReadLayout reader.
metadata=io.BytesIO()
for key,fields in [('bed',('center','size','anchor','angles')),
                   ('workbench',('center','size','roof','connection','usePoint'))]:
    for field in fields:vector(metadata,layout[key][field])
metadata.write(struct.pack('<i',len(layout['stages'])))
for stage in layout['stages']:
    for field in ('id','label','support'):string(metadata,stage.get(field,''))
    metadata.write(struct.pack('<i',stage['slots']))
metadata.write(struct.pack('<i',len(layout['donors'])))
for donor in layout['donors']:
    string(metadata,donor['id']);string(metadata,donor['kind']);donor.setdefault('assembly','');string(metadata,donor['assembly'])
    metadata.write(struct.pack('<i',donor['stage']))
    for field in ('center','size','angles'):vector(metadata,donor[field])
metadata.write(struct.pack('<i',len(layout['lights'])))
for light in layout['lights']:
    string(metadata,light['id']);metadata.write(struct.pack('<?',light['swing']))
    for field in ('center','anchor','size','angles'):
        vector(metadata,light.get(field,light['center']))
metadata.write(struct.pack('<i',len(layout['coverRopeZ'])))
for value in layout['coverRopeZ']:metadata.write(struct.pack('<f',value))
vector(metadata,layout['boarding'])
for field in ('bannerAnchor','bannerTop','bannerSize','rollAnchor','rollCenter','rollSize','rollPivot','rollBeamAttachment'):vector(metadata,layout[field])
for point in layout['rollSupports']:vector(metadata,point)
metadata.write(struct.pack('<i',len(layout['herbs'])))
for herb in layout['herbs']:
    vector(metadata,herb['anchor']);metadata.write(struct.pack('<i',herb['stage']))
for field in ('center','size','angles'):vector(metadata,layout['chest'][field])
metadata.write(struct.pack('<i',len(layout['colliders'])))
for collider in layout['colliders']:
    string(metadata,collider['name'])
    for field in ('center','size','angles'):vector(metadata,collider[field])
metadata.write(struct.pack('<i',len(layout['hulls'])))
for hull in layout['hulls']:
    string(metadata,hull['name']);metadata.write(struct.pack('<i',len(hull['vertices'])))
    for point in hull['vertices']:vector(metadata,point)
    metadata.write(struct.pack('<i',len(hull['triangles'])))
    for index in hull['triangles']:metadata.write(struct.pack('<i',index))
layout_bytes=metadata.getvalue()
out=out_dir/'nomad-geometry.bin'
with out.open('wb') as f:
    f.write(struct.pack('<iii',0x4E4F4D41,4,len(layout_bytes)));f.write(layout_bytes)
    f.write(struct.pack('<i',len(batches)))
    for (material,stage,donor,assembly,inside),chunks in batches.items():
        # Index entire (position, normal, UV) tuples. Preserve hard bevels,
        # mirrored normals, rope pin weights and atlas seams.
        verts,indices=np.unique(np.concatenate(chunks),axis=0,return_inverse=True)
        indices=indices.ravel().astype('<i4')
        string(f,f'Nomad{"Sheltered" if inside else "Exposed"}_{material}_{stage}_{donor}_{assembly}');string(f,material);string(f,assembly)
        f.write(struct.pack('<iiii',stage,donor,len(verts),len(indices)));f.write(verts.tobytes());f.write(indices.tobytes())
(out_dir/'runtime-layout.json').write_text(json.dumps(layout,indent=2))
print(f'Baked {len(batches)} material/stage batches, {len(colliders)} fitted contacts, {out.stat().st_size:,} bytes.')

