using System;
using System.Collections.Generic;
using System.Linq;
using System.Reflection;
using System.Reflection.Emit;
using HarmonyLib;
using UnityEngine;

namespace HaldorWagonMod
{
    // Articulated functional chassis. No extra ZNetViews: the wagon owns this assembly.
    public sealed partial class ArticulatedChassis : MonoBehaviour
    {
        public Rigidbody Turntable, Carrier;
        public Rigidbody[] Wheels;
        private Rigidbody body;
        private ZNetView net;
        private Vagon cart;
        private Rigidbody[] moving;
        private Vector3[] restPositions;
        private Quaternion[] restRotations;
        private bool owner, initialized, ready, faulted;
        public bool Preview;
        private ConfigurableJoint yawJoint,pitchJoint,settlingHitch;
        private Quaternion yawRest,pitchRest;
        private Vector3 desiredHitchAnchor;
        private float lastBreakAt=-100f;
        private string lastBreakBody="none";
        private static readonly MethodInfo Detach=AccessTools.Method(typeof(Vagon),"Detach");
        internal bool PhysicsReady { get { return ready && owner && !faulted && !Preview; } }
        internal string Identity { get { return net!=null&&net.IsValid()?net.GetZDO().m_uid.ToString():gameObject.GetInstanceID().ToString(); } }
        private float nextPublish, nextLog;
        private Vector3 lastRoot;
        private readonly List<CollisionPair> ignored=new List<CollisionPair>();
        private struct CollisionPair { public Collider A,B; public bool Previous; }
        private static readonly FieldInfo AttachField=AccessTools.Field(typeof(Vagon),"m_attachJoin");

        internal static void Build(GameObject wagon,GameObject ram)
        {
            var visual=wagon.GetComponent<VisualWheelRotation>();
            if(visual==null||visual.Shafts==null||visual.FrontAxle==null||visual.Wheels.Length!=4)
                throw new Exception("Articulated chassis requires separated wheels, shafts and front axle.");
            var cart=wagon.GetComponent<Vagon>();
            var donor=ram!=null?ram.GetComponent<Vagon>():null;
            var donorWheel=donor!=null && donor.m_wheels.Length>0?donor.m_wheels[0]:null;
            var donorCollider=donorWheel!=null?donorWheel.GetComponent<MeshCollider>():null;
            if(donorCollider==null||donorCollider.sharedMesh==null)
                throw new Exception("BatteringRam wheel collider unavailable; chassis cannot be built.");
            // Inspect-before-mutate above. Only donor wheel contact geometry/material is
            // reused: runtime diagnostics show no vanilla articulated bogie to clone.
            var chassis=wagon.AddComponent<ArticulatedChassis>();
            chassis.body=wagon.GetComponent<Rigidbody>();
            chassis.Turntable=NewBody("FrontTurntable",wagon.transform,new Vector3(0,1.25f,-2f),3);
            LimitedJoint(chassis.Turntable,chassis.body,Vector3.up,Vector3.forward,32,1.5f);
            // Offset pitch pivot 0.55 m behind the axle. Pitch moves the wheel centres
            // as well as the shafts. There is intentionally no roll DOF in this build.
            chassis.Carrier=NewBody("FrontAxleCarrier",chassis.Turntable.transform,new Vector3(0,0,.55f),3.6f);
            LimitedJoint(chassis.Carrier,chassis.Turntable,Vector3.right,Vector3.up,18,.8f);
            chassis.Wheels=new Rigidbody[4];
            for(int i=0;i<4;i++)
            {
                bool front=i<2;
                var parent=front?chassis.Carrier:chassis.body;
                var wheelPos=new Vector3((i%2==0?-1:1)*1.44284f,1,front?-2:2);
                var wheel=NewBody((front?"Front":"Rear")+(i%2==0?"Left":"Right")+"Wheel",parent.transform,
                    parent.transform.InverseTransformPoint(wagon.transform.TransformPoint(wheelPos)),2.1f);
                wheel.transform.rotation=wagon.transform.rotation;
                var contact=new GameObject("WheelContact");contact.layer=donorCollider.gameObject.layer;
                contact.transform.SetParent(wheel.transform,false);
                var meshBounds=donorCollider.sharedMesh.bounds;
                contact.transform.localScale=new Vector3(.14f/meshBounds.size.x,1.96f/meshBounds.size.y,1.96f/meshBounds.size.z);
                contact.transform.localPosition=-Vector3.Scale(meshBounds.center,contact.transform.localScale);
                var collider=contact.AddComponent<MeshCollider>();collider.sharedMesh=donorCollider.sharedMesh;
                collider.convex=true;collider.sharedMaterial=donorCollider.sharedMaterial;
                var joint=LockedJoint(wheel,parent,Vector3.right,Vector3.up);
                joint.angularXMotion=ConfigurableJointMotion.Free;joint.projectionMode=JointProjectionMode.None;
                chassis.Wheels[i]=wheel;
                // Visual spin stays independent of the physics wheel. The mount follows
                // steering/pitch without inheriting physics-wheel spin twice.
                var mount=new GameObject("VisualWheelMount"+i).transform;mount.SetParent(parent.transform,false);
                mount.position=visual.Wheels[i].position;mount.rotation=wagon.transform.rotation;
                visual.Wheels[i].SetParent(mount,true);
            }
            visual.Shafts.SetParent(chassis.Carrier.transform,true);
            visual.FrontAxle.SetParent(chassis.Carrier.transform,true);
            cart.m_attachPoint.SetParent(chassis.Carrier.transform,true);
            if(cart.m_lineAttachPoints0!=null)cart.m_lineAttachPoints0.SetParent(chassis.Carrier.transform,true);
            if(cart.m_lineAttachPoints1!=null)cart.m_lineAttachPoints1.SetParent(chassis.Carrier.transform,true);
            var hotspot=wagon.transform.Find("LoxHitch");if(hotspot!=null)hotspot.SetParent(chassis.Carrier.transform,true);
            // Remove old physical Cart wheels and body colliders. A high keel collider
            // avoids retaining the handcart undercarriage as a terrain-catching obstacle.
            foreach(var old in cart.m_wheels)if(old!=null)UnityEngine.Object.DestroyImmediate(old.gameObject);
            foreach(var c in wagon.GetComponentsInChildren<Collider>(true))
                if(!c.isTrigger && c.GetComponentInParent<Rigidbody>(true)==chassis.body)UnityEngine.Object.DestroyImmediate(c);
            var keel=wagon.AddComponent<BoxCollider>();keel.center=new Vector3(0,2.08f,.60f);keel.size=new Vector3(1.85f,.36f,5.25f);
            // Cart has no vanilla Chair. A slippery collider opts into
            // UpdateSnow's chair-only sled logic. Wheels keep donor materials.
            cart.m_slipperyCollider=null;
            WagonCollision.BuildBed(wagon);
            cart.m_wheels=chassis.Wheels;
            chassis.body.solverIterations=20;chassis.body.solverVelocityIterations=8;
            chassis.body.maxDepenetrationVelocity=2;
            chassis.body.centerOfMass=new Vector3(0,1.65f,.35f);
            chassis.SetMass(cart.m_baseMass);
            HaldorWagonPlugin.Log.LogDebug("Articulated chassis built: BatteringRam wheel contacts; yaw +/-32, offset pitch +/-18; shafts AND actual hitch on carrier; four physical wheels; roll locked.");
        }
        private static Rigidbody NewBody(string name,Transform parent,Vector3 pos,float mass)
        {
            var go=new GameObject(name);go.layer=parent.gameObject.layer;go.transform.SetParent(parent,false);go.transform.localPosition=pos;
            var rb=go.AddComponent<Rigidbody>();rb.mass=mass;rb.linearDamping=0;rb.angularDamping=.1f;
            rb.solverIterations=20;rb.solverVelocityIterations=8;rb.maxDepenetrationVelocity=2;
            rb.collisionDetectionMode=CollisionDetectionMode.ContinuousDynamic;
            rb.interpolation=RigidbodyInterpolation.Interpolate;rb.maxAngularVelocity=15;
            // Colliderless bogies need explicit finite inertia.
            rb.inertiaTensor=Vector3.one*.8f;rb.inertiaTensorRotation=Quaternion.identity;
            return rb;
        }
        private static ConfigurableJoint LockedJoint(Rigidbody child,Rigidbody parent,Vector3 axis,Vector3 secondary)
        {
            var j=child.gameObject.AddComponent<ConfigurableJoint>();j.autoConfigureConnectedAnchor=false;
            j.connectedBody=parent;j.anchor=Vector3.zero;j.connectedAnchor=parent.transform.InverseTransformPoint(child.transform.position);
            j.axis=axis;j.secondaryAxis=secondary;
            j.xMotion=j.yMotion=j.zMotion=ConfigurableJointMotion.Locked;
            j.angularXMotion=j.angularYMotion=j.angularZMotion=ConfigurableJointMotion.Locked;
            j.enableCollision=false;j.enablePreprocessing=true;
            j.projectionMode=JointProjectionMode.PositionAndRotation;j.projectionDistance=.05f;j.projectionAngle=3f;
            return j;
        }
        private static void LimitedJoint(Rigidbody child,Rigidbody parent,Vector3 axis,Vector3 secondary,float limit,float damping)
        {
            var j=LockedJoint(child,parent,axis,secondary);j.angularXMotion=ConfigurableJointMotion.Limited;
            j.lowAngularXLimit=new SoftJointLimit{limit=-limit,bounciness=0,contactDistance=2};
            j.highAngularXLimit=new SoftJointLimit{limit=limit,bounciness=0,contactDistance=2};
            // Damping only: no centering spring fighting the lox's natural pull.
            j.angularXDrive=new JointDrive{positionSpring=0,positionDamper=damping,maximumForce=30};
        }
        private bool BodiesValid()
        {
            return body!=null&&Turntable!=null&&Carrier!=null&&Wheels!=null&&Wheels.Length==4&&Wheels.All(w=>w!=null);
        }
        internal void SetMass(float total)
        {
            if(Preview||faulted)return;
            if(body==null)body=GetComponent<Rigidbody>();
            if(!BodiesValid())return; // Runtime validation reports the named missing body once.
            body.mass=total*.5f;Turntable.mass=total*.10f;Carrier.mass=total*.12f;
            foreach(var wheel in Wheels)wheel.mass=total*.07f;
            // Use finite inertia appropriate to the long shaft assembly, rather than
            // the same tiny tensor for every colliderless body at every cargo mass.
            Turntable.inertiaTensor=Vector3.one*Turntable.mass*.8f;
            Carrier.inertiaTensor=new Vector3(3f,3f,.5f)*Carrier.mass;
            foreach(var wheel in Wheels)wheel.ResetInertiaTensor();
        }
        private string MissingBodies()
        {
            var missing=new List<string>();
            if(body==null)missing.Add("WagonBody");if(Turntable==null)missing.Add("FrontTurntable");if(Carrier==null)missing.Add("FrontAxleCarrier");
            for(int i=0;i<4;i++)if(Wheels==null||Wheels.Length<=i||Wheels[i]==null)missing.Add("Wheel"+i);
            return string.Join(",",missing.ToArray());
        }
        private void Fail(string reason)
        {
            if(faulted)return;faulted=true;ready=false;
            HaldorWagonPlugin.Log.LogError("Chassis disabled wagon="+Identity+" reason="+reason);
            if(cart!=null&&net!=null&&net.IsValid()&&net.IsOwner())Detach.Invoke(cart,null);
            if(moving!=null)foreach(var rb in moving)if(rb!=null){rb.collisionDetectionMode=CollisionDetectionMode.ContinuousSpeculative;rb.isKinematic=true;}
            enabled=false;
        }
        private void Start()
        {
            body=GetComponent<Rigidbody>();net=GetComponent<ZNetView>();cart=GetComponent<Vagon>();
            // Placement previews deliberately have no network identity or physics bodies.
            if(Preview||net==null||!net.IsValid()){enabled=false;return;}
            if(!BodiesValid()){Fail("missing bodies: "+MissingBodies());return;}
            Physics.SyncTransforms();
            moving=new[]{Turntable,Carrier}.Concat(Wheels).ToArray();
            restPositions=moving.Select(r=>r.transform.localPosition).ToArray();
            restRotations=moving.Select(r=>r.transform.localRotation).ToArray();lastRoot=transform.position;
            // Recreate our constraints after instance placement so PhysX establishes
            // reference frames in this instance's actual starting orientation.
            foreach(var rb in moving)
            {
                foreach(var j in rb.GetComponents<ConfigurableJoint>())UnityEngine.Object.DestroyImmediate(j);
                if(rb.GetComponent<ChassisJointEvents>()==null)rb.gameObject.AddComponent<ChassisJointEvents>();
            }
            LimitedJoint(Turntable,body,Vector3.up,Vector3.forward,32,3f);
            LimitedJoint(Carrier,Turntable,Vector3.right,Vector3.up,18,2f);
            yawJoint=Turntable.GetComponent<ConfigurableJoint>();pitchJoint=Carrier.GetComponent<ConfigurableJoint>();
            yawRest=Quaternion.Inverse(body.rotation)*Turntable.rotation;
            pitchRest=Quaternion.Inverse(Turntable.rotation)*Carrier.rotation;
            for(int i=0;i<4;i++)
            {
                var bearing=LockedJoint(Wheels[i],i<2?Carrier:body,Vector3.right,Vector3.up);
                bearing.angularXMotion=ConfigurableJointMotion.Free;bearing.projectionMode=JointProjectionMode.None;
            }
            var colliders=GetComponentsInChildren<Collider>(true).Where(c=>!c.isTrigger).ToArray();
            for(int i=0;i<colliders.Length;i++)for(int j=i+1;j<colliders.Length;j++)
            {
                if(colliders[i].attachedRigidbody==colliders[j].attachedRigidbody)continue;
                ignored.Add(new CollisionPair{A=colliders[i],B=colliders[j],Previous=Physics.GetIgnoreCollision(colliders[i],colliders[j])});
                Physics.IgnoreCollision(colliders[i],colliders[j],true);
            }
            SetMass(cart.m_baseMass+cart.m_container.GetInventory().GetTotalWeight()*cart.m_itemWeightMassFactor);
            CaptureRecoveryPose();
            ready=true;
            HaldorWagonPlugin.Log.LogDebug("Chassis initialized wagon="+Identity+" bodies=7 joints=6 yawRest="+yawRest+" pitchRest="+pitchRest
                +" yawAnchorError="+AnchorError(yawJoint).ToString("F4")+" pitchAnchorError="+AnchorError(pitchJoint).ToString("F4"));
            FixedUpdate();
        }
        internal void JointBroken(string source,float force)
        {
            lastBreakAt=Time.time;lastBreakBody=source;
            var hitch=cart!=null?AttachField.GetValue(cart) as ConfigurableJoint:null;
            HaldorWagonPlugin.Log.LogWarning("Chassis joint break wagon="+Identity+" source="+source+" force="+force
                +" hitchPresent="+(hitch!=null)+" yawPresent="+(yawJoint!=null)+" pitchPresent="+(pitchJoint!=null));
        }
        internal string LossContext()
        {
            return " wagon="+Identity+" lastBreakBody="+lastBreakBody+" secondsSinceBreak="+(Time.time-lastBreakAt).ToString("F2");
        }
        private static float AnchorError(ConfigurableJoint j)
        {
            if(j==null||j.connectedBody==null)return -1;
            return Vector3.Distance(j.transform.TransformPoint(j.anchor),j.connectedBody.transform.TransformPoint(j.connectedAnchor));
        }
        // Twist about the permitted axis, measured relative to the connected body
        // and the captured rest rotation. Also report forbidden-axis swing separately.
        private static float Twist(Rigidbody child,Rigidbody parent,Quaternion rest,Vector3 axis,out float swing)
        {
            var delta=Quaternion.Inverse(rest)*(Quaternion.Inverse(parent.rotation)*child.rotation);
            var vector=new Vector3(delta.x,delta.y,delta.z);var projection=axis*Vector3.Dot(vector,axis);
            var twist=new Quaternion(projection.x,projection.y,projection.z,delta.w).normalized;
            swing=Quaternion.Angle(Quaternion.identity,delta*Quaternion.Inverse(twist));
            return Mathf.DeltaAngle(0,2*Mathf.Atan2(Vector3.Dot(projection,axis),delta.w)*Mathf.Rad2Deg);
        }
        private void SettleHitch()
        {
            if(settlingHitch==null||settlingHitch.connectedBody==null)return;
            // Advance only after the existing constraint has caught up. Never teleport
            // the lox, wagon, or an anchor several metres in one simulation step.
            if(AnchorError(settlingHitch)<.30f)
                settlingHitch.connectedAnchor=Vector3.MoveTowards(settlingHitch.connectedAnchor,desiredHitchAnchor,.75f*Time.fixedDeltaTime);
            if((settlingHitch.connectedAnchor-desiredHitchAnchor).sqrMagnitude<.0001f)
            {
                HaldorWagonPlugin.Log.LogDebug("Hitch settled wagon="+Identity);settlingHitch=null;
            }
        }
        private void FixedUpdate()
        {
            if(!ready||Preview||faulted)return;
            if(!BodiesValid()){Fail("runtime missing bodies: "+MissingBodies());return;}
            if(yawJoint==null||pitchJoint==null){Fail("structural joint missing"+LossContext());return;}
            bool valid=net!=null&&net.IsValid();bool nowOwner=valid&&net.IsOwner();
            if(!initialized||nowOwner!=owner)
            {
                if(initialized&&owner&&!nowOwner)GetComponent<LoxWagonController>().ReleaseLocalHitch();
                foreach(var rb in moving)
                {
                    if(!nowOwner)rb.collisionDetectionMode=CollisionDetectionMode.ContinuousSpeculative;
                    rb.isKinematic=!nowOwner;
                    if(nowOwner)rb.collisionDetectionMode=CollisionDetectionMode.ContinuousDynamic;
                }
                if(nowOwner)
                    for(int i=0;i<moving.Length;i++)
                    {
                        var rb=moving[i];
                        rb.transform.localPosition=net.GetZDO().GetVec3("lw_chassis_p"+i,rb.transform.localPosition);
                        rb.transform.localRotation=net.GetZDO().GetQuaternion("lw_chassis_q"+i,rb.transform.localRotation);
                        rb.position=rb.transform.position;rb.rotation=rb.transform.rotation;
                        rb.linearVelocity=net.GetZDO().GetVec3("lw_chassis_v"+i,body.linearVelocity);
                        rb.angularVelocity=net.GetZDO().GetVec3("lw_chassis_w"+i,body.angularVelocity);
                    }
                owner=nowOwner;initialized=true;
                HaldorWagonPlugin.Log.LogDebug("Articulated chassis physics owner="+owner);
            }
            if(!valid)return;
            if(owner)
            {
                SettleHitch();
                // Teleports must not leave child rigidbodies kilometres behind the root.
                if((transform.position-lastRoot).sqrMagnitude>100)
                    for(int i=0;i<moving.Length;i++)
                    {
                        var t=moving[i].transform;t.localPosition=restPositions[i];t.localRotation=restRotations[i];
                        moving[i].position=t.position;moving[i].rotation=t.rotation;
                        moving[i].linearVelocity=body.linearVelocity;moving[i].angularVelocity=Vector3.zero;
                    }
                if(Time.time>=nextPublish)
                {
                    nextPublish=Time.time+.1f;
                    for(int i=0;i<moving.Length;i++)
                    {
                        net.GetZDO().Set("lw_chassis_p"+i,moving[i].transform.localPosition);
                        net.GetZDO().Set("lw_chassis_q"+i,moving[i].transform.localRotation);
                        net.GetZDO().Set("lw_chassis_v"+i,moving[i].linearVelocity);
                        net.GetZDO().Set("lw_chassis_w"+i,moving[i].angularVelocity);
                    }
                }
                if(Time.time>=nextLog)
                {
                    nextLog=Time.time+10;
                    var hitch=AttachField.GetValue(cart) as ConfigurableJoint;
                    float gap=hitch!=null&&hitch.connectedBody!=null?Vector3.Distance(hitch.transform.TransformPoint(hitch.anchor),hitch.connectedBody.transform.TransformPoint(hitch.connectedAnchor)):0;
                    float yawSwing,pitchSwing;
                    float yaw=Twist(Turntable,body,yawRest,Vector3.up,out yawSwing);
                    float pitch=Twist(Carrier,Turntable,pitchRest,Vector3.right,out pitchSwing);
                    HaldorWagonPlugin.Log.LogDebug("Chassis state wagon="+Identity+" yawTwist="+yaw.ToString("F1")+" pitchTwist="+pitch.ToString("F1")
                        +" yawSwing="+yawSwing.ToString("F1")+" pitchSwing="+pitchSwing.ToString("F1")
                        +" yawAnchorError="+AnchorError(yawJoint).ToString("F3")+" pitchAnchorError="+AnchorError(pitchJoint).ToString("F3")
                        +" attached="+(hitch!=null)+" settling="+(settlingHitch!=null)+" hitchGap="+gap.ToString("F3")+" speed="+body.linearVelocity.magnitude.ToString("F2"));
                }
            }
            else
                for(int i=0;i<moving.Length;i++)
                {
                    var t=moving[i].transform;
                    t.localPosition=net.GetZDO().GetVec3("lw_chassis_p"+i,restPositions[i]);
                    t.localRotation=net.GetZDO().GetQuaternion("lw_chassis_q"+i,restRotations[i]);
                }
            lastRoot=transform.position;
        }
        internal void PublishForHandoff()
        {
            if(!PhysicsReady||net==null||!net.IsValid()||!net.IsOwner())return;
            for(int i=0;i<moving.Length;i++)
            {
                net.GetZDO().Set("lw_chassis_p"+i,moving[i].transform.localPosition);
                net.GetZDO().Set("lw_chassis_q"+i,moving[i].transform.localRotation);
                net.GetZDO().Set("lw_chassis_v"+i,moving[i].linearVelocity);
                net.GetZDO().Set("lw_chassis_w"+i,moving[i].angularVelocity);
            }
        }
        private void OnDestroy()
        {
            foreach(var pair in ignored)if(pair.A!=null&&pair.B!=null)Physics.IgnoreCollision(pair.A,pair.B,pair.Previous);
        }
        internal static ConfigurableJoint MakeHitch(GameObject wagon)
        {
            var chassis=wagon.GetComponent<ArticulatedChassis>();
            if(chassis!=null&&(!chassis.ready||chassis.faulted||!chassis.BodiesValid()))
                throw new InvalidOperationException("Articulated chassis is not ready for hitching.");
            return (chassis!=null?chassis.Carrier.gameObject:wagon).AddComponent<ConfigurableJoint>();
        }
        [HarmonyPatch(typeof(Vagon),"AttachTo")]
        private static class RouteHitch
        {
            private static IEnumerable<CodeInstruction> Transpiler(IEnumerable<CodeInstruction> instructions)
            {
                bool patched=false;
                foreach(var instruction in instructions)
                {
                    var method=instruction.operand as MethodInfo;
                    if(method!=null && method.Name=="AddComponent" && method.IsGenericMethod && method.GetGenericArguments()[0]==typeof(ConfigurableJoint))
                    {
                        instruction.opcode=OpCodes.Call;instruction.operand=AccessTools.Method(typeof(ArticulatedChassis),"MakeHitch");patched=true;
                    }
                    yield return instruction;
                }
                if(!patched)throw new Exception("Cannot route vanilla hitch joint to articulated carrier.");
            }
            private static void Postfix(Vagon __instance)
            {
                var chassis=__instance.GetComponent<ArticulatedChassis>();if(chassis==null)return;
                var joint=AttachField.GetValue(__instance) as ConfigurableJoint;if(joint==null)return;
                joint.anchor=joint.transform.InverseTransformPoint(__instance.m_attachPoint.position);
                joint.enableCollision=false;
                chassis.desiredHitchAnchor=__instance.m_attachOffset;
                if(!HaldorWagonPlugin.AllowHumanPulling.Value)WagonMount.FitJoint(joint);
                float initialGap=AnchorError(joint);
                joint.connectedAnchor=joint.connectedBody.transform.InverseTransformPoint(__instance.m_attachPoint.position);
                joint.xMotion=joint.yMotion=joint.zMotion=ConfigurableJointMotion.Limited;
                joint.linearLimit=new SoftJointLimit{limit=.08f,bounciness=0,contactDistance=.01f};
                // Retain the native spring/damper and finite break threshold. Release
                // the inherited locked Z axis that otherwise snaps a long lever into place.
                chassis.settlingHitch=joint;
                HaldorWagonPlugin.Log.LogDebug("Hitch settling wagon="+chassis.Identity+" initialNominalGap="+initialGap.ToString("F3")
                    +" actualGap="+AnchorError(joint).ToString("F3")+" spring="+joint.linearLimitSpring.spring+" damper="+joint.linearLimitSpring.damper+" breakForce="+joint.breakForce);
            }
        }
        [HarmonyPatch(typeof(Player),"SetupPlacementGhost")]
        private static class IgnorePlacementPreview
        {
            private static void Postfix(Player __instance)
            {
                var ghost=AccessTools.Field(typeof(Player),"m_placementGhost").GetValue(__instance) as GameObject;
                if(ghost==null)return;
                var chassis=ghost.GetComponent<ArticulatedChassis>();if(chassis==null)return;
                chassis.Preview=true;chassis.enabled=false;
                var cart=ghost.GetComponent<Vagon>();if(cart!=null){cart.CancelInvoke();cart.enabled=false;}
                var controller=ghost.GetComponent<LoxWagonController>();if(controller!=null)controller.enabled=false;
            }
        }
        [HarmonyPatch(typeof(Vagon),"SetMass")]
        private static class PreserveMassRatios
        {
            private static bool Prefix(Vagon __instance,float __0)
            {
                var chassis=__instance.GetComponent<ArticulatedChassis>();if(chassis==null)return true;
                if(!chassis.Preview)chassis.SetMass(__0);return false;
            }
        }
    }
    public sealed class ChassisJointEvents : MonoBehaviour
    {
        private void OnJointBreak(float force)
        {
            var chassis=GetComponentInParent<ArticulatedChassis>();
            if(chassis!=null)chassis.JointBroken(gameObject.name,force);
        }
    }
}
