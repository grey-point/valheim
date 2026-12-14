using System;
using System.Linq;
using HarmonyLib;
using UnityEngine;

namespace HaldorWagonMod
{
    internal static class NomadChest
    {
        [ThreadStatic] private static Container permitted;
        internal static bool Open(Container container,Humanoid user,bool alt)
        {
            var previous=permitted;permitted=container;
            try{return container.Interact(user,false,alt);}finally{permitted=previous;}
        }
        internal static string Hover(Container container)
        {
            var previous=permitted;permitted=container;
            try{return container.GetHoverText();}finally{permitted=previous;}
        }
        internal static void Connect(GameObject wagon,Container container,GameObject visual,NomadChestData data)
        {
            if(container==null)throw new InvalidOperationException("Nomad chest has no wagon inventory");
            var donor=ExpeditionGeometry.Find("piece_chest_wood");var source=donor!=null?donor.GetComponent<Container>():null;
            if(source!=null){container.m_openEffects=source.m_openEffects;container.m_closeEffects=source.m_closeEffects;}
            if(visual!=null)
            {
                var nodes=visual.GetComponentsInChildren<Transform>(true);
                var open=nodes.FirstOrDefault(x=>x.name=="NomadChestOpen");var closed=nodes.FirstOrDefault(x=>x.name=="NomadChestClosed");
                container.m_open=open!=null?open.gameObject:null;container.m_closed=closed!=null?closed.gameObject:null;
            }
            var use=ExpeditionUse.Make(wagon,"RearChestInventory",ExpeditionStructure.V(data.center),ExpeditionStructure.V(data.size)+Vector3.one*.06f,ExpeditionUse.Action.Storage);
            use.transform.localRotation=Quaternion.Euler(ExpeditionStructure.V(data.angles));
            HaldorWagonPlugin.Log.LogDebug("Nomad chest connected to original Cart inventory: "+container.name);
        }
        private static bool IsNomad(Container container){return container!=null&&container.GetComponentInParent<ExpeditionCamp>()!=null;}
        [HarmonyPatch(typeof(Container),"Interact")]
        private static class ChestOnlyOpen
        {
            private static bool Prefix(Container __instance,ref bool __result)
            {if(!IsNomad(__instance)||permitted==__instance)return true;__result=false;return false;}
        }
        [HarmonyPatch(typeof(Container),"GetHoverText")]
        private static class NoBodyOpenPrompt
        {
            private static bool Prefix(Container __instance,ref string __result)
            {if(!IsNomad(__instance)||permitted==__instance)return true;__result="Nomad Wagon";return false;}
        }
    }
}
