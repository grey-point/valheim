using System;
using System.Collections.Generic;
using System.Linq;
using UnityEngine;

namespace HaldorWagonMod
{
    internal static class WheelMeshBuilder
    {
        private static int Find(int[] p, int i)
        { while (p[i] != i) { p[i] = p[p[i]]; i = p[i]; } return i; }
        private static void Union(int[] p, int a, int b) { p[Find(p,a)] = Find(p,b); }
        private static bool IsSpokeTriangle(int[] indices,int offset,Vector3[] points,float z)
        {
            for(int j=0;j<3;j++)
            {
                var p=points[indices[offset+j]];float y=p.y-1f,zz=p.z-z,r=Mathf.Sqrt(y*y+zz*zz);
                float a=Mathf.Atan2(zz,y),axis=Mathf.Round(a/(Mathf.PI/4))*(Mathf.PI/4),t=r*Mathf.Sin(a-axis);
                if(r>=.595f || !(Mathf.Abs(t)<.07f || r<.25f))return false;
            }
            return true;
        }
        private static void WidenWheel(Mesh mesh,Vector3 pivot,Vector3[] points,int[] parents,Dictionary<int,Bounds> bounds,Transform wagon,Transform filter)
        {
            var originalUV=mesh.uv;var originalColors=mesh.colors;
            var vv=new List<Vector3>();var uv=new List<Vector2>();var cc=new List<Color>();var triangles=new List<int[]>();
            var indexMap=new Dictionary<long,int>();
            for(int sub=0;sub<mesh.subMeshCount;sub++)
            {
                var input=mesh.GetTriangles(sub);var output=new List<int>();
                for(int t=0;t<input.Length;t+=3)
                {
                    var component=bounds[Find(parents,input[t])];bool hub=component.size.y<.5f;
                    bool spoke=!hub&&IsSpokeTriangle(input,t,points,component.center.z);int kind=hub?0:spoke?1:2;
                    for(int j=0;j<3;j++)
                    {
                        int original=input[t+j],index;long key=(long)original*3+kind;
                        if(!indexMap.TryGetValue(key,out index))
                        {
                            var p=points[original];
                            if(!hub)
                            {
                                p.x=component.center.x+(p.x-component.center.x)*(spoke?1.5f:2.2f);
                                if(spoke)
                                {
                                    float y=p.y-1f,z=p.z-component.center.z,angle=Mathf.Atan2(z,y),axis=Mathf.Round(angle/(Mathf.PI/4))*(Mathf.PI/4);
                                    float radial=y*Mathf.Cos(axis)+z*Mathf.Sin(axis),tangent=(-y*Mathf.Sin(axis)+z*Mathf.Cos(axis))*1.5f;
                                    p.y=1f+radial*Mathf.Cos(axis)-tangent*Mathf.Sin(axis);p.z=component.center.z+radial*Mathf.Sin(axis)+tangent*Mathf.Cos(axis);
                                }
                            }
                            index=vv.Count;indexMap[key]=index;vv.Add(filter.InverseTransformPoint(wagon.TransformPoint(p))-pivot);
                            uv.Add(originalUV.Length>original?originalUV[original]:Vector2.zero);cc.Add(originalColors.Length>original?originalColors[original]:Color.white);
                        }
                        output.Add(index);
                    }
                }
                triangles.Add(output.ToArray());
            }
            mesh.Clear();mesh.SetVertices(vv);mesh.SetUVs(0,uv);mesh.SetColors(cc);mesh.subMeshCount=triangles.Count;
            for(int sub=0;sub<triangles.Count;sub++)mesh.SetTriangles(triangles[sub],sub,false);
            mesh.RecalculateNormals();mesh.RecalculateTangents();mesh.RecalculateBounds();
        }
        internal static void Build(GameObject wagon)
        {
            var root = wagon.transform.Find("HaldorWagonVisual");
            var filters = root.GetComponentsInChildren<MeshFilter>(true);
            if (filters.Length != 1) throw new Exception("Expected one merchant mesh; leaving original visual intact.");
            var filter = filters[0]; var source = filter.sharedMesh;
            if (!source.isReadable) throw new Exception("Merchant mesh is not readable.");
            var v = source.vertices; var points = new Vector3[v.Length];
            var parents = Enumerable.Range(0,v.Length).ToArray();
            var weld = new Dictionary<Vector3Int,int>();
            for (int i=0;i<v.Length;i++)
            {
                points[i] = wagon.transform.InverseTransformPoint(filter.transform.TransformPoint(v[i]));
                var key = new Vector3Int(Mathf.RoundToInt(points[i].x*100000),Mathf.RoundToInt(points[i].y*100000),Mathf.RoundToInt(points[i].z*100000));
                int prior; if (weld.TryGetValue(key,out prior)) Union(parents,i,prior); else weld[key]=i;
            }
            var tris = new int[source.subMeshCount][];
            for (int s=0;s<tris.Length;s++)
            {
                if (source.GetTopology(s)!=MeshTopology.Triangles) throw new Exception("Unsupported merchant topology.");
                tris[s]=source.GetTriangles(s);
                for (int t=0;t<tris[s].Length;t+=3) { Union(parents,tris[s][t],tris[s][t+1]); Union(parents,tris[s][t],tris[s][t+2]); }
            }
            var bounds = new Dictionary<int,Bounds>();
            for (int i=0;i<v.Length;i++)
            {
                int id=Find(parents,i); Bounds b;
                if (!bounds.TryGetValue(id,out b)) b=new Bounds(points[i],Vector3.zero);
                else b.Encapsulate(points[i]); bounds[id]=b;
            }
            var groups = new Dictionary<int,int>(); var counts=new int[4];
            foreach (var entry in bounds)
            {
                var b=entry.Value; var c=b.center;
                bool candidate=Mathf.Abs(c.y-1f)<0.02f && Mathf.Abs(Mathf.Abs(c.z)-2f)<0.02f
                    && Mathf.Abs(c.x)>1.34f && b.min.y>=-0.01f && b.max.y<=2.01f
                    && b.size.x<0.6f && b.size.z<=2.01f;
                if (!candidate)
                {
                    // Disconnected merchant mesh components: both long shafts and
                    // the transverse front axle. Keep the central frame on the body.
                    if(b.min.z< -6f && b.max.z< -2.4f && b.size.x<.3f) groups[entry.Key]=5;
                    else if(Mathf.Abs(c.z+2f)<.1f && b.size.x>2.5f && b.size.y<.3f && b.size.z<.4f) groups[entry.Key]=6;
                    continue;
                }
                int g=(c.z>0?2:0)+(c.x>0?1:0);
                groups[entry.Key]=g+1; counts[g]++;
            }
            if (counts.Any(c=>c!=2)) throw new Exception("Wheel/hub component validation failed; original mesh retained.");
            if(groups.Values.Count(g=>g==5)!=2 || groups.Values.Count(g=>g==6)!=1)
                throw new Exception("Shaft/front axle mesh validation failed.");
            var parts = new Mesh[7]; var pivots=new Vector3[7];
            for (int g=1;g<=4;g++) pivots[g]=filter.transform.InverseTransformPoint(wagon.transform.TransformPoint(new Vector3((g%2==0?1:-1)*1.44284f,1f,g>2?2f:-2f)));
            try
            {
                for (int g=0;g<7;g++)
                {
                    var mesh=UnityEngine.Object.Instantiate(source); parts[g]=mesh; mesh.name="LoxWagon_"+(g==0?"Body":"Wheel"+g);
                    var partVertices=v.Select(p=>p-pivots[g]).ToArray();
                    if(g==5)
                        for(int i=0;i<partVertices.Length;i++)
                        {
                            // Flare each shaft out ahead of the wheel, retaining the
                            // stock mounting point and wood thickness. Tips are 3.30m apart.
                            var point=points[i];
                            float t=Mathf.InverseLerp(-2.55f,-4.15f,point.z);
                            float flare=t*t*(3f-2f*t);
                            point.x+=Mathf.Sign(point.x)*(1.65f-.5169535f)*flare;
                            partVertices[i]=filter.transform.InverseTransformPoint(wagon.transform.TransformPoint(point));
                        }
                    mesh.vertices=partVertices;
                    bool any=false; var bb=new Bounds();
                    for (int s=0;s<tris.Length;s++)
                    {
                        var chosen=new List<int>();
                        for (int t=0;t<tris[s].Length;t+=3)
                        {
                            int part; groups.TryGetValue(Find(parents,tris[s][t]),out part);
                            if (part!=g) continue;
                            for(int k=0;k<3;k++)
                            {
                                int i=tris[s][t+k]; chosen.Add(i); var q=partVertices[i];
                                if(!any){bb=new Bounds(q,Vector3.zero);any=true;}else bb.Encapsulate(q);
                            }
                        }
                        mesh.SetTriangles(chosen.ToArray(),s,false);
                    }
                    if(!any)throw new Exception("Empty visual mesh part."); mesh.bounds=bb;
                    if(g>=1&&g<=4)WidenWheel(mesh,pivots[g],points,parents,bounds,wagon.transform,filter.transform);
                    if(g==5){mesh.RecalculateNormals();mesh.RecalculateTangents();}
                }
            }
            catch { foreach(var m in parts)if(m!=null)UnityEngine.Object.Destroy(m); throw; }
            var wheels=new Transform[4];
            for(int g=1;g<=4;g++)
            {
                var go=new GameObject("VisualWheel"+g); go.transform.SetParent(filter.transform,false);go.transform.localPosition=pivots[g];
                go.AddComponent<MeshFilter>().sharedMesh=parts[g];
                go.AddComponent<MeshRenderer>().sharedMaterials=filter.GetComponent<MeshRenderer>().sharedMaterials;
                wheels[g-1]=go.transform;
            }
            var moving=new Transform[2];
            for(int g=5;g<=6;g++)
            {
                var go=new GameObject(g==5?"VisualShafts":"VisualFrontAxle");go.transform.SetParent(filter.transform,false);
                go.AddComponent<MeshFilter>().sharedMesh=parts[g];
                go.AddComponent<MeshRenderer>().sharedMaterials=filter.GetComponent<MeshRenderer>().sharedMaterials;
                moving[g-5]=go.transform;
            }
            filter.sharedMesh=parts[0];
            var animator=wagon.AddComponent<VisualWheelRotation>(); animator.Wheels=wheels; animator.Shafts=moving[0]; animator.FrontAxle=moving[1];
            animator.LocalAxis=filter.transform.InverseTransformDirection(wagon.transform.right).normalized;
            HaldorWagonPlugin.Log.LogDebug("Separated four visual wheels: 2.2x rim width, 1.5x spoke section, native materials; hubs, axles and wheel centers unchanged.");
        }
    }

    public sealed class VisualWheelRotation : MonoBehaviour
    {
        public Transform[] Wheels;
        public Transform Shafts,FrontAxle;
        public Vector3 LocalAxis=Vector3.right;
        private Vector3[] previous;
        private float[] angles;
        private Quaternion[] baseRotations;
        private Vector3 previousForward;
        private void OnEnable(){previous=null;}
        private void LateUpdate()
        {
            if(Wheels==null||Wheels.Length!=4)return;
            if(previous==null)
            {
                previous=new Vector3[4]; if(angles==null) angles=new float[4]; previousForward=transform.forward;
                if(baseRotations==null)baseRotations=Wheels.Select(w=>w.localRotation).ToArray();
                for(int i=0;i<4;i++)previous[i]=Wheels[i].position;
                return;
            }
            var direction=(previousForward+transform.forward).normalized;
            float radius=Mathf.Max(0.01f,Mathf.Abs(transform.lossyScale.z));
            for(int i=0;i<4;i++)
            {
                var now=Wheels[i].position;var delta=now-previous[i];previous[i]=now;
                // Ignore placement/teleport jumps. Track each wheel independently through turns.
                if(delta.sqrMagnitude>100f)continue;
                float travel=Vector3.Dot(delta,GetComponent<ArticulatedChassis>()!=null ? Wheels[i].parent.forward : direction);
                angles[i]=Mathf.Repeat(angles[i]+travel/radius*Mathf.Rad2Deg,360f);
                Wheels[i].localRotation=baseRotations[i]*Quaternion.AngleAxis(angles[i],LocalAxis);
            }
            previousForward=transform.forward;
        }
    }
}
