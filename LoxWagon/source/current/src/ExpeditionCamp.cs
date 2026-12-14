using System;
using System.Collections.Generic;
using System.Linq;
using HarmonyLib;
using UnityEngine;

namespace HaldorWagonMod
{
    public sealed class ExpeditionCamp : MonoBehaviour
    {
        internal static readonly HashSet<ExpeditionCamp> Active = new HashSet<ExpeditionCamp>();
        private const string BedRequest="lw_expedition_bed", BedReply="lw_expedition_bed_reply";
        private ZNetView net;
        private float reservedUntil, nextRequest, pendingReplyUntil;
        private ZDOID reservedFor;
        private bool requestedSleep;
        private ExpeditionUse bed;
        private void OnEnable(){Active.Add(this);}
        private void OnDisable(){Active.Remove(this);}
        private void OnDestroy(){Active.Remove(this);}
        private void Awake()
        {
            net=GetComponent<ZNetView>();
            if(net==null||!net.IsValid())return;
            bed=GetComponentsInChildren<ExpeditionUse>(true).FirstOrDefault(x=>x.Kind==ExpeditionUse.Action.Bed);
            net.Register<ZDOID,bool>(BedRequest,OnBedRequest);
            net.Register<bool>(BedReply,OnBedReply);
        }
        internal bool Contains(Vector3 point)
        {
            if(!isActiveAndEnabled || net==null || !net.IsValid() || transform.up.y<.5f)return false;
            var p=transform.InverseTransformPoint(point);
            return Mathf.Abs(p.x)<=1.48f && p.z>=ExpeditionStructure.Front && p.z<=3.24f
                && p.y>=ExpeditionStructure.Floor-.20f && p.y<ExpeditionStructure.Roof(p.x)-.08f;
        }
        internal bool HasCover {get{var settings=GetComponent<NomadCustomization>();return settings==null||settings.CoverOn;}}
        internal static bool Shelters(Player player)
        {return player!=null && Active.Any(c=>c!=null && c.HasCover && c.Contains(player.transform.position));}
        internal bool Parked()
        {
            var cart=GetComponent<Vagon>();var controller=GetComponent<LoxWagonController>();var rb=GetComponent<Rigidbody>();
            return cart!=null && !cart.IsAttached() && controller!=null && controller.HitchTarget==ZDOID.None
                && transform.up.y>.8f && rb!=null && rb.linearVelocity.sqrMagnitude<.09f && rb.angularVelocity.sqrMagnitude<.09f;
        }
        internal bool CanRideInside()
        {return transform.up.y>.65f && GetComponent<Rigidbody>()!=null;}
        internal void RequestBed(Player player,bool sleep)
        {
            if(net==null || !net.IsValid() || bed==null || Time.time<nextRequest)return;
            string error=BedError(player,sleep);if(error!=null){player.Message(MessageHud.MessageType.Center,error);return;}
            nextRequest=Time.time+1;pendingReplyUntil=Time.time+5;requestedSleep=sleep;net.InvokeRPC(BedRequest,player.GetZDOID(),sleep);
        }
        private string BedError(Player p,bool sleep)
        {
            if(p==null || p.IsDead() || p.IsAttached() || p.IsEncumbered())return "$msg_blocked";
            if(!CanRideInside())return "The wagon must be upright to use the bed.";
            if(sleep&&!Parked())return "Stop and unhitch the wagon before sleeping. Use alternate place + Use to lie down while hitched.";
            if(bed==null || Vector3.Distance(p.GetCenterPoint(),bed.transform.position)>3.5f)return "Move closer to the bed.";
            if(!Contains(bed.Anchor.position))return "$msg_bedneedroof";
            if(!sleep)return null;
            if(!HasCover)
            {
                float coverage;bool roof;Cover.GetCoverForPoint(bed.Anchor.position,out coverage,out roof,.5f);
                if(!roof)return "$msg_bedneedroof";if(coverage<.8f)return "$msg_bedtooexposed";
            }
            // Vanilla sleep conditions and global sleep flow are retained. The
            // lantern is a light, not an artificial campfire or heat source.
            if(!EnvMan.CanSleep())return "$msg_cantsleep";
            if(p.IsSensed())return "$msg_bedenemiesnearby";
            if(!EffectArea.IsPointInsideArea(bed.Anchor.position,EffectArea.Type.Heat,0))return "$msg_bednofire";
            if(p.GetSEMan().HaveStatusEffect(SEMan.s_statusEffectWet))return "$msg_bedwet";
            return null;
        }
        private void OnBedRequest(long sender,ZDOID playerId,bool sleep)
        {
            if(!net.IsValid() || !net.IsOwner() || bed==null)return;
            var go=ZNetScene.instance.FindInstance(playerId);var p=go!=null?go.GetComponent<Player>():null;var peer=go!=null?go.GetComponent<ZNetView>():null;
            if(p==null||p.IsDead()||peer==null||!peer.IsValid()||peer.GetZDO().GetOwner()!=sender || Vector3.Distance(p.GetCenterPoint(),bed.transform.position)>3.5f)return;
            bool occupied=Player.GetAllPlayers().Any(x=>x!=null && x.IsAttached() && Vector3.Distance(x.transform.position,bed.Anchor.position)<.5f);
            bool allowed=BedError(p,sleep)==null && !occupied && (Time.time>=reservedUntil || reservedFor==playerId);
            if(allowed){reservedFor=playerId;reservedUntil=Time.time+3;}
            net.InvokeRPC(sender,BedReply,allowed);
        }
        private void OnBedReply(long sender,bool allowed)
        {
            if(!net.IsValid() || sender!=net.GetZDO().GetOwner() || pendingReplyUntil<Time.time)return;
            pendingReplyUntil=-1;
            var p=Player.m_localPlayer;if(p==null)return;
            var error=BedError(p,requestedSleep);
            if(!allowed || error!=null){p.Message(MessageHud.MessageType.Center,error??"Bed is occupied.");return;}
            // Uses the same in-bed flag and animation as Bed.Interact. Game's
            // EverybodyIsTryingToSleep performs night skipping. No custom spawn
            // position is written, avoiding a stranded moving respawn point.
            p.AttachStart(bed.Anchor,gameObject,true,requestedSleep,false,"attach_bed",new Vector3(-.90f,-.65f,-.12f),null);
            HaldorWagonPlugin.Log.LogDebug("Expedition bed used; sleep="+requestedSleep+" wagon="+net.GetZDO().m_uid);
        }
        private void Update()
        {
            var p=Player.m_localPlayer;
            if(p!=null && bed!=null && p.IsAttached() && p.GetAttachPoint()==bed.Anchor && !CanRideInside() && !p.IsSleeping())p.AttachStop();
        }
        [HarmonyPatch(typeof(SE_Rested),"CalculateComfortLevel",new[]{typeof(bool),typeof(Vector3)})]
        private static class CabinComfort
        {
            private static void Postfix(Vector3 __1,ref int __result)
            {if(Active.Any(c=>c!=null&&c.Contains(__1)))__result=Mathf.Max(5,__result);}
        }
        [HarmonyPatch(typeof(Player),"UpdateCover")]
        private static class ShelterInsideCoveredCabin
        {
            private static readonly HashSet<Player> Supplied=new HashSet<Player>();
            private static bool Prefix(Player __instance,ref float ___m_coverPercentage,ref bool ___m_underRoof,ref float ___m_updateCoverTimer)
            {
                Supplied.RemoveWhere(p=>p==null);
                if(Shelters(__instance))
                {___m_coverPercentage=1;___m_underRoof=true;___m_updateCoverTimer=0;Supplied.Add(__instance);return false;}
                // Recompute native cover immediately on exit. Never leave a
                // stale shelter flag or suppress shelter provided by buildings.
                if(Supplied.Remove(__instance))___m_updateCoverTimer=2;
                return true;
            }
        }
    }

    public sealed class ExpeditionUse : MonoBehaviour, Hoverable, Interactable
    {
        public enum Action { Storage, Bed, Lantern, Board, Workbench, Banner, Cover }
        public Action Kind;
        public Transform Anchor;
        internal static ExpeditionUse Make(GameObject wagon,string name,Vector3 position,Vector3 size,Action action)
        {
            var go=ExpeditionGeometry.New(wagon.transform,name);go.transform.localPosition=position;
            var hit=go.AddComponent<BoxCollider>();hit.isTrigger=true;hit.size=size;
            var use=go.AddComponent<ExpeditionUse>();use.Kind=action;return use;
        }
        public string GetHoverName(){return Kind==Action.Banner?"Banner":Kind==Action.Cover?"Fur Coverings":Kind==Action.Storage?"Chest":Kind==Action.Workbench?"Workbench":Kind==Action.Bed?"Bed":Kind==Action.Lantern?"Lantern":Kind==Action.Board?"Steps":"Nomad Wagon";}
        public float GetHoverOffset(){return 0;}
        public string GetHoverText()
        {
            var recovery=GetComponentInParent<WagonRecovery>();if(recovery!=null && recovery.IsOverturned)return recovery.GetHoverText();
            // Placement ghosts may strip gameplay components. Hover must remain
            // safe during preview, destruction and network initialization.
            var storage=NomadStorage.Resolve(this);
            if(Kind==Action.Storage)return storage!=null?NomadChest.Hover(storage):GetHoverName();
            if(Kind==Action.Workbench){var station=GetComponent<CraftingStation>();return station!=null?station.GetHoverText():"Workbench";}
            var settings=GetComponentInParent<NomadCustomization>();
            if(Kind==Action.Banner||Kind==Action.Cover)
            {
                string prompt=Kind==Action.Banner?"Banner: "+(settings!=null?settings.BannerName:"None")+"\n[<color=yellow><b>$KEY_Use</b></color>] Cycle Banner":
                    "Fur Coverings\n[<color=yellow><b>$KEY_Use</b></color>] "+(settings==null||settings.CoverOn?"Remove Coverings":"Restore Coverings");
                return Localization.instance!=null?Localization.instance.Localize(prompt):prompt;
            }
            var lantern=GetComponentInParent<ExpeditionLantern>();
            var action=Kind==Action.Bed?"Sleep":Kind==Action.Board?"Climb Aboard":lantern==null||lantern.IsOn?"Turn Off":"Turn On";
            string text=GetHoverName()+"\n[<color=yellow><b>$KEY_Use</b></color>] "+action;
            if(Kind==Action.Bed)text+="\n[<color=yellow><b>$KEY_AltPlace + $KEY_Use</b></color>] Lie Down";
            return Localization.instance!=null?Localization.instance.Localize(text):text;
        }
        public bool UseItem(Humanoid user,ItemDrop.ItemData item){return false;}
        public bool Interact(Humanoid user,bool hold,bool alt)
        {
            var p=user as Player;if(hold || p==null || p.IsDead())return false;
            var c=GetComponent<Collider>();if(c==null || Vector3.Distance(p.GetCenterPoint(),c.ClosestPoint(p.GetCenterPoint()))>3.5f)return false;
            var recovery=GetComponentInParent<WagonRecovery>();if(recovery!=null&&recovery.IsOverturned&&alt)return recovery.Interact(user,hold,true);
            if(Kind==Action.Storage)
            {var storage=NomadStorage.Resolve(this);return storage!=null&&WagonInventoryRange.CanAccess(storage,user)&&NomadChest.Open(storage,user,alt);}
            if(Kind==Action.Workbench){var station=GetComponent<CraftingStation>();return station!=null&&station.Interact(user,false,alt);}
            if(Kind==Action.Banner||Kind==Action.Cover)
            {var settings=GetComponentInParent<NomadCustomization>();if(settings==null)return false;settings.Change(p,Kind==Action.Banner);return true;}
            var camp=GetComponentInParent<ExpeditionCamp>();
            if(Kind==Action.Board)
            {
                if(Anchor==null||camp==null||p.IsAttached()||p.IsEncumbered())return false;
                if(!camp.CanRideInside()){p.Message(MessageHud.MessageType.Center,"The wagon must be upright to climb aboard.");return false;}
                // Same position/look update as a native ship ladder.
                p.transform.position=Anchor.position;p.transform.rotation=Anchor.rotation;
                p.SetLookDir(Anchor.forward,0);Physics.SyncTransforms();
                var body=p.GetComponent<Rigidbody>();var wagonBody=camp.GetComponent<Rigidbody>();
                if(body!=null&&wagonBody!=null)body.linearVelocity=wagonBody.GetPointVelocity(Anchor.position);
            }
            else if(Kind==Action.Bed){if(camp==null)return false;camp.RequestBed(p,!alt);}
            else {var lantern=GetComponentInParent<ExpeditionLantern>();if(lantern==null)return false;lantern.Toggle(p);}
            return true;
        }
    }

}
