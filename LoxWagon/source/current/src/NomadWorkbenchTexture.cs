using System;
using System.Linq;
using UnityEngine;
using UnityEngine.Rendering;

namespace HaldorWagonMod
{
    internal static class NomadWorkbenchTexture
    {
        internal static Material Create(Material fallback,out bool lengthIsU,params string[] sources)
        {
            lengthIsU=false;if(SystemInfo.graphicsDeviceType==GraphicsDeviceType.Null)return fallback;
            foreach(var name in sources.Length>0?sources:new[]{"piece_workbench","wood_floor_1x1"})try{
                var source=ExpeditionGeometry.Find(name);if(source==null)continue;
                var all=NomadNativeMesh.Read(source);var bounds=NomadNativeMesh.Bounds(all);
                var top=all.Where(t=>Vector3.Cross(t.B.Position-t.A.Position,t.C.Position-t.A.Position).normalized.y>.92f&&(t.A.Position.y+t.B.Position.y+t.C.Position.y)/3>bounds.min.y+bounds.size.y*.52f).ToList();
                var planks=NomadNativeMesh.Islands(top);
                var plank=planks.OrderByDescending(q=>q.Triangles.Sum(t=>Vector3.Cross(t.B.Position-t.A.Position,t.C.Position-t.A.Position).magnitude)).FirstOrDefault();
                if(plank==null)continue;
                var donor=plank.Triangles.GroupBy(t=>t.Material).OrderByDescending(q=>q.Count()).First();var vertices=donor.SelectMany(t=>t.Vertices).ToArray();
                float u0=vertices.Min(v=>v.UV.x),u1=vertices.Max(v=>v.UV.x),v0=vertices.Min(v=>v.UV.y),v1=vertices.Max(v=>v.UV.y);
                if(u1-u0<.01f||v1-v0<.01f)continue;
                int axis=plank.Bounds.size.x>plank.Bounds.size.z?0:2;
                float mean=vertices.Average(v=>v.Position[axis]),mu=vertices.Average(v=>v.UV.x),mv=vertices.Average(v=>v.UV.y);
                float cu=0,cv=0;foreach(var v in vertices){cu+=(v.Position[axis]-mean)*(v.UV.x-mu);cv+=(v.Position[axis]-mean)*(v.UV.y-mv);}lengthIsU=Mathf.Abs(cu)>Mathf.Abs(cv);
                var material=NomadMaterials.RigidMaterial(donor.Key);material.name="Nomad_NativeWorkbenchPlank";
                var crop=new Rect(u0+(u1-u0)*.01f,v0+(v1-v0)*.01f,(u1-u0)*.98f,(v1-v0)*.98f);
                foreach(var key in new[]{"_MainTex","_BumpMap","_MetallicGlossMap","_MetalTex"}){
                    if(!material.HasProperty(key)||material.GetTexture(key)==null)continue;
                    var scale=material.GetTextureScale(key);var offset=material.GetTextureOffset(key);
                    material.SetTexture(key,NomadWoodTexture.Crop(material.GetTexture(key),new Rect(crop.x*scale.x+offset.x,crop.y*scale.y+offset.y,crop.width*scale.x,crop.height*scale.y),key!="_MainTex",material.name+key));
                    material.SetTextureScale(key,Vector2.one);material.SetTextureOffset(key,Vector2.zero);
                }
                if(material.HasProperty("_Glossiness"))material.SetFloat("_Glossiness",.03f);
                HaldorWagonPlugin.Log.LogDebug("Nomad workbench grain: "+name+" / "+donor.Key.name+" UV="+crop);return material;
            }catch(Exception e){HaldorWagonPlugin.Log.LogWarning("Nomad workbench atlas "+name+": "+e.Message);}
            HaldorWagonPlugin.Log.LogWarning("Nomad workbench top retained its fallback wood material; native top atlas unavailable.");return fallback;
        }
    }
}
