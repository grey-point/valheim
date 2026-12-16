"""Reject loads balanced on one edge even when the closest gap is zero."""
from pathlib import Path
import sys,json
import numpy as np
from scipy.spatial import ConvexHull
root=Path(__file__).resolve().parents[1]
sys.path.insert(0,str(root/'scripts'))
from cargo_contact import shape,gap
import dunnage as du

data=json.loads((root/'validation/data/layout.json').read_text())
Q,S=data['items'],data['sizes']
blocks=list(du.seats(data))
V=[shape(q,S) for q in Q]
for i,x,b,t,k in blocks:
 assert k==-1 or Q[k]['stage']<=Q[i]['stage']
 v=np.vstack([np.c_[x.reshape(-1,2)[:,0],y.ravel(),x.reshape(-1,2)[:,1]] for y in [b,t]])
 for j,a in enumerate(V):
  if j in [i,k] or (np.minimum(a.max(0),v.max(0))<=np.maximum(a.min(0),v.min(0))).any():continue
  assert max(gap(v,a),gap(a,v))>=-.002,(i,'seat obstructed by',j)

# Re-sample on an independent grid. Include only the supports present
# when each item first appears. The load levels are cumulative.
for i,q in enumerate(Q):
 v=V[i]
 x,z=v[:,::2].min(0),v[:,::2].max(0)
 pts=np.array(np.mgrid[-1:1:65j,-1:1:65j]).reshape(2,-1).T*(z-x)*.499+v.mean(0)[::2]
 low,high=du.heights(v,pts)
 floor=np.interp(abs(pts[:,0]),[0,.504315,1.008629,1.38346,1.692595],[1.888802,1.970892,2.21477,2.569429,3.018836])
 ok=(low<high)&(low<=floor+.007)
 supports=[]
 for j,w in enumerate(V):
  if j==i or w[:,1].min()>q['position'][1] or (w[:,::2].min(0)>z).any() or (w[:,::2].max(0)<x).any() or Q[j]['stage']>q['stage']:continue
  a,b=du.heights(w,pts)
  t=(low<high)&(b>=a)&(abs(b-low)<=.007)
  if t.any(): supports.append(j)
  ok|=t
 for j,w,*_ in blocks:
  if i==j:ok|=((pts>=w[0,0])&(pts<=w[-1,-1])).all(1)
 area=ok.sum()/(low<high).sum()
 distance=10
 if ok.sum()>2 and np.linalg.matrix_rank(pts[ok]-pts[ok][0])==2:
  h=ConvexHull(pts[ok]).equations
  distance=(h[:,:2]@v.mean(0)[::2]+h[:,2]).max()
 assert distance<=-.005 and area>=.07,(i,distance,area,supports)
print('PASS:',len(Q),'items have support around their centres at first appearance;',len(blocks),'fitted seats clear adjacent cargo.')
