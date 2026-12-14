using System;
using System.Collections.Generic;
using System.Linq;
using UnityEngine;

namespace HaldorWagonMod
{
    internal static class WagonBench
    {
        internal static void Build(GameObject wagon)
        {
            var visual = wagon.transform.Find("HaldorWagonVisual");
            foreach (var filter in visual.GetComponentsInChildren<MeshFilter>(true))
            {
                if (filter.sharedMesh == null || !filter.sharedMesh.isReadable || filter.sharedMesh.name != "LoxWagon_Body") continue;
                var source = filter.sharedMesh;
                var points = source.vertices.Select(p => wagon.transform.InverseTransformPoint(filter.transform.TransformPoint(p))).ToArray();
                var indices = new List<int>[source.subMeshCount]; int total = 0;
                for (int s=0;s<indices.Length;s++)
                {
                    indices[s]=new List<int>(); var triangles=source.GetTriangles(s);
                    for (int t=0;t<triangles.Length;t+=3)
                    {
                        bool fits=true;
                        for (int k=0;k<3;k++)
                        {
                            var p=points[triangles[t+k]];
                            fits &= p.y>=1.95f && p.y<=2.14f && p.z>=-3.03f && p.z<=-2.12f && Mathf.Abs(p.x)<=1.31f;
                        }
                        if(fits){indices[s].AddRange(new[]{triangles[t],triangles[t+1],triangles[t+2]});total++;}
                    }
                }
                if(total<8 || total>80)throw new Exception("Unexpected front platform selection: "+total);
                // Reuse merchant wood/UVs for a raised sitting board. Retain the
                // lower original platform for the passengers' feet.
                var mesh=UnityEngine.Object.Instantiate(source);mesh.name="LoxWagon_RaisedBench";
                var used=indices.SelectMany(a=>a).Distinct().ToArray();
                var vertices=source.vertices; var bounds=new Bounds();bool first=true;
                foreach(int i in used)
                {
                    var p=points[i];p.y+=.51f;
                    p.z=Mathf.Lerp(-2.78f,-2.135f,Mathf.InverseLerp(-3.016679f,-2.132553f,p.z));
                    vertices[i]=filter.transform.InverseTransformPoint(wagon.transform.TransformPoint(p));
                    if(first){bounds=new Bounds(vertices[i],Vector3.zero);first=false;}else bounds.Encapsulate(vertices[i]);
                }
                mesh.vertices=vertices;
                for(int s=0;s<indices.Length;s++)mesh.SetTriangles(indices[s].ToArray(),s,false);
                mesh.bounds=bounds; mesh.RecalculateNormals();mesh.RecalculateTangents();
                var go=new GameObject("RaisedFrontBench");go.transform.SetParent(filter.transform,false);
                go.layer=filter.gameObject.layer;
                go.AddComponent<MeshFilter>().sharedMesh=mesh;
                go.AddComponent<MeshRenderer>().sharedMaterials=filter.GetComponent<MeshRenderer>().sharedMaterials;
                var contact=go.AddComponent<BoxCollider>();contact.center=bounds.center;contact.size=bounds.size;contact.isTrigger=false;
                HaldorWagonPlugin.Log.LogDebug("Front bench sitting board raised 0.51m; seat anchors and foot platform retained; triangles="+total);
                return;
            }
            throw new Exception("Readable merchant body not found for raised bench");
        }
    }
}
