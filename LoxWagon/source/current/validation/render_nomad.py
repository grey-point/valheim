"""Render generated geometry with flat preview colors. Not a native game render.
Run scripts/bake_nomad.py first. Requires numpy and Pillow.
"""
from pathlib import Path
import json,math
import numpy as np
from PIL import Image,ImageDraw,ImageFont
root=Path(__file__).resolve().parents[1]
def unit(v):
    return v/np.linalg.norm(v)

def render(w,h,yaw,pitch,radius,target):
    target=np.array(target); eye=target+radius*np.array([math.sin(yaw)*math.cos(pitch),math.sin(pitch),math.cos(yaw)*math.cos(pitch)])
    z=unit(eye-target); x=unit(np.cross([0,1,0],z)); y=np.cross(z,x)
    rotation=np.stack([x,y,z]); f=1/math.tan(math.pi/8)
    def project(pts):
        q=(pts-eye)@rotation.T
        depth=-q[...,2]
        return np.stack([(q[...,0]/depth*f/(w/h)+1)*w/2,(1-q[...,1]/depth*f)*h/2,1/depth],-1)
    img=Image.new('RGB',(w,h),(236,236,231)); d=ImageDraw.Draw(img)
    for i in range(-10,11):
        for a,b in [([i,-.025,-10],[i,-.025,10]),([-10,-.025,i],[10,-.025,i])]:
            q=project(np.array([a,b]))
            if (q[:,2]>0).all():d.line([tuple(q[0,:2]),tuple(q[1,:2])],fill=(212,215,205),width=1)
    pixels=np.array(img); zbuf=np.zeros((h,w),dtype=np.float32)
    light1=unit(np.array([-.5,1,.65]));light2=unit(np.array([.7,.35,-.7]))
    for _,triangles,color in parts:
        projected=project(triangles)
        for pts,world in zip(projected,triangles):
            if (pts[:,2]<=0).any():continue
            xmin=max(0,int(np.floor(pts[:,0].min())));xmax=min(w-1,int(np.ceil(pts[:,0].max())))
            ymin=max(0,int(np.floor(pts[:,1].min())));ymax=min(h-1,int(np.ceil(pts[:,1].max())))
            if xmin>xmax or ymin>ymax:continue
            a,b,c=pts
            den=(b[1]-c[1])*(a[0]-c[0])+(c[0]-b[0])*(a[1]-c[1])
            if abs(den)<1e-8:continue
            yy,xx=np.mgrid[ymin:ymax+1,xmin:xmax+1];xx=xx+.5;yy=yy+.5
            u=((b[1]-c[1])*(xx-c[0])+(c[0]-b[0])*(yy-c[1]))/den
            v=((c[1]-a[1])*(xx-c[0])+(a[0]-c[0])*(yy-c[1]))/den
            t=1-u-v;depth=u*a[2]+v*b[2]+t*c[2]
            zarea=zbuf[ymin:ymax+1,xmin:xmax+1]
            visible=(u>=-1e-7)&(v>=-1e-7)&(t>=-1e-7)&(depth>zarea)
            if not visible.any():continue
            normal=np.cross(world[1]-world[0],world[2]-world[0]);m=np.linalg.norm(normal)
            if m<1e-10:continue
            normal/=m
            if normal@(eye-world.mean(0))<0:normal=-normal
            light=.32+.56*max(0,normal@light1)+.16*max(0,normal@light2)
            rgb=np.clip(color*light*255,0,255).astype(np.uint8)
            zarea[visible]=depth[visible];pixels[ymin:ymax+1,xmin:xmax+1][visible]=rgb
    return Image.fromarray(pixels)

font=ImageFont.truetype('/usr/share/fonts/truetype/dejavu/DejaVuSans.ttf',18)
def load(name):
 global parts
 m=json.loads((root/'preview'/name).read_text());parts=[]
 for p in m['parts']:
  v=np.array(p['positions']).reshape(-1,3);f=np.array(p['indices']).reshape(-1,3);parts.append((p['name'],v[f],np.array(p['reviewColor'])))
load('scene.json')
views=[('Port rear',-.72,.32,14.8,[0,2.60,-.2]),('Starboard rear',.75,.32,14.8,[0,2.60,-.2]),('Rear',0,.10,10.8,[0,2.8,.65]),('Cabin overhead',0,1.40,9.5,[0,2.5,.4])]
board=Image.new('RGB',(1600,1200),(240,241,234))
for i,(name,yaw,pitch,radius,target) in enumerate(views):
 img=render(800,600,yaw,pitch,radius,target);ImageDraw.Draw(img).text((18,18),name,font=font,fill=(30,38,25));board.paste(img,((i%2)*800,(i//2)*600))
board.save(root/'preview/review-open.png')
load('scene-tarp.json')
board=Image.new('RGB',(1600,600),(240,241,234))
for i,(name,yaw,pitch,radius,target) in enumerate([('Tarp on, port',-.72,.32,14.8,[0,2.60,-.2]),('Tarp on, rear',0,.10,10.8,[0,2.8,.65])]):
 img=render(800,600,yaw,pitch,radius,target);ImageDraw.Draw(img).text((18,18),name,font=font,fill=(30,38,25));board.paste(img,(i*800,0))
board.save(root/'preview/review-covered.png')
render(900,750,math.pi,.18,12.2,[0,2.9,-.1]).save(root/'preview/review-front.png')
load('scene-banner.json')
board=Image.new('RGB',(1500,650),(240,241,234))
for i,(name,yaw,pitch,radius,target) in enumerate([('Side-facing banner',1.10,.18,10.3,[0,3.0,1.7]),('Rear roll clearance',0,.08,7.1,[0,4.15,3.05])]):
 img=render(750,650,yaw,pitch,radius,target);ImageDraw.Draw(img).text((18,18),name,font=font,fill=(30,38,25));board.paste(img,(i*750,0))
board.save(root/'preview/review-controls.png')
print('Rendered open, covered, front-hide, banner and rear-roll geometry views. These are not native game renders.')
