using System;
using System.Collections.Generic;
using System.Linq;
using UnityEngine;
namespace HaldorWagonMod
{
    internal static class CargoContact
    {
        // Swept separating-axis test between transformed mesh-bounds hulls.
        // Downward translation ends at first contact, not at an axis-aligned roof.
        internal static float Drop(List<Vector3[]> moving,IEnumerable<List<Vector3[]>> supports)
        {
            float drop=1.5f;
            foreach(var hull in moving)foreach(var p in hull)
                drop=Mathf.Min(drop,p.y-WagonCargo.InteriorFloor(p.x)-.012f);
            drop=Mathf.Max(0,drop);
            foreach(var other in supports)foreach(var a in moving)foreach(var b in other)
            {
                Vector3[] ea={a[1]-a[0],a[2]-a[0],a[4]-a[0]},eb={b[1]-b[0],b[2]-b[0],b[4]-b[0]};
                var axes=new List<Vector3>();
                for(int i=0;i<3;i++){axes.Add(Vector3.Cross(ea[i],ea[(i+1)%3]));axes.Add(Vector3.Cross(eb[i],eb[(i+1)%3]));}
                foreach(var x in ea)foreach(var y in eb)axes.Add(Vector3.Cross(x,y));
                float enter=0,leave=drop;bool possible=true;
                foreach(var raw in axes)
                {
                    if(raw.sqrMagnitude<1e-10f)continue;
                    var axis=raw.normalized;
                    float amin=float.MaxValue,amax=float.MinValue,bmin=float.MaxValue,bmax=float.MinValue;
                    foreach(var p in a){float q=Vector3.Dot(p,axis);amin=Mathf.Min(amin,q);amax=Mathf.Max(amax,q);}
                    foreach(var p in b){float q=Vector3.Dot(p,axis);bmin=Mathf.Min(bmin,q);bmax=Mathf.Max(bmax,q);}
                    if(Mathf.Abs(axis.y)<1e-6f)
                    {if(amax<bmin-.0001f||bmax<amin-.0001f){possible=false;break;}continue;}
                    float lo=(amin-bmax)/axis.y,hi=(amax-bmin)/axis.y;
                    enter=Mathf.Max(enter,Mathf.Min(lo,hi));leave=Mathf.Min(leave,Mathf.Max(lo,hi));
                    if(enter>leave){possible=false;break;}
                }
                if(possible&&leave>=0)drop=Mathf.Min(drop,Mathf.Max(0,enter-.003f));
            }
            return drop;
        }
    }
}
