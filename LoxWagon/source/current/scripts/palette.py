"""Original point-sampled surfaces. Row zero is UV bottom."""
import numpy as np
from scipy.ndimage import gaussian_filter
import zlib
names=['Rough timber','Floor planks','Fine wood','Worn bench','End grain','Linen','Tanned hide','Rolled edge']
def pixels():
    rng=np.random.default_rng(472)
    y,x=np.mgrid[:128,:128]
    for i,color in enumerate([(121,83,55),(155,111,72),(174,128,79),(144,98,63),(133,91,59),(181,171,148),(119,76,49),(177,139,96)]):
        def noise(a,b):
            q=gaussian_filter(rng.normal(size=x.shape),(a,b),mode='wrap')
            return q/q.std()
        grain=noise(.45,.5)
        if i<4:
            u=y+noise(7,12)*1.25
            for a,b in [(26+i*4,38),(90,87-i*4)]:
                r=np.hypot((x-a)*.49,y-b)
                u+=np.sign(y-b)*4*np.exp(-r*r/60)
            k=np.floor(u).astype(int)%128
            v=1+(.07 if i!=2 else .04)*noise(.65,8)[k,x]+.065*noise(4,18)[k,x]+.035*grain
            v-=.16*(noise(.3,12)[k,x]>1.93)
            for a,b in [(26+i*4,38),(90,87-i*4)]:
                r=np.hypot((x-a)*.49,y-b)
                v-=.26*(r<2)+.105*(abs(r-4)<.6)
            if i==3:
                v+=.14*np.clip(noise(7,8),0,1)
                for _ in range(34):
                    a,b=rng.integers(7,121,2)
                    v+=rng.choice([-.21,.14])*(abs(y-b)<6)*(abs(x-a+(y-b)*rng.uniform(-1,1))<.53)
        elif i==4:
            r=np.hypot(x-42,y-51)+noise(5,7)*1.7
            v=.99-.14*(r%6<1.4)+.04*grain+.055*noise(3,3)
        elif i==5:v=.98+.04*grain+.06*noise(5,5)+.024*((x+y)%2)
        elif i==6:v=.99+.055*grain+.08*noise(5,6)+.04*noise(1,4)
        else:
            a=np.arctan2(y-64,x-64);r=np.hypot(x-64,y-64)+1.2*np.cos(4*a)
            f=(r/20-a/(np.pi*2))%1
            v=.94+.05*grain-.19*(f<.13)+.065*((f>.13)&(f<.26))-.38*np.exp(-r*r/44)
        yield (v[:,:,None]*color).clip(0,255).astype('uint8')

def finish_surfaces(parts):
    out=[]
    for q in parts:
        kind={'workbenchWood':3,'floorWood':1,'fineWood':2,'cloth':5,'leather':6,'rolledEnds':7,'blocking':0}.get(q['material'])
        if q['group'] in ('bedWood','mounts','filler') and kind in (None,1) and q['material'] in ('woodPlank','floorWood'):kind=0
        if kind is None or q['group'] in ('base','avatar','placeholder') or q['donor']>=0:
            out.append(q);continue
        if kind>=5 and 'uv' in q:
            q['material']='pool'+str(kind);out.append(q);continue
        v=np.reshape(q['positions'],(-1,3))
        t=np.reshape(q['indices'],(-1,3))
        a,b,c=v[t].transpose(1,0,2)
        n=np.cross(b-a,c-a)
        axis=int(np.argmax(np.ptp(v,axis=0)))
        seed=zlib.crc32(q['name'].encode())
        side=np.argmax(abs(n),1)
        uv=np.empty((len(t),3,2))
        for i in range(3):
            j=[k for k in range(3) if k!=i]
            if axis in j and j[0]!=axis:j.reverse()
            uv[side==i]=v[t[side==i]][:,:,j]*.72+[(seed%31)/31,(seed%79)/79]
        ends=(kind<4)&(abs(n[:,axis])>.98*np.linalg.norm(n,axis=1))
        for mask,m in [(~ends,kind),(ends,4)]:
            if not mask.any():continue
            f=t[mask].ravel()
            b=dict(q,material='pool'+str(m),positions=v[f].ravel().tolist(),indices=list(range(len(f))),uv=uv[mask].ravel().tolist())
            if 'normals' in b:b['normals']=np.reshape(q['normals'],(-1,3))[f].ravel().tolist()
            out.append(b)
    parts[:]=out
