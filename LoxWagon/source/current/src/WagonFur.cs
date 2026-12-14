using System;
using System.Collections.Generic;
using System.Linq;
using UnityEngine;

namespace HaldorWagonMod
{
    // Geometry and materials come from the installed lox rug. Nothing is instantiated
    // from its prefab, so building pieces, wear, colliders and network views cannot leak in.
    internal static class WagonFur
    {
        private sealed class Part
        {
            internal Mesh Mesh;
            internal Matrix4x4 Matrix;
            internal Material[] Materials;
        }

        internal static void Build(Transform full,Transform nearlyFull,List<Bounds> loads,GameObject cart,List<Vector3> rollCenters)
        {
            var scene=ZNetScene.instance;
            Func<GameObject,bool> isLoxRug=p=>
            {
                if(p==null)return false;
                string name=p.name;
                var piece=p.GetComponent<Piece>();
                if(piece!=null)name+=" "+piece.m_name;
                return name.IndexOf("rug",StringComparison.OrdinalIgnoreCase)>=0
                    &&name.IndexOf("lox",StringComparison.OrdinalIgnoreCase)>=0;
            };
            var rug=scene==null?null:scene.m_prefabs.FirstOrDefault(isLoxRug);
            if(rug==null)rug=Resources.FindObjectsOfTypeAll<GameObject>().FirstOrDefault(isLoxRug);
            if(rug==null)
            {
                string names=scene==null?"no ZNetScene":string.Join(", ",scene.m_prefabs.Where(p=>p!=null
                    &&p.name.IndexOf("rug",StringComparison.OrdinalIgnoreCase)>=0).Select(p=>p.name).ToArray());
                throw new Exception("No lox rug asset found. Registered rug candidates: "+names);
            }
            var renderers=rug.GetComponentsInChildren<Renderer>(true)
                .Where(r=>r is MeshRenderer||r is SkinnedMeshRenderer).ToArray();
            var lod=rug.GetComponentInChildren<LODGroup>(true);
            if(lod!=null&&lod.GetLODs().Length>0)
                renderers=lod.GetLODs()[0].renderers.Where(r=>r is MeshRenderer||r is SkinnedMeshRenderer).ToArray();
            var parts=new List<Part>();var sourceBounds=new Bounds();bool any=false;
            foreach(var renderer in renderers)
            {
                var filter=renderer.GetComponent<MeshFilter>();
                var skin=renderer as SkinnedMeshRenderer;
                var mesh=filter!=null?filter.sharedMesh:skin!=null?skin.sharedMesh:null;
                if(mesh==null)continue;
                var matrix=rug.transform.worldToLocalMatrix*renderer.transform.localToWorldMatrix;
                var b=mesh.bounds;
                for(int x=-1;x<=1;x+=2)for(int y=-1;y<=1;y+=2)for(int z=-1;z<=1;z+=2)
                {
                    var point=matrix.MultiplyPoint3x4(b.center+Vector3.Scale(b.extents,new Vector3(x,y,z)));
                    if(!any){sourceBounds=new Bounds(point,Vector3.zero);any=true;}else sourceBounds.Encapsulate(point);
                }
                parts.Add(new Part{Mesh=mesh,Matrix=matrix,Materials=renderer.sharedMaterials});
                HaldorWagonPlugin.Log.LogDebug("Lox rug mesh: prefab="+rug.name+" renderer="+renderer.GetType().Name
                    +" mesh="+mesh.name+" readable="+mesh.isReadable+" materials="+renderer.sharedMaterials.Length);
            }
            if(!any)throw new Exception("Lox rug has no usable mesh renderers: "+rug.name);
            // Some imported rugs use a vertical local mesh plane. Normalize the thin axis
            // to Y before either deformation or the native-mesh fallback.
            Quaternion orient=Quaternion.identity;
            if(sourceBounds.size.z<sourceBounds.size.y&&sourceBounds.size.z<sourceBounds.size.x)
                orient=Quaternion.Euler(90,0,0);
            else if(sourceBounds.size.x<sourceBounds.size.y&&sourceBounds.size.x<sourceBounds.size.z)
                orient=Quaternion.Euler(0,0,90);
            if(orient!=Quaternion.identity)
            {
                any=false;
                foreach(var part in parts)
                {
                    part.Matrix=Matrix4x4.Rotate(orient)*part.Matrix;var b=part.Mesh.bounds;
                    for(int x=-1;x<=1;x+=2)for(int y=-1;y<=1;y+=2)for(int z=-1;z<=1;z+=2)
                    {
                        var point=part.Matrix.MultiplyPoint3x4(b.center+Vector3.Scale(b.extents,new Vector3(x,y,z)));
                        if(!any){sourceBounds=new Bounds(point,Vector3.zero);any=true;}else sourceBounds.Encapsulate(point);
                    }
                }
            }
            if(sourceBounds.size.x<0.01f||sourceBounds.size.z<0.01f)
                throw new Exception("Lox rug plane is degenerate: "+sourceBounds);
            if(parts.Any(p=>!p.Mesh.isReadable))
            {
                BuildNativeCover(full,parts,sourceBounds,loads);
                HaldorWagonPlugin.Log.LogWarning("Lox rug is GPU-only: original fur meshes retained as flat overlapping covers; draping and rolls unavailable. Source="+rug.name);
                return;
            }
            var cover=new GameObject("FullLoadLoxHides");cover.transform.SetParent(full,false);
            var rolls=new GameObject("RolledLoxHides");rolls.transform.SetParent(nearlyFull,false);
            int originalLoadCount=loads.Count;
            var allocatedMeshes=new List<Mesh>();
            try
            {
                // All three supports are part of the 80% stage, so rolled hides never float
                // on cargo that has not appeared yet. Add their bounds before draping the cover.
                for(int roll=0;roll<rollCenters.Count;roll++)
                {
                    var center=rollCenters[roll];
                    foreach(var part in parts)
                    {
                        var mesh=Deform(part,sourceBounds,(u,v,y)=>
                        {
                            float angle=u*Mathf.PI*4; // two turns, with a slightly exposed outer lip
                            float radius=0.12f+u*0.035f+y*0.03f;
                            return center+new Vector3((v-0.5f)*0.74f,
                                Mathf.Cos(angle)*radius,Mathf.Sin(angle)*radius);
                        });
                        allocatedMeshes.Add(mesh);AddMesh(rolls.transform,"FurBedroll"+roll,mesh,part.Materials);
                    }
                    loads.Add(new Bounds(center,new Vector3(0.76f,0.32f,0.32f)));
                }
                // Three overlapping real hides retain their original outline, UVs, vertex
                // colours and submaterials. The overlap covers narrow areas in the hide shape.
                float[] centers={-0.75f,0.60f,2.00f};
                for(int hide=0;hide<centers.Length;hide++)
                {
                    float middle=centers[hide],layerLift=hide*0.085f;bool reverse=hide==1;
                    foreach(var part in parts)
                    {
                        var mesh=Deform(part,sourceBounds,(u,v,y)=>
                        {
                            if(reverse){u=1-u;v=1-v;}
                            float x=(u-0.5f)*3.52f;
                            float z=middle+(v-0.5f)*2.40f;
                            // A common fold function and separated layers prevent z-fighting
                            // where the actual hide outlines overlap. No clamped/degenerate edges.
                            float lift=0.014f*Mathf.Sin(x*6+z*3);
                            return new Vector3(x,Surface(loads,x,z)+layerLift+lift+y*0.05f,z);
                        });
                        allocatedMeshes.Add(mesh);AddMesh(cover.transform,"DrapedLoxHide"+hide,mesh,part.Materials);
                    }
                }
                // Reuse an existing rope material where available; create geometry only.
                Material ropeMaterial=cart.GetComponentsInChildren<LineRenderer>(true)
                    .Select(r=>r.sharedMaterial).FirstOrDefault(m=>m!=null);
                if(ropeMaterial==null)
                {
                    var shader=Shader.Find("Standard")??Shader.Find("Legacy Shaders/Diffuse");
                    if(shader!=null)
                    {
                        ropeMaterial=new Material(shader){name="LoxWagon_HempLashing",color=new Color(0.30f,0.22f,0.12f,1)};
                        if(ropeMaterial.HasProperty("_Glossiness"))ropeMaterial.SetFloat("_Glossiness",0);
                    }
                }
                if(ropeMaterial!=null)
                {
                    foreach(float z in new[]{-1.05f,0.60f,2.20f})
                    {
                        float hideLift=(z>0.8f?2:(z>-0.6f?1:0))*0.085f;
                        var path=new List<Vector3>{new Vector3(-1.75f,2.47f,z)};
                        for(int i=0;i<=48;i++)
                        {
                            float x=Mathf.Lerp(-1.75f,1.75f,i/48f);
                            path.Add(new Vector3(x,Surface(loads,x,z)+hideLift+0.09f,z));
                        }
                        path.Add(new Vector3(1.75f,2.47f,z));
                        var mesh=Rope(path,0.024f);allocatedMeshes.Add(mesh);
                        AddMesh(cover.transform,"CargoLashing",mesh,new[]{ropeMaterial});
                        foreach(float side in new[]{-1f,1f})
                        {
                            var knot=new List<Vector3>();
                            for(int i=0;i<=40;i++)
                            {
                                float angle=i/40f*Mathf.PI*4;
                                knot.Add(new Vector3(side*(1.75f+0.055f*Mathf.Cos(angle)),
                                    2.50f+0.065f*Mathf.Sin(angle),z-0.045f+i/40f*0.09f));
                            }
                            var knotMesh=Rope(knot,0.020f);allocatedMeshes.Add(knotMesh);
                            AddMesh(cover.transform,"LashingKnot",knotMesh,new[]{ropeMaterial});
                        }
                    }
                }
                HaldorWagonPlugin.Log.LogDebug("Lox fur ready: source="+rug.name+"; three overlapping draped hides, "+rollCenters.Count+" rolled hides, full-load lashings. Original rug materials and UVs retained.");
            }
            catch(Exception e)
            {
                UnityEngine.Object.DestroyImmediate(cover);UnityEngine.Object.DestroyImmediate(rolls);
                foreach(var mesh in allocatedMeshes)UnityEngine.Object.DestroyImmediate(mesh);
                if(loads.Count>originalLoadCount)loads.RemoveRange(originalLoadCount,loads.Count-originalLoadCount);
                BuildNativeCover(full,parts,sourceBounds,loads);
                HaldorWagonPlugin.Log.LogWarning("Lox fur draping failed; original flat hides retained instead: "+e);
            }
        }

        // Do not discard readable GPU-rendered fur merely because CPU deformation is
        // unavailable. This fallback keeps the original mesh/materials and never accesses
        // vertices or triangles. The log explicitly distinguishes it from the draped version.
        private static void BuildNativeCover(Transform parent,List<Part> parts,Bounds source,List<Bounds> loads)
        {
            var root=new GameObject("NativeLoxFurFallback");root.transform.SetParent(parent,false);
            try
            {
                for(int i=0;i<3;i++)
                {
                    float z=new[]{-0.75f,0.60f,2.00f}[i];
                    float top=loads.Where(b=>b.max.z>=z-1.2f&&b.min.z<=z+1.2f).Max(b=>b.max.y)+0.18f+i*0.085f;
                    var patch=new GameObject("OriginalLoxHide"+i);patch.transform.SetParent(root.transform,false);
                    var scale=new Vector3(3.52f/source.size.x,1,2.40f/source.size.z);
                    patch.transform.localScale=scale;
                    patch.transform.localPosition=new Vector3(-source.center.x*scale.x,top-source.min.y,z-source.center.z*scale.z);
                    foreach(var part in parts)
                    {
                        var go=new GameObject("OriginalRugMesh");go.transform.SetParent(patch.transform,false);
                        go.transform.localPosition=part.Matrix.GetColumn(3);
                        go.transform.localRotation=Quaternion.LookRotation(part.Matrix.GetColumn(2),part.Matrix.GetColumn(1));
                        go.transform.localScale=new Vector3(part.Matrix.GetColumn(0).magnitude,part.Matrix.GetColumn(1).magnitude,part.Matrix.GetColumn(2).magnitude);
                        go.AddComponent<MeshFilter>().sharedMesh=part.Mesh;go.AddComponent<MeshRenderer>().sharedMaterials=part.Materials;
                    }
                }
            }
            catch {UnityEngine.Object.DestroyImmediate(root);throw;}
        }

        private static float Surface(List<Bounds> loads,float x,float z)
        {
            // Fabric bridges neighbouring high cargo instead of following each box edge.
            float top=3.5f;
            foreach(var b in loads)
            {
                float dx=Mathf.Max(b.min.x-x,0,x-b.max.x);
                float dz=Mathf.Max(b.min.z-z,0,z-b.max.z);
                top=Mathf.Max(top,b.max.y+0.16f-0.68f*Mathf.Sqrt(dx*dx+dz*dz));
            }
            // Short overhang, with exposed side cargo. Keep the drape clear of the load.
            float edge=Mathf.Max(Mathf.Abs(x)-1.48f,0)*1.2f;
            float safe=2.8f;
            foreach(var b in loads)
                if(x>=b.min.x&&x<=b.max.x&&z>=b.min.z&&z<=b.max.z)safe=Mathf.Max(safe,b.max.y+0.10f);
            return Mathf.Max(safe,top-edge);
        }

        private static void AddMesh(Transform parent,string name,Mesh mesh,Material[] materials)
        {
            var go=new GameObject(name);go.transform.SetParent(parent,false);
            go.AddComponent<MeshFilter>().sharedMesh=mesh;
            go.AddComponent<MeshRenderer>().sharedMaterials=materials;
        }

        // Subdivide before bending so even a low-poly flat rug conforms to the pile.
        // Preserve all eight UV channels and vertex colours used by the source shader.
        private static Mesh Deform(Part part,Bounds bounds,Func<float,float,float,Vector3> shape)
        {
            var src=part.Mesh;
            var positions=src.vertices.Select(p=>part.Matrix.MultiplyPoint3x4(p)).ToList();
            var colors=src.colors.ToList();bool hasColors=colors.Count==positions.Count;
            var uv=new List<Vector4>[8];
            for(int c=0;c<8;c++){uv[c]=new List<Vector4>();src.GetUVs(c,uv[c]);}
            var submeshes=Enumerable.Range(0,src.subMeshCount).Select(i=>src.GetTriangles(i).ToList()).ToArray();
            for(int pass=0;pass<3&&positions.Count<12000;pass++)
            {
                var edges=new Dictionary<long,int>();
                Func<int,int,int> midpoint=(a,b)=>
                {
                    long key=((long)Math.Min(a,b)<<32)|(uint)Math.Max(a,b);int index;
                    if(edges.TryGetValue(key,out index))return index;
                    index=positions.Count;positions.Add((positions[a]+positions[b])*0.5f);
                    if(hasColors)colors.Add(Color.Lerp(colors[a],colors[b],0.5f));
                    for(int c=0;c<8;c++)if(uv[c].Count>0)uv[c].Add((uv[c][a]+uv[c][b])*0.5f);
                    edges[key]=index;return index;
                };
                for(int s=0;s<submeshes.Length;s++)
                {
                    var input=submeshes[s];var output=new List<int>(input.Count*4);
                    for(int t=0;t<input.Count;t+=3)
                    {
                        int a=input[t],b=input[t+1],c=input[t+2];
                        int ab=midpoint(a,b),bc=midpoint(b,c),ca=midpoint(c,a);
                        output.AddRange(new[]{a,ab,ca,ab,b,bc,ca,bc,c,ab,bc,ca});
                    }
                    submeshes[s]=output;
                }
            }
            for(int i=0;i<positions.Count;i++)
            {
                var p=positions[i];
                positions[i]=shape((p.x-bounds.min.x)/bounds.size.x,(p.z-bounds.min.z)/bounds.size.z,
                    bounds.size.y>0.001f?(p.y-bounds.min.y)/bounds.size.y:0);
            }
            var mesh=new Mesh{name="LoxWagon_DeformedLoxRug"};
            if(positions.Count>65535)mesh.indexFormat=UnityEngine.Rendering.IndexFormat.UInt32;
            mesh.SetVertices(positions);mesh.subMeshCount=submeshes.Length;
            if(hasColors)mesh.SetColors(colors);
            for(int c=0;c<8;c++)if(uv[c].Count==positions.Count)mesh.SetUVs(c,uv[c]);
            for(int s=0;s<submeshes.Length;s++)mesh.SetTriangles(submeshes[s],s,false);
            mesh.RecalculateNormals();
            if(uv[0].Count==positions.Count)mesh.RecalculateTangents();
            mesh.RecalculateBounds();return mesh;
        }

        private static Mesh Rope(List<Vector3> path,float radius)
        {
            const int sides=6;var vertices=new List<Vector3>();var uv=new List<Vector2>();var triangles=new List<int>();
            float length=0;
            for(int i=0;i<path.Count;i++)
            {
                if(i>0)length+=Vector3.Distance(path[i],path[i-1]);
                var tangent=(path[Mathf.Min(i+1,path.Count-1)]-path[Mathf.Max(i-1,0)]).normalized;
                var axis=Vector3.Cross(tangent,Vector3.forward).normalized;
                if(axis.sqrMagnitude<0.01f)axis=Vector3.Cross(tangent,Vector3.up).normalized;
                var other=Vector3.Cross(tangent,axis).normalized;
                for(int j=0;j<sides;j++)
                {
                    float angle=j*Mathf.PI*2/sides;
                    vertices.Add(path[i]+radius*(axis*Mathf.Cos(angle)+other*Mathf.Sin(angle)));
                    uv.Add(new Vector2(j/(float)sides,length*4));
                    if(i>0)
                    {
                        int a=(i-1)*sides+j,b=(i-1)*sides+(j+1)%sides,c=i*sides+j,d=i*sides+(j+1)%sides;
                        triangles.AddRange(new[]{a,b,c,b,d,c});
                    }
                }
            }
            var mesh=new Mesh{name="LoxWagon_RopeLashing"};mesh.SetVertices(vertices);mesh.SetUVs(0,uv);
            mesh.SetTriangles(triangles,0);mesh.RecalculateNormals();mesh.RecalculateBounds();return mesh;
        }
    }
}
