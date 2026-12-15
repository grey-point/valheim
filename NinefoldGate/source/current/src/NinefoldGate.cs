using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Reflection;
using System.Reflection.Emit;
using BepInEx;
using BepInEx.Configuration;
using BepInEx.Logging;
using HarmonyLib;
using UnityEngine;
using UnityEngine.Rendering;
using Object = UnityEngine.Object;

namespace NinefoldGateMod
{
    [BepInPlugin(Guid, "Ninefold Gate", Version)]
    public sealed class NinefoldGatePlugin : BaseUnityPlugin
    {
        public const string Guid = "greypoint.ninefoldgate";
        public const string Version = "0.1.6";
        public const string PrefabName = "greypoint_NinefoldGate";
        internal static ManualLogSource Log;
        internal static ConfigEntry<float> RuneIntensity;
        internal static ConfigEntry<float> EffectScale;
        private static GameObject template, storage;
        private Harmony harmony;

        private void Awake()
        {
            Log = Logger;
            RuneIntensity = Config.Bind("Visuals", "RuneIntensity", 1.65f,
                new ConfigDescription("Deep orange-red emission strength. Native Stone Portal connection/fade logic is unchanged.", new AcceptableValueRange<float>(0f, 4f)));
            EffectScale = Config.Bind("Visuals", "PortalEffectScale", 0f,
                new ConfigDescription("0 fits the vanilla effect automatically. A positive value overrides the uniform VFX scale for visual calibration.", new AcceptableValueRange<float>(0f, 8f)));
            harmony = new Harmony(Guid);
            harmony.PatchAll(typeof(NinefoldGatePlugin).Assembly);
            Logger.LogInfo("Ninefold Gate " + Version + " loaded; model 21, baked rune surfaces, native portal behavior.");
        }

        [HarmonyPatch(typeof(ZNetScene), "Awake")]
        private static class SceneReady
        {
            [HarmonyPostfix, HarmonyPriority(Priority.Last)]
            private static void Postfix(ZNetScene __instance)
            {
                try
                {
                    if (template == null) template = CreateTemplate(__instance);
                    if (template == null) return;
                    var registry = (Dictionary<int, GameObject>)AccessTools.Field(typeof(ZNetScene), "m_namedPrefabs").GetValue(__instance);
                    int hash = PrefabName.GetStableHashCode();
                    if (registry.TryGetValue(hash, out var other) && other != template)
                        throw new InvalidOperationException("Another prefab already owns the Ninefold Gate hash.");
                    if (!__instance.m_prefabs.Contains(template)) __instance.m_prefabs.Add(template);
                    registry[hash] = template;
                    RegisterRecipe(ObjectDB.instance);
                }
                catch (Exception ex) { Log.LogError("Ninefold Gate registration failed: " + ex); }
            }
        }

        [HarmonyPatch(typeof(ObjectDB), "Awake")]
        private static class DbReady { private static void Postfix(ObjectDB __instance) { RegisterRecipe(__instance); } }
        [HarmonyPatch(typeof(ObjectDB), "CopyOtherDB")]
        private static class DbCopied { private static void Postfix(ObjectDB __instance) { RegisterRecipe(__instance); } }

        // ZDOMan indexes portal objects by this list, including while loading a world.
        // Registering only a network prefab leaves a custom portal invisible to pairing.
        [HarmonyPatch(typeof(Game), "PortalPrefabHash", MethodType.Getter)]
        private static class PortalIndex
        {
            private static void Postfix(List<int> __result)
            {
                int hash = PrefabName.GetStableHashCode();
                if (__result != null && !__result.Contains(hash)) __result.Add(hash);
            }
        }

        // Keep initialization within each native placement/load guard. These helpers
        // only touch our own clones; the registered template remains under storage.
        [HarmonyPatch(typeof(Player), "PlacePiece")]
        private static class PlacedGate
        {
            private static IEnumerable<CodeInstruction> Transpiler(IEnumerable<CodeInstruction> instructions)
            { return InsertInitialization(instructions, 3, "InitializePlaced", "Player.PlacePiece"); }
        }
        [HarmonyPatch(typeof(ZNetScene), "CreateObject")]
        private static class LoadedGate
        {
            private static IEnumerable<CodeInstruction> Transpiler(IEnumerable<CodeInstruction> instructions)
            { return InsertInitialization(instructions, 3, "InitializeLoaded", "ZNetScene.CreateObject"); }
        }
        [HarmonyPatch(typeof(Player), "SetupPlacementGhost")]
        private static class PreviewGate
        {
            private static IEnumerable<CodeInstruction> Transpiler(IEnumerable<CodeInstruction> instructions)
            { return InsertInitialization(instructions, 1, "InitializePreview", "Player.SetupPlacementGhost"); }
        }
        private static IEnumerable<CodeInstruction> InsertInitialization(IEnumerable<CodeInstruction> instructions, int parameterCount, string helper, string target)
        {
            int matches = 0;
            var initializer = typeof(NinefoldGatePlugin).GetMethod(helper, BindingFlags.NonPublic | BindingFlags.Static)
                ?? throw new MissingMethodException(typeof(NinefoldGatePlugin).FullName, helper);
            foreach (var instruction in instructions)
            {
                yield return instruction;
                var method = instruction.operand as MethodInfo;
                if (instruction.opcode != OpCodes.Call || method == null || method.DeclaringType != typeof(Object) ||
                    method.Name != "Instantiate" || !method.IsGenericMethod ||
                    method.GetGenericArguments()[0] != typeof(GameObject) || method.GetParameters().Length != parameterCount) continue;
                yield return new CodeInstruction(OpCodes.Call, initializer);
                matches++;
            }
            if (matches != 1) throw new InvalidOperationException("Expected one Ninefold initialization point in " + target + "; found " + matches);
        }
        private static GameObject InitializePlaced(GameObject instance) { return InitializeClone(instance, "placed"); }
        private static GameObject InitializeLoaded(GameObject instance) { return InitializeClone(instance, "loaded"); }
        private static GameObject InitializePreview(GameObject instance) { return InitializeClone(instance, "preview"); }
        private static GameObject InitializeClone(GameObject instance, string context)
        {
            if (instance == null || !instance.name.StartsWith(PrefabName + "(", StringComparison.Ordinal)) return instance;
            if (context == "preview" && !ZNetView.m_forceDisableInit)
            {
                Log.LogError("Ninefold preview initialization was called outside the native network guard.");
                return instance;
            }
            instance.SetActive(true);
            var state = instance.GetComponent<NinefoldModelState>();
            if (state == null) { Log.LogError("Ninefold clone has no model state: " + context); return instance; }
            state.Context = context;
            state.RestoreVisibility();
            state.Report("clone");
            return instance;
        }

        private static void RegisterRecipe(ObjectDB db)
        {
            if (db == null || template == null) return;
            var hammer = db.GetItemPrefab("Hammer")?.GetComponent<ItemDrop>();
            var stone = db.GetItemPrefab("Stone")?.GetComponent<ItemDrop>();
            if (hammer == null || stone == null || hammer.m_itemData.m_shared.m_buildPieces == null) return;
            var piece = template.GetComponent<Piece>();
            piece.m_resources = new[] { new Piece.Requirement { m_resItem = stone, m_amount = 1, m_recover = true } };
            var table = hammer.m_itemData.m_shared.m_buildPieces;
            if (table.m_pieces.Any(x => x != null && x.name == PrefabName)) return;
            table.m_pieces.Add(template);
            Log.LogInfo("Ninefold Gate registered in Hammer: 1 Stone; original Stone Portal crafting station retained.");
        }

        private static GameObject CreateTemplate(ZNetScene scene)
        {
            var source = scene.GetPrefab("portal_stone");
            if (source == null) throw new InvalidOperationException("Vanilla portal_stone is unavailable.");
            if (storage == null)
            {
                storage = new GameObject("NinefoldGate_PrefabStorage");
                storage.SetActive(false);
                Object.DontDestroyOnLoad(storage);
            }
            // Parenting at instantiation prevents Awake on the template. Clone helpers
            // explicitly initialize and inspect previews and world instances.
            var gate = Object.Instantiate(source, storage.transform, false);
            try
            {
                gate.name = PrefabName;
                gate.SetActive(true);
                var portal = gate.GetComponent<TeleportWorld>();
                var piece = gate.GetComponent<Piece>();
                if (portal == null || piece == null || gate.GetComponent<ZNetView>() == null)
                    throw new InvalidDataException("portal_stone is missing required gameplay components.");
                piece.m_name = "Ninefold Gate";
                piece.m_description = "An ancient stone gateway. Give two portals the same tag to connect them.";
                // All teleport permissions, health, networking and station requirements are inherited.
                var stone = MaterialFactory.ResolveStone(scene, portal);
                int visualLayer = portal.m_model != null ? portal.m_model.gameObject.layer : gate.layer;
                var hiddenFrame = HideFrame(gate, portal);
                var surfaces = RuneSurface.ReadAll();
                var renderers = MeshPayload.Build(gate, stone, surfaces, visualLayer);
                var state = gate.AddComponent<NinefoldModelState>();
                state.Visual = gate.transform.Find("NinefoldGateVisual").gameObject;
                state.ModelRenderers = state.Visual.GetComponentsInChildren<MeshRenderer>(true);
                state.HiddenFrame = hiddenFrame;
                // All health states select the new stonework. Health and structural
                // support calculations remain native.
                var wear = gate.GetComponent<WearNTear>();
                if (wear != null) { wear.m_new = state.Visual; wear.m_worn = state.Visual; wear.m_broken = state.Visual; }
                var lights = gate.AddComponent<NinefoldRuneLighting>();
                lights.RuneFaces = renderers.ToArray();
                lights.Portal = portal;
                PortalGeometry.Adapt(gate, portal);
                state.Report("template");
                Log.LogInfo("Ninefold Gate template ready: allowAllItems=" + portal.m_allowAllItems +
                    "; activationRange=" + portal.m_activationRange + "; rune surfaces=" + renderers.Count +
                    "; activeSelf=" + gate.activeSelf + "; activeInHierarchy=" + gate.activeInHierarchy);
                return gate;
            }
            catch { Object.Destroy(gate); throw; }
        }

        private static MeshRenderer[] HideFrame(GameObject gate, TeleportWorld portal)
        {
            var hidden = new List<MeshRenderer>();
            foreach (var renderer in gate.GetComponentsInChildren<MeshRenderer>(true))
            {
                if (portal.m_target_found != null && renderer.transform.IsChildOf(portal.m_target_found.transform)) continue;
                bool frame = renderer == portal.m_model || renderer.sharedMaterials.Any(m => m != null &&
                    (m.shader.name == "Custom/StaticRock" || m.name.IndexOf("Portal_Metal", StringComparison.OrdinalIgnoreCase) >= 0));
                if (!frame) continue;
                renderer.enabled = false;
                renderer.forceRenderingOff = true; // LOD/wear state changes cannot resurrect the old frame.
                hidden.Add(renderer);
            }
            if (hidden.Count == 0) throw new InvalidDataException("Could not identify the vanilla portal frame.");
            // Discard LOD controllers that only describe the replaced frame. Keep the
            // original effect hierarchy and any mixed LOD group intact.
            foreach (var lod in gate.GetComponentsInChildren<LODGroup>(true))
            {
                var members = lod.GetLODs().SelectMany(x => x.renderers).Where(x => x != null).ToArray();
                if (members.Length > 0 && members.All(x => hidden.Contains(x as MeshRenderer)))
                { lod.enabled = false; Object.DestroyImmediate(lod); }
            }
            foreach (var collider in gate.GetComponentsInChildren<Collider>(true))
                if (!collider.isTrigger) Object.DestroyImmediate(collider);
            Log.LogInfo("Replaced " + hidden.Count + " vanilla frame renderers; native effect and emission driver retained.");
            return hidden.ToArray();
        }

        internal static Stream Resource(string name)
        {
            return Assembly.GetExecutingAssembly().GetManifestResourceStream(name)
                ?? throw new FileNotFoundException("Embedded resource missing: " + name);
        }
    }

    public sealed class NinefoldModelState : MonoBehaviour
    {
        public GameObject Visual;
        public MeshRenderer[] ModelRenderers;
        public MeshRenderer[] HiddenFrame;
        [NonSerialized] public string Context = "instance";
        private void Awake() { RestoreVisibility(); }
        private void Start() { RestoreVisibility(); Report("start"); }

        internal void RestoreVisibility()
        {
            if (Visual != null) Visual.SetActive(true);
            if (ModelRenderers != null) foreach (var renderer in ModelRenderers)
            {
                if (renderer == null) continue;
                renderer.gameObject.SetActive(true);
                renderer.enabled = true;
                renderer.forceRenderingOff = false;
            }
            if (HiddenFrame != null) foreach (var renderer in HiddenFrame)
            {
                if (renderer == null) continue;
                renderer.enabled = false;
                renderer.forceRenderingOff = true;
            }
        }

        internal void Report(string phase)
        {
            var renderers = ModelRenderers ?? new MeshRenderer[0];
            var camera = Utils.GetMainCamera();
            int active = 0, enabledCount = 0, suppressed = 0, cameraLayers = 0, missing = 0, verts = 0, colors = 0;
            Bounds bounds = new Bounds(transform.position, Vector3.zero);
            bool hasBounds = false;
            foreach (var renderer in renderers)
            {
                if (renderer == null) { missing++; continue; }
                if (renderer.gameObject.activeInHierarchy) active++;
                if (renderer.enabled) enabledCount++;
                if (renderer.forceRenderingOff) suppressed++;
                if (camera != null && (camera.cullingMask & (1 << renderer.gameObject.layer)) != 0) cameraLayers++;
                var mesh = renderer.GetComponent<MeshFilter>()?.sharedMesh;
                if (mesh == null) { missing++; continue; }
                verts += mesh.vertexCount; colors += mesh.colors32.Length;
                if (!hasBounds) { bounds = renderer.bounds; hasBounds = true; }
                else bounds.Encapsulate(renderer.bounds);
            }
            var view = GetComponent<ZNetView>();
            string prefix = "Ninefold visibility [" + (phase == "template" ? "template" : Context + "/" + phase) + "]: ";
            NinefoldGatePlugin.Log.LogInfo(prefix + "root=" + gameObject.activeSelf + "/" + gameObject.activeInHierarchy +
                "; model=" + (Visual != null && Visual.activeInHierarchy) + "; renderers=" + renderers.Length +
                "; active=" + active + "; enabled=" + enabledCount + "; forcedOff=" + suppressed +
                "; cameraLayers=" + (camera == null ? "no camera" : cameraLayers + "/" + renderers.Length) +
                "; missingMeshes=" + missing + "; vertices=" + verts + "; vertexColors=" + colors +
                "; scale=" + transform.lossyScale + "; boundsCenter=" + bounds.center + "; boundsSize=" + bounds.size +
                "; networkValid=" + (view != null && view.IsValid()));
            if (phase == "template")
            {
                var first = renderers.FirstOrDefault(x => x != null);
                var material = first != null ? first.sharedMaterial : null;
                NinefoldGatePlugin.Log.LogInfo("Ninefold render material: layer=" + (first != null ? LayerMask.LayerToName(first.gameObject.layer) : "missing") +
                    "; material=" + (material != null ? material.name : "missing") +
                    "; shader=" + (material != null && material.shader != null ? material.shader.name + "/supported=" + material.shader.isSupported : "missing") +
                    "; tint=" + (material != null && material.HasProperty("_Color") ? material.GetColor("_Color").ToString() : "none") +
                    "; keywords=" + (material != null ? string.Join(",", material.shaderKeywords) : "none"));
            }
            if (phase != "template" && (renderers.Length != 22 || active != renderers.Length || enabledCount != renderers.Length ||
                suppressed != 0 || missing != 0 || verts != 29772 || (camera != null && cameraLayers != renderers.Length)))
                NinefoldGatePlugin.Log.LogWarning(prefix + "model visibility check failed; retain this log for diagnosis.");
        }
    }

    // Serialized references are remapped by Unity for every placed/loaded instance.
    // The old source configured private template-only arrays, which did not survive cloning.
    public sealed class NinefoldRuneLighting : MonoBehaviour
    {
        public MeshRenderer[] RuneFaces;
        public TeleportWorld Portal;
        private MaterialPropertyBlock block;
        private static readonly FieldInfo NativeBlend = AccessTools.Field(typeof(TeleportWorld), "m_colorAlpha");
        private static readonly int Emission = Shader.PropertyToID("_EmissionColor");
        private void Awake() { block = new MaterialPropertyBlock(); }
        private void LateUpdate()
        {
            if (Portal == null || RuneFaces == null) return;
            if (block == null) block = new MaterialPropertyBlock();
            // This is the vanilla frame-rune connection fade. Proximity controls the inherited
            // portal effect separately, exactly as it does on portal_stone.
            float fade = NativeBlend != null ? Mathf.Clamp01((float)NativeBlend.GetValue(Portal)) : 0f;
            Color color = new Color(1f, .135f, .018f, 1f) * (fade * NinefoldGatePlugin.RuneIntensity.Value);
            foreach (var renderer in RuneFaces)
            {
                if (renderer == null) continue;
                renderer.GetPropertyBlock(block); // Preserve damage, wetness, snow and build highlighting.
                block.SetColor(Emission, color);
                renderer.SetPropertyBlock(block);
            }
        }
    }

    internal static class MaterialFactory
    {
        internal static Material ResolveStone(ZNetScene scene, TeleportWorld portal)
        {
            foreach (string prefab in new[] { "stonewall_2", "stone_floor_2x2", "stone_wall_2x1", "stone_wall_4x2" })
            {
                var obj = scene.GetPrefab(prefab);
                if (obj == null) continue;
                var materials = obj.GetComponentsInChildren<Renderer>(true).SelectMany(x => x.sharedMaterials).Where(x => x != null).ToArray();
                var stone = materials.FirstOrDefault(x => x.name.Split('(')[0].Trim() == "stonewall")
                    ?? materials.FirstOrDefault(x => x.shader.name == "Custom/StaticRock");
                if (stone == null) continue;
                NinefoldGatePlugin.Log.LogInfo("Stone material: " + prefab + " / " + stone.name + " / " + stone.shader.name);
                return stone;
            }
            throw new InvalidDataException("No vanilla masonry material found; refusing a metal or untextured substitute.");
        }

        internal static Material CloneStone(Material donor, string name, float tone)
        {
            var m = new Material(donor) { name = "Ninefold_" + name };
            // Baked independent UVs must take precedence over the donor's world-space mapping.
            Set(m, "_TriplanarMap", 0f);
            foreach (var keyword in m.shaderKeywords.Where(k => k.IndexOf("TRIPLANAR", StringComparison.OrdinalIgnoreCase) >= 0 ||
                k.StartsWith("LOD_FADE_", StringComparison.Ordinal)).ToArray())
                m.DisableKeyword(keyword);
            if (m.HasProperty("_Color"))
            {
                Color tint = donor.GetColor("_Color") * new Color(tone, tone, tone, 1f);
                tint.a = 1f; m.SetColor("_Color", tint);
            }
            Set(m, "_Metallic", 0f); Set(m, "_Glossiness", .08f); Set(m, "_MetalGloss", 0f);
            if (m.HasProperty("_EmissionColor")) m.SetColor("_EmissionColor", Color.black);
            return m;
        }
        internal static void Set(Material m, string property, float value) { if (m.HasProperty(property)) m.SetFloat(property, value); }
    }

    internal sealed class RuneSurface
    {
        internal string Name;
        internal float Width, Height, Tone;
        internal uint Seed;
        internal byte[] Mask;
        internal static Dictionary<string, RuneSurface> ReadAll()
        {
            var result = new Dictionary<string, RuneSurface>();
            using (var r = new BinaryReader(NinefoldGatePlugin.Resource("NinefoldGate.Runes")))
            {
                if (new string(r.ReadChars(4)) != "NFRS") throw new InvalidDataException("Bad rune surface header.");
                uint count = r.ReadUInt32();
                if (count != 10) throw new InvalidDataException("Expected nine keystones and one rune dial.");
                for (int i=0;i<count;i++)
                {
                    string n = System.Text.Encoding.UTF8.GetString(r.ReadBytes(r.ReadUInt16()));
                    var s = new RuneSurface { Name=n, Width=r.ReadSingle(), Height=r.ReadSingle(), Tone=r.ReadSingle(), Seed=r.ReadUInt32() };
                    int len = checked((int)r.ReadUInt32());
                    if (len < 1 || len > 2*1024*1024) throw new InvalidDataException("Bad rune mask length.");
                    s.Mask = r.ReadBytes(len);
                    if(s.Mask.Length != len) throw new EndOfStreamException();
                    result.Add(n,s);
                }
            }
            return result;
        }
    }

    internal sealed class SurfaceBaker : IDisposable
    {
        private readonly Dictionary<Texture, Texture2D> copies = new Dictionary<Texture, Texture2D>();
        internal Material Bake(Material donor, RuneSurface surface)
        {
            var material = MaterialFactory.CloneStone(donor, surface.Name, surface.Tone);
            if (SystemInfo.graphicsDeviceType == GraphicsDeviceType.Null) return material;
            var mask = new Texture2D(2,2,TextureFormat.RGBA32,false,true);
            if (!ImageConversion.LoadImage(mask,surface.Mask)) throw new InvalidDataException("Rune mask decoding failed.");
            try
            {
                var source = Readable(donor.GetTexture("_MainTex"),false);
                if (source == null) throw new InvalidDataException("Vanilla stone has no diffuse texture.");
                var normal = donor.HasProperty("_BumpMap") ? Readable(donor.GetTexture("_BumpMap"),true) : null;
                int w=mask.width,h=mask.height;
                var m=mask.GetPixels(); var diffuse=new Color[w*h];var glow=new Color[w*h];var normals=normal != null ? new Color[w*h] : null;
                float offsetX=(surface.Seed%997)/137f,offsetY=((surface.Seed>>11)%991)/179f;
                // Keep real texture density in meters, including the long unwrapped dial strip.
                Vector2 tile=donor.GetTextureScale("_MainTex"),offset=donor.GetTextureOffset("_MainTex");
                Vector2 ntile=normal != null ? donor.GetTextureScale("_BumpMap") : Vector2.one;
                Vector2 noffset=normal != null ? donor.GetTextureOffset("_BumpMap") : Vector2.zero;
                for(int y=0;y<h;y++) for(int x=0;x<w;x++)
                {
                    int i=y*w+x;
                    float u=((x+.5f)/w*surface.Width*.9f)+offsetX, v=((y+.5f)/h*surface.Height*.9f)+offsetY;
                    Color stone=source.GetPixelBilinear(Mathf.Repeat(u*tile.x+offset.x,1f),Mathf.Repeat(v*tile.y+offset.y,1f));
                    float soot=m[i].g*.62f, burn=m[i].r;
                    stone.r*=1f-soot;stone.g*=1f-soot;stone.b*=1f-soot;
                    float grain=.75f+.25f*stone.grayscale;
                    Color ink = new Color(.015f*grain,.0135f*grain,.012f*grain,1f);
                    diffuse[i]=Color.Lerp(stone,ink,Mathf.Clamp01(burn));diffuse[i].a=1f;
                    float ember=Mathf.Pow(m[i].b,1.25f);glow[i]=new Color(ember,ember,ember,1f);
                    if(normals!=null) normals[i]=normal.GetPixelBilinear(Mathf.Repeat(u*ntile.x+noffset.x,1f),Mathf.Repeat(v*ntile.y+noffset.y,1f));
                }
                Assign(material,"_MainTex",Texture(surface.Name+"_stone_char",w,h,diffuse,false));
                string emission = material.HasProperty("_EmissiveTex") ? "_EmissiveTex" : "_EmissionMap";
                if(!material.HasProperty(emission)) throw new InvalidDataException("Vanilla stone shader does not expose emission texture.");
                Assign(material,emission,Texture(surface.Name+"_ember",w,h,glow,true));
                if(normals!=null) Assign(material,"_BumpMap",Texture(surface.Name+"_native_normal",w,h,normals,true));
                // The rune face is actual stone geometry, not an offset overlay/decal.
                // Secondary maps are rebaked too, preserving material response at the same UV density.
                foreach(string property in new[]{"_MossTex","_GlossMap","_MetalTex"})
                {
                    if(!donor.HasProperty(property) || donor.GetTexture(property)==null) continue;
                    var tex=Readable(donor.GetTexture(property),property!="_MossTex");
                    var pixels=new Color[w*h];Vector2 st=donor.GetTextureScale(property),so=donor.GetTextureOffset(property);
                    for(int y=0;y<h;y++)for(int x=0;x<w;x++)
                    {
                        int i=y*w+x;float u=(x+.5f)/w*surface.Width*.9f+offsetX,v=(y+.5f)/h*surface.Height*.9f+offsetY;
                        Color c=tex.GetPixelBilinear(Mathf.Repeat(u*st.x+so.x,1f),Mathf.Repeat(v*st.y+so.y,1f));
                        if(property=="_MossTex") { float f=1f-m[i].r; c.r*=f;c.g*=f;c.b*=f;c.a*=f; }
                        pixels[i]=c;
                    }
                    Assign(material,property,Texture(surface.Name+property,w,h,pixels,property!="_MossTex"));
                }
                material.EnableKeyword("_EMISSION");
                return material;
            }
            finally { Object.Destroy(mask); }
        }
        private Texture2D Readable(Texture source,bool linear)
        {
            if(source==null)return null;
            if(copies.TryGetValue(source,out var existing))return existing;
            int w=Math.Min(source.width,1024),h=Math.Min(source.height,1024);
            var rt=RenderTexture.GetTemporary(w,h,0,RenderTextureFormat.ARGB32,linear?RenderTextureReadWrite.Linear:RenderTextureReadWrite.sRGB);
            var old=RenderTexture.active;
            try
            {
                Graphics.Blit(source,rt);RenderTexture.active=rt;
                var result=new Texture2D(w,h,TextureFormat.RGBA32,false,linear);
                result.ReadPixels(new Rect(0,0,w,h),0,0);result.Apply(false,false);
                result.wrapMode=TextureWrapMode.Repeat;
                copies.Add(source,result);return result;
            }
            finally {RenderTexture.active=old;RenderTexture.ReleaseTemporary(rt);}
        }
        private static Texture2D Texture(string name,int w,int h,Color[] pixels,bool linear)
        {
            var result=new Texture2D(w,h,TextureFormat.RGBA32,true,linear){name="Ninefold_"+name,wrapMode=TextureWrapMode.Clamp,filterMode=FilterMode.Bilinear,anisoLevel=4};
            result.SetPixels(pixels);result.Apply(true,true);return result;
        }
        private static void Assign(Material m,string prop,Texture tex)
        {m.SetTexture(prop,tex);m.SetTextureScale(prop,Vector2.one);m.SetTextureOffset(prop,Vector2.zero);}
        public void Dispose(){foreach(var t in copies.Values)Object.Destroy(t);copies.Clear();}
    }

    internal static class MeshPayload
    {
        internal static List<MeshRenderer> Build(GameObject gate,Material donor,Dictionary<string,RuneSurface> surfaces,int visualLayer)
        {
            var faceRenderers=new List<MeshRenderer>();
            var root=new GameObject("NinefoldGateVisual");root.transform.SetParent(gate.transform,false);
            // Authoring front is -Z; vanilla portal exits and build-facing direction are +Z.
            root.transform.localRotation=Quaternion.Euler(0f,180f,0f);
            int collisionLayer=LayerMask.NameToLayer("piece");if(collisionLayer<0)collisionLayer=gate.layer;
            root.layer=visualLayer;
            int verts=0,triangles=0;
            using(var baker=new SurfaceBaker())
            using(var r=new BinaryReader(NinefoldGatePlugin.Resource("NinefoldGate.Geometry")))
            {
                if(new string(r.ReadChars(4))!="NFGM"||r.ReadUInt16()!=3)throw new InvalidDataException("Bad mesh payload header.");
                int count=r.ReadUInt16();if(count<1||count>64)throw new InvalidDataException("Invalid mesh group count.");
                for(int g=0;g<count;g++)
                {
                    string name=System.Text.Encoding.UTF8.GetString(r.ReadBytes(r.ReadUInt16()));
                    int vc=checked((int)r.ReadUInt32()),ic=checked((int)r.ReadUInt32());
                    if(vc<3||vc>1000000||ic<3||ic>3000000||ic%3!=0)throw new InvalidDataException("Invalid mesh sizes.");
                    var v=new Vector3[vc];var n=new Vector3[vc];var uv=new Vector2[vc];var indices=new int[ic];
                    for(int i=0;i<vc;i++)v[i]=new Vector3(r.ReadSingle(),r.ReadSingle(),r.ReadSingle());
                    for(int i=0;i<vc;i++)n[i]=new Vector3(r.ReadSingle(),r.ReadSingle(),r.ReadSingle());
                    for(int i=0;i<vc;i++)uv[i]=new Vector2(r.ReadSingle(),r.ReadSingle());
                    for(int i=0;i<ic;i++){indices[i]=checked((int)r.ReadUInt32());if(indices[i]>=vc)throw new InvalidDataException("Mesh index out of range.");}
                    var obj=new GameObject("Ninefold_"+name);obj.layer=visualLayer;obj.transform.SetParent(root.transform,false);
                    var mesh=new Mesh{name="Ninefold_"+name,indexFormat=vc>65535?IndexFormat.UInt32:IndexFormat.UInt16};
                    mesh.vertices=v;mesh.normals=n;mesh.uv=uv;
                    // Native shaders can consume COLOR as well as normals/UVs. Supply
                    // an explicit opaque white stream instead of relying on GPU defaults.
                    mesh.colors32=Enumerable.Repeat(new Color32(255,255,255,255),vc).ToArray();
                    mesh.triangles=indices;mesh.RecalculateBounds();mesh.RecalculateTangents();
                    obj.AddComponent<MeshFilter>().sharedMesh=mesh;
                    var renderer=obj.AddComponent<MeshRenderer>();renderer.enabled=true;renderer.forceRenderingOff=false;
                    renderer.shadowCastingMode=ShadowCastingMode.On;renderer.receiveShadows=true;
                    if(surfaces.TryGetValue(name,out var surface))
                    { renderer.sharedMaterial=baker.Bake(donor,surface);faceRenderers.Add(renderer); }
                    else
                    {
                        int variant=name[name.Length-1]-'0';float tone=.96f+variant*.035f;
                        if(name.StartsWith("band"))tone*=.75f;else if(name.StartsWith("dial"))tone*=.86f;
                        renderer.sharedMaterial=MaterialFactory.CloneStone(donor,name,tone);
                    }
                    // Exact structural collisions; rune marks add no collision geometry.
                    if(!name.StartsWith("band")&&!name.StartsWith("dial")&&name!="face_dial")
                    {
                        var solid=new GameObject("collision");solid.layer=collisionLayer;solid.transform.SetParent(obj.transform,false);
                        var collider=solid.AddComponent<MeshCollider>();collider.sharedMesh=mesh;collider.convex=false;
                    }
                    verts+=vc;triangles+=ic/3;
                }
                if(r.BaseStream.Position!=r.BaseStream.Length)throw new InvalidDataException("Trailing mesh payload data.");
            }
            NinefoldGatePlugin.Log.LogInfo("Ninefold geometry: "+verts+" vertices, "+triangles+" triangles; "+faceRenderers.Count+" baked rune surfaces.");
            return faceRenderers;
        }
    }

    internal static class PortalGeometry
    {
        internal static void Adapt(GameObject gate,TeleportWorld portal)
        {
            FitEffect(portal);
            var proximity=new GameObject("NinefoldProximity");proximity.transform.SetParent(gate.transform,false);
            proximity.transform.localPosition=new Vector3(0f,2.3f,0f);portal.m_proximityRoot=proximity.transform;
            var triggers=gate.GetComponentsInChildren<TeleportWorldTrigger>(true);
            if(triggers.Length==0)throw new InvalidDataException("Vanilla teleport trigger was not found.");
            // Reuse the game's trigger component and callback, positioned across the enlarged doorway.
            foreach(var trigger in triggers)
            {
                foreach(var c in trigger.GetComponents<Collider>())Object.DestroyImmediate(c);
                trigger.transform.SetParent(gate.transform,false);
                trigger.transform.localPosition=new Vector3(0f,3.975f,0f);
                trigger.transform.localRotation=Quaternion.identity;trigger.transform.localScale=Vector3.one;
                var box=trigger.gameObject.AddComponent<BoxCollider>();box.isTrigger=true;box.size=new Vector3(5.45f,4.75f,.28f);
            }
            NinefoldGatePlugin.Log.LogInfo("Native trigger aligned to doorway; proximity range unchanged; dial stationary.");
        }

        private static void FitEffect(TeleportWorld portal)
        {
            var effect=portal.m_target_found;
            if(effect==null)throw new InvalidDataException("Vanilla portal EffectFade was not found.");
            var root=effect.transform;float diameter=0f;Vector3 center=root.position;float score=float.MinValue;
            foreach(var ps in effect.GetComponentsInChildren<ParticleSystem>(true))
            {
                var shape=ps.shape;var main=ps.main;
                // ParticleRenderer bounds are unreliable before simulation. Use emitter geometry.
                bool circle=shape.enabled&&(shape.shapeType==ParticleSystemShapeType.Circle||shape.shapeType==ParticleSystemShapeType.Donut);
                if(!circle)continue;
                var rotation=Quaternion.Euler(shape.rotation);
                var x=ps.transform.TransformVector(rotation*new Vector3(shape.radius*shape.scale.x,0,0));
                var y=ps.transform.TransformVector(rotation*new Vector3(0,shape.radius*shape.scale.y,0));
                float d=2f*Mathf.Max(x.magnitude,y.magnitude);
                if(d<.3f||d>8f)continue;
                float s=d+(ps.name.IndexOf("portal",StringComparison.OrdinalIgnoreCase)>=0?4f:0f);
                if(s<=score)continue;
                score=s;diameter=d;center=ps.transform.TransformPoint(shape.position);
            }
            if(diameter<.1f)
            {
                // A visible planar mesh is a stronger fallback than uninitialized particle bounds.
                foreach(var mf in effect.GetComponentsInChildren<MeshFilter>(true))
                {
                    if(mf.sharedMesh==null)continue;var b=mf.sharedMesh.bounds;
                    float d=Mathf.Max(mf.transform.TransformVector(Vector3.right*b.size.x).magnitude,mf.transform.TransformVector(Vector3.up*b.size.y).magnitude);
                    if(d<=diameter||d>8f)continue;diameter=d;center=mf.transform.TransformPoint(b.center);
                }
            }
            if(diameter<.1f)
            {diameter=2.5f;NinefoldGatePlugin.Log.LogWarning("Portal emitter dimensions unavailable; using 2.5 m fitting fallback. Check VFX coverage in game.");}
            Vector3 anchor=root.InverseTransformPoint(center);
            float scale=NinefoldGatePlugin.EffectScale.Value>0f?NinefoldGatePlugin.EffectScale.Value:Mathf.Clamp(6.52f/diameter,.5f,8f);
            root.localScale*=scale;
            root.position+=portal.transform.TransformPoint(new Vector3(0f,4.34f,-.10f))-root.TransformPoint(anchor);
            foreach(var ps in effect.GetComponentsInChildren<ParticleSystem>(true))
            {var main=ps.main;main.scalingMode=ParticleSystemScalingMode.Hierarchy;}
            NinefoldGatePlugin.Log.LogInfo("Native portal VFX fit: emitter diameter="+diameter.ToString("F3")+", scale="+scale.ToString("F3")+", center=(0,4.34,-0.10), aperture=6.76 m.");
        }
    }

    // Vanilla computes arrival from the target ZDO origin plus 1 m. Our sill is 1.56 m high.
    // Scope this geometric correction to actual arrivals at Ninefold, including cross-links
    // from vanilla portals. Validation, permissions, connection and teleport execution stay vanilla.
    internal static class ArrivalClearance
    {
        internal sealed class Context { internal Player Player;internal ZDO Target; }
        [ThreadStatic] private static Context current;
        [HarmonyPatch(typeof(TeleportWorld),"Teleport")]
        private static class TrackPortal
        {
            private static void Prefix(TeleportWorld __instance,Player player,out Context __state)
            {
                __state=current;current=null;
                var zdo=__instance.GetComponent<ZNetView>()?.GetZDO();
                if(zdo==null||ZDOMan.instance==null)return;
                var target=ZDOMan.instance.GetZDO(zdo.GetConnectionZDOID(ZDOExtraData.ConnectionType.Portal));
                if(target!=null&&target.GetPrefab()==NinefoldGatePlugin.PrefabName.GetStableHashCode())
                    current=new Context{Player=player,Target=target};
            }
            private static Exception Finalizer(Exception __exception,Context __state){current=__state;return __exception;}
        }
        [HarmonyPatch(typeof(Player),"TeleportTo")]
        private static class LiftArrival
        {
            private static void Prefix(Player __instance,ref Vector3 pos)
            {
                if(current==null||current.Player!=__instance)return;
                var target=current.Target;
                pos=target.GetPosition()+target.GetRotation()*Vector3.forward*1.75f+Vector3.up*1.65f;
            }
        }
    }
}
