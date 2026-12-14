using System;
using System.Collections.Generic;
using System.Linq;
using UnityEngine;
using UnityEngine.Rendering;

namespace HaldorWagonMod
{
    // A render-only, attribute-preserving read of a native asset. GPU buffers
    // cover meshes whose CPU read/write flag is disabled in the shipped game.
    internal struct NomadVertex
    {
        internal Vector3 Position,Normal;
        internal Vector2 UV,UV2;
        internal Color Color;
        internal Vector4 Tangent;
        internal static NomadVertex Lerp(NomadVertex a,NomadVertex b,float t)
        {
            return new NomadVertex{Position=Vector3.Lerp(a.Position,b.Position,t),Normal=Vector3.Lerp(a.Normal,b.Normal,t).normalized,
                UV=Vector2.Lerp(a.UV,b.UV,t),UV2=Vector2.Lerp(a.UV2,b.UV2,t),Color=Color.Lerp(a.Color,b.Color,t),Tangent=Vector4.Lerp(a.Tangent,b.Tangent,t)};
        }
    }
    internal sealed class NomadTriangle
    {
        internal NomadVertex A,B,C;
        internal Material Material;
        internal IEnumerable<NomadVertex> Vertices {get{return new[]{A,B,C};}}
    }
    internal sealed class NomadMeshIsland
    {
        internal List<NomadTriangle> Triangles=new List<NomadTriangle>();
        internal Bounds Bounds;
    }
    internal static class NomadNativeMesh
    {
        internal static List<NomadTriangle> Read(GameObject source,bool bannerOnly=false)
        {
            var result=new List<NomadTriangle>();
            foreach(var renderer in ExpeditionDonors.SelectRenderers(source,false,bannerOnly))
            {
                Mesh mesh=null;bool temporary=false;
                try
                {
                    var skin=renderer as SkinnedMeshRenderer;
                    if(skin!=null){mesh=new Mesh();skin.BakeMesh(mesh,false);temporary=true;}
                    else {var filter=renderer.GetComponent<MeshFilter>();if(filter!=null)mesh=filter.sharedMesh;}
                    if(mesh==null||mesh.vertexCount==0)continue;
                    var matrix=source.transform.worldToLocalMatrix*renderer.transform.localToWorldMatrix;
                    var normalMatrix=matrix.inverse.transpose;
                    var buffers=new Dictionary<int,byte[]>();
                    Func<VertexAttribute,int,float[]> read=(attr,n)=>mesh.HasVertexAttribute(attr)?NomadWoodTexture.Attribute(mesh,attr,n,buffers):null;
                    Vector3[] positions=null,normals=null;Vector2[] uv=null,uv2=null;Color[] colors=null;Vector4[] tangents=null;
                    float[] p=null,nr=null,u=null,u2=null,col=null,tan=null;
                    if(mesh.isReadable){positions=mesh.vertices;normals=mesh.normals;uv=mesh.uv;uv2=mesh.uv2;colors=mesh.colors;tangents=mesh.tangents;}
                    else {p=read(VertexAttribute.Position,3);nr=read(VertexAttribute.Normal,3);u=read(VertexAttribute.TexCoord0,2);u2=read(VertexAttribute.TexCoord1,2);col=read(VertexAttribute.Color,4);tan=read(VertexAttribute.Tangent,4);}
                    var vertices=new NomadVertex[mesh.vertexCount];
                    for(int i=0;i<vertices.Length;i++)
                    {
                        var v=new NomadVertex();
                        v.Position=matrix.MultiplyPoint3x4(positions!=null?positions[i]:new Vector3(p[i*3],p[i*3+1],p[i*3+2]));
                        v.Normal=normalMatrix.MultiplyVector(normals!=null&&normals.Length>i?normals[i]:nr!=null?new Vector3(nr[i*3],nr[i*3+1],nr[i*3+2]):Vector3.up).normalized;
                        v.UV=uv!=null&&uv.Length>i?uv[i]:u!=null?new Vector2(u[i*2],u[i*2+1]):Vector2.zero;
                        v.UV2=uv2!=null&&uv2.Length>i?uv2[i]:u2!=null?new Vector2(u2[i*2],u2[i*2+1]):Vector2.zero;
                        v.Color=colors!=null&&colors.Length>i?colors[i]:col!=null?new Color(col[i*4],col[i*4+1],col[i*4+2],col[i*4+3]):Color.white;
                        var tangent=tangents!=null&&tangents.Length>i?tangents[i]:tan!=null?new Vector4(tan[i*4],tan[i*4+1],tan[i*4+2],tan[i*4+3]):new Vector4(1,0,0,1);
                        var direction=matrix.MultiplyVector(new Vector3(tangent.x,tangent.y,tangent.z)).normalized;
                        v.Tangent=new Vector4(direction.x,direction.y,direction.z,tangent.w*(matrix.determinant<0?-1:1));vertices[i]=v;
                    }
                    byte[] indexBytes=null;
                    if(!mesh.isReadable)using(var buffer=mesh.GetIndexBuffer()){
                        if(buffer==null||buffer.count*buffer.stride>8388608)throw new InvalidOperationException("Native index buffer unavailable or too large");
                        indexBytes=new byte[buffer.count*buffer.stride];buffer.GetData(indexBytes);
                    }
                    var materials=renderer.sharedMaterials;
                    for(int sub=0;sub<mesh.subMeshCount;sub++)
                    {
                        if(sub>=materials.Length||!ExpeditionDonors.IsSurface(materials[sub]))continue;
                        if(bannerOnly&&materials[sub].name.IndexOf("banner",StringComparison.OrdinalIgnoreCase)<0&&materials[sub].shader.name.IndexOf("cloth",StringComparison.OrdinalIgnoreCase)<0)continue;
                        var desc=mesh.GetSubMesh(sub);if(desc.topology!=MeshTopology.Triangles)continue;
                        var indices=mesh.isReadable?mesh.GetIndices(sub):new int[desc.indexCount];
                        if(indexBytes!=null)for(int j=0;j<indices.Length;j++)indices[j]=(mesh.indexFormat==IndexFormat.UInt16?BitConverter.ToUInt16(indexBytes,(desc.indexStart+j)*2):(int)BitConverter.ToUInt32(indexBytes,(desc.indexStart+j)*4))+desc.baseVertex;
                        for(int j=0;j+2<indices.Length;j+=3){
                            NomadVertex a=vertices[indices[j]],b=vertices[indices[j+1]],c=vertices[indices[j+2]];
                            if(matrix.determinant<0){var swap=b;b=c;c=swap;}
                            if(Vector3.Cross(b.Position-a.Position,c.Position-a.Position).sqrMagnitude<1e-14f)continue;
                            result.Add(new NomadTriangle{A=a,B=b,C=c,Material=materials[sub]});
                        }
                    }
                }
                finally{if(temporary&&mesh!=null)UnityEngine.Object.DestroyImmediate(mesh);}
            }
            return result;
        }
        internal static Bounds Bounds(IEnumerable<NomadTriangle> triangles)
        {
            var result=new Bounds();bool first=true;
            foreach(var t in triangles)foreach(var v in t.Vertices){if(first){result=new Bounds(v.Position,Vector3.zero);first=false;}else result.Encapsulate(v.Position);}return result;
        }
        internal static List<NomadTriangle> ClipBelow(IEnumerable<NomadTriangle> input,float height)
        {
            var result=new List<NomadTriangle>();
            foreach(var t in input){
                var source=new[]{t.A,t.B,t.C};var polygon=new List<NomadVertex>();
                for(int i=0;i<3;i++){
                    var a=source[i];var b=source[(i+1)%3];bool inside=a.Position.y<=height,next=b.Position.y<=height;
                    if(inside)polygon.Add(a);
                    if(inside!=next)polygon.Add(NomadVertex.Lerp(a,b,(height-a.Position.y)/(b.Position.y-a.Position.y)));
                }
                for(int i=1;i+1<polygon.Count;i++)result.Add(new NomadTriangle{A=polygon[0],B=polygon[i],C=polygon[i+1],Material=t.Material});
            }return result;
        }
        internal static List<NomadMeshIsland> Islands(List<NomadTriangle> triangles)
        {
            var parent=Enumerable.Range(0,triangles.Count).ToArray();var points=new Dictionary<Vector3Int,int>();
            Func<int,int> root=null;root=i=>parent[i]==i?i:(parent[i]=root(parent[i]));
            for(int i=0;i<triangles.Count;i++)foreach(var v in triangles[i].Vertices){
                var k=new Vector3Int(Mathf.RoundToInt(v.Position.x*10000),Mathf.RoundToInt(v.Position.y*10000),Mathf.RoundToInt(v.Position.z*10000));int previous;
                if(points.TryGetValue(k,out previous))parent[root(i)]=root(previous);else points[k]=i;
            }
            var groups=new Dictionary<int,NomadMeshIsland>();
            for(int i=0;i<triangles.Count;i++){int id=root(i);NomadMeshIsland island;if(!groups.TryGetValue(id,out island)){island=new NomadMeshIsland();groups[id]=island;}island.Triangles.Add(triangles[i]);}
            foreach(var q in groups.Values)q.Bounds=Bounds(q.Triangles);return groups.Values.ToList();
        }
        internal static GameObject Render(Transform parent,string name,List<NomadTriangle> triangles,Func<Vector3,Vector3> position=null)
        {
            var go=ExpeditionGeometry.New(parent,name);var materials=triangles.Select(t=>t.Material).Distinct().ToArray();
            var vertices=new List<Vector3>();var normals=new List<Vector3>();var uv=new List<Vector2>();var uv2=new List<Vector2>();var colors=new List<Color>();var tangents=new List<Vector4>();
            var indices=materials.Select(m=>new List<int>()).ToArray();
            foreach(var t in triangles){var list=indices[Array.IndexOf(materials,t.Material)];foreach(var v in t.Vertices){list.Add(vertices.Count);vertices.Add(position!=null?position(v.Position):v.Position);normals.Add(v.Normal);uv.Add(v.UV);uv2.Add(v.UV2);colors.Add(v.Color);tangents.Add(v.Tangent);}}
            var mesh=new Mesh{name=name,indexFormat=vertices.Count>65535?IndexFormat.UInt32:IndexFormat.UInt16};
            mesh.SetVertices(vertices);mesh.SetNormals(normals);mesh.SetUVs(0,uv);mesh.SetUVs(1,uv2);mesh.SetColors(colors);mesh.SetTangents(tangents);mesh.subMeshCount=materials.Length;
            for(int i=0;i<indices.Length;i++)mesh.SetTriangles(indices[i],i);mesh.RecalculateBounds();
            go.AddComponent<MeshFilter>().sharedMesh=mesh;go.AddComponent<MeshRenderer>().sharedMaterials=materials;return go;
        }
    }
}
