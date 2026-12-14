using System;
using System.Collections.Generic;
using System.Linq;
using UnityEngine;

namespace HaldorWagonMod
{
    internal static class NomadBanner
    {
        private sealed class Mask
        {
            internal Color[] Pixels;
            internal Vector2 Scale,Offset;
            internal float Cutoff;
            internal float Alpha(Vector2 uv){uv=Vector2.Scale(uv,Scale)+Offset;int x=Mathf.Clamp(Mathf.FloorToInt(Mathf.Repeat(uv.x,1)*256),0,255),y=Mathf.Clamp(Mathf.FloorToInt(Mathf.Repeat(uv.y,1)*256),0,255);return Pixels[y*256+x].a;}
        }
        private static Mask ReadMask(Material material)
        {
            if(!material.HasProperty("_MainTex")||material.mainTexture==null)return null;
            var previous=RenderTexture.active;var rt=RenderTexture.GetTemporary(256,256,0,RenderTextureFormat.ARGB32);Texture2D texture=null;
            try{
                Graphics.Blit(material.mainTexture,rt);RenderTexture.active=rt;texture=new Texture2D(256,256,TextureFormat.RGBA32,false);texture.ReadPixels(new Rect(0,0,256,256),0,0);texture.Apply(false,false);
                return new Mask{Pixels=texture.GetPixels(),Scale=material.mainTextureScale,Offset=material.mainTextureOffset,Cutoff=material.HasProperty("_Cutoff")?material.GetFloat("_Cutoff"):.5f};
            }finally{RenderTexture.active=previous;RenderTexture.ReleaseTemporary(rt);if(texture!=null)UnityEngine.Object.DestroyImmediate(texture);}
        }
        internal static List<NomadTriangle> Orient(List<NomadTriangle> triangles)
        {
            // Native banner prefabs can face along X. Work in a cloth XY plane
            // before checking its width or finding the edge below the eyelets.
            var bounds=NomadNativeMesh.Bounds(triangles);
            if(bounds.size.x>=bounds.size.z)return triangles;
            Func<Vector3,Vector3> turn=v=>new Vector3(v.z,v.y,-v.x);
            Func<NomadVertex,NomadVertex> rotate=v=>{
                v.Position=turn(v.Position);v.Normal=turn(v.Normal);
                var t=turn(new Vector3(v.Tangent.x,v.Tangent.y,v.Tangent.z));
                v.Tangent=new Vector4(t.x,t.y,t.z,v.Tangent.w);return v;
            };
            return triangles.Select(t=>new NomadTriangle{A=rotate(t.A),B=rotate(t.B),C=rotate(t.C),Material=t.Material}).ToList();
        }
        internal static float FindBodyTop(List<NomadTriangle> triangles,Bounds bounds,Func<NomadTriangle,Vector2,bool> opaqueAt)
        {
            int consecutive=0;
            // Find the first continuous opaque band beneath the tabs/eyelets.
            // This handles alpha-cutout holes as well as actual mesh openings.
            for(int row=1;row<=48;row++){
                float y=bounds.max.y-bounds.size.y*row/128f;int opaque=0;
                for(int sample=0;sample<40;sample++){
                    float x=Mathf.Lerp(bounds.min.x,bounds.max.x,.025f+.95f*(sample+.5f)/40);bool found=false;
                    foreach(var triangle in triangles){
                        var a=triangle.A.Position;var b=triangle.B.Position;var c=triangle.C.Position;
                        float den=(b.y-c.y)*(a.x-c.x)+(c.x-b.x)*(a.y-c.y);if(Mathf.Abs(den)<1e-9f)continue;
                        float u=((b.y-c.y)*(x-c.x)+(c.x-b.x)*(y-c.y))/den,v=((c.y-a.y)*(x-c.x)+(a.x-c.x)*(y-c.y))/den,w=1-u-v;
                        if(u<-.0001f||v<-.0001f||w<-.0001f)continue;
                        var uv=triangle.A.UV*u+triangle.B.UV*v+triangle.C.UV*w;
                        if(opaqueAt(triangle,uv)){found=true;break;}
                    }
                    if(found)opaque++;
                }
                consecutive=opaque>=39?consecutive+1:0;
                if(consecutive>=3)return y;
            }
            // A decorative alpha pattern must not remove an entire style from
            // the selector. Trim the stock tab zone if no solid band is found.
            return bounds.max.y-bounds.size.y*.12f;
        }
        private static float BodyTop(List<NomadTriangle> triangles,Bounds bounds)
        {
            var masks=new Dictionary<Material,Mask>();
            foreach(var m in triangles.Select(t=>t.Material).Distinct()){
                try{masks[m]=ReadMask(m);}
                catch(Exception e){masks[m]=null;HaldorWagonPlugin.Log.LogWarning("Nomad banner alpha read failed; using mesh edge: "+e.Message);}
            }
            return FindBodyTop(triangles,bounds,(t,uv)=>masks[t.Material]==null||masks[t.Material].Alpha(uv)>=Mathf.Max(.5f,masks[t.Material].Cutoff));
        }
        internal static GameObject Build(Transform parent,GameObject source,Vector3 top,Vector3 size,out string reason)
        {
            reason=null;GameObject result=null;
            try{
                var original=Orient(NomadNativeMesh.Read(source,true));var bounds=NomadNativeMesh.Bounds(original);
                if(original.Count==0||bounds.size.x<.01f||bounds.size.y<.01f)throw new InvalidOperationException("native banner cloth unavailable");
                float cut=BodyTop(original,bounds);var triangles=NomadNativeMesh.ClipBelow(original,cut);var cloth=NomadNativeMesh.Bounds(triangles);
                float scale=Mathf.Min(size.x/cloth.size.x,size.y/cloth.size.y),width=cloth.size.x*scale;
                result=NomadNativeMesh.Render(parent,source.name,triangles,v=>new Vector3((v.x-cloth.center.x)*scale,(v.y-cloth.max.y)*scale,(v.z-cloth.center.z)*scale));
                result.transform.localRotation=Quaternion.Euler(0,-90,0);
                // The aft cloth edge meets the tip, even if the donor aspect ratio
                // leaves unused width in the requested fitting envelope.
                result.transform.localPosition=new Vector3(top.x,top.y,top.z+size.x*.5f-width*.5f);
                var mesh=result.GetComponent<MeshFilter>().sharedMesh;
                var upper=original.SelectMany(t=>t.Vertices).Where(v=>v.Position.y>=bounds.max.y-bounds.size.y*.005f).ToArray();
                if(upper.Length>0){
                    var pinUV=upper.Aggregate(Vector2.zero,(a,v)=>a+v.UV2)/upper.Length;
                    var pinColor=upper.Aggregate(new Color(0,0,0,0),(a,v)=>a+v.Color)/upper.Length;
                    var uv=mesh.uv2;var colors=mesh.colors;var vertices=mesh.vertices;
                    for(int i=0;i<vertices.Length;i++){float blend=Mathf.Clamp01(-vertices[i].y/.075f);uv[i]=Vector2.Lerp(pinUV,uv[i],blend);colors[i]=Color.Lerp(pinColor,colors[i],blend);}
                    mesh.uv2=uv;mesh.colors=colors;
                }
                result.AddComponent<NomadBannerGravity>();
                HaldorWagonPlugin.Log.LogDebug("Nomad banner "+source.name+": continuous cloth edge at "+((bounds.max.y-cut)/bounds.size.y).ToString("P0")+" below native top; gravity enabled");
                return result;
            }catch(Exception e){if(result!=null)UnityEngine.Object.DestroyImmediate(result);reason=e.Message;return null;}
        }
    }

    // Every vertical column hangs in world gravity; the entire top edge remains
    // on its tilted pole. The native shader still provides wind and cloth ripples.
    [DefaultExecutionOrder(90)]
    public sealed class NomadBannerGravity : MonoBehaviour
    {
        internal static Vector3 DeformVertex(Vector3 rest,Vector3 down){return new Vector3(rest.x,0,rest.z)+down*(-rest.y);}
        private Mesh mesh;
        private Vector3[] rest,vertices;
        private Rigidbody body;
        private Vector3 lastVelocity,acceleration,direction,directionSpeed,lastPosition;
        private bool initialized;
        private void Start(){mesh=GetComponent<MeshFilter>().mesh;mesh.MarkDynamic();rest=mesh.vertices;vertices=new Vector3[rest.Length];body=GetComponentInParent<Rigidbody>();}
        private void OnEnable(){initialized=false;}
        private void LateUpdate()
        {
            if(mesh==null)return;float dt=Time.deltaTime;if(dt<=0)return;
            var position=transform.position;var velocity=body!=null&&!body.isKinematic?body.GetPointVelocity(position):(initialized?(position-lastPosition)/dt:Vector3.zero);
            if(!initialized||dt>.2f||(position-lastPosition).sqrMagnitude>16){direction=Physics.gravity.normalized;directionSpeed=acceleration=Vector3.zero;lastVelocity=velocity;initialized=true;}
            acceleration=Vector3.Lerp(acceleration,Vector3.ClampMagnitude((velocity-lastVelocity)/Mathf.Max(.001f,dt),12),1-Mathf.Exp(-7*dt));
            var target=(Physics.gravity-acceleration*.8f).normalized;
            direction=Vector3.SmoothDamp(direction,target,ref directionSpeed,.22f,20,Mathf.Min(dt,.1f)).normalized;
            var down=transform.InverseTransformDirection(direction).normalized;
            for(int i=0;i<rest.Length;i++)vertices[i]=DeformVertex(rest[i],down);
            mesh.vertices=vertices;mesh.RecalculateNormals();mesh.RecalculateTangents();mesh.RecalculateBounds();
            var bounds=mesh.bounds;bounds.Expand(.45f);mesh.bounds=bounds;
            lastVelocity=velocity;lastPosition=position;
        }
        private void OnDestroy(){if(mesh!=null)Destroy(mesh);}
    }
}
