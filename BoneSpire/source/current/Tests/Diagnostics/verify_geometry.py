import sys
from pathlib import Path
sys.path.insert(0,str(Path(__file__).resolve().parents[2]/"Scripts"))
from common import *
for f in sorted(Path('Assets').glob("greater*.bsm")):
 v=np.vstack([p[:,:3] for h,p in records(f)]).reshape(-1,3,3)
 for i in range(0,8,2):
  a=i*math.pi/4+.13;y=4.2+i*1.8;r=2.55*(1-.79*(y/20)**.982)-.1+1.025
  p=v[(v[:,:,1].max(1)>y-1.05)&(v[:,:,1].min(1)<y-.138)][:,:,[0,2]]-r*np.array([math.sin(a),math.cos(a)])
  d=np.roll(p,-1,axis=1)-p
  t=np.clip(-(p*d).sum(2)/np.maximum(1.e-12,(d*d).sum(2)),0,1)
  edges=np.linalg.norm(p+t[:,:,None]*d,axis=2)
  side=p[:,:,0]*d[:,:,1]-p[:,:,1]*d[:,:,0]
  assert edges.min()>.335 and not ((side.min(1)>0)|(side.max(1)<0)).any()
  print(f.name,i,edges.min().round(3),((side.min(1)>0)|(side.max(1)<0)).sum())
