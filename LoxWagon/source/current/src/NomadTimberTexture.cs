using System;
using System.Collections.Generic;
using System.Linq;
using UnityEngine;
using UnityEngine.Rendering;

namespace HaldorWagonMod
{
    internal static class NomadTimberTexture
    {
        private sealed class Plank {internal Material Material;internal Rect UV;internal bool LengthIsU;}
        internal static Material[] Create(Material fallback,out bool[] lengthIsU)
        {
            const int count=6;
            lengthIsU=new bool[count];var result=new Material[count];
            var planks=new List<Plank>();var keys=new HashSet<string>();
            if(SystemInfo.graphicsDeviceType!=GraphicsDeviceType.Null)
            foreach(var name in new[]{"wood_floor","wood_floor_1x1"})try{
                var source=ExpeditionGeometry.Find(name);if(source==null)continue;
                var all=NomadNativeMesh.Read(source);var bounds=NomadNativeMesh.Bounds(all);
                var top=all.Where(t=>Vector3.Cross(t.B.Position-t.A.Position,t.C.Position-t.A.Position).normalized.y>.92f
                    &&(t.A.Position.y+t.B.Position.y+t.C.Position.y)/3>bounds.center.y).ToList();
                foreach(var island in NomadNativeMesh.Islands(top).OrderByDescending(q=>q.Bounds.size.x*q.Bounds.size.z)){
                    var group=island.Triangles.GroupBy(t=>t.Material).OrderByDescending(q=>q.Count()).First();
                    var vv=group.SelectMany(t=>t.Vertices).ToArray();
                    float u0=vv.Min(v=>v.UV.x),u1=vv.Max(v=>v.UV.x),v0=vv.Min(v=>v.UV.y),v1=vv.Max(v=>v.UV.y);
                    if(u1-u0<.01f||v1-v0<.01f)continue;
                    string key=group.Key.name+":"+u0.ToString("F4")+":"+u1.ToString("F4")+":"+v0.ToString("F4")+":"+v1.ToString("F4");
                    if(!keys.Add(key))continue;
                    int axis=island.Bounds.size.x>island.Bounds.size.z?0:2;
                    float mean=vv.Average(v=>v.Position[axis]),mu=vv.Average(v=>v.UV.x),mv=vv.Average(v=>v.UV.y),cu=0,cv=0;
                    foreach(var v in vv){cu+=(v.Position[axis]-mean)*(v.UV.x-mu);cv+=(v.Position[axis]-mean)*(v.UV.y-mv);}
                    planks.Add(new Plank{Material=group.Key,UV=new Rect(u0,v0,u1-u0,v1-v0),LengthIsU=Mathf.Abs(cu)>Mathf.Abs(cv)});
                }
            }catch(Exception e){HaldorWagonPlugin.Log.LogWarning("Nomad floor-board atlas "+name+": "+e.Message);}
            var cache=new Dictionary<int,Material>();
            var tones=new[]{.94f,1f,.90f,.97f,.92f,.985f};
            for(int i=0;i<count;i++){
                Material native=fallback;
                if(planks.Count>0){
                    int index=i%planks.Count;var plank=planks[index];
                    if(!cache.TryGetValue(index,out native)){
                        try{
                        native=NomadMaterials.RigidMaterial(plank.Material);var r=plank.UV;
                        r=new Rect(r.x+r.width*.025f,r.y+r.height*.025f,r.width*.95f,r.height*.95f);
                        foreach(var property in new[]{"_MainTex","_BumpMap","_MetallicGlossMap","_MetalTex"}){
                            if(!native.HasProperty(property)||native.GetTexture(property)==null)continue;
                            var scale=native.GetTextureScale(property);var offset=native.GetTextureOffset(property);
                            native.SetTexture(property,NomadWoodTexture.Crop(native.GetTexture(property),new Rect(r.x*scale.x+offset.x,r.y*scale.y+offset.y,r.width*scale.x,r.height*scale.y),property!="_MainTex","Nomad_FloorPlank"+index+property));
                            native.SetTextureScale(property,Vector2.one);native.SetTextureOffset(property,Vector2.zero);
                        }
                        }catch(Exception e){
                            native=fallback;plank.LengthIsU=false;
                            HaldorWagonPlugin.Log.LogWarning("Nomad floor-board crop retained fallback: "+e.Message);
                        }
                        cache[index]=native;
                    }
                    lengthIsU[i]=plank.LengthIsU;
                }
                var material=new Material(native){name="Nomad_FloorAndDividerWood"+i};
                if(material.HasProperty("_Color")){var color=material.GetColor("_Color");material.SetColor("_Color",new Color(color.r*tones[i],color.g*tones[i],color.b*tones[i],color.a));}
                if(material.HasProperty("_Glossiness"))material.SetFloat("_Glossiness",.03f);
                result[i]=material;
            }
            if(planks.Count==0&&SystemInfo.graphicsDeviceType!=GraphicsDeviceType.Null)HaldorWagonPlugin.Log.LogWarning("Nomad timber retained fallback wood: native floor-board regions unavailable.");
            return result;
        }
    }
}
