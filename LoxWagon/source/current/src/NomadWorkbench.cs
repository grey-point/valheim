using System;
using HarmonyLib;
using UnityEngine;

namespace HaldorWagonMod
{
    public sealed class NomadWorkbench : MonoBehaviour
    {
        internal static void Build(GameObject wagon,ExpeditionGeometry g,NomadWorkbenchData data)
        {
            var prefab=ExpeditionGeometry.Find("piece_workbench");
            var donor=prefab!=null?prefab.GetComponent<CraftingStation>():null;
            if(donor==null)throw new InvalidOperationException("Native workbench CraftingStation was not found");
            var go=ExpeditionGeometry.New(g.Root,"NomadWorkbench");go.transform.localPosition=ExpeditionStructure.V(data.center)-new Vector3(0,.86f,0);
            var station=go.AddComponent<CraftingStation>();go.AddComponent<NomadWorkbench>();
            station.m_name=donor.m_name;station.m_icon=donor.m_icon;
            station.m_discoverRange=donor.m_discoverRange;station.m_rangeBuild=donor.m_rangeBuild;station.m_extraRangePerLevel=donor.m_extraRangePerLevel;
            station.m_craftRequireRoof=donor.m_craftRequireRoof;station.m_craftRequireFire=donor.m_craftRequireFire;
            station.m_showBasicRecipies=donor.m_showBasicRecipies;station.m_useDistance=donor.m_useDistance;
            station.m_useAnimation=donor.m_useAnimation;station.m_craftingSkill=donor.m_craftingSkill;
            station.m_hoverOffset=donor.m_hoverOffset;station.m_hasCraftTab=donor.m_hasCraftTab;station.m_canRepair=donor.m_canRepair;station.m_upgrader=donor.m_upgrader;
            station.m_craftItemEffects=donor.m_craftItemEffects;station.m_craftItemDoneEffects=donor.m_craftItemDoneEffects;
            station.m_repairItemDoneEffects=donor.m_repairItemDoneEffects;station.m_craftItemDoneFailEffects=donor.m_craftItemDoneFailEffects;
            station.m_roofCheckPoint=ExpeditionGeometry.New(go.transform,"RoofCheck").transform;
            station.m_roofCheckPoint.localPosition=ExpeditionStructure.V(data.roof)-go.transform.localPosition;
            station.m_connectionPoint=ExpeditionGeometry.New(go.transform,"UpgradeConnection").transform;
            station.m_connectionPoint.localPosition=ExpeditionStructure.V(data.connection)-go.transform.localPosition;
            var collider=go.AddComponent<BoxCollider>();collider.size=ExpeditionStructure.V(data.size);collider.center=new Vector3(0,.86f,0);collider.isTrigger=true;
            go.AddComponent<ExpeditionUse>().Kind=ExpeditionUse.Action.Workbench;
            // Retain the vanilla player-base/workbench area without copying any
            // networked donor object or tying the wagon to a second Piece.
            foreach(var area in prefab.GetComponentsInChildren<EffectArea>(true))
            {
                var sphere=area.GetComponent<SphereCollider>();if(sphere==null)continue;
                var child=ExpeditionGeometry.New(go.transform,"NativeWorkbenchArea");child.layer=area.gameObject.layer;
                child.transform.localPosition=prefab.transform.InverseTransformPoint(area.transform.position);
                child.transform.localScale=area.transform.lossyScale;
                var shape=child.AddComponent<SphereCollider>();shape.isTrigger=true;shape.center=sphere.center;shape.radius=sphere.radius;
                var effect=child.AddComponent<EffectArea>();effect.m_type=area.m_type;effect.m_statusEffect=area.m_statusEffect;effect.m_playerOnly=area.m_playerOnly;
                if(station.m_effectAreaCollider==null)station.m_effectAreaCollider=shape;
            }
            // No duplicate Piece, ZNetView, inventory, destruction or build recipe.
        }
        [HarmonyPatch(typeof(CraftingStation),"Start")]
        private static class IgnorePlacementGhostStation
        {
            private static bool Prefix(CraftingStation __instance)
            {
                if(__instance.GetComponent<NomadWorkbench>()==null)return true;
                var net=__instance.GetComponentInParent<ZNetView>();
                return net!=null&&net.IsValid();
            }
        }
        [HarmonyPatch(typeof(CraftingStation),"CheckUsable")]
        private static class CoveredMobileWorkbench
        {
            private static bool Prefix(CraftingStation __instance,ref bool __result)
            {
                if(__instance.GetComponent<NomadWorkbench>()==null)return true;
                var camp=__instance.GetComponentInParent<ExpeditionCamp>();
                // The enabled fur cover follows the wagon. Native raycasts
                // can miss thin moving surfaces, just as with the sleeping shelter.
                if(camp!=null&&camp.HasCover&&__instance.m_roofCheckPoint!=null&&camp.Contains(__instance.m_roofCheckPoint.position)&&!__instance.m_craftRequireFire)
                {__result=true;return false;}
                return true;
            }
        }
    }
}
