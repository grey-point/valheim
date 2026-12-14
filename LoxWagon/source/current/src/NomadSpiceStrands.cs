using System;
using System.Collections.Generic;
using System.Linq;
using UnityEngine;

namespace HaldorWagonMod
{
    internal sealed class NomadSpiceStrand
    {
        internal float Hook;
        internal List<NomadTriangle> Triangles=new List<NomadTriangle>();
    }
    internal static class NomadSpiceStrands
    {
        internal static List<NomadSpiceStrand> Split(IEnumerable<NomadTriangle> source,float cut,int axis)
        {
            // Cut away the rack's entire upper rope bridle. Locate individual
            // cord roots at the cut, rather than merging overlapping foliage.
            var islands=NomadNativeMesh.Islands(NomadNativeMesh.ClipBelow(source,cut))
                .Where(q=>q.Bounds.size.y>.08f||q.Bounds.max.y<cut-.035f).ToList();
            var roots=islands.Where(q=>q.Bounds.size.y>.15f)
                .SelectMany(q=>q.Triangles).SelectMany(q=>q.Vertices)
                .Where(v=>v.Position.y>=cut-.002f).Select(v=>v.Position[axis]).OrderBy(x=>x).ToArray();
            var hooks=new List<float>();
            for(int i=0;i<roots.Length;){
                int end=i+1;while(end<roots.Length&&roots[end]-roots[end-1]<.04f)end++;
                hooks.Add((roots[i]+roots[end-1])*.5f);i=end;
            }
            if(hooks.Count==0)throw new InvalidOperationException("no individual spice cords reach the rack underside");
            var groups=hooks.Select(h=>new NomadSpiceStrand{Hook=h}).ToList();
            Func<float,int> nearest=x=>Enumerable.Range(0,hooks.Count).OrderBy(i=>Mathf.Abs(hooks[i]-x)).First();
            foreach(var island in islands){
                var attached=island.Triangles.SelectMany(t=>t.Vertices).Where(v=>v.Position.y>=cut-.002f)
                    .Select(v=>nearest(v.Position[axis])).Distinct().ToArray();
                if(attached.Length>1){
                    // Separate any lower bridge that still joins two cords.
                    foreach(var t in island.Triangles)groups[nearest((t.A.Position[axis]+t.B.Position[axis]+t.C.Position[axis])/3f)].Triangles.Add(t);
                }else{
                    int index=attached.Length==1?attached[0]:nearest(island.Bounds.center[axis]);
                    groups[index].Triangles.AddRange(island.Triangles);
                }
            }
            return groups.Where(q=>NomadNativeMesh.Bounds(q.Triangles).size.y>.15f).ToList();
        }
    }
}
