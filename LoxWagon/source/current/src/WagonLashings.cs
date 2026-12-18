using System.Linq;
using UnityEngine;
namespace HaldorWagonMod
{
    internal static class WagonLashings
    {
        private static Material material;
        internal static Material NativeRope { get { return material; } }
        internal static void Initialize(GameObject vanillaCart)
        {
            if(material!=null)return;
            var line=vanillaCart.GetComponentsInChildren<LineRenderer>(true).FirstOrDefault(r=>r.sharedMaterial!=null&&r.sharedMaterial.shader!=null);
            var donor=line!=null?line.sharedMaterial:null;
            if(donor==null)donor=Resources.FindObjectsOfTypeAll<Material>().FirstOrDefault(m=>m!=null&&m.shader!=null&&m.name.ToLowerInvariant().Contains("rope"));
            if(donor==null){HaldorWagonPlugin.Log.LogWarning("Lashings: no loaded vanilla rope material; no incomplete renderers created.");return;}
            material=new Material(donor){name="LoxWagon_NativeRope"};
            HaldorWagonPlugin.Log.LogDebug("Lashings: cloned complete vanilla material "+donor.name+" shader="+donor.shader.name);
        }
    }
}
