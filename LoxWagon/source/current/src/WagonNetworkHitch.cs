using System;
using System.Collections.Generic;
using System.Linq;
using System.Reflection;
using System.Reflection.Emit;
using HarmonyLib;
using UnityEngine;

namespace HaldorWagonMod
{
    public sealed partial class LoxWagonController
    {
        private const string TargetKey = "lw_hitch_target";
        private static readonly FieldInfo AttachedObjectField = AccessTools.Field(typeof(Vagon), "m_attachedObject");
        private static readonly int AttachedHash = ZDOVars.s_attachJointHash;
        private static readonly MethodInfo UpdateAudio = AccessTools.Method(typeof(Vagon), "UpdateAudio");
        private static readonly MethodInfo CanAttach = AccessTools.Method(typeof(Vagon), "CanAttach");
        private float nextRestore;
        internal ZDOID HitchTarget { get { return _net != null && _net.IsValid() ? _net.GetZDO().GetZDOID(TargetKey) : ZDOID.None; } }

        // Local physics lifetime is separate from persistent hitch intent. In particular,
        // ownership loss and target streaming must NEVER write an unhitched ZDO.
        internal void ReleaseLocalHitch()
        {
            if (_cart == null) return;
            var joint = HitchJoint;
            JointField.SetValue(_cart, null);
            AttachedObjectField.SetValue(_cart, null);
            if (joint != null) UnityEngine.Object.DestroyImmediate(joint);
            _hadJoint = false;
            ReleaseCollisionPairs();
        }
        internal bool BeforeDetach()
        {
            if (_net == null || !_net.IsValid() || !_net.IsOwner())
            {
                ReleaseLocalHitch();
                return false;
            }
            bool attached = HitchJoint != null || _cart.IsAttached() || HitchTarget != ZDOID.None;
            if (!attached) return false; // No repeated force impulses or tracing on idle wagons.
            _net.GetZDO().Set(TargetKey, ZDOID.None);
            if (HitchJoint != null) LogDetach();
            ReleaseCollisionPairs();
            _hadJoint = false;
            return true;
        }
        internal void RequestHitch(Character lox)
        {
            _net.GetZDO().Set(TargetKey, lox.GetZDOID());
            _net.GetZDO().Set(AttachedHash, true);
            nextRestore = 0;
            TickNetworkHitch();
        }
        private void TickNetworkHitch()
        {
            if (!_net.IsOwner()) { if (HitchJoint != null) ReleaseLocalHitch(); return; }
            var chassis = GetComponent<ArticulatedChassis>();
            if (chassis == null || !chassis.PhysicsReady) return;
            var target = HitchTarget;
            if (target == ZDOID.None)
            {
                // 0.7.3 stored only a boolean. No target can be recovered from that
                // after a reload; clear that stale flag once and allow manual hitching.
                if (HitchJoint == null && _cart.IsAttached()) _net.GetZDO().Set(AttachedHash, false);
                return;
            }
            var go = ZNetScene.instance != null ? ZNetScene.instance.FindInstance(target) : null;
            if (go == null) { ReleaseLocalHitch(); return; } // Streamed out, not a user detach.
            var character = go.GetComponent<Character>();
            var targetNet = go.GetComponent<ZNetView>();
            var targetBody = go.GetComponent<Rigidbody>();
            if (character == null || character.IsDead() || !character.IsTamed() || Utils.GetPrefabName(go) != "Lox")
            { Detach.Invoke(_cart, null); return; }
            if (targetNet == null || !targetNet.IsValid() || targetBody == null) { ReleaseLocalHitch(); return; }
            long loxOwner = targetNet.GetZDO().GetOwner();
            if (loxOwner == 0) { ReleaseLocalHitch(); return; }
            if (loxOwner != _net.GetZDO().GetOwner())
            {
                // Follow the lox's authority, never steal it from its rider. One peer
                // must simulate both sides of the joint. Publish before relinquishing.
                chassis.PublishForHandoff();
                _net.GetZDO().SetOwner(loxOwner);
                ReleaseLocalHitch();
                HaldorWagonPlugin.Log.LogDebug("Hitch authority handed to lox owner wagon=" + _net.GetZDO().m_uid + " target=" + target);
                return;
            }
            var joint = HitchJoint;
            if (joint != null && joint.connectedBody != targetBody) { ReleaseLocalHitch(); joint = null; }
            if (joint != null)
            {
                if (!(bool)CanAttach.Invoke(_cart, new object[] { go })) Detach.Invoke(_cart, null);
                return;
            }
            if (_hadJoint) { Detach.Invoke(_cart, null); return; } // Actual broken constraint.
            if (Time.time < nextRestore) return;
            nextRestore = Time.time + 1f;
            if (!(bool)CanAttach.Invoke(_cart, new object[] { go })) { Detach.Invoke(_cart, null); return; }
            try
            {
                Attach.Invoke(_cart, new object[] { go });
                _hadJoint = HitchJoint != null;
                HaldorWagonPlugin.Log.LogDebug("Hitch restored by owner wagon=" + _net.GetZDO().m_uid + " target=" + target);
            }
            catch (Exception e) { ReleaseLocalHitch(); HaldorWagonPlugin.Log.LogError("Hitch restore failed: " + e); }
        }

        [HarmonyPatch(typeof(Vagon), "Update")]
        private static class NetworkHitchUpdate
        {
            private static bool Prefix(Vagon __instance)
            {
                var controller = __instance.GetComponent<LoxWagonController>();
                if (controller == null || HaldorWagonPlugin.AllowHumanPulling.Value) return true;
                // Vanilla Update detaches every non-owner whenever the replicated
                // attached boolean is true. Our FixedUpdate owns the lox lifecycle.
                if (controller._net != null && controller._net.IsValid())
                    UpdateAudio.Invoke(__instance, new object[] { Time.deltaTime });
                return false;
            }
        }
        [HarmonyPatch(typeof(Vagon), "LateUpdate")]
        private static class RemoteHitchRope
        {
            private static bool Prefix(Vagon __instance)
            {
                var controller = __instance.GetComponent<LoxWagonController>();
                if (controller == null || HaldorWagonPlugin.AllowHumanPulling.Value) return true;
                var rope = __instance.GetComponent<LineRenderer>();
                if (rope == null) return false;
                var go = ZNetScene.instance != null ? ZNetScene.instance.FindInstance(controller.HitchTarget) : null;
                rope.enabled = go != null;
                if (go != null)
                {
                    rope.positionCount = 3;
                    rope.SetPosition(0, __instance.m_lineAttachPoints0.position);
                    rope.SetPosition(1, go.transform.position + __instance.m_lineAttachOffset);
                    rope.SetPosition(2, __instance.m_lineAttachPoints1.position);
                }
                return false;
            }
        }
        internal static void PrepareAttach(Vagon cart)
        {
            var controller = cart.GetComponent<LoxWagonController>();
            if (controller != null) controller.ReleaseLocalHitch();
            else AccessTools.Method(typeof(Vagon), "DetachAll").Invoke(null, null);
        }
        [HarmonyPatch(typeof(Vagon), "AttachTo")]
        private static class PersistHitchTarget
        {
            private static IEnumerable<CodeInstruction> Transpiler(IEnumerable<CodeInstruction> instructions)
            {
                int replacements = 0;
                foreach (var instruction in instructions)
                {
                    if (instruction.Calls(AccessTools.Method(typeof(Vagon), "DetachAll")))
                    {
                        // Keep branch labels on the new first instruction.
                        instruction.opcode = OpCodes.Ldarg_0; instruction.operand = null;
                        yield return instruction;
                        yield return new CodeInstruction(OpCodes.Call, AccessTools.Method(typeof(LoxWagonController), "PrepareAttach"));
                        replacements++;
                    }
                    else yield return instruction;
                }
                if (replacements != 1) throw new Exception("Cannot isolate LoxWagon hitch from vanilla DetachAll");
            }
            private static void Postfix(Vagon __instance, GameObject __0)
            {
                var c = __instance.GetComponent<LoxWagonController>();
                if (c == null || c._net == null || !c._net.IsValid() || !c._net.IsOwner() || c.HitchJoint == null) return;
                var targetNet = __0.GetComponent<ZNetView>();
                if (targetNet == null || !targetNet.IsValid()) return;
                c._net.GetZDO().Set(TargetKey, targetNet.GetZDO().m_uid);
                c._net.GetZDO().Set(AttachedHash, true);
                c._hadJoint = true;
            }
        }
        // Vanilla carts still detach one another as before. They no longer tear
        // down independently hitched expedition wagons when a player pulls a cart.
        [HarmonyPatch(typeof(Vagon), "DetachAll")]
        private static class ProtectOtherWagons
        {
            private static bool Prefix()
            {
                var wagons = (List<Vagon>)AccessTools.Field(typeof(Vagon), "m_instances").GetValue(null);
                foreach (var cart in wagons.ToArray())
                    if (cart != null && cart.GetComponent<LoxWagonController>() == null) Detach.Invoke(cart, null);
                return false;
            }
        }
    }
}
