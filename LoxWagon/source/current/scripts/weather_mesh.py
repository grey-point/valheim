"""Classify triangle centres beneath the actual authored canopy, including its ends."""
import numpy as np

class CanopyExposure:
    def __init__(self, scene):
        roof=next(p for p in scene['parts'] if p['name']=='Continuous lox-hide weather backing')
        self.rows=np.array(roof['positions']).reshape(35,41,3)
        self.z=self.rows[:,:,2].mean(1)
    def sheltered(self, points):
        x,y,z=points.T
        lower=np.clip(np.searchsorted(self.z,z)-1,0,len(self.z)-2)
        fraction=(z-self.z[lower])/(self.z[lower+1]-self.z[lower])
        heights=np.empty((len(self.rows),len(points)))
        inside=np.empty((len(self.rows),len(points)),bool)
        for i,row in enumerate(self.rows):
            order=np.argsort(row[:,0]);sx=row[order,0];sy=row[order,1]
            heights[i]=np.interp(x,sx,sy)
            inside[i]=(x>=sx[0])&(x<=sx[-1])
        index=np.arange(len(points))
        height=heights[lower,index]*(1-fraction)+heights[lower+1,index]*fraction
        return (z>=self.z[0])&(z<=self.z[-1])&inside[lower,index]&inside[lower+1,index]&(y<height-.025)
