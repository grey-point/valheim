using System;
using System.Linq;
using UnityEngine;

namespace HaldorWagonMod
{
    public sealed class WagonTarpTexture : MonoBehaviour
    {
        public Renderer Tarp;
        private static Texture2D fur;
        private static float nextLookup;
        private int attempts;
        [SerializeField] private bool applied;

        internal static void Add(GameObject wagon, Renderer tarp)
        {
            var resolver = wagon.AddComponent<WagonTarpTexture>();
            resolver.Tarp = tarp;
            resolver.TryApply();
        }
        private void Start() { if (!applied) InvokeRepeating(nameof(TryApply), 1f, 5f); }
        private void OnDestroy() { CancelInvoke(); }
        private void TryApply()
        {
            if (Tarp == null || applied) { CancelInvoke(); return; }
            if (SystemInfo.graphicsDeviceType == UnityEngine.Rendering.GraphicsDeviceType.Null) { CancelInvoke(); return; }
            try
            {
                if (fur == null)
                {
                    if (Time.realtimeSinceStartup < nextLookup) return;
                    nextLookup = Time.realtimeSinceStartup + 5f;
                    if (++attempts > 12) { CancelInvoke(); return; }
                    fur = FindFur();
                    if (fur == null)
                    {
                        if (attempts == 1 || attempts == 12)
                            HaldorWagonPlugin.Log.LogWarning("Lox tarp: rug albedo not yet available; keeping visible canvas. Lookup " + attempts);
                        return;
                    }
                }
                // Opaque backing remains below the native transparent rug surface.
                // It supports the rug shader depth fade and prevents cargo showing through.
                var material = new Material(Tarp.sharedMaterial) { name = "LoxWagon_LoxFurTarp" };
                material.mainTexture = fur;
                material.color = Color.white;
                material.mainTextureScale = new Vector2(1.5f, 1.05f);
                material.mainTextureOffset = Vector2.zero;
                Tarp.sharedMaterial = material;
                WagonRugSurface.Build(Tarp);
                applied = true; CancelInvoke();
                HaldorWagonPlugin.Log.LogDebug("Lox tarp backing applied: " + fur.name + "; shader=" + material.shader.name);
            }
            catch (Exception e)
            {
                CancelInvoke();
                HaldorWagonPlugin.Log.LogWarning("Lox tarp texture failed; canvas retained: " + e);
            }
        }
        private static Texture2D FindFur()
        {
            // Scan all renderers, not only the first LOD (which may be empty).
            var rugs = Resources.FindObjectsOfTypeAll<GameObject>().Where(p =>
                p.name == "rug_fur" || (p.GetComponent<Piece>() != null && p.GetComponent<Piece>().m_name == "$piece_rug_lox"));
            var materials = rugs.SelectMany(p => p.GetComponentsInChildren<Renderer>(true))
                .SelectMany(r => r.sharedMaterials)
                .Concat(Resources.FindObjectsOfTypeAll<Material>().Where(m => m.name == "rug_fur" || m.name == "rug_fur_l2" || m.name.StartsWith("rug_fur (") || m.name.StartsWith("rug_fur_l2 (")))
                .Where(m => m != null).Distinct();
            foreach (var material in materials)
            {
                HaldorWagonPlugin.Log.LogDebug("Lox rug material: " + material.name + "; shader=" + material.shader.name
                    + "; textures=" + string.Join(",", material.GetTexturePropertyNames().Select(p => p + "=" + (material.GetTexture(p) != null ? material.GetTexture(p).name : "none"))));
                foreach (var property in new[] { "_MainTex", "_BaseMap", "_BaseColorMap" })
                {
                    if (!material.HasProperty(property)) continue;
                    var source = material.GetTexture(property);
                    if (source == null || source.width < 16 || source.height < 16) continue;
                    // Crop central fur, excluding the hide outline. GPU copy also
                    // works when the installed game's texture is not CPU-readable.
                    var previous = RenderTexture.active;
                    var target = RenderTexture.GetTemporary(512, 512, 0, RenderTextureFormat.ARGB32, RenderTextureReadWrite.sRGB);
                    Texture2D result = null;
                    try
                    {
                        Graphics.Blit(source, target, new Vector2(.5f, .5f), new Vector2(.25f, .25f));
                        RenderTexture.active = target;
                        result = new Texture2D(512, 512, TextureFormat.RGB24, true, false);
                        result.name = "LoxWagon_FurFrom_" + source.name;
                        result.ReadPixels(new Rect(0, 0, 512, 512), 0, 0);
                        result.wrapMode = TextureWrapMode.Mirror;
                        result.filterMode = FilterMode.Trilinear; result.anisoLevel = 4;
                        result.Apply(true, true);
                        HaldorWagonPlugin.Log.LogDebug("Lox rug albedo selected: " + material.name + "/" + property + "=" + source.name);
                        return result;
                    }
                    catch { if (result != null) Destroy(result); throw; }
                    finally { RenderTexture.active = previous; RenderTexture.ReleaseTemporary(target); }
                }
            }
            return null;
        }
    }
}
