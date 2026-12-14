using HarmonyLib;
using UnityEngine;

namespace HaldorWagonMod
{
    // Vanilla gives ships an idle local foothold but only transfers velocity on
    // other rigidbodies. Extend that position correction to the Nomad cabin.
    // Walking, jumping, dodging, knockback and steep surfaces keep vanilla motion.
    public sealed class NomadFooting : MonoBehaviour
    {
        private Rigidbody platform;
        private Vector3 localPoint;
        private float lastContact;
        internal void Release(){platform=null;}
        internal Vector3 Correction(Rigidbody ground,Rigidbody player,float time)
        {
            if(platform!=ground||time-lastContact>.12f){platform=ground;localPoint=ground.transform.InverseTransformPoint(player.position);}
            lastContact=time;
            var error=ground.transform.TransformPoint(localPoint)-player.position;error.y=0;
            if(error.sqrMagnitude>.09f){Release();return Vector3.zero;}
            return Vector3.ClampMagnitude(error*10f,.8f);
        }
    }
    [HarmonyPatch(typeof(Character),"ApplyGroundForce")]
    internal static class NomadIdleFooting
    {
        private static void Postfix(Character __instance,ref Vector3 __0,Vector3 __1,
            Rigidbody ___m_lastGroundBody,Collider ___m_lastGroundCollider,Rigidbody ___m_body,
            Vector3 ___m_moveDir,Vector3 ___m_lastGroundNormal,float ___m_groundForceTimer)
        {
            var player=__instance as Player;if(player==null||player!=Player.m_localPlayer)return;
            var footing=player.GetComponent<NomadFooting>();
            var ground=___m_lastGroundBody;
            var camp=ground!=null?ground.GetComponent<ExpeditionCamp>():null;
            bool eligible=camp!=null&&___m_lastGroundCollider!=null&&___m_body!=null
                &&player.IsOnGround()&&!player.IsAttached()&&!player.IsDead()&&!player.InDodge()
                &&___m_groundForceTimer<=0&&___m_moveDir.sqrMagnitude<.0001f&&__1.sqrMagnitude<.0001f
                &&ground.transform.up.y>.82f&&Vector3.Dot(___m_lastGroundNormal,ground.transform.up)>.9f
                &&camp.Contains(player.transform.position);
            if(eligible){
                var relative=___m_body.linearVelocity-ground.GetPointVelocity(___m_body.position);
                // Do not capture a jump, fall or impact as a new standing point.
                eligible=relative.sqrMagnitude<6.25f&&relative.y<.65f;
            }
            if(!eligible){if(footing!=null)footing.Release();return;}
            if(footing==null)footing=player.gameObject.AddComponent<NomadFooting>();
            __0+=footing.Correction(ground,___m_body,Time.time);
        }
    }
}
