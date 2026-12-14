using System;
using System.Collections.Generic;
using System.Reflection;
using System.Reflection.Emit;
using HarmonyLib;
using UnityEngine;
namespace HaldorWagonMod
{
    internal static class WagonInventoryRange
    {
        private static readonly FieldInfo Current=AccessTools.Field(typeof(InventoryGui),"m_currentContainer");
        private static readonly FieldInfo CloseDistance=AccessTools.Field(typeof(InventoryGui),"m_autoCloseDistance");
        internal static float Distance(Container container,Vector3 point)
        {
            var root=container.GetComponent<Rigidbody>();float result=float.PositiveInfinity;
            // Cargo-body contacts only: neither long shafts, wheels nor interaction
            // triggers enlarge the inventory's usable surface.
            foreach(var c in container.GetComponentsInChildren<Collider>())
                if(c.enabled && !c.isTrigger && c.attachedRigidbody==root)
                    result=Mathf.Min(result,Vector3.Distance(point,c.ClosestPoint(point)));
            return float.IsPositiveInfinity(result)?Vector3.Distance(container.transform.position,point):result;
        }
        internal static bool CanAccess(Container container,Humanoid user)
        {
            if(user==null || InventoryGui.instance==null)return false;
            return Distance(container,user.transform.position)<=Mathf.Max(0,(float)CloseDistance.GetValue(InventoryGui.instance)-.1f);
        }
        private static float ContainerDistance(Vector3 original,Vector3 player,InventoryGui gui)
        {
            var container=Current.GetValue(gui) as Container;
            if(container==null || container.GetComponent<LoxWagonController>()==null)return Vector3.Distance(original,player);
            return Distance(container,player);
        }
        [HarmonyPatch(typeof(InventoryGui),"UpdateContainer")]
        private static class KeepCargoOpenAtBody
        {
            private static IEnumerable<CodeInstruction> Transpiler(IEnumerable<CodeInstruction> instructions)
            {
                int count=0;var distance=AccessTools.Method(typeof(Vector3),"Distance",new[]{typeof(Vector3),typeof(Vector3)});
                foreach(var i in instructions)
                {
                    if(i.Calls(distance))
                    {
                        // Preserve incoming branch labels on the first instruction.
                        i.opcode=OpCodes.Ldarg_0;i.operand=null;yield return i;
                        yield return new CodeInstruction(OpCodes.Call,AccessTools.Method(typeof(WagonInventoryRange),"ContainerDistance"));count++;
                    }
                    else yield return i;
                }
                if(count!=1)throw new Exception("Unexpected inventory distance-check layout; wagon range patch not applied");
            }
        }
    }
}
