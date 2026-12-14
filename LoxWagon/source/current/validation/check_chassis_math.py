"""Numerical regression: joint-relative twist and gradual hitch anchor settlement.
No Unity/PhysX execution. Run with Python 3 and numpy.
"""
import numpy as np
from math import sin,cos,radians,degrees,atan2

def mul(a,b):
 av,aw=a[:3],a[3];bv,bw=b[:3],b[3]
 return np.r_[aw*bv+bw*av+np.cross(av,bv),aw*bw-np.dot(av,bv)]
def inv(q):return np.r_[-q[:3],q[3]]
def rot(axis,angle):return np.r_[np.array(axis)*sin(radians(angle)/2),cos(radians(angle)/2)]
def twist(q,axis):return (degrees(2*atan2(np.dot(q[:3],axis),q[3]))+180)%360-180
count=0
for yaw in [-179,-90,0,37,179]:
 for slope in [-35,0,24]:
  world=mul(rot([0,1,0],yaw),rot([1,0,0],slope))
  for axis,limit in [([0,1,0],32),([1,0,0],18)]:
   for initial in [-12,0,17]:
    rest=rot(axis,initial)
    for angle in [-limit,-5,0,8,limit]:
     child=mul(mul(world,rest),rot(axis,angle))
     delta=mul(inv(rest),mul(inv(world),child))
     assert abs(twist(delta,axis)-angle)<1e-9
     assert abs(twist(-delta,axis)-angle)<1e-9
     count+=1
print('PASS:',count,'joint twist cases, including arbitrary world headings/slopes, rest angles and quaternion signs.')
for gap in [1.903206,2.710693,6.09743]:
 remaining=gap;ticks=0
 while remaining>0:
  prior=remaining;remaining=max(0,remaining-.75*.02);ticks+=1
  assert prior-remaining<=.015000001
 assert ticks*.02>=gap/.75
print('PASS: logged starting gaps converge with an ideal responsive body; anchor changes are bounded to 1.5 cm per 20 ms tick.')
print('LIMIT: constraint convergence, break forces, preview lifecycle and terrain behavior require Valheim testing.')
