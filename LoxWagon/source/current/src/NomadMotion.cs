using UnityEngine;

namespace HaldorWagonMod
{
    // Cosmetic only: no extra Rigidbody, joints, forces or moving body contacts.
    public sealed class NomadMotion : MonoBehaviour
    {
        public float Limit=3f, Spring=35f, Damping=9f, Bob=.009f;
        public float SideLimit=-1f;
        public float Response=1f;
        private Rigidbody body;
        private Vector3 rest,lastPosition,lastVelocity,acceleration;
        private Quaternion rotation;
        private Vector2 angle,speed;
        private float phase,lift,liftSpeed;
        private bool initialized;
        internal void Bump(Vector2 impulse){speed+=Vector2.ClampMagnitude(impulse,60f);}
        private void Awake(){body=GetComponentInParent<Rigidbody>();rest=transform.localPosition;rotation=transform.localRotation;}
        private void OnEnable(){initialized=false;}
        private void LateUpdate()
        {
            float dt=Time.deltaTime;if(dt<=0||transform.parent==null)return;
            var pos=transform.parent.TransformPoint(rest);
            var velocity=body!=null&&!body.isKinematic?body.GetPointVelocity(pos):(initialized?(pos-lastPosition)/dt:Vector3.zero);
            if(!initialized||dt>.2f||(pos-lastPosition).sqrMagnitude>16f)
            {initialized=true;lastPosition=pos;lastVelocity=velocity;acceleration=Vector3.zero;angle=speed=Vector2.zero;lift=liftSpeed=0;transform.localRotation=rotation;transform.localPosition=rest;return;}
            var measured=Vector3.ClampMagnitude((velocity-lastVelocity)/dt,15f);
            acceleration=Vector3.Lerp(acceleration,measured,1-Mathf.Exp(-8f*dt));
            var force=transform.parent.InverseTransformDirection(Physics.gravity-acceleration*Response);
            var target=new Vector2(Mathf.Atan2(-force.z,-force.y),Mathf.Atan2(force.x,-force.y))*Mathf.Rad2Deg;
            float sideLimit=SideLimit>=0?SideLimit:Limit;
            target.x=Mathf.Clamp(target.x,-Limit,Limit);target.y=Mathf.Clamp(target.y,-sideLimit,sideLimit);
            phase+=(pos-lastPosition).magnitude*5.5f;
            float moving=Mathf.Clamp01(velocity.magnitude/2f);
            float goal=Bob*(Mathf.Sin(phase)*moving-Mathf.Clamp(force.y+9.81f,-3,3)*.22f);
            int steps=Mathf.CeilToInt(dt/.012f);float h=dt/steps;
            for(int i=0;i<steps;i++)
            {
                speed+=((target-angle)*Spring-speed*Damping)*h;angle+=speed*h;
                liftSpeed+=((goal-lift)*Spring-liftSpeed*Damping)*h;lift+=liftSpeed*h;
                angle.x=Mathf.Clamp(angle.x,-Limit*1.3f,Limit*1.3f);angle.y=Mathf.Clamp(angle.y,-sideLimit*1.3f,sideLimit*1.3f);
            }
            transform.localRotation=rotation*Quaternion.Euler(angle.x,0,angle.y);
            transform.localPosition=rest+Vector3.up*Mathf.Clamp(lift,-Bob*2,Bob*2);
            lastPosition=pos;lastVelocity=velocity;
        }
        internal static Transform Assembly(Transform parent,string name,Vector3 anchor,float limit,float spring,float damping,float bob,float sideLimit=-1f,float response=1f)
        {
            var pivot=ExpeditionGeometry.New(parent,name+"Pivot");pivot.transform.localPosition=anchor;
            var motion=pivot.AddComponent<NomadMotion>();motion.Limit=limit;motion.Spring=spring;motion.Damping=damping;motion.Bob=bob;motion.SideLimit=sideLimit;motion.Response=response;
            var geometry=ExpeditionGeometry.New(pivot.transform,name);geometry.transform.localPosition=-anchor;
            return geometry.transform;
        }
    }
}
