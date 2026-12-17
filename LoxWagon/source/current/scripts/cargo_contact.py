"""Vertical separation for the native cargo proxies and the measured bed."""
import numpy as np
from scipy.spatial import ConvexHull
from scipy.spatial.transform import Rotation
def shape(q,sizes):
    p,y,r=q['angles']
    if q['kind'][0]=='C':
        v=np.array(list(np.ndindex((2,2,2))))-.5
    else:
        # Include the hoop shoulders between the smaller heads and belly.
        a=np.arange(16)*np.pi/8
        v=np.vstack([np.column_stack([rad*np.cos(a),0*a+height,rad*np.sin(a)]) for height,rad in [(-.5,.45),(-.33,.493),(0,.50),(.33,.493),(.5,.45)]])
    return Rotation.from_euler('YXZ',[y,p,r],degrees=True).apply(v*sizes[q['kind']])+q['position']

def bed_height(x):
    return np.interp(abs(x),[0,.504315,1.008629,1.38346,1.692595],[1.888802,1.970892,2.21477,2.569429,3.018836])

def bed_gap(v):
    return min(v[:,1]-bed_height(v[:,0]))

def gap(v,w):
    # Intersect the Minkowski difference with a vertical line through the origin.
    if (np.minimum(v.max(0),w.max(0))[[0,2]]-np.maximum(v.min(0),w.min(0))[[0,2]]<=1e-6).any():return np.inf
    eq=ConvexHull((v[:,None]-w).reshape(-1,3)).equations
    if (eq[abs(eq[:,1])<1e-9,3]>1e-8).any():return np.inf
    lo,hi=eq[eq[:,1]<-1e-9],eq[eq[:,1]>1e-9]
    low=max(-lo[:,3]/lo[:,1])
    high=min(-hi[:,3]/hi[:,1])
    return low if low<=high else np.inf

