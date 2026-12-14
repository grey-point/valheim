"""Compare the revised shaft meshes with 0.1.7 and verify every bundle at each growth stage."""
import argparse
import sys
from pathlib import Path
import numpy as np
sys.path.insert(0,str(Path(__file__).resolve().parents[2]/'Scripts'))
from build_ornament import records

def run(old,new):
    wedges=0;changed=0
    for original in old.iterdir():
        revised=new/original.name
        if not original.name.startswith('lesser') or original.suffix!='.bsm' or 'lod2' in original.stem:
            assert original.read_bytes()==revised.read_bytes(),original.name
            continue
        changed+=1
        before=list(records(original));after=list(records(revised));assert len(before)==len(after)
        for (h,v),(k,w) in zip(before,after):
            assert h==k and v.shape==w.shape
            if h[1:3]!=(3,1):assert np.array_equal(v,w);continue
            assert np.array_equal(v[:,3:],w[:,3:])
            c=v[:,:3].reshape(-1,12,3);n=w[:,:3].reshape(-1,12,3)
            assert np.array_equal(c[:,[6,9]],n[:,[6,9]])
            for j in range(12):
                end=np.where((c[:,j,None,:]==c[:,6:9]).all(axis=-1).any(axis=-1)[:,None],c[:,6],c[:,9])
                np.testing.assert_allclose(n[:,j]-end,1.5*(c[:,j]-end),rtol=1e-4,atol=7e-7)
            wedges+=len(c)
    assert changed==6 and wedges==13056
    rows=list(records(new/'trophy-halo.bsm'))
    assert len(rows)==len({header for header,_ in rows})
    for stage in range(1,6):
        counts=np.zeros(8,int);wreath=0
        for (tier,material,kind,_),data in rows:
            if kind!=2 or tier>stage:continue
            for bone in data[:,:3].reshape(-1,288,3):
                r=np.linalg.norm(bone[:,:2],axis=1)
                if r.max()<.55:wreath+=1;continue
                axis=bone[r>r.max()-.05].mean(axis=0)-bone[r<r.min()+.05].mean(axis=0)
                a=np.arctan2(axis[0],axis[1]);clock=int(np.rint(a/(np.pi/4)))%8
                assert np.abs(np.angle(np.exp(1j*(a-clock*np.pi/4))))<np.deg2rad(5)
                assert abs(axis[2])/np.linalg.norm(axis)<.13
                counts[clock]+=1
        assert (counts==stage+1).all() and wreath==6*stage
        wraps=next(v for (t,_,k,_),v in rows if t==stage and k==1)
        assert len(wraps)==8*3*2*16*5*6
    print('PASS: all original Greater assets, shaft bones, far meshes and existing Hammer thumbnails; 13,056 rope wedges at 1.5x; eight cohesive bundles at every growth stage.')
if __name__=='__main__':
    p=argparse.ArgumentParser(description=__doc__);p.add_argument('baseline',type=Path);p.add_argument('assets',type=Path);a=p.parse_args();run(a.baseline,a.assets)
