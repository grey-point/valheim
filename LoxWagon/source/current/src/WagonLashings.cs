using System;
using System.Collections.Generic;
using System.Linq;
using UnityEngine;
namespace HaldorWagonMod
{
    internal static class WagonLashings
    {
        private static Material material;
        internal static Material NativeRope { get { return material; } }
        internal static void Initialize(GameObject vanillaCart)
        {
            if(material!=null)return;
            var line=vanillaCart.GetComponentsInChildren<LineRenderer>(true).FirstOrDefault(r=>r.sharedMaterial!=null&&r.sharedMaterial.shader!=null);
            var donor=line!=null?line.sharedMaterial:null;
            if(donor==null)donor=Resources.FindObjectsOfTypeAll<Material>().FirstOrDefault(m=>m!=null&&m.shader!=null&&m.name.ToLowerInvariant().Contains("rope"));
            if(donor==null){HaldorWagonPlugin.Log.LogWarning("Lashings: no loaded vanilla rope material; no incomplete renderers created.");return;}
            material=new Material(donor){name="LoxWagon_NativeRope"};
            HaldorWagonPlugin.Log.LogDebug("Lashings: cloned complete vanilla material "+donor.name+" shader="+donor.shader.name);
        }
        internal static void Tube(Transform parent,string name,List<Vector3> points,float radius)
        {
            if(material==null)throw new InvalidOperationException("Vanilla rope material unavailable");
            const int sides=8;var vertices=new List<Vector3>();var normals=new List<Vector3>();var uv=new List<Vector2>();var tris=new List<int>();float distance=0;
            var axis=Vector3.forward;
            for(int i=0;i<points.Count;i++)
            {
                if(i>0)distance+=Vector3.Distance(points[i-1],points[i]);
                var tangent=(points[Mathf.Min(i+1,points.Count-1)]-points[Mathf.Max(0,i-1)]).normalized;
                axis=Vector3.ProjectOnPlane(axis,tangent).normalized;
                if(axis.sqrMagnitude<.01f)axis=Vector3.Cross(tangent,Vector3.up).normalized;
                var other=Vector3.Cross(tangent,axis).normalized;
                for(int j=0;j<=sides;j++)
                {
                    float angle=j*2*Mathf.PI/sides;var normal=axis*Mathf.Cos(angle)+other*Mathf.Sin(angle);
                    vertices.Add(points[i]+normal*radius);normals.Add(normal);uv.Add(new Vector2(distance*6,j/(float)sides));
                    if(i>0&&j<sides){int a=i*(sides+1)+j,b=a-(sides+1);tris.AddRange(new[]{b,b+1,a,b+1,a+1,a});}
                }
            }
            var mesh=new Mesh{name=name};mesh.SetVertices(vertices);mesh.SetNormals(normals);mesh.SetUVs(0,uv);mesh.SetTriangles(tris,0);mesh.colors=Enumerable.Repeat(Color.white,vertices.Count).ToArray();mesh.RecalculateTangents();mesh.RecalculateBounds();
            var go=new GameObject(name);go.transform.SetParent(parent,false);go.AddComponent<MeshFilter>().sharedMesh=mesh;go.AddComponent<MeshRenderer>().sharedMaterial=material;
        }
        internal static void Build(Transform parent,Vector3[] cover,Vector3[] normals)
        {
            WagonRugSurface.PrepareSurface(cover);
            int completed=0;
            foreach(int row in new[]{3,17,32,45})
            {
                try
                {
                float z=cover[row*25].z;var path=new List<Vector3>();
                path.Add(new Vector3(-1.735f,3.037f,z));
                for(int x=0;x<25;x++)path.Add(WagonRugSurface.LashingPoint(cover,cover[row*25+x]));
                path.Add(new Vector3(1.735f,3.037f,z));
                Tube(parent,"HempLashing"+row,path,.027f);
                // Wrap the upper lip, measured from the Haldor mesh (top y=3.02).
                foreach(int side in new[]{-1,1})
                {
                    var wrap=new List<Vector3>();
                    for(int i=0;i<=32;i++)
                    {
                        float angle=i/32f*4*Mathf.PI+.1f;
                        wrap.Add(new Vector3(side*(1.722f+.138f*Mathf.Sin(angle)),2.966f+.086f*Mathf.Cos(angle),z+(i/32f-.5f)*.088f));
                    }
                    Tube(parent,"RailWrap"+row+"_"+side,wrap,.019f);
                }
                completed++;
                }
                catch(Exception e){HaldorWagonPlugin.Log.LogWarning("Lashing "+row+" failed independently: "+e.Message);}
            }
            HaldorWagonPlugin.Log.LogDebug("Lashings ready: "+completed+"/4 cross-load ropes with rail wraps.");
        }
    }
}
