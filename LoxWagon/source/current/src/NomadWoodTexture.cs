using System;
using System.Collections.Generic;
using System.Linq;
using UnityEngine;
using UnityEngine.Rendering;

namespace HaldorWagonMod
{
    // Core Wood uses a texture atlas. Identify the cylindrical side UVs from
    // the native log, then tile that bark region along the authored hoops.
    // Reading is confined to prefab construction, never the per-frame path.
    internal static class NomadWoodTexture
    {
        internal static Material Create(Material fallback,out bool lengthIsU,out float logLength)
        {
            lengthIsU=false;logLength=2f;
            if(SystemInfo.graphicsDeviceType==GraphicsDeviceType.Null)return fallback;
            var donor=ExpeditionGeometry.Find("wood_pole_log","wood_pole_log_4");
            if(donor==null)return fallback;
            foreach(var renderer in ExpeditionDonors.SelectRenderers(donor))
            {
                var filter=renderer.GetComponent<MeshFilter>();if(filter==null||filter.sharedMesh==null)continue;
                try
                {
                    var mesh=filter.sharedMesh;var buffers=new Dictionary<int,byte[]>();
                    var positions=Attribute(mesh,VertexAttribute.Position,3,buffers);
                    var normals=Attribute(mesh,VertexAttribute.Normal,3,buffers);
                    var uv=Attribute(mesh,VertexAttribute.TexCoord0,2,buffers);
                    int axis=0;var size=mesh.bounds.size;if(size.y>size.x)axis=1;if(size.z>size[axis])axis=2;
                    float minU=float.PositiveInfinity,minV=minU,maxU=float.NegativeInfinity,maxV=maxU;
                    var sides=new List<int>();
                    for(int i=0;i<mesh.vertexCount;i++)
                    {
                        var n=new Vector3(normals[i*3],normals[i*3+1],normals[i*3+2]);
                        if(n.sqrMagnitude<.25f||Mathf.Abs(n.normalized[axis])>.55f)continue;
                        sides.Add(i);minU=Mathf.Min(minU,uv[i*2]);maxU=Mathf.Max(maxU,uv[i*2]);
                        minV=Mathf.Min(minV,uv[i*2+1]);maxV=Mathf.Max(maxV,uv[i*2+1]);
                    }
                    if(sides.Count<6||maxU-minU<.01f||maxV-minV<.01f)throw new InvalidOperationException("Native bark UVs were empty or degenerate");
                    double meanP=sides.Average(i=>(double)positions[i*3+axis]),meanU=sides.Average(i=>(double)uv[i*2]),meanV=sides.Average(i=>(double)uv[i*2+1]);
                    double covU=0,covV=0;foreach(int i in sides){double d=positions[i*3+axis]-meanP;covU+=d*(uv[i*2]-meanU);covV+=d*(uv[i*2+1]-meanV);}
                    lengthIsU=Math.Abs(covU)>Math.Abs(covV);logLength=size[axis];
                    var source=renderer.sharedMaterials.First(ExpeditionDonors.IsSurface);
                    var material=new Material(source){name="Nomad_NativeCoreWoodBark"};
                    // A small inset keeps neighboring end-grain tiles out of mipmaps.
                    var rect=new Rect(minU+(maxU-minU)*.006f,minV+(maxV-minV)*.006f,(maxU-minU)*.988f,(maxV-minV)*.988f);
                    bool albedo=false;
                    foreach(var property in new[]{"_MainTex","_BumpMap","_MetallicGlossMap"})
                    {
                        if(!source.HasProperty(property)||source.GetTexture(property)==null)continue;
                        var scale=source.GetTextureScale(property);var offset=source.GetTextureOffset(property);
                        var crop=new Rect(rect.x*scale.x+offset.x,rect.y*scale.y+offset.y,rect.width*scale.x,rect.height*scale.y);
                        material.SetTexture(property,Crop(source.GetTexture(property),crop,property!="_MainTex",material.name+property));
                        material.SetTextureScale(property,Vector2.one);material.SetTextureOffset(property,Vector2.zero);
                        if(property=="_MainTex")albedo=true;
                    }
                    if(!albedo)throw new InvalidOperationException("Native Core Wood albedo unavailable");
                    HaldorWagonPlugin.Log.LogDebug("Nomad bark atlas: "+source.name+" UV="+rect+" grain="+(lengthIsU?"U":"V")+" length="+logLength+"m; source readable="+mesh.isReadable);
                    return material;
                }
                catch(Exception e){HaldorWagonPlugin.Log.LogWarning("Nomad Core Wood UV extraction: "+e.Message);}
            }
            HaldorWagonPlugin.Log.LogWarning("Nomad retained native Core Wood material; bark atlas extraction did not succeed.");
            lengthIsU=false;logLength=2f;
            return fallback;
        }
        internal static void Map(Mesh mesh,bool lengthIsU,float length)
        {
            var uv=mesh.uv;float factor=2f/Mathf.Max(.1f,length);
            for(int i=0;i<uv.Length;i++)uv[i]=lengthIsU?new Vector2(uv[i].y*factor,uv[i].x):new Vector2(uv[i].x,uv[i].y*factor);
            mesh.uv=uv;mesh.RecalculateTangents();
        }
        internal static float[] Attribute(Mesh mesh,VertexAttribute attribute,int dimensions,Dictionary<int,byte[]> buffers)
        {
            if(!mesh.HasVertexAttribute(attribute)||mesh.GetVertexAttributeDimension(attribute)<dimensions)throw new InvalidOperationException("Native log lacks "+attribute);
            int stream=mesh.GetVertexAttributeStream(attribute),stride=mesh.GetVertexBufferStride(stream),offset=mesh.GetVertexAttributeOffset(attribute);
            byte[] bytes;
            if(!buffers.TryGetValue(stream,out bytes))
            {
                using(var buffer=mesh.GetVertexBuffer(stream))
                {
                    if(buffer==null||buffer.count<=0)throw new InvalidOperationException("Native log GPU buffer unavailable");
                    int count=checked(buffer.count*buffer.stride);if(count>4194304)throw new InvalidOperationException("Native log GPU buffer exceeds the sampling budget");
                    bytes=new byte[count];buffer.GetData(bytes);buffers[stream]=bytes;
                }
            }
            var format=mesh.GetVertexAttributeFormat(attribute);int width=Width(format);
            var result=new float[mesh.vertexCount*dimensions];
            for(int i=0;i<mesh.vertexCount;i++)for(int j=0;j<dimensions;j++)
            {
                float value=Decode(bytes,i*stride+offset+j*width,format);
                if(float.IsNaN(value)||float.IsInfinity(value))throw new InvalidOperationException("Nonfinite native "+attribute);
                result[i*dimensions+j]=value;
            }
            return result;
        }
        internal static int Width(VertexAttributeFormat f)
        {
            switch(f){case VertexAttributeFormat.Float32:return 4;case VertexAttributeFormat.Float16:case VertexAttributeFormat.UNorm16:case VertexAttributeFormat.SNorm16:return 2;case VertexAttributeFormat.UNorm8:case VertexAttributeFormat.SNorm8:return 1;default:throw new NotSupportedException("Native vertex format "+f);}
        }
        internal static float Decode(byte[] b,int at,VertexAttributeFormat f)
        {
            switch(f)
            {
                case VertexAttributeFormat.Float32:return BitConverter.ToSingle(b,at);
                case VertexAttributeFormat.Float16:
                    int h=BitConverter.ToUInt16(b,at),exponent=(h>>10)&31,mantissa=h&1023;float sign=(h&32768)==0?1f:-1f;
                    if(exponent==31)return mantissa==0?sign*float.PositiveInfinity:float.NaN;
                    return sign*(float)(exponent==0?mantissa*Math.Pow(2,-24):(1+mantissa/1024.0)*Math.Pow(2,exponent-15));
                case VertexAttributeFormat.UNorm8:return b[at]/255f;
                case VertexAttributeFormat.SNorm8:return Math.Max(-1f,(sbyte)b[at]/127f);
                case VertexAttributeFormat.UNorm16:return BitConverter.ToUInt16(b,at)/65535f;
                case VertexAttributeFormat.SNorm16:return Math.Max(-1f,BitConverter.ToInt16(b,at)/32767f);
                default:throw new NotSupportedException("Native vertex format "+f);
            }
        }
        internal static Texture2D Crop(Texture source,Rect rect,bool linear,string name)
        {
            var previous=RenderTexture.active;bool previousWrite=GL.sRGBWrite;
            var rt=RenderTexture.GetTemporary(512,512,0,RenderTextureFormat.ARGB32,linear?RenderTextureReadWrite.Linear:RenderTextureReadWrite.sRGB);
            Texture2D texture=null;
            try
            {
                GL.sRGBWrite=!linear&&QualitySettings.activeColorSpace==ColorSpace.Linear;
                Graphics.Blit(source,rt,new Vector2(rect.width,rect.height),new Vector2(rect.x,rect.y));RenderTexture.active=rt;
                texture=new Texture2D(512,512,TextureFormat.RGBA32,true,linear){name=name,wrapMode=TextureWrapMode.Repeat,filterMode=FilterMode.Trilinear,anisoLevel=4};
                texture.ReadPixels(new Rect(0,0,512,512),0,0);texture.Apply(true,true);return texture;
            }
            catch{if(texture!=null)UnityEngine.Object.Destroy(texture);throw;}
            finally{GL.sRGBWrite=previousWrite;RenderTexture.active=previous;RenderTexture.ReleaseTemporary(rt);}
        }
    }
}
