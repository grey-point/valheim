using System;
using System.Collections.Generic;
using System.Linq;
using UnityEngine;
using UnityEngine.Rendering;

namespace HaldorWagonMod
{
    internal static class WagonRugSurface
    {
        private sealed class Part
        {
            internal Mesh Mesh;
            internal Matrix4x4 ToRug;
            internal Material[] Materials;
        }
        private sealed class Surface
        {
            internal Mesh Mesh;
            internal Material[] Materials;
        }
        private static Surface[] cached;
        private static bool IsRug(GameObject p)
        {
            return p != null && (p.name == "rug_fur" || (p.GetComponent<Piece>() != null && p.GetComponent<Piece>().m_name == "$piece_rug_lox"));
        }
        internal static void Build(Renderer tarp)
        {
            if(tarp.transform.Find("NativeLoxFur")!=null)return;
            var cover=tarp.GetComponent<MeshFilter>().sharedMesh;
            if(cached==null)
            {
                var rugs=Resources.FindObjectsOfTypeAll<GameObject>().Where(IsRug).OrderBy(p=>p.name=="rug_fur"?0:1).ToArray();
                foreach(var rug in rugs)
                {
                    var renderers=rug.GetComponentsInChildren<MeshRenderer>(true);
                    // A nonempty LOD selection avoids drawing distant copies. An
                    // empty first LOD must not erase the full renderer collection.
                    var lod=rug.GetComponentInChildren<LODGroup>(true);
                    if(lod!=null)
                    {
                        var selected=lod.GetLODs().Select(l=>l.renderers.OfType<MeshRenderer>().Where(r=>r!=null).ToArray()).FirstOrDefault(a=>a.Length>0);
                        if(selected!=null)renderers=selected;
                    }
                    var parts=new List<Part>();bool unreadable=false;
                    foreach(var r in renderers)
                    {
                        var filter=r.GetComponent<MeshFilter>();if(filter==null||filter.sharedMesh==null)continue;
                        if(!r.sharedMaterials.Any(m=>m!=null && m.shader.name=="Custom/Rug"))continue;
                        var mesh=filter.sharedMesh;
                        HaldorWagonPlugin.Log.LogDebug("Lox rug surface source: "+rug.name+"/"+r.name+" mesh="+mesh.name+" vertices="+mesh.vertexCount+" readable="+mesh.isReadable+" bounds="+mesh.bounds);
                        if(!mesh.isReadable){unreadable=true;continue;}
                        parts.Add(new Part{Mesh=mesh,ToRug=rug.transform.worldToLocalMatrix*r.transform.localToWorldMatrix,Materials=r.sharedMaterials});
                    }
                    if(parts.Count==0||unreadable)continue;
                    try { cached=Warp(parts,cover); break; }
                    catch(Exception e){HaldorWagonPlugin.Log.LogWarning("Native rug mesh warp unavailable: "+e.Message);}
                }
                if(cached==null)cached=MaterialShells(cover,rugs);
            }
            if(cached==null||cached.Length==0)throw new Exception("No usable native lox rug surface; opaque backing retained");
            var root=new GameObject("NativeLoxFur");root.transform.SetParent(tarp.transform,false);
            for(int i=0;i<cached.Length;i++)
            {
                var go=new GameObject("RugSurface"+i);go.transform.SetParent(root.transform,false);
                go.AddComponent<MeshFilter>().sharedMesh=cached[i].Mesh;
                var r=go.AddComponent<MeshRenderer>();r.sharedMaterials=cached[i].Materials;
                r.shadowCastingMode=ShadowCastingMode.TwoSided;
            }
            HaldorWagonPlugin.Log.LogDebug("Native lox fur surface ready: "+cached.Length+" render parts; four proportionally scaled overlapping hides; original rug shader, alpha and normal maps retained");
        }

        // Exact interpolation of the accepted tarp triangles. Fur height follows
        // the outward normal; the original cover and its cargo clearance do not move.
        private static void Sample(Mesh cover,Vector3[] vertices,Vector3[] normals,float u,float v,out Vector3 p,out Vector3 n)
        {
            const int nx=24,nz=48;
            float fx=Mathf.Clamp01(u)*nx,fz=Mathf.Clamp01(v)*nz;
            int x=Mathf.Min((int)fx,nx-1),z=Mathf.Min((int)fz,nz-1);float a=fx-x,b=fz-z;
            int i=z*(nx+1)+x,j=i+nx+1;
            if(a+b<=1){p=vertices[i]*(1-a-b)+vertices[i+1]*a+vertices[j]*b;n=normals[i]*(1-a-b)+normals[i+1]*a+normals[j]*b;}
            else {p=vertices[j+1]*(a+b-1)+vertices[j]*(1-a)+vertices[i+1]*(1-b);n=normals[j+1]*(a+b-1)+normals[j]*(1-a)+normals[i+1]*(1-b);}
            n.Normalize();
        }
        // Intrinsic metres across the cover: follow arc length instead of
        // stretching a planar hide down a steep height-field slope.
        private sealed class ArcPath
        {
            internal Vector3[] Points;internal float[] Distances;
            internal ArcPath(Vector3[] points){Points=points;Distances=new float[points.Length];for(int i=1;i<points.Length;i++)Distances[i]=Distances[i-1]+Vector3.Distance(points[i-1],points[i]);}
            internal Vector3 At(float distance)
            {
                float target=distance+Distances[Distances.Length-1]*.5f;int i=1;
                while(i<Points.Length-1&&Distances[i]<target)i++;
                return Vector3.LerpUnclamped(Points[i-1],Points[i],(target-Distances[i-1])/(Distances[i]-Distances[i-1]));
            }
        }
        private static ArcPath[] rows,longitudes;
        internal static void PrepareSurface(Vector3[] cv)
        {
            rows=new ArcPath[49];var centre=new Vector3[49];
            for(int z=0;z<49;z++){var row=new Vector3[25];Array.Copy(cv,z*25,row,0,25);rows[z]=new ArcPath(row);centre[z]=row[12];}
            longitudes=new ArcPath[161];
            for(int x=0;x<161;x++){var path=new Vector3[49];for(int z=0;z<49;z++)path[z]=rows[z].At((x-80)*.05f);longitudes[x]=new ArcPath(path);}
        }
        private static Vector3 SurfacePoint(Vector3[] cv,float across,float along)
        {
            float f=across/.05f+80;int x=Mathf.Clamp(Mathf.FloorToInt(f),0,159);
            float core=Mathf.Clamp(along,-1.9f,1.9f),overhang=along-core;
            // Free ends bridge the sharp front/rear shoulder rather than stretching into it.
            var p=Vector3.LerpUnclamped(longitudes[x].At(core),longitudes[x+1].At(core),f-x)
                +new Vector3(0,-Mathf.Abs(overhang)*.25f,overhang*.968246f);
            if(p.x>=-1.62f&&p.x<=1.62f&&p.z>=-1.73f&&p.z<=2.86f)
            {
                float fx=(p.x+1.62f)/3.24f*24,fz=(p.z+1.73f)/4.59f*48;
                int ix=Mathf.Min((int)fx,23),iz=Mathf.Min((int)fz,47);float a=fx-ix,b=fz-iz;int i=iz*25+ix;
                float height=a+b<=1?cv[i].y*(1-a-b)+cv[i+1].y*a+cv[i+25].y*b:cv[i+26].y*(a+b-1)+cv[i+25].y*(1-a)+cv[i+1].y*(1-b);
                p.y=Mathf.Max(p.y,height+.003f);
            }
            return p;
        }
        private static void Drape(Vector3[] cv,float across,float along,out Vector3 p,out Vector3 n)
        {
            p=SurfacePoint(cv,across,along);
            var a=SurfacePoint(cv,across+.01f,along)-SurfacePoint(cv,across-.01f,along);
            var b=SurfacePoint(cv,across,along+.01f)-SurfacePoint(cv,across,along-.01f);
            n=Vector3.Cross(b,a).normalized;if(n.y<0)n=-n;
        }
        internal static Vector3 LashingPoint(Vector3[] cv,Vector3 target)
        {
            float s=target.x,t=target.z-.565f;
            for(int i=0;i<10;i++)
            {
                var p=SurfacePoint(cv,s,t);var ds=(SurfacePoint(cv,s+.002f,t)-p)/.002f;var dt=(SurfacePoint(cv,s,t+.002f)-p)/.002f;
                float dx=target.x-p.x,dz=target.z-p.z,det=ds.x*dt.z-dt.x*ds.z;
                if(Mathf.Abs(det)<.001f)break;
                s+=Mathf.Clamp((dx*dt.z-dz*dt.x)/det,-.5f,.5f);t+=Mathf.Clamp((dz*ds.x-dx*ds.z)/det,-.5f,.5f);
            }
            Vector3 point,normal;Drape(cv,s,t,out point,out normal);return point+normal*.028f;
        }
        private static Surface[] Warp(List<Part> parts,Mesh cover)
        {
            var points=parts.SelectMany(part=>part.Mesh.vertices.Select(p=>part.ToRug.MultiplyPoint3x4(p))).ToArray();
            var bounds=new Bounds(points[0],Vector3.zero);foreach(var p in points)bounds.Encapsulate(p);
            if(bounds.size.x<.2f||bounds.size.z<.2f||bounds.size.y>1f)throw new Exception("Unexpected rug orientation/thickness "+bounds);
            var cv=cover.vertices;var cn=cover.normals;var result=new List<Surface>();
            PrepareSurface(cv);
            float uniformScale=3.75f/Mathf.Max(bounds.size.x,bounds.size.z);
            for(int hide=0;hide<4;hide++)
            foreach(var part in parts)
            {
                var source=part.Mesh;var sv=source.vertices;var su=source.uv;var sc=source.colors;
                if(su.Length!=sv.Length)throw new Exception("Rug has no primary UVs");
                var vv=new List<Vector3>();var nn=new List<Vector3>();var uv=new List<Vector2>();var colors=new List<Color>();var triangles=new List<int>[source.subMeshCount];
                for(int sub=0;sub<source.subMeshCount;sub++)
                {
                    triangles[sub]=new List<int>();var indices=source.GetTriangles(sub);
                    for(int t=0;t<indices.Length;t+=3)
                    {
                        int ia=indices[t],ib=indices[t+1],ic=indices[t+2];
                        var a=part.ToRug.MultiplyPoint3x4(sv[ia]);var b=part.ToRug.MultiplyPoint3x4(sv[ib]);var c=part.ToRug.MultiplyPoint3x4(sv[ic]);
                        int steps=Mathf.Clamp(Mathf.CeilToInt(Mathf.Max((a-b).magnitude,(a-c).magnitude,(b-c).magnitude)*uniformScale/.13f),1,48);
                        var grid=new Dictionary<int,int>();
                        for(int row=0;row<=steps;row++)for(int col=0;col<=steps-row;col++)
                        {
                            float wb=row/(float)steps,wc=col/(float)steps,wa=1-wb-wc;
                            var q=a*wa+b*wb+c*wc;
                            float[] angles={-12,15,10,-17};
                            Vector2[] centres={new Vector2(-.72f,-.82f),new Vector2(.73f,-.74f),new Vector2(-.71f,.92f),new Vector2(.74f,.98f)};
                            var local=new Vector2(q.x-bounds.center.x,q.z-bounds.center.z)*uniformScale;
                            float angle=angles[hide]*Mathf.Deg2Rad;
                            var at=new Vector2(local.x*Mathf.Cos(angle)-local.y*Mathf.Sin(angle),local.x*Mathf.Sin(angle)+local.y*Mathf.Cos(angle))+centres[hide];
                            Vector3 p,n;Drape(cv,at.x,at.y,out p,out n);
                            float h=CompressedHeight((p.z+1.73f)/4.59f,Mathf.Clamp(q.y-bounds.min.y,0,.30f)*uniformScale+.014f+hide*.009f);
                            grid[row*100+col]=vv.Count;vv.Add(p+n*h);nn.Add(n);
                            uv.Add(su[ia]*wa+su[ib]*wb+su[ic]*wc);
                            colors.Add(sc.Length==sv.Length?sc[ia]*wa+sc[ib]*wb+sc[ic]*wc:Color.white);
                        }
                        for(int row=0;row<steps;row++)for(int col=0;col<steps-row;col++)
                        {
                            triangles[sub].AddRange(new[]{grid[row*100+col],grid[(row+1)*100+col],grid[row*100+col+1]});
                            if(col+row<steps-1)triangles[sub].AddRange(new[]{grid[(row+1)*100+col],grid[(row+1)*100+col+1],grid[row*100+col+1]});
                        }
                    }
                }
                if(vv.Count>500000)throw new Exception("Rug tessellation exceeds budget");
                var mesh=new Mesh{name="LoxWagon_NativeRugWarp_Hide"+hide,indexFormat=IndexFormat.UInt32};mesh.SetVertices(vv);mesh.SetNormals(nn);mesh.SetUVs(0,uv);mesh.SetColors(colors);mesh.subMeshCount=triangles.Length;
                for(int s=0;s<triangles.Length;s++)mesh.SetTriangles(triangles[s],s,false);
                mesh.RecalculateTangents();mesh.RecalculateBounds();
                result.Add(new Surface{Mesh=mesh,Materials=part.Materials.Select(m=>m==null?null:new Material(m)).ToArray()});
                HaldorWagonPlugin.Log.LogDebug("Lox rug native geometry warped: "+source.name+" -> "+vv.Count+" vertices; source thickness="+bounds.size.y);
            }
            return result.ToArray();
        }
        private static float CompressedHeight(float v,float height)
        {
            float distance=100f;
            foreach(int row in new[]{3,17,32,45})distance=Mathf.Min(distance,Mathf.Abs(v-row/48f)*4.59f);
            return Mathf.Lerp(.004f,height,Mathf.Clamp01((distance-.04f)/.09f));
        }
        // Runtime rug meshes are GPU-only in the tested game build. Recreate
        // the surface using the original complete alpha/normal-map materials.
        // No native mesh vertices or indices are read by this path.
        private static Surface[] MaterialShells(Mesh cover,GameObject[] rugs)
        {
            var candidates=rugs.SelectMany(p=>p.GetComponentsInChildren<Renderer>(true))
                .SelectMany(r=>r.sharedMaterials).Concat(Resources.FindObjectsOfTypeAll<Material>())
                .Where(m=>m!=null&&m.shader!=null&&m.shader.name=="Custom/Rug").Distinct().ToArray();
            var result=new List<Surface>();var cv=cover.vertices;PrepareSurface(cv);
            float[] angles={-12,15,10,-17};
            Vector2[] centres={new Vector2(-.72f,-.82f),new Vector2(.73f,-.74f),new Vector2(-.71f,.92f),new Vector2(.74f,.98f)};
            foreach(var name in new[]{"rug_fur","rug_fur_l2"})
            {
                var donor=candidates.FirstOrDefault(m=>m.name==name||m.name.StartsWith(name+" ("));
                if(donor==null){HaldorWagonPlugin.Log.LogWarning("Lox hide layer not found: "+name);continue;}
                for(int hide=0;hide<4;hide++)
                {
                    const int cells=32;var verts=new List<Vector3>();var normals=new List<Vector3>();var uv=new List<Vector2>();var triangles=new List<int>();
                    float angle=angles[hide]*Mathf.Deg2Rad;
                    for(int z=0;z<=cells;z++)for(int x=0;x<=cells;x++)
                    {
                        float u=x/(float)cells,v=z/(float)cells;
                        var local=new Vector2(u-.5f,v-.5f)*3.75f;
                        var at=new Vector2(local.x*Mathf.Cos(angle)-local.y*Mathf.Sin(angle),local.x*Mathf.Sin(angle)+local.y*Mathf.Cos(angle))+centres[hide];
                        Vector3 p,n;Drape(cv,at.x,at.y,out p,out n);
                        float height=CompressedHeight((p.z+1.73f)/4.59f,(name=="rug_fur"?.025f:.075f)+hide*.009f);
                        verts.Add(p+n*height);normals.Add(n);uv.Add(new Vector2(u,v));
                        if(x<cells&&z<cells){int i=z*(cells+1)+x,j=i+cells+1;triangles.AddRange(new[]{i,j,i+1,i+1,j,j+1,i+1,j,i,j+1,j,i+1});}
                    }
                    var mesh=new Mesh{name="LoxWagon_RugMaterial_"+name+"_"+hide};
                    mesh.SetVertices(verts);mesh.SetNormals(normals);mesh.SetUVs(0,uv);mesh.SetTriangles(triangles,0);
                    mesh.colors=Enumerable.Repeat(Color.white,verts.Count).ToArray();mesh.RecalculateTangents();mesh.RecalculateBounds();
                    result.Add(new Surface{Mesh=mesh,Materials=new[]{new Material(donor)}});
                }
                HaldorWagonPlugin.Log.LogDebug("Lox hides: GPU-only compatible layer "+name+"; four hides; shader="+donor.shader.name);
            }
            if(result.Count==0)throw new Exception("Native rug materials not available yet");
            return result.ToArray();
        }
    }
}
