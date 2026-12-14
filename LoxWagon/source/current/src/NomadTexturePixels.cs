using System;
using UnityEngine;
namespace HaldorWagonMod
{
    internal sealed class NomadTexturePixels
    {
        internal const int Size=256;
        private readonly Color[] pixels;
        internal NomadTexturePixels(Texture source)
        {
            var previous=RenderTexture.active;var rt=RenderTexture.GetTemporary(Size,Size,0,RenderTextureFormat.ARGB32,RenderTextureReadWrite.sRGB);
            Texture2D copy=null;
            try{Graphics.Blit(source,rt);RenderTexture.active=rt;copy=new Texture2D(Size,Size,TextureFormat.RGBA32,false,false);copy.ReadPixels(new Rect(0,0,Size,Size),0,0);copy.Apply();pixels=copy.GetPixels();}
            finally{if(copy!=null)UnityEngine.Object.DestroyImmediate(copy);RenderTexture.active=previous;RenderTexture.ReleaseTemporary(rt);}
        }
        internal Color At(Vector2 uv)
        {return pixels[Mathf.Clamp(Mathf.RoundToInt(uv.y*(Size-1)),0,Size-1)*Size+Mathf.Clamp(Mathf.RoundToInt(uv.x*(Size-1)),0,Size-1)];}
        internal Vector2 Rim(Vector2 direction,float cutoff)
        {
            direction.Normalize();float edge=.49f/Mathf.Max(Mathf.Abs(direction.x),Mathf.Abs(direction.y));
            // Trace inward from the texture border, retaining the actual pale pelt
            // edge instead of cropping the centre or painting a synthetic border.
            for(int i=0;i<128;i++){float radius=edge*(1-i/128f);var uv=Vector2.one*.5f+direction*radius;if(At(uv).a>=cutoff)return Vector2.one*.5f+direction*Mathf.Max(0,radius-.009f);}
            return Vector2.one*.5f+direction*edge*.90f;
        }
        internal void MapHide(Mesh mesh,bool roll,float cutoff)
        {
            var uv=mesh.uv;
            for(int i=0;i<uv.Length;i++)uv[i]=MapUV(uv[i],roll,cutoff);
            mesh.uv=uv;mesh.RecalculateTangents();
        }
        internal Vector2 MapUV(Vector2 input,bool roll,float cutoff)
        {
                if(roll){float v=.20f+Mathf.Clamp01(input.y)*.60f,left=.02f,right=.98f;
                    for(int j=0;j<128;j++){float x=.01f+j/256f;if(At(new Vector2(x,v)).a>=cutoff){left=x+.008f;break;}}
                    for(int j=0;j<128;j++){float x=.99f-j/256f;if(At(new Vector2(x,v)).a>=cutoff){right=x-.008f;break;}}
                    return new Vector2(Mathf.Lerp(left,right,Mathf.Clamp01(input.x)),v);
                }
                var d=input-Vector2.one*.5f;float t=Mathf.Clamp01(d.magnitude*2);
                return t<.00001f?Vector2.one*.5f:Vector2.Lerp(Vector2.one*.5f,Rim(d,cutoff),t);
        }
    }
}
