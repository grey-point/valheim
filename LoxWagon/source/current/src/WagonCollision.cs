using UnityEngine;
namespace HaldorWagonMod
{
    // IgnoreCollision state can be lost when a loading stage is disabled.
    // Restore internal assembly exclusions whenever its hull becomes visible.
    public sealed class WagonLoadCollision : MonoBehaviour
    {
        private void OnEnable()
        {
            var c=GetComponent<Collider>();var chassis=GetComponentInParent<ArticulatedChassis>();
            if(c==null || chassis==null)return;
            foreach(var other in chassis.GetComponentsInChildren<Collider>(true))
                if(other!=c && !other.isTrigger && other.attachedRigidbody!=c.attachedRigidbody)
                    Physics.IgnoreCollision(c,other,true);
        }
    }
    internal static class WagonCollision
    {
        internal static void BuildBed(GameObject wagon)
        {
            // Follow the measured curved bed profile, keeping the central keel and
            // wheel contacts. Thin strips leave the open interior usable when empty.
            float[] x={0,.5044f,1.0087f,1.3835f,1.6927f};
            float[] y={1.91f,1.995f,2.245f,2.605f,3.065f};
            foreach(int side in new[]{-1,1})for(int i=0;i<4;i++)
            {
                var go=new GameObject("BedCollision"+side+"_"+i);go.layer=wagon.layer;go.transform.SetParent(wagon.transform,false);
                float dx=x[i+1]-x[i],dy=y[i+1]-y[i];
                go.transform.localPosition=new Vector3(side*(x[i]+x[i+1])*.5f,(y[i]+y[i+1])*.5f-.035f,.60f);
                go.transform.localRotation=Quaternion.Euler(0,0,side*Mathf.Atan2(dy,dx)*Mathf.Rad2Deg);
                var c=go.AddComponent<BoxCollider>();c.size=new Vector3(Mathf.Sqrt(dx*dx+dy*dy)+.035f,.09f,5.20f);
            }
        }
        internal static void Hull(Transform parent,string name,Vector3[] vertices,int[] triangles)
        {
            var go=new GameObject(name);go.layer=parent.root.gameObject.layer;go.transform.SetParent(parent,false);
            var mesh=new Mesh{name=name};mesh.vertices=vertices;mesh.triangles=triangles;mesh.RecalculateBounds();
            var collider=go.AddComponent<MeshCollider>();collider.sharedMesh=mesh;collider.convex=true;go.AddComponent<WagonLoadCollision>();
        }
        internal static void BuildCargo(Transform[] stages){CargoCollisionData.Build(stages);}
    }
}
