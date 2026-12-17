"""Build the single offline model viewer from the production finishing pass."""
import json,zlib,base64,re
from pathlib import Path
import numpy as np
from scipy.spatial.transform import Rotation
from carving import unit,load_ropes,cargo_shapes
from nomad_finish import finish,points,cord
from cabin import grid,board,part
root=Path(__file__).resolve().parents[1]
scene=json.loads((root/'assets/nomad-scene.json').read_text())
finish(scene)
parts=scene['parts']
data=json.loads((root/'validation/data/layout.json').read_text())
# Native item proxies are used only in the offline viewer.
parts[:]=[q for q in parts if q['group']!='avatar' and 'contact' not in q['name'].lower() and q['name'] not in ('Workbench hammer','Workbench knife','Bedside tankard') and not q['material'].endswith('Tips') and q['material']!='hideBacking' and q['material']!='canopySnow']
parts+= [board('Handle','tool',[1.064,3.34,.17],[.041,.05,.44],mat='fineWood'),board('Hammer head','tool',[1.064,3.365,.01],[.195,.11,.10],mat='iron'),board('Knife handle','tool',[.971,3.332,.65],[.055,.044,.13]),board('Blade','tool',[.971,3.323,.494],[.06,.019,.18],mat='iron')]
for q in parts[-4:]:
    c=[1.064,3.31,.17] if q['name'].startswith('Ha') else [.971,3.31,.56]
    q['positions']=(Rotation.from_euler('y',22 if c[0]>1 else -18,degrees=True).apply(points(q)-c)+c).ravel().tolist()
parts.append(board('Parchment','tool',[-.84,3.287,1.23],[.67,.01,.52],mat='paper'))
def vessel(x,y,z,r,h,group):
    a,b=np.meshgrid(np.linspace(0,2*np.pi,15),[0,0,.14,.5,.86,1,1])
    t=r*np.array([.001,.90,.95,1,.95,.90,.001])[:,None]
    return grid('Staves',group,'woodPlank',np.stack([x+t*np.cos(a),y+h*b,z+t*np.sin(a)],2),None,True,False)
bread=vessel(.87,3.10,-1.10,.112,.126,'tool')
bread['positions']=((points(bread)-[.87,0,0])*[1.42,1,1]+[.87,0,0]).ravel().tolist()
bread.update(stage=2,material='fineWood')
parts.append(bread)
parts.append(vessel(.46,2.98,-1.38,.084,.2,'tool'))
parts.append(vessel(-.59,3.29,1.33,.07,.065,'tool'))
parts[-1]['material']='book0'
from palette import pixels,names
for number,item in enumerate(data['items']):
    w,h,d=data['sizes'][item['kind']]
    c=np.array(item['position'])*[-1,1,1]
    pitch,yaw,roll=item['angles']
    rot=Rotation.from_euler('YXZ',[-yaw,pitch,-roll],degrees=True)
    if item['kind'][0]=='C':
        # Keep proxy trim inside the stock prop envelope.
        qs=[board('Crate','cargo',[0,0,0],[w-.003,h-.0006,d-.003],bevel=.002)]
        for j in [-1,1]:
            for y in [-1,1]:
                qs.append(board('Edge','cargo',[0,y*h*.423,j*(d*.5-.013)],[w*.749,h*.136,.024]))
        for side in [-1,1]:
            for t in [-1,1]:
                qs.append(board('Edge','cargo',[side*w*.43,0,t*(d*.5-.01)],[w*.105,h,.02]))
                qs.append(board('Edge','cargo',[side*(w*.5-.01),t*h*.43,0],[.02,h*.115,d]))
    else:
        qs=[vessel(0,-h/2,0,w/2,h,'cargo')]
        for y in [-.33,.33]:
            a=np.linspace(0,2*np.pi,17)
            qs.append(cord('Hoop',np.stack([w*.482*np.cos(a),a*0+h*y,w*.482*np.sin(a)],1),w*.013,material='iron'))
    if item['kind'][0]=='B':
        # Align the head, shoulder and belly samples with the contact profile.
        a,b=np.meshgrid(np.linspace(0,2*np.pi,17),[0,0,.17,.5,.83,1,1])
        t=w*np.array([.001,.45,.493,.5,.493,.45,.001])[:,None]
        qs[0]=grid('Staves','cargo','woodPlank',np.stack([t*np.cos(a),h*(b-.5),t*np.sin(a)],2),None,True,False)
    for q in qs:
        q['tone']=number
        if q['name']=='Crate':
            t=np.reshape(q['indices'],(-1,3))
            v=points(q)[t]
            axis=np.argmax(abs(np.cross(v[:,1]-v[:,0],v[:,2]-v[:,0])),axis=1)
            uv=np.zeros((*v.shape[:2],2))
            for j,pair in enumerate([[2,1],[0,2],[0,1]]):
                uv[axis==j]=v[axis==j][:,:,pair]+[.31*number%1,.179*number%1]
            q.update(positions=v.ravel().tolist(),indices=list(range(v.size//3)),uv=uv.ravel().tolist())
        if q['name']=='Staves':
            # Approximate the radial staves and end boards of the in-game barrel.
            q.update(material='cask')
            v=points(q)
            q['uv']=np.c_[v[:,0]/w+.5,v[:,2]/w+.5].ravel().tolist()
        q.update(positions=(rot.apply(points(q))+c).ravel().tolist(),cargo=True,stage=item['stage'])
        parts.append(q)
shapes=list(cargo_shapes(data))
for i in range(3,6):
    for path in load_ropes(shapes,i):
        q=cord('Tied',path,.022);q.update(cargo=True,stage=i);parts.append(q)
s=(root/'src/CargoLayout.cs').read_text().split('CoverHeights={')[1].split('}')[0]
y=np.array(re.findall(r'([\d.]+)f',s),float).reshape(49,25)
u,v=np.meshgrid(np.linspace(0,1,25),np.linspace(0,1,49))
slack=np.sin(np.minimum(np.min([abs(48*v-j) for j in [3,17,32,45]],axis=0)/7,1)*np.pi/2)
y+=slack**2*(.033+.018*np.cos(14*u+6*v)+.012*np.sin(24*v-9*u))
xyz=np.stack([1.62-u*3.24,y,4.59*v-1.73],2)
parts.append(grid('Load cover','cargo','loxFur',xyz,np.stack([u,v],2),cargo=True,stage=6))
# Keep the preview's cover and ropes the same colour when the cargo count changes.
parts[-1]['tint']='734e39'
for i,tint in zip((3,17,32,45),('b7935e','b28f5b','af8d5a','ae8c59')):
    z=xyz[i,0,2]
    q=cord('Load rope',np.vstack([[1.735,3.037,z],xyz[i]+[0,.038,0],[-1.735,3.037,z]]),.027)
    q.update(cargo=True,stage=6,tint=tint);parts.append(q)
palette=dict(woodPlank='93613c',floorWood='a37449',woodLog='705037',fineWood='b58250',workbenchWood='b58658',rope='c49e65',iron='484446',leather='663921',paper='cfb889',bedFur='a49a88',cloth='cebf9e',rolledEnds='b89970',loxFur='78513c',frontLoxFur='81563c',rollLoxFur='845c3d',book0='893e27',book1='596647',book2='526069',book3='8a5635')
out=[];spans=[]
for i,q in enumerate(parts):
    g=q['group'];m=q['material'];name=q['name']
    v=points(q);t=np.reshape(q['indices'],(-1,3))
    a,b,c=v[t].transpose(1,0,2)
    n=unit(np.cross(b-a,c-a))
    uv=np.reshape(q.get('uv',np.zeros((len(v),2))),(-1,2))
    typ=1 if m in ['floorWood','workbenchWood','woodLog','woodPlank','fineWood'] else 2 if m.endswith('Fur') else 3 if m=='rolledEnds' else 4 if m=='rope' else 0
    rgb=palette.get(m,'825332')
    if 'lantern interior' in name:rgb='ffba47';typ=5
    if 'spice-rack' in name:rgb='73733c'
    if 'native banner' in name:rgb='892e26'
    if m=='bedFur':typ=6
    if m=='rollLoxFur':typ=7
    if m.startswith('pool'):typ=8+int(m[4])
    if m=='cask':
        typ=16;rgb=['846044','805b39','926845','75523e'][q['tone']%4]
        # Use the unrotated barrel dimensions so the end boards run across the head.
        f=t.ravel()
        caps=((t.min(1)<17)|(t.max(1)>=102)).repeat(3)
        stave=np.c_[np.tile(np.linspace(0,1,17),7),np.repeat([0,0,.14,.5,.86,1,1],17)][f]
        stave[caps]=uv[f[caps]]+[2,0]
        v=v[f];uv=stave;t=np.arange(len(v)).reshape(-1,3)
    if name=='Crate':
        typ=17;rgb=['816146','976f4a','73604a','74543b','8a6345'][q['tone']%5]
    if name=='Edge':rgb=['8a684a','9d7957','856949'][q['tone']%3]
    if typ==1:
        axis=np.argmax(np.ptp(v,axis=0))
        uv=v[:,[axis,(axis+1)%3]]*.68
        uv[:,1]+=v[:,(axis+2)%3]*.8+i*.36
    rgb=np.array(list(bytes.fromhex(q.get('tint',rgb))))*(1 if 'tint' in q else .96+.07*np.sin(i*13))
    arr=np.zeros((t.size,16),np.uint8)
    arr[:,:6]=np.round(v[t].reshape(-1,3)*3600).astype('<i2').view('u1')
    arr[:,6:9]=np.repeat(np.round(n*126).astype('i1').view('u1'),3,axis=0)
    if name=='Hide section':
        arr[:,6:9]=np.round(np.reshape(q['normals'],(-1,3))[t].reshape(-1,3)*126).astype('i1').view('u1')
    arr[:,9:12]=rgb.clip(0,255)
    arr[:,12:16]=(uv[t].reshape(-1,2).clip(-15,15)*2000).astype('<i2').view('u1')
    out.append(arr.tobytes())
    vehicle=0 if g=='base' else 2 if q.get('cargo') else 1
    layer=1 if q.get('assembly')=='cover' or name in ('Load rope','Load cover') else 2 if g=='frame' or name.startswith(('Hoop ','Small longitudinal','Retractable','PLACEHOLDER native')) else 0
    if name in ("Beam wrap","Pot bail","Pot hanger","Camp pot"):layer=3
    spans.append([t.size,vehicle,q['stage'],layer,typ,int(name=='Tied')])
import gzip
html=(root/'scripts/review.html').read_text().replace('@SPANS@',json.dumps(spans)).replace('@MESH@',base64.b64encode(gzip.compress(b''.join(out),compresslevel=4)).decode())
html=html.replace('@POOL@',base64.b64encode(b''.join(q.tobytes() for q in pixels())).decode()).replace('@NAMES@',json.dumps(names))
html=html.replace('@COUNTS@',json.dumps([sum(q['stage']<=i for q in data['items']) for i in range(-1,7)]))
(root/'LoxWagon-0.12.0-Repacked.html').write_text(html)


