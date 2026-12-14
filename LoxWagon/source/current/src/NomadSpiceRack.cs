using System;
using System.Collections.Generic;
using System.Linq;
using UnityEngine;

namespace HaldorWagonMod
{
    internal static class NomadSpiceRack
    {
        // Keep native connected strings, jars and bundles together. No pickup
        // prefabs and no cloned crafting/network/physics components are used.
        internal static void Build(Transform parent,NomadHerbs[] mounts,NomadCargoVisuals cargo)
        {
            var roots=new List<GameObject>();var stages=new List<int>();
            try
            {
                var source=ExpeditionGeometry.Find("cauldron_ext1_spice");
                if(source==null)throw new InvalidOperationException("cauldron_ext1_spice was not found");
                var triangles=NomadNativeMesh.Read(source);var full=NomadNativeMesh.Bounds(triangles);
                int axis=full.size.x>=full.size.z?0:2;
                var islands=NomadNativeMesh.Islands(triangles);
                var rail=islands.Where(q=>q.Bounds.size[axis]>full.size[axis]*.55f&&q.Bounds.size.y<full.size.y*.36f&&q.Bounds.center.y>full.min.y+full.size.y*.57f)
                    .OrderByDescending(q=>q.Bounds.size[axis]*q.Bounds.size.y*q.Bounds.size[2-axis]).FirstOrDefault();
                if(rail==null)throw new InvalidOperationException("native rack support could not be isolated safely ("+islands.Count+" mesh islands)");
                float cut=rail.Bounds.min.y-.015f;
                var groups=NomadSpiceStrands.Split(islands.Where(q=>q!=rail).SelectMany(q=>q.Triangles),cut,axis);
                if(groups.Count==0)throw new InvalidOperationException("native rack has no isolated hangings");
                var content=NomadNativeMesh.Bounds(groups.SelectMany(q=>q.Triangles));
                float available=Vector3.Distance(ExpeditionStructure.V(mounts[0].anchor),ExpeditionStructure.V(mounts[mounts.Length-1].anchor))+.35f;
                float scale=Mathf.Min(1f,available/Mathf.Max(.1f,content.size[axis]),.92f/Mathf.Max(.1f,cut-content.min.y));
                for(int i=0;i<groups.Count;i++)
                {
                    var group=groups[i];
                    float hook=group.Hook;
                    float t=(groups.Count==1?.5f:(float)i/(groups.Count-1))*(mounts.Length-1);
                    int left=Mathf.Min(mounts.Length-2,Mathf.FloorToInt(t));
                    var anchor=Vector3.Lerp(ExpeditionStructure.V(mounts[left].anchor),ExpeditionStructure.V(mounts[left+1].anchor),t-left);
                    anchor.y-=.055f;
                    var pivot=ExpeditionGeometry.New(parent,"NativeSpiceHanging"+i);pivot.transform.localPosition=anchor;
                    var center=rail.Bounds.center;center[axis]=hook;center.y=cut;
                    var model=NomadNativeMesh.Render(pivot.transform,"SpiceRackOriginalAssembly"+i,group.Triangles,v=>(v-center)*scale);
                    // Native horizontal rack becomes the lengthwise port cabin rail.
                    model.transform.localRotation=axis==0?Quaternion.Euler(0,-90,0):Quaternion.identity;
                    NomadMaterials.RigidProp(model);
                    var motion=pivot.AddComponent<NomadMotion>();motion.Limit=27f;motion.SideLimit=23f;motion.Spring=11.5f+i%3;motion.Damping=1.65f+i%2*.18f;motion.Bob=.006f;motion.Response=1.7f;
                    var deform=model.AddComponent<NomadHangingAttachment>();deform.Motion=motion;deform.FixedFrame=parent;deform.FixedAnchor=anchor;
                    roots.Add(pivot);stages.Add(mounts[i%mounts.Length].stage);pivot.SetActive(false);
                }
                HaldorWagonPlugin.Log.LogDebug("Nomad native spice rack: "+groups.Count+" independent strands; upper rack ropes removed; native scale "+scale.ToString("F3"));
            }
            catch(Exception e){HaldorWagonPlugin.Log.LogWarning("Nomad spice rack hangings unavailable: "+e.Message+". No substitute pickup bundles were added.");}
            cargo.Herbs=roots.ToArray();cargo.HerbStages=stages.ToArray();
        }
    }

    // The cut top of each cord stays against the rail while the lower native
    // bundle swings. Only a short attachment zone flexes; native item groupings
    // and the cords between them otherwise move together.
    [DefaultExecutionOrder(110)]
    public sealed class NomadHangingAttachment : MonoBehaviour
    {
        public NomadMotion Motion;
        public Transform FixedFrame;
        public Vector3 FixedAnchor;
        private Mesh mesh;
        private Vector3[] rest,vertices,normals,workNormals;
        private float[] weights;
        private Matrix4x4 restMatrix;
        private void Start()
        {
            var filter=GetComponent<MeshFilter>();if(filter==null)return;
            mesh=filter.mesh;mesh.MarkDynamic();rest=mesh.vertices;normals=mesh.normals;vertices=new Vector3[rest.Length];workNormals=new Vector3[rest.Length];weights=new float[rest.Length];
            restMatrix=Matrix4x4.TRS(FixedAnchor,transform.localRotation,transform.localScale);
            for(int i=0;i<rest.Length;i++)weights[i]=Mathf.SmoothStep(0,1,Mathf.InverseLerp(-.14f,-.025f,rest[i].y));
        }
        private void LateUpdate()
        {
            if(mesh==null||FixedFrame==null)return;
            var fixedMatrix=transform.worldToLocalMatrix*FixedFrame.localToWorldMatrix*restMatrix;
            var fixedNormals=fixedMatrix.inverse.transpose;
            for(int i=0;i<rest.Length;i++){vertices[i]=Vector3.Lerp(rest[i],fixedMatrix.MultiplyPoint3x4(rest[i]),weights[i]);workNormals[i]=Vector3.Lerp(normals[i],fixedNormals.MultiplyVector(normals[i]),weights[i]).normalized;}
            mesh.vertices=vertices;mesh.normals=workNormals;mesh.RecalculateBounds();
        }
        private void OnDestroy(){if(mesh!=null)Destroy(mesh);}
    }
}
