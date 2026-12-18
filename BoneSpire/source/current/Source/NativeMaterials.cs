using System;
using System.Collections.Generic;
using Jotunn.Managers;
using UnityEngine;

namespace GreyPoint.BoneSpire
{
    internal static class NativeMaterials
    {
        private static readonly Color[] Tints = {
            new Color(.75f,.70f,.62f), new Color(.95f,.90f,.80f), new Color(1f,.98f,.88f),
            new Color(.582f,.403f,.220f), new Color(.90f,.86f,.76f), new Color(1f,1f,.95f),
            new Color(.70f,.66f,.56f), new Color(.16f,.14f,.11f), new Color(.72f,.72f,.65f)
        };
        internal static Material[] Build()
        {
            var wood = FindSurface("wood_pole_log", "logwall") ?? FindSurface("wood_pole", null);
            var bone = FindSurface("bone_stack", "bonefragments") ?? FindSurface("BoneFragments", "bonefragments");
            var rope = FindSurface("LinenThread", "thread") ?? FindSurface("LeatherScraps", "leatherscraps");
            if (wood == null || bone == null || rope == null)
                throw new InvalidOperationException("Textured native wood, bone or thread surface unavailable. Refusing to substitute a snow/effect material.");
            // Bundled shaders can be absent from Shader.Find's global registry.
            // The validated native surface already holds the loaded shader;
            // use that reference and retain the game's shader fallback behavior.
            var shader = wood.shader;
            if (shader == null) throw new InvalidOperationException("Native wood surface has no shader reference.");
            var result = new Material[9];
            try
            {
                for (int i = 0; i < result.Length; i++)
                {
                    var donor = i == 3 ? rope : i <= 2 || i == 8 ? wood : bone;
                    // Fresh opaque building material; donor contributes textures,
                    // never snow, particle, cloth or vertex-displacement settings.
                    var m = new Material(shader) { name = "BS_Rigid_" + i, renderQueue = 2000 }; result[i] = m;
                    m.SetTexture("_MainTex", donor.GetTexture("_MainTex"));
                    m.SetTextureScale("_MainTex", Vector2.one); m.SetTextureOffset("_MainTex", Vector2.zero);
                    if (m.HasProperty("_MainTex_ST")) m.SetVector("_MainTex_ST", new Vector4(1, 1, 0, 0));
                    m.SetColor("_Color", Tints[i]);
                    if (donor.HasProperty("_BumpMap") && donor.GetTexture("_BumpMap") != null)
                    { m.SetTexture("_BumpMap", donor.GetTexture("_BumpMap")); Set(m, "_BumpScale", .65f); m.EnableKeyword("_NORMALMAP"); }
                    foreach (var keyword in new[] { "_ALPHATEST_ON", "_ALPHABLEND_ON", "_ALPHAPREMULTIPLY_ON", "_EMISSION", "_ADDSNOW_ON", "_VALUENOISEVERTEX_ON", "_TRIPLANARMAP_ON", "_WIND_ON" }) m.DisableKeyword(keyword);
                    foreach (var prop in new[] { "_Cutoff", "_Metallic", "_MetallicAlphaGloss", "_AddSnow", "_ValueNoise", "_ValueNoiseVertex", "_RippleDistance", "_RippleFreq", "_TriplanarMap", "_Wind", "_WindStrength" }) Set(m, prop, 0);
                    Set(m, "_Glossiness", .06f); Set(m, "_Cull", 0); Set(m, "_TwoSidedNormals", 1);
                    Set(m, "_MoveableObject", 1); m.EnableKeyword("_MOVEABLEOBJECT_ON"); m.EnableKeyword("_TWOSIDEDNORMALS_ON");
                    if (m.HasProperty("_EmissionColor")) m.SetColor("_EmissionColor", Color.black);
                    m.SetOverrideTag("RenderType", "Opaque");
                    if (m.GetTexture("_MainTex") == null) throw new InvalidOperationException("Missing albedo after material assembly");
                }
                foreach (var pair in new[] { new KeyValuePair<string, Material>("wood", wood), new KeyValuePair<string, Material>("bone", bone), new KeyValuePair<string, Material>("lashings", rope) })
                    BoneSpirePlugin.Log.LogInfo("Native surface " + pair.Key + ": " + pair.Value.name + ", albedo=" + pair.Value.GetTexture("_MainTex").name + "; shader=" + shader.name + " (native reference); displacement=off; opaque");
                return result;
            }
            catch { foreach (var m in result) if (m != null) UnityEngine.Object.Destroy(m); throw; }
        }
        private static void Set(Material m, string property, float value) { if (m.HasProperty(property)) m.SetFloat(property, value); }
        private static Material FindSurface(string prefabName, string expectedName)
        {
            var prefab = PrefabManager.Instance.GetPrefab(prefabName);
            if (prefab == null && ObjectDB.instance != null) prefab = ObjectDB.instance.GetItemPrefab(prefabName);
            if (prefab == null) return null;
            foreach (var renderer in prefab.GetComponentsInChildren<Renderer>(true))
            {
                if (!(renderer is MeshRenderer) && !(renderer is SkinnedMeshRenderer)) continue;
                foreach (var m in renderer.sharedMaterials)
                {
                    if (m == null || m.shader == null || !m.HasProperty("_MainTex")) continue;
                    string name = m.name.Replace(" (Instance)", "");
                    if (expectedName != null && !name.Equals(expectedName, StringComparison.OrdinalIgnoreCase)) continue;
                    string shader = m.shader.name;
                    if (shader != "Custom/Piece" && shader != "Standard" && shader != "Custom/Creature") continue;
                    var texture = m.GetTexture("_MainTex");
                    if (texture == null || texture.width <= 4 || texture.height <= 4) continue;
                    if (name.IndexOf("worn", StringComparison.OrdinalIgnoreCase) >= 0 || name.IndexOf("broken", StringComparison.OrdinalIgnoreCase) >= 0) continue;
                    return m;
                }
            }
            return null;
        }
    }
}
