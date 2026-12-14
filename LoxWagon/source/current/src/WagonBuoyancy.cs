using UnityEngine;
namespace HaldorWagonMod
{
    // Optional water-only support. Every rigidbody lifts its own mass so the
    // bogie joints do not carry the entire floating assembly through one body.
    public sealed class WagonBuoyancy : MonoBehaviour
    {
        private ArticulatedChassis chassis;
        private Rigidbody root;
        private Rigidbody[] parts;
        // At level rest, water crosses the lower cargo bed at local y=2.15.
        // The wheel tops are about 1.98 and axle pivots 1.25: both submerge.
        // Bed floor is 1.91; upper rim is 3.02. Cargo mass does not move this
        // target waterline because every body's lift scales with its own mass.
        private const float HullWaterline=2.15f;
        private const float FullSupportDepth=.50f;
        private const float SampleHeight=HullWaterline-FullSupportDepth;
        private static readonly Vector3[] HullPoints={
            new Vector3(-.90f,SampleHeight,-1.65f),new Vector3(.90f,SampleHeight,-1.65f),
            new Vector3(-.90f,SampleHeight,2.35f),new Vector3(.90f,SampleHeight,2.35f)};
        private void Start()
        {
            chassis=GetComponent<ArticulatedChassis>();root=GetComponent<Rigidbody>();
            if(chassis==null || root==null || chassis.Wheels==null || chassis.Wheels.Length!=4){enabled=false;return;}
            parts=new[]{chassis.Turntable,chassis.Carrier,chassis.Wheels[0],chassis.Wheels[1],chassis.Wheels[2],chassis.Wheels[3]};
        }
        internal static float Immersion(float level,float height)
        {
            // Full support at 0.5 m submersion; up to twice weight when deeply
            // submerged. The continuous ramp avoids an on/off surface impulse.
            if(float.IsNaN(level)||float.IsInfinity(level)||level<=-9999f)return 0;
            return Mathf.Clamp((level-height)/FullSupportDepth,0,2);
        }
        private static float Sample(Vector3 p)
        {
            return Immersion(Floating.GetLiquidLevel(p,1f,LiquidType.Water),p.y);
        }
        private static void WaterDrag(Rigidbody rb,float wet)
        {
            wet=Mathf.Clamp01(wet);
            if(wet<=0 || rb.isKinematic)return;
            var v=rb.linearVelocity;
            rb.AddForce(new Vector3(-v.x*.65f,-v.y*2f,-v.z*.65f)*wet,ForceMode.Acceleration);
            rb.AddTorque(-rb.angularVelocity*.8f*wet,ForceMode.Acceleration);
        }
        private void FixedUpdate()
        {
            if(!HaldorWagonPlugin.FloatOnWater.Value || chassis==null || !chassis.PhysicsReady || root.isKinematic)return;
            float gravity=Mathf.Max(0,-Physics.gravity.y),wet=0;
            foreach(var local in HullPoints)
            {
                var point=transform.TransformPoint(local);float fraction=Sample(point);wet+=fraction*.25f;
                if(fraction>0)root.AddForceAtPosition(Vector3.up*(gravity*root.mass*fraction*.25f),point,ForceMode.Force);
            }
            WaterDrag(root,wet);
            for(int i=0;i<parts.Length;i++)
            {
                var rb=parts[i];if(rb==null || rb.isKinematic)continue;
                // Reference the common flotation plane without following wheel
                // spin. Offsets use authored pivot heights (1.25 bogies, 1 wheels).
                var sample=rb.position+transform.up*(SampleHeight-(i<2?1.25f:1f));
                float fraction=Sample(sample);
                if(fraction>0)rb.AddForce(Vector3.up*(gravity*fraction),ForceMode.Acceleration);
                WaterDrag(rb,fraction);
            }
        }
    }
}
