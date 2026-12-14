from pathlib import Path
import json,numpy as np
from scipy.spatial.transform import Rotation
import matplotlib;matplotlib.use('Agg')
import matplotlib.pyplot as plt
from mpl_toolkits.mplot3d.art3d import Poly3DCollection
r=Path(__file__).resolve().parents[1];d=json.loads((r/'validation/data/layout.json').read_text())
fig=plt.figure(figsize=(14,7))
for k,(elev,azim) in enumerate([(5,90),(18,25)]):
 ax=fig.add_subplot(1,2,k+1,projection='3d')
 for it in d['items']:
  sx,sy,sz=d['sizes'][it['kind']];pitch,yaw,roll=it['angles'];R=Rotation.from_euler('YXZ',[yaw,pitch,roll],degrees=True)
  if it['kind'].startswith('B'):
   verts=np.array([[sx*.5*np.cos(t),y,sz*.5*np.sin(t)] for y in [-sy/2,sy/2] for t in np.linspace(0,2*np.pi,12,endpoint=False)])
   inds=[list(range(12)),list(range(12,24))]+[[j,(j+1)%12,(j+1)%12+12,j+12] for j in range(12)];color='#b18243'
  else:
   verts=np.array([[x,y,z] for x in [-sx/2,sx/2] for y in [-sy/2,sy/2] for z in [-sz/2,sz/2]])
   inds=[[0,1,3,2],[4,5,7,6],[0,1,5,4],[2,3,7,6],[0,2,6,4],[1,3,7,5]];color='#775039'
  verts=R.apply(verts)+it['position'];verts=verts[:,[0,2,1]]
  ax.add_collection3d(Poly3DCollection([verts[i] for i in inds],facecolor=color,edgecolor='#302219',linewidth=.5))
 for z in [-1.95,3.2]:
  x=np.linspace(-1.69,1.69,101);y=np.interp(abs(x),[0,.5044,1.0087,1.3835,1.6927],[1.91,1.995,2.245,2.605,3.065]);ax.plot(x,np.full_like(x,z),y,c='#9c4f24',lw=3)
 ax.set_xlim(-1.8,1.8);ax.set_ylim(-2,3.3);ax.set_zlim(1.8,4.8);ax.set_box_aspect([3.6,5.3,3]);ax.view_init(elev,azim);ax.set_title('Rear' if k==0 else 'Side / rear');ax.set_axis_off()
plt.tight_layout();fig.savefig(r/'preview/cargo-review.png',dpi=130)
