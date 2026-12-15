using System;
using System.Collections.Generic;
using System.Linq;
using System.Reflection;
using System.Reflection.Emit;
using BepInEx;
using BepInEx.Logging;
using HarmonyLib;
using UnityEngine;

namespace HaldorWagonMod
{
    [BepInPlugin("greypoint.loxwagon", "LoxWagon", "0.11.4")]
    public sealed class HaldorWagonPlugin : BaseUnityPlugin
    {
        internal const string PrefabName = "greypoint_LoxWagon";
        internal static ManualLogSource Log;
        private Harmony _harmony;
        internal static BepInEx.Configuration.ConfigEntry<bool> AllowHumanPulling;
        internal static BepInEx.Configuration.ConfigEntry<float> CargoMassScale;
        internal static BepInEx.Configuration.ConfigEntry<bool> FloatOnWater;
        internal static BepInEx.Configuration.ConfigEntry<float> BaseChassisMass;
        internal const string ExpeditionPrefabName = "greypoint_ExpeditionWagon";
        private static GameObject _prefab, _expeditionPrefab;
        private static bool _beastsPatched;
        private static readonly HashSet<PieceTable> RegisteredTables = new HashSet<PieceTable>();
        private static readonly HashSet<GameObject> RegisteredPrefabs = new HashSet<GameObject>();

        private void Awake()
        {
            Log = Logger;
            // Remove obsolete orphaned settings so BepInEx does not write them back.
            var orphanProperty = AccessTools.Property(typeof(BepInEx.Configuration.ConfigFile), "OrphanedEntries");
            var orphans = orphanProperty != null ? orphanProperty.GetValue(Config, null) as System.Collections.IDictionary : null;
            if (orphans != null)
            {
                orphans.Remove(new BepInEx.Configuration.ConfigDefinition("Diagnostics", "HumanPullTest"));
                orphans.Remove(new BepInEx.Configuration.ConfigDefinition("Diagnostics", "ArticulatedChassisTest"));
                orphans.Remove(new BepInEx.Configuration.ConfigDefinition("Wagon", "EnableNomadWagon"));
            }
            AllowHumanPulling = Config.Bind("Wagon", "AllowHumanPulling", false,
                "Use player pulling at the hitch instead of lox hitching. Default false. Restart required.");
            BaseChassisMass = Config.Bind("Wagon", "BaseChassisMass", 65f,
                "Empty Cargo Wagon mass. The furnished Nomad adds 35 to this mass. Distributed across the articulated assembly. Restart required.");
            CargoMassScale = Config.Bind("Wagon", "CargoMassScale", 0.30f,
                "Mass added per unit of inventory weight (direct multiplier). Does not change empty mass. Restart required.");
            FloatOnWater = Config.Bind("Wagon", "FloatOnWater", true,
                "Let the wagon float at the lower cargo bed with wheels and axles submerged. Default true. Restart required.");
            Config.Save();
            Logger.LogDebug("Active wagon config: BaseChassisMass="+BaseChassisMass.Value+" CargoMassScale="+CargoMassScale.Value+" FloatOnWater="+FloatOnWater.Value+" (existing config values are retained; Cargo and Nomad recipes are always registered)");
            _harmony = new Harmony("greypoint.loxwagon");
            _harmony.PatchAll(typeof(HaldorWagonPlugin).Assembly);
            Logger.LogInfo("LoxWagon "+Info.Metadata.Version+" loading (singleplayer test release; multiplayer unverified)");
        }

        private void OnDestroy()
        {
            foreach (var table in RegisteredTables)
                if (table != null) table.m_pieces.RemoveAll(p => RegisteredPrefabs.Contains(p));
            if (_prefab != null) UnityEngine.Object.Destroy(_prefab);
            if (_expeditionPrefab != null) UnityEngine.Object.Destroy(_expeditionPrefab);
            NomadCartography.ReleaseAssets();
            if (_harmony != null) _harmony.UnpatchSelf();
        }

        [HarmonyPatch(typeof(ZNetScene), "Awake")]
        private static class RegisterNetworkPrefab
        {
            private static void Postfix(ZNetScene __instance)
            {
                try
                {
                    if (_prefab == null) _prefab = CreatePrefab(__instance);
                    // Both variants register automatically, including saved wagons.
                    if (_expeditionPrefab == null)
                    {
                        try { _expeditionPrefab = CreatePrefab(__instance, true); }
                        catch (Exception e) { Log.LogError("Nomad Wagon prefab construction failed: " + e); }
                    }
                    var registry = (Dictionary<int, GameObject>)AccessTools.Field(typeof(ZNetScene), "m_namedPrefabs").GetValue(__instance);
                    foreach (var prefab in new[] { _prefab, _expeditionPrefab })
                    {
                        if (prefab == null) continue;
                        if (!__instance.m_prefabs.Contains(prefab)) __instance.m_prefabs.Add(prefab);
                        registry[prefab.name.GetStableHashCode()] = prefab;
                        Log.LogDebug("Network prefab registered: " + prefab.GetComponent<Piece>().m_name + " (" + prefab.name + ")");
                    }
                    PatchBeasts();
                    RegisterBuildPiece(ObjectDB.instance);
                }
                catch (Exception ex) { Log.LogError("Network prefab registration failed: " + ex); }
            }
        }

        // The source prefab must remain inactive to avoid creating a spurious
        // network object. Vanilla placement and ZDO reconstruction instantiate
        // it without activating the copy. Activate only those world instances.
        [HarmonyPatch(typeof(Player), "PlacePiece")]
        private static class ActivatePlacedWagon
        {
            private static IEnumerable<CodeInstruction> Transpiler(IEnumerable<CodeInstruction> instructions)
            {
                return InsertActivation(instructions, "Player.PlacePiece");
            }
        }

        [HarmonyPatch(typeof(ZNetScene), "CreateObject")]
        private static class ActivateLoadedWagon
        {
            private static IEnumerable<CodeInstruction> Transpiler(IEnumerable<CodeInstruction> instructions)
            {
                return InsertActivation(instructions, "ZNetScene.CreateObject");
            }
        }

        [HarmonyPatch(typeof(Player), "SetupPlacementGhost")]
        private static class ActivatePreviewInsideNativeGuard
        {
            private static IEnumerable<CodeInstruction> Transpiler(IEnumerable<CodeInstruction> instructions)
            {
                int patched = 0;
                foreach (var instruction in instructions)
                {
                    yield return instruction;
                    var method = instruction.operand as MethodInfo;
                    if (instruction.opcode != OpCodes.Call || method == null || method.Name != "Instantiate" || !method.IsGenericMethod) continue;
                    if (method.GetGenericArguments()[0] != typeof(GameObject) || method.GetParameters().Length != 1) continue;
                    yield return new CodeInstruction(OpCodes.Call, AccessTools.Method(typeof(HaldorWagonPlugin), "ActivatePreview"));
                    patched++;
                }
                if (patched != 1) throw new Exception("Cannot initialize wagon preview inside native network guard");
            }
        }

        private static GameObject ActivatePreview(GameObject instance)
        {
            if (instance == null || !IsWagonInstance(instance)) return instance;
            // Native SetupPlacementGhost has enabled this guard around Instantiate.
            // Our inactive source delays Awake until SetActive, so do that NOW,
            // before the guard resets, rather than during UpdatePlacementGhost.
            if (!ZNetView.m_forceDisableInit) throw new InvalidOperationException("Wagon preview network guard is not active");
            var chassis = instance.GetComponent<ArticulatedChassis>();
            if (chassis != null) { chassis.Preview = true; chassis.enabled = false; }
            var controller = instance.GetComponent<LoxWagonController>();
            if (controller != null) controller.enabled = false;
            foreach(var bench in instance.GetComponentsInChildren<NomadWorkbench>(true))
            {
                var station=bench.GetComponent<CraftingStation>();if(station!=null)station.enabled=false;
                foreach(var area in bench.GetComponentsInChildren<EffectArea>(true))area.enabled=false;
            }
            instance.SetActive(true);
            var view = instance.GetComponent<ZNetView>();
            if (view != null && view.IsValid()) throw new InvalidOperationException("Wagon preview unexpectedly acquired a ZDO");
            Log.LogDebug("Wagon placement preview initialized without a network identity");
            return instance;
        }

        private static IEnumerable<CodeInstruction> InsertActivation(IEnumerable<CodeInstruction> instructions, string target)
        {
            bool found = false;
            foreach (var instruction in instructions)
            {
                yield return instruction;
                var method = instruction.operand as MethodInfo;
                if (instruction.opcode != OpCodes.Call || method == null || method.Name != "Instantiate" || !method.IsGenericMethod) continue;
                if (method.GetGenericArguments()[0] != typeof(GameObject) || method.GetParameters().Length != 3) continue;
                found = true;
                yield return new CodeInstruction(OpCodes.Call, AccessTools.Method(typeof(HaldorWagonPlugin), "ActivateInstance"));
            }
            if (!found) Log.LogError("Could not patch wagon activation in " + target);
        }

        private static bool IsWagonInstance(GameObject instance)
        {
            return instance != null && (instance.name.StartsWith(PrefabName + "(", StringComparison.Ordinal)
                || instance.name.StartsWith(ExpeditionPrefabName + "(", StringComparison.Ordinal));
        }

        private static GameObject ActivateInstance(GameObject instance)
        {
            if (instance != null && IsWagonInstance(instance))
            {
                instance.SetActive(true);
                Log.LogDebug("Activated wagon instance; network view valid: " + (instance.GetComponent<ZNetView>() != null && instance.GetComponent<ZNetView>().IsValid()));
            }
            return instance;
        }

        [HarmonyPatch(typeof(ObjectDB), "Awake")]
        private static class RegisterHammerPiece
        {
            private static void Postfix(ObjectDB __instance) { RegisterBuildPiece(__instance); }
        }

        [HarmonyPatch(typeof(ObjectDB), "CopyOtherDB")]
        private static class RegisterHammerPieceAfterCopy
        {
            private static void Postfix(ObjectDB __instance) { RegisterBuildPiece(__instance); }
        }

        private static void RegisterBuildPiece(ObjectDB db)
        {
            RegisterBuildPiece(db, _prefab, false);
            RegisterBuildPiece(db, _expeditionPrefab, true);
        }

        private static void RegisterBuildPiece(ObjectDB db, GameObject prefab, bool expedition)
        {
            if (db == null || prefab == null) return;
            var hammerObject = db.GetItemPrefab("Hammer");
            if (hammerObject == null) return;
            var hammer = hammerObject.GetComponent<ItemDrop>();
            if (hammer == null || hammer.m_itemData.m_shared.m_buildPieces == null) return;
            var table = hammer.m_itemData.m_shared.m_buildPieces;
            var piece = prefab.GetComponent<Piece>();
            if (piece == null) { Log.LogError("Wagon registration rejected: missing Piece"); return; }
            var materials = new [] {
                new KeyValuePair<string,int>("FineWood",expedition ? 120 : 80),
                new KeyValuePair<string,int>("RoundLog",expedition ? 80 : 30),
                new KeyValuePair<string,int>("IronNails",expedition ? 160 : 80),
                new KeyValuePair<string,int>("BarrelRings",expedition ? 8 : 4),
                new KeyValuePair<string,int>("LoxPelt",expedition ? 24 : 16),
                new KeyValuePair<string,int>("LinenThread",expedition ? 24 : 8)
            };
            var reqs = new List<Piece.Requirement>();
            foreach (var material in materials)
            {
                var itemObject = db.GetItemPrefab(material.Key);
                if (itemObject == null) { Log.LogWarning("Missing recipe item " + material.Key); return; }
                var resource = itemObject.GetComponent<ItemDrop>();
                if (resource == null || resource.m_itemData == null || resource.m_itemData.m_shared == null)
                { Log.LogError("Invalid recipe ItemDrop " + material.Key); return; }
                reqs.Add(new Piece.Requirement { m_resItem = resource, m_amount = material.Value, m_recover = true });
            }
            piece.m_craftingStation = null;
            piece.m_resources = reqs.ToArray();
            // Remove only references tracked as ours, including Unity's destroyed wrappers.
            table.m_pieces.RemoveAll(p => (p == null && RegisteredPrefabs.Contains(p))
                || ReferenceEquals(p, prefab) || (p != null && p.name == prefab.name));
            table.m_pieces.Add(prefab);
            RegisteredTables.Add(table); RegisteredPrefabs.Add(prefab);
            AccessTools.Field(typeof(ObjectDB), "m_buildPieces").SetValue(db, null);
            Log.LogDebug("Hammer recipe registered: " + piece.m_name + " (" + prefab.name + ")");
        }

        private static GameObject CreatePrefab(ZNetScene scene, bool expedition = false)
        {
            var cart = scene.m_prefabs.FirstOrDefault(p => p != null && p.name == "Cart");
            var trader = scene.m_prefabs.FirstOrDefault(p => p != null && p.name == "trader_wagon_destructable");
            if (cart == null || trader == null)
            {
                Log.LogError("Missing vanilla Cart or trader_wagon_destructable prefab");
                return null;
            }
            // Instantiating an active network prefab invokes ZNetView.Awake and
            // creates an unwanted world ZDO. Clone it while inactive instead.
            var wasActive = cart.activeSelf;
            cart.SetActive(false);
            GameObject wagon;
            try { wagon = UnityEngine.Object.Instantiate(cart); }
            finally { cart.SetActive(wasActive); }
            wagon.name = expedition ? ExpeditionPrefabName : PrefabName;
            wagon.SetActive(false);
            var piece = wagon.GetComponent<Piece>();
            var vagon = wagon.GetComponent<Vagon>();
            var container = wagon.GetComponentInChildren<Container>(true);
            if (piece == null || vagon == null || container == null)
            {
                Log.LogError("Cart prefab lacks Piece, Vagon, or Container");
                UnityEngine.Object.Destroy(wagon);
                return null;
            }
            var durability = wagon.GetComponent<WearNTear>();
            if (durability == null) { Log.LogError("Cart prefab lacks wagon durability"); UnityEngine.Object.Destroy(wagon); return null; }
            durability.m_health = expedition ? 3600f : 1200f;
            piece.m_name = expedition ? "Nomad Wagon" : "Cargo Wagon";
            piece.m_description = expedition ? "A covered traveling wagon drawn by a tamed lox, built for long journeys." : "A sturdy cargo wagon drawn by a tamed lox.";
            vagon.m_name = piece.m_name;
            vagon.m_container = container;
            vagon.m_playerExtraPullMass = 0f;
            vagon.m_detachDistance = AllowHumanPulling.Value ? 2f : 8f;
            vagon.m_attachOffset = AllowHumanPulling.Value ? new Vector3(0f, 0.8f, 0f) : new Vector3(0f, 1.25f, 0f);
            vagon.m_baseMass = Mathf.Clamp(BaseChassisMass.Value, 30f, 200f) + (expedition ? 35f : 0f);
            vagon.m_itemWeightMassFactor = Mathf.Clamp(CargoMassScale.Value, 0f, 1f);
            container.m_name = expedition ? "Wagon Inventory" : piece.m_name;
            container.m_width = expedition ? 6 : 8;
            container.m_height = 4;
            if(expedition)NomadStorage.Prepare(vagon,container);
            // The cart prefab supplies all physical/networked components. Keep its
            // colliders for the first tuning build; hide only its rendered body.
            foreach (var renderer in wagon.GetComponentsInChildren<Renderer>(true)) renderer.enabled = false;
            CopyVisualMeshes(trader.transform, wagon.transform);
            AddBodyColliderAndInteractionPoints(wagon, vagon, container);
            // Fit existing colliders/hotspots before splitting the rendered mesh.
            try { WheelMeshBuilder.Build(wagon); }
            catch (Exception e) { Log.LogWarning("Visual wheels unavailable: " + e.Message); }
            if (!expedition) WagonThumbnail.Apply(wagon);
            {
                try { ArticulatedChassis.Build(wagon,scene.m_prefabs.FirstOrDefault(p=>p!=null&&p.name=="BatteringRam")); }
                catch(Exception e) { Log.LogError("Articulated chassis failed: "+e); UnityEngine.Object.DestroyImmediate(wagon); return null; }
            }
            AddShaftHotspots(wagon, vagon);
            try { WagonBench.Build(wagon); }
            catch(Exception e) { Log.LogWarning("Raised bench unavailable: " + e.Message); }
            try { WagonCarving.Build(wagon, expedition); }
            catch(Exception e) { Log.LogWarning("Wagon joinery unavailable: " + e.Message); }
            WagonSeat.Build(wagon);
            if (expedition)
            {
                try
                {
                    var rearSeat = wagon.transform.Find("RearSeat");
                    if (rearSeat != null) UnityEngine.Object.DestroyImmediate(rearSeat.gameObject);
                    ExpeditionStructure.Build(wagon, cart, container);
                    WagonThumbnail.Apply(wagon, true);
                }
                catch { UnityEngine.Object.DestroyImmediate(wagon); throw; }
            }
            else
            {
                try { WagonCargo.Build(wagon, cart); }
                catch (Exception e) { Log.LogWarning("Visible cargo unavailable: " + e.Message); }
            }
            try { WagonCarving.FitRunningGear(wagon); }
            catch(Exception e) { Log.LogWarning("Wheel trim unavailable: " + e.Message); }
            foreach (var floating in wagon.GetComponentsInChildren<Floating>(true))
                UnityEngine.Object.DestroyImmediate(floating);
            foreach (var impact in wagon.GetComponentsInChildren<ImpactEffect>(true))
                UnityEngine.Object.DestroyImmediate(impact);
            wagon.AddComponent<LoxWagonController>();
            wagon.AddComponent<WagonRecovery>();
            if(FloatOnWater.Value) wagon.AddComponent<WagonBuoyancy>();
            var recoveryAccess=new GameObject("RecoveryAccess"); recoveryAccess.transform.SetParent(wagon.transform,false); recoveryAccess.AddComponent<WagonRecoveryHandle>();
            UnityEngine.Object.DontDestroyOnLoad(wagon);
            Log.LogDebug("Built wagon with articulated four-wheel chassis");
            return wagon;
        }

        private static void CopyVisualMeshes(Transform source, Transform target)
        {
            var root = new GameObject("HaldorWagonVisual").transform;
            root.SetParent(target, false);
            int count = 0;
            foreach (var src in source.GetComponentsInChildren<MeshRenderer>(true))
            {
                var filter = src.GetComponent<MeshFilter>();
                if (filter == null || filter.sharedMesh == null) continue;
                var part = new GameObject("visual_" + count++);
                part.transform.SetParent(root, false);
                var relative = source.worldToLocalMatrix * src.transform.localToWorldMatrix;
                part.transform.localPosition = relative.GetColumn(3);
                part.transform.localRotation = Quaternion.LookRotation(relative.GetColumn(2), relative.GetColumn(1));
                part.transform.localScale = new Vector3(relative.GetColumn(0).magnitude, relative.GetColumn(1).magnitude, relative.GetColumn(2).magnitude);
                part.AddComponent<MeshFilter>().sharedMesh = filter.sharedMesh;
                part.AddComponent<MeshRenderer>().sharedMaterials = src.sharedMaterials;
            }
            Log.LogDebug("Copied " + count + " merchant wagon mesh parts");
        }

        private static void AddBodyColliderAndInteractionPoints(GameObject wagon, Vagon cart, Container storage)
        {
            var visual = wagon.transform.Find("HaldorWagonVisual");
            if (visual == null) return;
            var meshes = visual.GetComponentsInChildren<MeshFilter>(true);
            if (meshes.Length == 0) return;
            var min = new Vector3(float.MaxValue, float.MaxValue, float.MaxValue);
            var max = new Vector3(float.MinValue, float.MinValue, float.MinValue);
            foreach (var part in meshes)
            {
                var b = part.sharedMesh.bounds;
                foreach (var x in new [] { b.min.x, b.max.x })
                foreach (var y in new [] { b.min.y, b.max.y })
                foreach (var z in new [] { b.min.z, b.max.z })
                {
                    var point = wagon.transform.InverseTransformPoint(part.transform.TransformPoint(new Vector3(x,y,z)));
                    min = Vector3.Min(min, point);
                    max = Vector3.Max(max, point);
                }
            }
            var center = (min + max) * 0.5f;
            var size = max - min;
            Log.LogDebug("Merchant visual bounds center=" + center + " size=" + size + " cart attach=" + cart.m_attachPoint.localPosition);
            // A low, conservative body collider stops players and animals from
            // walking through the wagon without making its full canopy solid.
            var body = wagon.AddComponent<BoxCollider>();
            body.center = new Vector3(center.x, min.y + Mathf.Min(0.85f, size.y * 0.35f), center.z);
            body.size = new Vector3(Mathf.Max(1.4f, size.x * 0.72f), Mathf.Min(1.5f, size.y * 0.42f), Mathf.Max(2f, size.z * 0.60f));
            float side = body.size.x * 0.5f + 0.10f;
            for (int sign = -1; sign <= 1; sign += 2)
                MakeHotspot(wagon, "CargoAccess" + sign, new Vector3(center.x + sign * side, min.y + 1.1f, center.z),
                    new Vector3(0.30f, 1.6f, body.size.z), storage, null);
            bool frontIsNegative = cart.m_attachPoint.localPosition.z >= center.z;
            float front = frontIsNegative ? min.z - 0.35f : max.z + 0.35f;
            var anchor = new GameObject("LoxHitchAnchor");
            anchor.transform.SetParent(wagon.transform, false);
            anchor.transform.localPosition = new Vector3(center.x, min.y + 0.9f, front);
            cart.m_attachPoint = anchor.transform;
            foreach (int sign in new [] { -1, 1 })
            {
                var rope = new GameObject("WagonRopeAnchor" + sign).transform;
                rope.SetParent(wagon.transform, false);
                // Centre of the exported shaft end cap, independent of the physics hitch.
                rope.localPosition = new Vector3(sign * 1.65f, 1.6571805f, -6.484933f);
                if (sign < 0) cart.m_lineAttachPoints0 = rope; else cart.m_lineAttachPoints1 = rope;
            }
            Log.LogDebug("Corrected wagon hitch local=" + anchor.transform.localPosition);
            MakeHotspot(wagon, "LoxHitch", new Vector3(center.x, min.y + 1.1f, front),
                new Vector3(Mathf.Min(2.4f, size.x * 0.7f), 1.3f, 0.7f), null, cart);
        }

        private static void AddShaftHotspots(GameObject wagon,Vagon cart)
        {
            var chassis=wagon.GetComponent<ArticulatedChassis>();
            for(int side=-1;side<=1;side+=2)
            for(int segment=0;segment<12;segment++)
            {
                float z=Mathf.Lerp(-2.62f,-6.45f,(segment+.5f)/12f);
                float t=Mathf.InverseLerp(-2.55f,-4.15f,z);float flare=t*t*(3-2*t);
                float x=side*(.517f+(1.65f-.517f)*flare);
                float y=Mathf.Lerp(1.22f,1.66f,Mathf.InverseLerp(-2.62f,-6.45f,z));
                string name="ShaftHitch_"+side+"_"+segment;
                MakeHotspot(wagon,name,new Vector3(x,y,z),new Vector3(.52f,.72f,.48f),null,cart);
                wagon.transform.Find(name).SetParent(chassis.Carrier.transform,true);
            }
        }

        private static void MakeHotspot(GameObject wagon, string name, Vector3 center, Vector3 size, Container storage, Vagon cart)
        {
            var go = new GameObject(name);
            go.transform.SetParent(wagon.transform, false);
            go.transform.localPosition = center;
            go.layer = wagon.layer;
            var collider = go.AddComponent<BoxCollider>();
            collider.size = size;
            collider.isTrigger = true;
            var hotspot = go.AddComponent<WagonHotspot>();
            hotspot.Storage = storage;
            hotspot.Cart = cart;
        }

        // BeastsOfBurden patches Vagon globally. Suppress its wagon patch methods
        // only for this prefab; ordinary vanilla carts retain its behavior.
        private static void PatchBeasts()
        {
            if (_beastsPatched) return;
            var type = AppDomain.CurrentDomain.GetAssemblies()
                .Select(assembly => assembly.GetType("BeastsOfBurden.BeastsOfBurden+Vagon_Update_Patch", false))
                .FirstOrDefault(candidate => candidate != null);
            if (type == null) return;
            foreach (var name in new [] { "Vagon_Update_Patch", "Vagon_CanAttach_Patch", "LateUpdate_Vagon_Patch", "InUse_Vagon_Patch" })
            {
                var patchType = type.Assembly.GetType("BeastsOfBurden.BeastsOfBurden+" + name, false);
                var original = patchType != null ? AccessTools.Method(patchType, "Prefix") : null;
                if (original == null) continue;
                var guard = AccessTools.Method(typeof(HaldorWagonPlugin), original.ReturnType == typeof(bool) ? (name == "InUse_Vagon_Patch" ? "SkipBeastsInUse" : "SkipBeastsBoolPatch") : "SkipBeastsPatch");
                new Harmony("greypoint.loxwagon.beasts").Patch(original, prefix: new HarmonyMethod(guard));
            }
            _beastsPatched = true;
        }

        private static bool SkipBeastsPatch(Vagon __0) { return __0 == null || __0.GetComponent<LoxWagonController>() == null; }
        // __result here is the RETURN VALUE of BeastsOfBurden's Prefix,
        // not the ref bool parameter it receives from Vagon. Return true from
        // that Prefix to allow vanilla code to execute for our wagon.
        private static bool SkipBeastsBoolPatch(Vagon __0, ref bool __result)
        {
            if (__0 == null || __0.GetComponent<LoxWagonController>() == null) return true;
            __result = true;
            return false;
        }
        private static bool SkipBeastsInUse(Vagon __1, ref bool __result)
        {
            if (__1 == null || __1.GetComponent<LoxWagonController>() == null) return true;
            __result = true;
            return false;
        }

        [HarmonyPatch(typeof(Vagon), "CanAttach")]
        private static class LoxAttachmentCheck
        {
            private static void Postfix(Vagon __instance, GameObject go, ref bool __result)
            {
                if (__instance.GetComponent<LoxWagonController>() == null) return;
                var c = go != null ? go.GetComponent<Character>() : null;
                if (AllowHumanPulling.Value)
                {
                    // Keep vanilla position/dodge/teleport validation for players.
                    __result = __result && c is Player;
                    if (!__result) __instance.GetComponent<LoxWagonController>().LogCheckFailure(go);
                    return;
                }
                __result = c != null && c.IsTamed() && !c.IsDead()
                    && Utils.GetPrefabName(go) == "Lox"
                    && go.GetComponent<Rigidbody>() != null
                    && __instance.transform.up.y >= 0.1f
                    && Vector3.Distance(go.transform.TransformPoint(__instance.m_attachOffset),
                        __instance.m_attachPoint.position) < __instance.m_detachDistance;
                if (!__result) __instance.GetComponent<LoxWagonController>().LogCheckFailure(go);
            }
        }

        [HarmonyPatch(typeof(Vagon), "Detach")]
        private static class TraceDetach
        {
            private static bool Prefix(Vagon __instance)
            {
                var controller = __instance.GetComponent<LoxWagonController>();
                return controller == null || controller.BeforeDetach();
            }
        }

        // Collision callbacks on OTHER objects can damage the wagon too.
        [HarmonyPatch(typeof(ImpactEffect), "OnCollisionEnter")]
        private static class NoWagonImpactDamage
        {
            private static bool Prefix(ImpactEffect __instance, Collision info)
            {
                return __instance.GetComponentInParent<LoxWagonController>() == null
                    && (info == null || info.collider == null || info.collider.GetComponentInParent<LoxWagonController>() == null);
            }
        }

        [HarmonyPatch(typeof(Player), "FindHoverObject")]
        private static class IncludeWagonTriggers
        {
            // Vanilla resolves body hits to their root Rigidbody, where Vagon
            // provides the hitch action. Route those hits to a storage proxy.
            // Explicit hotspots keep their own action and vanilla reach checks.
            private static void Postfix(ref GameObject hover)
            {
                if (hover == null || NomadCartography.IsSwitch(hover) || hover.GetComponent<ExpeditionUse>() != null || (hover.GetComponent<WagonHotspot>() != null || hover.GetComponent<WagonSeat>() != null)) return;
                var wagon = hover.GetComponentInParent<LoxWagonController>();
                if (wagon == null) return;
                var recovery = wagon.GetComponent<WagonRecovery>();
                if (recovery != null && recovery.IsOverturned) { hover = wagon.transform.Find("RecoveryAccess").gameObject; return; }
                if (hover != wagon.gameObject)
                {
                    hover = null; // Wheel hits remain occluding, without hitch prompts.
                    return;
                }
                var cargo = wagon.transform.Find("CargoAccess-1");
                hover = cargo != null ? cargo.gameObject : null;
            }
            private static IEnumerable<CodeInstruction> Transpiler(IEnumerable<CodeInstruction> instructions)
            {
                var original = AccessTools.Method(typeof(Physics), "RaycastNonAlloc", new [] {
                    typeof(Vector3), typeof(Vector3), typeof(RaycastHit[]), typeof(float), typeof(int) });
                foreach (var instruction in instructions)
                {
                    if (instruction.Calls(original))
                        instruction.operand = AccessTools.Method(typeof(HaldorWagonPlugin), "RaycastWithWagonTriggers");
                    yield return instruction;
                }
            }
        }
        private static int RaycastWithWagonTriggers(Vector3 origin, Vector3 direction, RaycastHit[] hits, float distance, int mask)
        {
            int count = Physics.RaycastNonAlloc(origin, direction, hits, distance, mask);
            var combined = hits.Take(count).ToList();
            foreach (var hit in Physics.RaycastAll(origin, direction, distance, mask, QueryTriggerInteraction.Collide))
                if (hit.collider != null && hit.collider.isTrigger && (NomadCartography.IsSwitch(hit.collider.gameObject) || hit.collider.GetComponent<WagonHotspot>() != null || hit.collider.GetComponent<WagonSeat>() != null || hit.collider.GetComponent<ExpeditionUse>() != null)
                    && !combined.Any(h => h.collider == hit.collider)) combined.Add(hit);
            var ordered = combined.OrderBy(h => h.distance).Take(hits.Length).ToArray();
            Array.Copy(ordered, hits, ordered.Length);
            return ordered.Length;
        }

        [HarmonyPatch(typeof(Vagon), "SetMass")]
        private static class ReportWagonMass
        {
            private static void Postfix(Vagon __instance,float __0)
            {
                var controller=__instance.GetComponent<LoxWagonController>();
                if(controller!=null&&controller.enabled)controller.ReportMass(__0);
                // Refresh through the native inventory/mass notification as
                // well as the periodic observer used by non-owning peers.
                var nomad=__instance.GetComponent<NomadCargoVisuals>();
                if(nomad!=null)nomad.Refresh();
            }
        }

        [HarmonyPatch(typeof(Vagon), "UpdateAudio")]
        private static class CleanWheelAudioReferences
        {
            private static void Prefix(Vagon __instance)
            {
                if (__instance.GetComponent<LoxWagonController>() == null) return;
                // Placement ghosts can lose their physics bodies after Awake.
                if (__instance.m_wheels == null) __instance.m_wheels = new Rigidbody[0];
                else if (__instance.m_wheels.Any(w => w == null))
                    __instance.m_wheels = __instance.m_wheels.Where(w => w != null).ToArray();
            }
        }

        [HarmonyPatch(typeof(Hud), "SetupPieceInfo")]
        private static class EnsureRecipeDisplaySlots
        {
            private static readonly FieldInfo Slots = AccessTools.Field(typeof(Hud), "m_requirementItems");
            private static void Prefix(Hud __instance, Piece piece)
            {
                if (piece == null || piece.GetComponent<LoxWagonController>() == null) return;
                var items = (GameObject[])Slots.GetValue(__instance);
                int needed = piece.m_resources.Length + (piece.m_craftingStation != null ? 1 : 0);
                if (items == null || items.Length == 0 || items.Length >= needed) return;
                var expanded = new List<GameObject>(items);
                var template = items[items.Length - 1];
                var rect = template.GetComponent<RectTransform>();
                Vector2 step = new Vector2(0f, -40f);
                if (items.Length > 1 && rect != null)
                {
                    var previous = items[items.Length - 2].GetComponent<RectTransform>();
                    if (previous != null) step = rect.anchoredPosition - previous.anchoredPosition;
                }
                while (expanded.Count < needed)
                {
                    var extra = UnityEngine.Object.Instantiate(template, template.transform.parent, false);
                    extra.name = "LoxWagonRequirement" + expanded.Count;
                    var extraRect = extra.GetComponent<RectTransform>();
                    if (rect != null && extraRect != null)
                        extraRect.anchoredPosition = rect.anchoredPosition + step * (expanded.Count - items.Length + 1);
                    extra.SetActive(false);
                    expanded.Add(extra);
                }
                Slots.SetValue(__instance, expanded.ToArray());
                Log.LogDebug("Expanded recipe display slots to " + needed);
            }
        }

        [HarmonyPatch(typeof(Vagon), "Interact")]
        private static class BlockHandPull
        {
            private static bool Prefix(Vagon __instance, Humanoid character, bool hold, bool __2, ref bool __result)
            {
                var controller = __instance.GetComponent<LoxWagonController>();
                if (controller == null) return true;
                var recovery=__instance.GetComponent<WagonRecovery>();
                if(recovery!=null && recovery.IsOverturned && __2) { __result=recovery.Interact(character,hold,__2); return false; }
                if (AllowHumanPulling.Value)
                {
                    if (!(character is Player)) { __result = false; return false; }
                    __instance.m_attachOffset = new Vector3(0f, 0.8f, 0f);
                    __instance.m_detachDistance = 2f;
                    if (!hold) controller.BeginHumanTrace(character);
                    return true;
                }
                __result = controller.Interact(character, hold);
                return false;
            }
        }

        [HarmonyPatch(typeof(Vagon), "GetHoverText")]
        private static class HitchHoverText
        {
            private static bool Prefix(Vagon __instance, ref string __result)
            {
                if (__instance.GetComponent<LoxWagonController>() == null) return true;
                var recovery=__instance.GetComponent<WagonRecovery>();
                if(recovery!=null && recovery.IsOverturned) { __result=recovery.GetHoverText(); return false; }
                __result = Localization.instance.Localize(__instance.m_name + "\n[<color=yellow><b>$KEY_Use</b></color>] " + (__instance.IsAttached() ? (AllowHumanPulling.Value ? "Detach player" : "Detach Lox") : (AllowHumanPulling.Value ? "Pull wagon" : "Attach Lox")));
                return false;
            }
        }
    }

    // Raycast targets on the outside of the wagon. They route interactions to
    // the single vanilla Container/Vagon, so no duplicate inventory or RPCs.
    public sealed class WagonHotspot : MonoBehaviour, Hoverable, Interactable
    {
        public Container Storage;
        public Vagon Cart;
        public string GetHoverName() { return Storage != null ? Storage.GetHoverName() : Cart != null ? Cart.m_name : "Wagon"; }
        public string GetHoverText() { var r=GetComponentInParent<WagonRecovery>(); return r!=null && r.IsOverturned ? r.GetHoverText() : Storage != null ? (WagonInventoryRange.CanAccess(Storage,Player.m_localPlayer) ? Storage.GetHoverText() : GetHoverName()+"\nMove closer to open cargo") : Cart.GetHoverText(); }
        public float GetHoverOffset() { return 0f; }
        public bool Interact(Humanoid user, bool hold, bool alt)
        {
            var recovery=GetComponentInParent<WagonRecovery>();
            if(recovery!=null && recovery.IsOverturned && alt) return recovery.Interact(user,hold,alt);
            if(Storage!=null && !WagonInventoryRange.CanAccess(Storage,user)) { user.Message(MessageHud.MessageType.Center,"Move closer to open cargo."); return true; }
            return Storage != null ? Storage.Interact(user, hold, alt) : Cart.Interact(user, hold, alt);
        }
        public bool UseItem(Humanoid user, ItemDrop.ItemData item) { return false; }
    }

    public sealed partial class LoxWagonController : MonoBehaviour
    {
        private const string HitchRpc = "greypoint_LoxWagon_ToggleHitch";
        private static readonly MethodInfo Attach = AccessTools.Method(typeof(Vagon), "AttachTo", new[] { typeof(GameObject) });
        private static readonly MethodInfo Detach = AccessTools.Method(typeof(Vagon), "Detach");
        private Vagon _cart;
        private ZNetView _net;
        private float _verifyAt;
        private ZDOID _verifyTarget;
        private readonly List<CollisionPair> _ignored = new List<CollisionPair>();
        private Rigidbody _collisionTarget;
        private float _nextPairScan;
        private bool _hadJoint;
        private struct CollisionPair { public Collider A, B; public bool Previous; }

        private float _reportedMass=-1;
        internal void ReportMass(float total)
        {
            if(_net==null||!_net.IsValid()||!_net.IsOwner()||_cart==null||Mathf.Abs(total-_reportedMass)<.01f)return;
            _reportedMass=total;
            HaldorWagonPlugin.Log.LogDebug("Wagon mass wagon="+_net.GetZDO().m_uid+" inventoryWeight="+_cart.m_container.GetInventory().GetTotalWeight()
                +" baseMass="+_cart.m_baseMass+" cargoFactor="+_cart.m_itemWeightMassFactor+" totalMass="+total);
        }

        public void ReleaseCollisionPairs()
        {
            foreach (var pair in _ignored)
                if (pair.A != null && pair.B != null) Physics.IgnoreCollision(pair.A, pair.B, pair.Previous);
            _ignored.Clear();
            _collisionTarget = null;
        }
        private void OnDisable() { ReleaseCollisionPairs(); }
        private void FixedUpdate()
        {
            if (_cart == null || _net == null || !_net.IsValid()) return;
            if (!HaldorWagonPlugin.AllowHumanPulling.Value) TickNetworkHitch();
            var joint = HitchJoint;
            var body = joint != null ? joint.connectedBody : null;
            var character = body != null ? body.GetComponent<Character>() : null;
            bool invalid = (joint != null && (body == null || character == null || character.IsDead()))
                || ((_hadJoint || _cart.IsAttached()) && joint == null);
            if (invalid && _net.IsOwner() && HaldorWagonPlugin.AllowHumanPulling.Value)
            {
                var chassis=GetComponent<ArticulatedChassis>();
                string reason=joint==null?"joint missing":body==null?"connected body missing":character==null?"character missing":"character dead";
                HaldorWagonPlugin.Log.LogWarning("Hitch cleanup reason="+reason+(chassis!=null?chassis.LossContext():""));
                Detach.Invoke(_cart, null);
                body = null; joint = null; character = null;
            }
            _hadJoint = joint != null;
            bool lox = character != null && character.IsTamed() && Utils.GetPrefabName(character.gameObject) == "Lox";
            if (!lox || body != _collisionTarget)
            {
                ReleaseCollisionPairs();
                if (lox) { _collisionTarget = body; _nextPairScan = 0f; }
            }
            if (_collisionTarget == null || Time.time < _nextPairScan) return;
            _nextPairScan = Time.time + 0.5f;
            foreach (var a in GetComponentsInChildren<Collider>(true))
            foreach (var b in _collisionTarget.GetComponentsInChildren<Collider>(true))
            {
                if (a == null || b == null || a.isTrigger || b.isTrigger || !a.enabled || !b.enabled) continue;
                if (!_ignored.Any(pair => pair.A == a && pair.B == b))
                    _ignored.Add(new CollisionPair { A = a, B = b, Previous = Physics.GetIgnoreCollision(a,b) });
                Physics.IgnoreCollision(a,b,true);
            }
        }
        private float _traceUntil;
        private bool _checkLogged;
        private bool _detachLogged;
        private static readonly FieldInfo JointField = AccessTools.Field(typeof(Vagon), "m_attachJoin");

        internal ConfigurableJoint HitchJoint { get { return (ConfigurableJoint)JointField.GetValue(_cart); } }

        private string HitchState(GameObject target)
        {
            var joint = HitchJoint;
            var c = target != null ? target.GetComponent<Character>() : null;
            float gap = target != null && _cart.m_attachPoint != null
                ? Vector3.Distance(target.transform.TransformPoint(_cart.m_attachOffset), _cart.m_attachPoint.position) : -1f;
            return " owner=" + (_net != null && _net.IsValid() && _net.IsOwner())
                + " joint=" + (joint != null) + " body=" + (joint != null && joint.connectedBody != null)
                + " target=" + (target != null ? Utils.GetPrefabName(target) : "none")
                + " tamed=" + (c != null && c.IsTamed()) + " dead=" + (c != null && c.IsDead())
                + " radius=" + (c != null ? c.GetRadius() : -1f)
                + " wagonAnchor=" + (_cart.m_attachPoint != null ? _cart.m_attachPoint.position.ToString("F3") : "none")
                + " targetAnchor=" + (target != null ? target.transform.TransformPoint(_cart.m_attachOffset).ToString("F3") : "none")
                + " actualJointAnchor=" + (joint != null ? joint.transform.TransformPoint(joint.anchor).ToString("F3") : "none")
                + " actualConnectedAnchor=" + (joint != null && joint.connectedBody != null ? joint.connectedBody.transform.TransformPoint(joint.connectedAnchor).ToString("F3") : "none")
                + " gap=" + gap + " limit=" + _cart.m_detachDistance
                + " upright=" + transform.up.y + " offset=" + _cart.m_attachOffset
                + " breakForce=" + (joint != null ? joint.breakForce : _cart.m_breakForce);
        }

        public void LogCheckFailure(GameObject target)
        {
            if (Time.time > _traceUntil || _checkLogged) return;
            _checkLogged = true;
            HaldorWagonPlugin.Log.LogDebug("Hitch CanAttach rejected:" + HitchState(target));
        }

        public void LogDetach()
        {
            var chassis=GetComponent<ArticulatedChassis>();
            if(chassis!=null&&!chassis.Preview)
            {
                var current=HitchJoint;
                var targetObject=current!=null&&current.connectedBody!=null?current.connectedBody.gameObject:null;
                HaldorWagonPlugin.Log.LogDebug("Chassis detach"+chassis.LossContext()+" "+HitchState(targetObject));
                return;
            }
            if (Time.time > _traceUntil || _detachLogged) return;
            _detachLogged = true;
            var joint = HitchJoint;
            var target = joint != null && joint.connectedBody != null ? joint.connectedBody.gameObject : null;
            HaldorWagonPlugin.Log.LogDebug("Hitch detached:" + HitchState(target));
        }

        private void OnJointBreak(float force)
        {
            if (Time.time > _traceUntil) return;
            // Unity reports any broken joint on this object. Correlate with
            // the hitch field so a wheel-joint break is not mislabelled.
            HaldorWagonPlugin.Log.LogWarning("Wagon OnJointBreak: force=" + force
                + " hitchJointPresent=" + (HitchJoint != null));
        }

        private void Update()
        {
            if (_verifyAt <= 0f || Time.time < _verifyAt) return;
            _verifyAt = 0f;
            var joint = HitchJoint;
            HaldorWagonPlugin.Log.LogDebug("Hitch after 1s: target=" + _verifyTarget
                + " attached=" + _cart.IsAttached() + " joint=" + (joint != null)
                + " connectedBody=" + (joint != null && joint.connectedBody != null));
        }

        public void BeginHumanTrace(Humanoid user)
        {
            _traceUntil = Time.time + 5f;
            _checkLogged = false;
            _detachLogged = false;
            _verifyAt = Time.time + 1f;
            _verifyTarget = user.GetZDOID();
            HaldorWagonPlugin.Log.LogDebug("Player hitch requested:" + HitchState(user.gameObject));
        }

        private void Awake()
        {
            _cart = GetComponent<Vagon>();
            _net = GetComponent<ZNetView>();
            if (_net != null) _net.Register<ZDOID>(HitchRpc, ToggleHitch);
        }

        public bool Interact(Humanoid user, bool hold)
        {
            if (HaldorWagonPlugin.AllowHumanPulling.Value) return false;
            if (hold || _net == null || !_net.IsValid()) return false;
            var lox = _cart.IsAttached() ? null : NearestLox();
            if (!_cart.IsAttached() && lox == null)
            {
                user.Message(MessageHud.MessageType.Center, "No tamed lox nearby.");
                return true;
            }
            var id = lox != null ? lox.GetZDOID() : ZDOID.None;
            HaldorWagonPlugin.Log.LogDebug("Hitch interaction: attached=" + _cart.IsAttached() + " selected=" + id + " owner=" + _net.IsOwner());
            _net.InvokeRPC(HitchRpc, id);
            return true;
        }

        private Character NearestLox()
        {
            Character closest = null;
            float nearest = 12f;
            foreach (var c in Character.GetAllCharacters())
            {
                if (c == null || c.IsDead() || !c.IsTamed()) continue;
                var view = c.GetComponent<ZNetView>();
                if (view == null || Utils.GetPrefabName(c.gameObject) != "Lox") continue;
                if(Vector3.Distance(c.transform.position,transform.position)>12f)continue;
                var distance = Vector3.Distance(c.transform.TransformPoint(_cart.m_attachOffset), _cart.m_attachPoint.position);
                HaldorWagonPlugin.Log.LogDebug("Candidate lox " + c.GetZDOID() + " distance=" + distance);
                if (distance >= nearest) continue;
                nearest = distance;
                closest = c;
            }
            return closest;
        }

        private void ToggleHitch(long sender, ZDOID target)
        {
            if (HaldorWagonPlugin.AllowHumanPulling.Value) return;
            if (_net == null || !_net.IsValid() || !_net.IsOwner())
            {
                HaldorWagonPlugin.Log.LogWarning("Hitch request reached a non-owner or invalid network view");
                return;
            }
            if (_cart.IsAttached())
            {
                Detach.Invoke(_cart, null);
                return;
            }
            if (target == ZDOID.None) return;
            var lox = Character.GetAllCharacters().FirstOrDefault(c => c != null && c.GetZDOID() == target);
            if (lox == null || lox.IsDead() || !lox.IsTamed() || lox.GetComponent<ZNetView>() == null || Utils.GetPrefabName(lox.gameObject) != "Lox")
            {
                HaldorWagonPlugin.Log.LogWarning("Hitch rejected: selected character is unavailable or not a tamed lox");
                return;
            }
            var distance = Vector3.Distance(lox.transform.position, transform.position);
            if (distance > 12f) { HaldorWagonPlugin.Log.LogWarning("Hitch rejected: lox distance " + distance); return; }
            if (lox.GetComponent<Rigidbody>() == null) { HaldorWagonPlugin.Log.LogWarning("Hitch rejected: lox has no root rigidbody"); return; }
            try
            {
                // Vagon's vanilla joint is authoritative on the owning client.
                // Use its own private joint builder, which also marks the ZDO.
                _cart.m_attachOffset = new Vector3(0f, 1.25f, 0f);
                _traceUntil = Time.time + 5f;
                _checkLogged = false;
                _detachLogged = false;
                HaldorWagonPlugin.Log.LogDebug("Hitch before creation:" + HitchState(lox.gameObject));
                RequestHitch(lox);
                // AttachTo calls DetachAll internally. Log later detach calls
                // separately from that pre-creation cleanup.
                _detachLogged = false;
                var joint = HitchJoint;
                bool connected = joint != null && joint.connectedBody == lox.GetComponent<Rigidbody>();
                HaldorWagonPlugin.Log.LogDebug("Hitch result: lox=" + target + " attached=" + _cart.IsAttached() + " connected=" + connected);
                HaldorWagonPlugin.Log.LogDebug("Hitch created:" + HitchState(lox.gameObject));
                if (connected) { _verifyAt = Time.time + 1f; _verifyTarget = target; }
            }
            catch (Exception ex) { HaldorWagonPlugin.Log.LogError("Hitch failed: " + ex); }
        }
    }
}
