using System;
using UnityEngine;

namespace HaldorWagonMod
{
    internal static class NomadPropOrientation
    {
        // A tankard has a broad closed base and a narrow open rim. Identify the
        // largest end-facing plane, rather than assuming a hand-held asset uses Y up.
        internal static Quaternion Tankard(GameObject source)
        {
            var bottom=FindBottom(NomadNativeMesh.Read(source));
            HaldorWagonPlugin.Log.LogDebug("Nomad tankard base normal: "+bottom);
            return Quaternion.FromToRotation(bottom,Vector3.down);
        }
        internal static Vector3 FindBottom(System.Collections.Generic.List<NomadTriangle> triangles)
        {
            var bounds=NomadNativeMesh.Bounds(triangles);
            float best=0;Vector3 bottom=Vector3.down;
            for(int axis=0;axis<3;axis++)foreach(int sign in new[]{-1,1}){
                var direction=Vector3.zero;direction[axis]=sign;float area=0,edge=sign<0?bounds.min[axis]:bounds.max[axis];
                foreach(var t in triangles){
                    var normal=Vector3.Cross(t.B.Position-t.A.Position,t.C.Position-t.A.Position);float size=normal.magnitude*.5f;
                    var center=(t.A.Position+t.B.Position+t.C.Position)/3;
                    if(size>0&&Vector3.Dot(normal.normalized,direction)>.94f&&Mathf.Abs(center[axis]-edge)<bounds.size[axis]*.08f)area+=size;
                }
                if(area>best){best=area;bottom=direction;}
            }
            if(best<=0)throw new InvalidOperationException("Native tankard has no recognizable flat base");
            return bottom;
        }
    }
}
