"""Fit the hide to the reviewed cargo and the four transverse tie stations."""
import numpy as np
from scipy.ndimage import gaussian_filter, gaussian_filter1d
from scipy.spatial.transform import Rotation
from carving import GRID_X, GRID_Z, TIED_ROWS, tension, section


def surface(data):
    # Use the outer dimensions here, including room for native hoop details.
    box=np.array(list(np.ndindex((2,2,2))))-.5
    a,b=np.where(np.triu((np.abs(box[:,None]-box).sum(axis=2)==1)))
    edges=[]
    for it in data['items']:
        pitch,yaw,roll=it['angles']
        rot=Rotation.from_euler('YXZ',[yaw,pitch,roll],degrees=True)
        v=rot.apply(box*data['sizes'][it['kind']])+it['position']
        edges.append(v[np.stack([a,b],1)])
    edges=np.vstack(edges)
    x,z=np.meshgrid(GRID_X,GRID_Z)
    dist=np.min(abs(z[:,:,None]-GRID_Z[list(TIED_ROWS)]),axis=2)
    pressure=np.exp(-(dist/.13)**2)
    # The free edge between ties falls against the load. Each tie draws
    # the sheet straighter across the top and tighter onto the rail.
    h=[]
    for row,station in enumerate(GRID_Z):
        p=section(edges,station,.096)
        p=p[p[:,1]>2.84]
        shoulder=np.array([[-.117,.123],[0,.138],[.117,.123]])
        rim=(p[:,None,:]+shoulder).reshape(-1,2)
        anchors=[[-1.722,3.053],[1.722,3.053]]
        h.append(tension(np.vstack([anchors,rim]),GRID_X,.055+.29*(1-pressure[row,0])))
    h=np.array(h)
    # A heavy hide bridges small voids lengthwise but rolls off the load
    # at each end. Smooth away the outlines of individual boxes.
    dz=abs(GRID_Z[:,None]-GRID_Z)
    limit=np.sqrt(dz*dz+.15**2)-.15
    draped=np.max(h[:,None,:]-1.38*limit[:,:,None],axis=0)
    draped=gaussian_filter(draped,(1.22,.82),mode='nearest')
    edge=(abs(x)/1.62)**3
    folds=.022*np.sin(9*z+3*x)+.014*np.sin(17*z-5*x)+.012*np.sin(13*x+4*z)
    cloth=draped+(1-pressure)*(.034+folds)-edge*(.075+.061*(1-pressure))
    floor=gaussian_filter1d(h,.53,axis=1,mode='nearest')-.017
    return np.round(np.maximum(cloth,floor),7)
