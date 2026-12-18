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

        // Measure each transverse strip in fabric metres, so the native rug
        // follows the shoulders rather than stretching vertically down them.
        private sealed class Strip
        {
            private readonly float[] distance=new float[25];
            internal Strip(Vector3[] cv,int row)
            {
                for(int i=1;i<25;i++)
                    distance[i]=distance[i-1]+Vector3.Distance(cv[row*25+i-1],cv[row*25+i]);
            }
            internal float Column(float across)
            {
                float d=across+distance[24]*.5f;
                if(d<0)return d/.135f;
                if(d>distance[24])return 24+(d-distance[24])/.135f;
                int i=1;
                while(i<24 && distance[i]<d)i++;
                return i-1+(d-distance[i-1])/(distance[i]-distance[i-1]);
            }
        }
        private static Strip[] rows;
        private static void PrepareSurface(Vector3[] cv)
        {
            rows=new Strip[49];
            for(int z=0;z<rows.Length;z++)rows[z]=new Strip(cv,z);
        }
        private static Vector3 SurfacePoint(Vector3[] cv,float across,float along)
        {
            float length=Mathf.Clamp(along,-2.295f,2.295f);
            float fz=(length+2.295f)*48/4.59f;
            int z=Mathf.Min((int)fz,47);
            float b=fz-z;
            float column=Mathf.Lerp(rows[z].Column(across),rows[z+1].Column(across),b);
            float fx=Mathf.Clamp(column,0,24);
            int x=Mathf.Min((int)fx,23);
            float a=fx-x;
            int i=z*25+x;
            var p=a+b<=1?cv[i]*(1-a-b)+cv[i+1]*a+cv[i+25]*b
                        :cv[i+26]*(a+b-1)+cv[i+25]*(1-a)+cv[i+1]*(1-b);
            // Beyond the final support the hide curls down under its own
            // weight. Keep the back hem above the rider and the sides
            // inside the rail wraps. No flat extension past the load.
            float end=Mathf.Abs(along-length),side=Mathf.Abs(column-fx)*.135f;
            float curl=1-Mathf.Exp(-end/.235f);
            float fold=1-Mathf.Exp(-side/.14f);
            p.z+=Mathf.Sign(along)*(.218f*curl+.026f*end);
            p.x+=Mathf.Sign(across)*(.094f*fold+.024f*side);
            p.y-=(end-.205f*curl)*(.61f+.065f*Mathf.Cos(7*across));
            p.y-=side*(.62f+.072f*Mathf.Sin(8*along+across));
            return p;
        }
        private static void Drape(Vector3[] cv,float across,float along,out Vector3 p,out Vector3 n)
        {
            p=SurfacePoint(cv,across,along);
            var a=SurfacePoint(cv,across+.01f,along)-SurfacePoint(cv,across-.01f,along);
            var b=SurfacePoint(cv,across,along+.01f)-SurfacePoint(cv,across,along-.01f);
            n=Vector3.Cross(b,a).normalized;if(n.y<0)n=-n;
        }
        private static Surface[] Warp(List<Part> parts,Mesh cover)
        {
            var points=parts.SelectMany(part=>part.Mesh.vertices.Select(p=>part.ToRug.MultiplyPoint3x4(p))).ToArray();
            var bounds=new Bounds(points[0],Vector3.zero);foreach(var p in points)bounds.Encapsulate(p);
            if(bounds.size.x<.2f||bounds.size.z<.2f||bounds.size.y>1f)throw new Exception("Unexpected rug orientation/thickness "+bounds);
            var cv=cover.vertices;var result=new List<Surface>();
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
            foreach(int row in CargoLayout.TieRows)distance=Mathf.Min(distance,Mathf.Abs(v-row/48f)*4.59f);
            // Keep the overlapping hides at distinct depths even under tension.
            float free=Mathf.SmoothStep(0,1,Mathf.Clamp01((distance-.065f)/.145f));
            return Mathf.Lerp(.007f+.15f*height,height,free);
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
                    const int cells=56;var verts=new List<Vector3>();var normals=new List<Vector3>();var uv=new List<Vector2>();var triangles=new List<int>();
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
