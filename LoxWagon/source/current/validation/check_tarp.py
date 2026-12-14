"""Numerical check of arc-length hide mapping and preserved cover profile."""
from pathlib import Path
import numpy as np
root=Path(__file__).resolve().parents[1];h=np.load(root/'validation/data/cover.npy')
x,z=np.meshgrid(np.linspace(-1.62,1.62,25),np.linspace(-1.73,2.86,49));cv=np.stack([x,h,z],axis=2)
def arc(path,d):
 lengths=np.r_[0,np.cumsum(np.linalg.norm(np.diff(path,axis=0),axis=1))];target=d+lengths[-1]/2;i=np.clip(np.searchsorted(lengths,target),1,len(path)-1)
 return path[i-1]+(path[i]-path[i-1])*((target-lengths[i-1])/(lengths[i]-lengths[i-1]))
longitudes=[np.array([arc(row,(i-80)*.05) for row in cv]) for i in range(161)]
def surface(s,t):
 f=s/.05+80;i=int(np.clip(np.floor(f),0,159));core=np.clip(t,-1.9,1.9);extra=t-core
 p=arc(longitudes[i],core)*(1-(f-i))+arc(longitudes[i+1],core)*(f-i)+np.array([0,-abs(extra)*.25,extra*.968246])
 if -1.62<=p[0]<=1.62 and -1.73<=p[2]<=2.86:
  fx=(p[0]+1.62)/3.24*24;fz=(p[2]+1.73)/4.59*48;ix=min(int(fx),23);iz=min(int(fz),47);a=fx-ix;b=fz-iz
  roof=h[iz,ix]*(1-a-b)+h[iz,ix+1]*a+h[iz+1,ix]*b if a+b<=1 else h[iz+1,ix+1]*(a+b-1)+h[iz+1,ix]*(1-a)+h[iz,ix+1]*(1-b)
  p[1]=max(p[1],roof+.003)
 return p
stretches=[];points=[]
for s in np.linspace(-2.7,2.7,35):
 for t in np.linspace(-2.8,2.8,35):
  p=surface(s,t);a=(surface(s+.002,t)-surface(s-.002,t))/.004;b=(surface(s,t+.002)-surface(s,t-.002))/.004
  sv=np.linalg.svd(np.stack([a,b],axis=1),compute_uv=False);stretches.extend(sv);points.append(p)
points=np.array(points)
assert np.isfinite(points).all() and min(stretches)>.6 and max(stretches)<1.6
assert points[:,0].min()<-1.62 and points[:,0].max()>1.62
s=(root/'src/WagonRugSurface.cs').read_text()
assert 'MapHide' not in s and 'uniformScale=3.75f/Mathf.Max(bounds.size.x,bounds.size.z)' in s
assert 'hide<4' in s and 'LerpUnclamped' in s
rope=(root/'src/WagonLashings.cs').read_text();assert 'SetNormals' in rope and 'RailWrap' in rope and 'new Material(donor)' in rope
print('PASS: proportional hide scale, four hides, no boundary clamping; edge positions can overhang.')
print('Surface local scale range %.3f..%.3f (1.0 preserves length).'%(min(stretches),max(stretches)))
print('PASS: finite mapping across cover and overhang; textured tube ropes with explicit normals and rail wraps.')
print('LIMIT: actual pelt outline, material lighting, overlap and rope/wood fit need in-game inspection.')

assert 'if(cached==null)cached=MaterialShells(cover,rugs);' in s
fallback=s.split('private static Surface[] MaterialShells')[1]
assert 'part.Mesh' not in fallback and 'source.vertices' not in fallback
assert 'new Vector2(u,v)' in fallback and 'new Material(donor)' in fallback
assert 'Shader.Find' not in rope and 'completed+"/4' in rope
print('PASS: GPU-only mesh fallback present; full rug UVs and materials retained; no rope Shader.Find dependency.')
