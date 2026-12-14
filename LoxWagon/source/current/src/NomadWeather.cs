using System;
using System.Collections.Generic;
using System.Linq;
using UnityEngine;

namespace HaldorWagonMod
{
    public sealed class NomadWeather : MonoBehaviour
    {
        private sealed class Surface {internal MeshRenderer Renderer;internal bool Sheltered,SnowLayer;internal Material[] Dry,Snow;}
        private sealed class Pair {internal Material Dry,Snow;}
        private readonly List<Surface> surfaces=new List<Surface>();
        private readonly Dictionary<Material,Pair> materials=new Dictionary<Material,Pair>();
        private NomadCustomization settings;private float nextCheck;private bool refresh=true;
        internal static bool SnowBiome(Heightmap.Biome biome)
        {return (biome&(Heightmap.Biome.Mountain|Heightmap.Biome.DeepNorth))!=0;}
        internal static bool SnowAllowed(bool cold,bool covered,bool sheltered)
        {return cold&&(!covered||!sheltered);}
        internal void Refresh(){refresh=true;}
        private void Start(){settings=GetComponent<NomadCustomization>();Refresh();}
        internal static Material CanopyMaterial()
        {
            foreach(var name in new[]{"wood_roof","wood_floor","wood_floor_1x1"}){
                var prefab=ExpeditionGeometry.Find(name);var wear=prefab!=null?prefab.GetComponent<WearNTear>():null;
                if(wear!=null&&wear.m_snow!=null&&wear.m_snow.sharedMaterial!=null)
                    return new Material(wear.m_snow.sharedMaterial){name="Nomad_NativeCanopySnow"};
            }
            var shader=Shader.Find("Custom/StaticRock")??Shader.Find("Standard");
            var result=new Material(shader){name="Nomad_CanopySnowFallback",color=new Color(.83f,.87f,.88f)};
            if(result.HasProperty("_Glossiness"))result.SetFloat("_Glossiness",.05f);
            HaldorWagonPlugin.Log.LogWarning("Nomad canopy snow: native snow material unavailable; matte surface retained.");return result;
        }
        private static void SnowSwitch(Material material,bool enabled)
        {
            if(enabled&&material.HasProperty("_AddSnow")){material.EnableKeyword("_ADDSNOW_ON");material.SetFloat("_AddSnow",1);}
            else{material.DisableKeyword("_ADDSNOW_ON");if(material.HasProperty("_AddSnow"))material.SetFloat("_AddSnow",0);}
            if(material.HasProperty("_SnowCover"))material.SetFloat("_SnowCover",enabled?1:0);
        }
        private Pair Variants(Material original)
        {
            Pair pair;if(materials.TryGetValue(original,out pair))return pair;
            pair=new Pair{Dry=new Material(original){name=original.name+"_NomadSheltered"},Snow=new Material(original){name=original.name+"_NomadExposed"}};
            SnowSwitch(pair.Dry,false);SnowSwitch(pair.Snow,true);materials.Add(original,pair);return pair;
        }
        private void Gather()
        {
            // Restore our references before a retry so variants never wrap variants.
            foreach(var s in surfaces)if(s.Renderer!=null&&s.Dry!=null){var current=s.Renderer.sharedMaterials;for(int i=0;i<current.Length;i++)foreach(var p in materials)if(current[i]==p.Value.Dry||current[i]==p.Value.Snow){current[i]=p.Key;break;}s.Renderer.sharedMaterials=current;}
            surfaces.Clear();
            foreach(var r in GetComponentsInChildren<MeshRenderer>(true)){
                var p=transform.InverseTransformPoint(r.bounds.center);
                bool baked=r.name.StartsWith("NomadSheltered_",StringComparison.Ordinal)||r.name.StartsWith("NomadExposed_",StringComparison.Ordinal);
                bool sheltered=baked?r.name.StartsWith("NomadSheltered_",StringComparison.Ordinal):Mathf.Abs(p.x)<1.68f&&p.z>ExpeditionStructure.Front-.28f&&p.z<ExpeditionStructure.Rear-.13f&&p.y<ExpeditionStructure.Roof(p.x)-.04f;
                var mats=r.sharedMaterials;bool layer=mats.Any(m=>m!=null&&m.name.StartsWith("Nomad_NativeCanopySnow",StringComparison.Ordinal)||m!=null&&m.name=="Nomad_CanopySnowFallback");
                var dry=new Material[mats.Length];var snow=new Material[mats.Length];
                for(int i=0;i<mats.Length;i++){if(mats[i]==null)continue;var pair=Variants(mats[i]);dry[i]=pair.Dry;snow[i]=pair.Snow;}
                surfaces.Add(new Surface{Renderer=r,Sheltered=sheltered,SnowLayer=layer,Dry=dry,Snow=snow});
            }
            refresh=false;
        }
        private void LateUpdate()
        {
            if(refresh)Gather();
            if(Time.time<nextCheck)return;nextCheck=Time.time+.35f;
            bool cold=SnowBiome(Heightmap.FindBiome(transform.position)),covered=settings==null||settings.CoverOn;
            var block=new MaterialPropertyBlock();
            foreach(var s in surfaces){if(s.Renderer==null)continue;
                bool snow=SnowAllowed(cold,covered,s.Sheltered);
                s.Renderer.sharedMaterials=snow?s.Snow:s.Dry;
                s.Renderer.GetPropertyBlock(block);block.SetFloat("_SnowCover",snow?1:0);
                if(s.SnowLayer){s.Renderer.enabled=cold&&covered;block.SetFloat("_SnowLevel",.65f);}
                else block.SetFloat("_SnowLevel",snow?.65f:0);
                s.Renderer.SetPropertyBlock(block);block.Clear();
            }
        }
        private void OnDestroy(){foreach(var p in materials.Values){Destroy(p.Dry);Destroy(p.Snow);}materials.Clear();}
    }
}
