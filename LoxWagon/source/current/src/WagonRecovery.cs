using System;
using System.Collections.Generic;
using System.Linq;
using UnityEngine;

namespace HaldorWagonMod
{
    public sealed class WagonRecovery : MonoBehaviour
    {
        private const string RequestRpc="lw_right_wagon", ResultRpc="lw_right_result";
        private ZNetView net;
        private ArticulatedChassis chassis;
        private float nextRequest,nextRecovery;
        public bool IsOverturned { get { return Vector3.Dot(transform.up,Vector3.up)<.574f; } }
        private void Awake()
        {
            net=GetComponent<ZNetView>();chassis=GetComponent<ArticulatedChassis>();
            if(net==null || !net.IsValid())return;
            net.Register<ZDOID>(RequestRpc,OnRequest);
            net.Register<string>(ResultRpc,(sender,message)=>{
                if(net.IsValid() && sender==net.GetZDO().GetOwner() && Player.m_localPlayer!=null)
                    Player.m_localPlayer.Message(MessageHud.MessageType.Center,message);
            });
        }
        public string GetHoverName(){return "Wagon";}
        public float GetHoverOffset(){return 0;}
        public string GetHoverText()
        {
            var cart=GetComponent<Vagon>();
            string normal=cart.IsAttached()?"Detach":"Use wagon";
            return Localization.instance.Localize("Wagon\n[<color=yellow><b>$KEY_Use</b></color>] "+normal+"\n[<color=yellow><b>$KEY_AltPlace + $KEY_Use</b></color>] Right wagon");
        }
        public bool UseItem(Humanoid user,ItemDrop.ItemData item){return false;}
        public bool Interact(Humanoid user,bool hold,bool alt)
        {
            if(!alt)return GetComponent<Vagon>().Interact(user,hold,false);
            if(hold || !(user is Player) || net==null || !net.IsValid() || !IsOverturned)return false;
            if(Time.time<nextRequest)return true;
            nextRequest=Time.time+1;
            net.InvokeRPC(RequestRpc,user.GetZDOID());
            return true;
        }
        private bool Own(Collider c){return c!=null && c.transform.IsChildOf(transform);}
        private bool Near(Player player)
        {
            return GetComponentsInChildren<Collider>().Any(c=>c.enabled && Vector3.Distance(c.ClosestPoint(player.transform.position),player.transform.position)<3.5f);
        }
        private void OnRequest(long sender,ZDOID playerId)
        {
            if(net==null || !net.IsValid() || !net.IsOwner() || Time.time<nextRecovery)return;
            var go=ZNetScene.instance.FindInstance(playerId);
            var player=go!=null?go.GetComponent<Player>():null;
            var playerNet=go!=null?go.GetComponent<ZNetView>():null;
            if(player==null || player.IsDead() || playerNet==null || !playerNet.IsValid() || playerNet.GetZDO().GetOwner()!=sender || !Near(player))return;
            nextRecovery=Time.time+1;
            string reason=TryRecover();
            net.InvokeRPC(sender,ResultRpc,reason);
        }
        private string TryRecover()
        {
            if(!IsOverturned)return "Wagon is already upright.";
            if(chassis==null || !chassis.PhysicsReady)return "Wait a moment before righting the wagon.";
            var controller=GetComponent<LoxWagonController>();
            if(GetComponent<Vagon>().IsAttached() || controller.HitchTarget!=ZDOID.None || controller.HitchJoint!=null)
                return "Detach the wagon before righting it.";
            // Passengers and riders immediately beside the wagon must still dismount.
            if(Player.GetAllPlayers().Any(p=>p.IsAttached() && Vector3.Distance(p.transform.position,transform.position)<8f))
                return "Nearby riders and passengers must dismount first.";
            var bodies=GetComponentsInChildren<Rigidbody>();
            if(bodies.Any(b=>b.linearVelocity.magnitude>.7f || b.angularVelocity.magnitude>.65f))return "Wait for the wagon to stop moving.";
            var forward=Vector3.ProjectOnPlane(transform.forward,Vector3.up);
            if(forward.sqrMagnitude<.01f)forward=Vector3.Cross(Vector3.ProjectOnPlane(transform.right,Vector3.up),Vector3.up);
            if(forward.sqrMagnitude<.01f)return "Move the wagon slightly and try again.";
            var rotation=Quaternion.LookRotation(forward.normalized,Vector3.up);
            float high=float.NegativeInfinity,low=float.PositiveInfinity;
            foreach(float x in new[]{-1.45f,0f,1.45f})foreach(float z in new[]{-2f,0f,2f})
            {
                var origin=transform.position+rotation*new Vector3(x,0,z)+Vector3.up*7f;
                var hits=Physics.RaycastAll(origin,Vector3.down,14f,~0,QueryTriggerInteraction.Ignore).Where(h=>!Own(h.collider)).OrderBy(h=>h.distance).ToArray();
                if(hits.Length==0 || hits[0].collider.attachedRigidbody!=null || hits[0].normal.y<.70f)
                    return "No safe, solid footing here. Move the wagon to clearer ground.";
                high=Mathf.Max(high,hits[0].point.y);low=Mathf.Min(low,hits[0].point.y);
            }
            if(high-low>1.50f)return "Ground is too uneven to right the wagon here.";
            var position=new Vector3(transform.position.x,high+.22f,transform.position.z);
            if(Mathf.Abs(position.y-transform.position.y)>5f)return "No safe recovery position nearby.";
            if(!chassis.RecoveryClear(position,rotation))return "Not enough clear space to right the wagon. Move away from its body and shafts.";
            chassis.RecoverUpright(position,rotation);
            HaldorWagonPlugin.Log.LogDebug("Wagon righted wagon="+chassis.Identity+" position="+position);
            return "Wagon righted.";
        }
    }

    public sealed class WagonRecoveryHandle : MonoBehaviour, Hoverable, Interactable
    {
        private WagonRecovery Recovery { get { return GetComponentInParent<WagonRecovery>(); } }
        public string GetHoverName(){return "Wagon";}
        public float GetHoverOffset(){return 0;}
        public string GetHoverText(){return Recovery.GetHoverText();}
        public bool Interact(Humanoid user,bool hold,bool alt){return Recovery.Interact(user,hold,alt);}
        public bool UseItem(Humanoid user,ItemDrop.ItemData item){return false;}
    }

    public sealed partial class ArticulatedChassis
    {
        private struct RecoveryShape { internal Collider Collider; internal Vector3 Position; internal Quaternion Rotation; }
        private RecoveryShape[] recoveryShapes;
        private Vector3[] recoveryPositions;
        private Quaternion[] recoveryRotations;
        private void CaptureRecoveryPose()
        {
            recoveryPositions=moving.Select(r=>transform.InverseTransformPoint(r.position)).ToArray();
            recoveryRotations=moving.Select(r=>Quaternion.Inverse(transform.rotation)*r.rotation).ToArray();
            recoveryShapes=GetComponentsInChildren<Collider>(true).Where(c=>!c.isTrigger).Select(c=>new RecoveryShape{
                Collider=c,Position=transform.InverseTransformPoint(c.transform.position),Rotation=Quaternion.Inverse(transform.rotation)*c.transform.rotation}).ToArray();
        }
        internal bool RecoveryClear(Vector3 position,Quaternion rotation)
        {
            if(recoveryShapes==null)return false;
            Physics.SyncTransforms();
            foreach(var s in recoveryShapes)
            {
                var c=s.Collider;
                if(c==null || !c.enabled || !c.gameObject.activeInHierarchy)continue;
                var p=position+rotation*s.Position;var q=rotation*s.Rotation;
                float radius=c.bounds.extents.magnitude+Vector3.Distance(c.bounds.center,c.transform.position)+.05f;
                foreach(var other in Physics.OverlapSphere(p,radius,~0,QueryTriggerInteraction.Ignore))
                {
                    if(other.transform.IsChildOf(transform))continue;
                    Vector3 direction;float depth;
                    if(Physics.ComputePenetration(c,p,q,other,other.transform.position,other.transform.rotation,out direction,out depth) && depth>(other.attachedRigidbody!=null?.002f:.012f))return false;
                }
            }
            // Shafts have no physical colliders in this pass. Reserve their upright
            // envelope too, so recovery cannot place them through a player or wall.
            foreach(var c in Physics.OverlapBox(position+rotation*new Vector3(0,1.65f,-4.5f),new Vector3(1.80f,.50f,2.10f),rotation,~0,QueryTriggerInteraction.Ignore))
                if(!c.transform.IsChildOf(transform))return false;
            return true;
        }
        internal void RecoverUpright(Vector3 position,Quaternion rotation)
        {
            if(!PhysicsReady || recoveryPositions==null)throw new InvalidOperationException("Recovery requires initialized owner physics");
            // One rigid assembly reset in a single callback. No forces and no live hitch.
            body.position=position;body.rotation=rotation;
            transform.SetPositionAndRotation(position,rotation);
            body.linearVelocity=body.angularVelocity=Vector3.zero;
            for(int i=0;i<moving.Length;i++)
            {
                var p=position+rotation*recoveryPositions[i];var q=rotation*recoveryRotations[i];
                moving[i].transform.SetPositionAndRotation(p,q);
                moving[i].position=p;moving[i].rotation=q;
                moving[i].linearVelocity=moving[i].angularVelocity=Vector3.zero;
                moving[i].WakeUp();
            }
            settlingHitch=null;lastRoot=position;body.WakeUp();
            Physics.SyncTransforms();
            net.GetZDO().SetPosition(position);net.GetZDO().SetRotation(rotation);
            PublishForHandoff();
        }
    }
}
