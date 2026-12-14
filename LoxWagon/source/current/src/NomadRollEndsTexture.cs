using System;
using UnityEngine;

namespace HaldorWagonMod
{
    internal static class NomadRollEndsTexture
    {
        // A cut cross-section of layered hide/cloth, separate from the fur wrap.
        // The seam is one continuous irregular spiral rather than wood end grain.
        internal static Color Pixel(float u,float v)
        {
            u=(float)(Math.Floor(u*64)+.5)/64;v=(float)(Math.Floor(v*64)+.5)/64;
            double x=(u-.5)*2,y=(v-.5)*2,r=Math.Sqrt(x*x+y*y),a=Math.Atan2(y,x);
            double phase=r*4.3-a/(Math.PI*2)+.040*Math.Sin(a*7+r*5)+.018*Math.Sin(a*11);
            double f=phase-Math.Floor(phase),distance=Math.Min(f,1-f);
            double seam=Math.Exp(-Math.Pow(distance/.085,2));
            double lip=Math.Exp(-Math.Pow((f-.15)/.10,2));
            double grain=Math.Sin(Math.Floor(u*24)*13.13+Math.Floor(v*24)*7.71)*.012;
            double shade=.84-.23*seam+.055*lip+grain-.21*Math.Exp(-r*r/.003);
            return new Color((float)(.62*shade),(float)(.52*shade),(float)(.39*shade),1);
        }
        internal static Texture2D Create()
        {
            const int size=64;
            var texture=new Texture2D(size,size,TextureFormat.RGB24,true,false){name="Nomad_RolledHideCrossSection",wrapMode=TextureWrapMode.Clamp,filterMode=FilterMode.Point,anisoLevel=2};
            var pixels=new Color[size*size];
            for(int y=0;y<size;y++)for(int x=0;x<size;x++)pixels[y*size+x]=Pixel((x+.5f)/size,(y+.5f)/size);
            texture.SetPixels(pixels);texture.Apply(true,true);return texture;
        }
    }
}
