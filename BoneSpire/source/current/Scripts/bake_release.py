from model import *
dest=Path(__file__).resolve().parents[1]/'Assets'
def save(name,rows):
 grouped=defaultdict(list)
 for t,m,k,p in rows:grouped[t,m,k,100].append(p)
 result=[(key,bake(np.vstack(value))) for key,value in sorted(grouped.items())]
 print(name,sum(len(v)//3 for _,v in result),flush=True)
 write(dest/(name+'.bsm'),result)
def heads_lod(lod):
 styles={len(skull(0,s)['bone']):s for s in range(3)}
 for t,c,parts in fitted():
  m,p=parts[0];style=styles[len(p)]
  points=skull(0,style)['bone'].reshape(-1,3)
  R=np.linalg.lstsq(points,p.reshape(-1,3)-c,rcond=None)[0]
  assert abs(points@R+c-p.reshape(-1,3)).max()<1e-6
  for key,v in (distant() if lod==2 else skull(1,style)).items():
   yield t,dict(bone=m,shade=6,dark=7)[key],3,v@R+c
def simple(p,lod):
 # Recover the profile rings and preserve the source triangle orientation.
 n=len(p)//24
 first=p[:24].reshape(12,2,3,3)
 rev=np.allclose(first[:,0,2],first[:,1,2])
 v=(p[:,::-1] if rev else p)[:-24].reshape(n-1,12,2,3,3)
 rings=np.concatenate([v[:,:,0,0],v[-1:,:,1,2]])
 assert np.allclose(v[:,:,0,2],np.roll(rings[1:],-1,1))
 idx=[0,1,3,n-5,n-3,n-1] if lod==1 else [0,2,n-3,n-1]
 q=rings[idx,::(2 if lod==1 else 4)]
 tris=np.vstack([strip(a,b) for a,b in zip(q,q[1:])]+[np.stack([r,np.roll(r,-1,0),np.broadcast_to(r.mean(0),r.shape)],1)[:,::d] for r,d in [(q[0],-1),(q[-1],1)]])
 return tris[:,::-1] if rev else tris
def compact(p):
 # Shorten the winding path and use a five-sided section on mid-distance ropes.
 # The first open tube is the main wrap. Preserve closed knots at close range.
 end=next(i for i in range(16,len(p),16) if np.allclose(p[i:i+8,0],p[i,0]))
 ring=p[:end].reshape(-1,8,2,3,3)
 path=np.vstack([ring[:,:,0,0].mean(1),ring[-1,:,1,2].mean(0)])
 return tube(path[sorted(set(range(0,len(path),2))|{len(path)-1})],.025,5)
if __name__=='__main__':
 for idx,seed in enumerate((51,52,53)):
  rows=lesser(seed);name=['lesser','lesser_v1','lesser_v2'][idx]
  save(name,rows)
  for lod in (1,2):
   save(name+'_lod'+str(lod),[(t,m,k,simple(p,lod) if k==2 else compact(p)) for t,m,k,p in rows if k==2 or lod==1])
 save('greater',greater())
 for lod in (1,2):save('greater_lod'+str(lod),heads_lod(lod))
 # Local +Z points outward along the native socket.
 save('hanger',[(0,3,1,p@frame(-T/4)) for t,m,k,p in hanger() if m==3])
