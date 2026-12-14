using UnityEngine;

namespace HaldorWagonMod
{
    [DefaultExecutionOrder(110)]
    public sealed class NomadCargoTie : MonoBehaviour
    {
        public Transform FixedFrame;
        public bool FixedHitch;
        private Mesh mesh;
        private Vector3[] rest,normals,vertices,deformedNormals;
        private float[] weight;
        private void Start(){
            mesh=GetComponent<MeshFilter>().mesh;mesh.MarkDynamic();rest=mesh.vertices;normals=mesh.normals;vertices=new Vector3[rest.Length];deformedNormals=new Vector3[rest.Length];weight=new float[rest.Length];var uv=mesh.uv;
            for(int i=0;i<rest.Length;i++)weight[i]=FixedHitch?1:Mathf.SmoothStep(0,1,uv[i].x);
        }
        private void LateUpdate(){
            if(mesh==null||FixedFrame==null)return;var fixedMatrix=transform.worldToLocalMatrix*FixedFrame.localToWorldMatrix;var normalMatrix=fixedMatrix.inverse.transpose;
            for(int i=0;i<rest.Length;i++){vertices[i]=Vector3.Lerp(rest[i],fixedMatrix.MultiplyPoint3x4(rest[i]),weight[i]);deformedNormals[i]=Vector3.Lerp(normals[i],normalMatrix.MultiplyVector(normals[i]),weight[i]).normalized;}
            mesh.vertices=vertices;mesh.normals=deformedNormals;mesh.RecalculateBounds();
        }
        private void OnDestroy(){if(mesh!=null)Destroy(mesh);}
    }
    // Three independent slings blend from the moving roll to fixed timber hitches.
    // Every instance owns its mesh, so different wagons cannot deform each other.
    [DefaultExecutionOrder(100)]
    public sealed class NomadSuspension : MonoBehaviour
    {
        public Transform Moving;
        public Vector3 Anchor;
        public Vector3 RollCenter;
        public float WrapRadius;
        private Mesh mesh;
        private Vector3[] rest,normals,vertices,deformedNormals;
        private float[] pinned;
        private void Start()
        {
            mesh=GetComponent<MeshFilter>().mesh;mesh.MarkDynamic();
            rest=mesh.vertices;normals=mesh.normals;vertices=new Vector3[rest.Length];deformedNormals=new Vector3[rest.Length];pinned=new float[rest.Length];
            float anchorDistance=new Vector2(Anchor.y-RollCenter.y,Anchor.z-RollCenter.z).magnitude;
            for(int i=0;i<rest.Length;i++){
                float distance=new Vector2(rest[i].y-RollCenter.y,rest[i].z-RollCenter.z).magnitude;
                pinned[i]=Mathf.Clamp01((distance-WrapRadius-.032f)/Mathf.Max(.04f,anchorDistance-WrapRadius-.050f));
            }
        }
        private void LateUpdate()
        {
            if(mesh==null||Moving==null)return;
            var matrix=transform.worldToLocalMatrix*Moving.localToWorldMatrix;
            for(int i=0;i<rest.Length;i++){
                vertices[i]=Vector3.Lerp(matrix.MultiplyPoint3x4(rest[i]),rest[i],pinned[i]);
                deformedNormals[i]=Vector3.Lerp(matrix.MultiplyVector(normals[i]),normals[i],pinned[i]).normalized;
            }
            mesh.vertices=vertices;mesh.normals=deformedNormals;mesh.RecalculateBounds();
        }
        private void OnDestroy(){if(mesh!=null)Destroy(mesh);}
    }

    // Trigger-only reactions to an avatar. No collision force enters the wagon.
    public sealed class NomadBump : MonoBehaviour
    {
        public NomadMotion Motion;
        public ExpeditionLanternSwing Lantern;
        private Rigidbody wagon;
        private float nextBump;
        private void Awake(){wagon=GetComponentInParent<Rigidbody>();}
        private void OnTriggerEnter(Collider other){React(other,true);}
        private void OnTriggerStay(Collider other){React(other,false);}
        private void React(Collider other,bool entering)
        {
            if(Time.time<nextBump)return;
            var player=other.GetComponentInParent<Player>();if(player==null||player.IsDead()||player.IsAttached())return;
            var body=player.GetComponent<Rigidbody>();if(body==null)return;
            var relative=body.linearVelocity-(wagon!=null?wagon.GetPointVelocity(body.position):Vector3.zero);
            if(relative.sqrMagnitude<(entering?.04f:.16f))return;
            var basis=wagon!=null?wagon.transform:transform;
            var local=basis.InverseTransformDirection(relative);
            var impulse=new Vector2(-local.z*16f,local.x*12f);
            if(Mathf.Abs(local.y)>.2f)impulse.x+=local.y*8f;
            if(Motion!=null)Motion.Bump(impulse);if(Lantern!=null)Lantern.Bump(impulse);
            nextBump=Time.time+.22f;
        }
    }
}
