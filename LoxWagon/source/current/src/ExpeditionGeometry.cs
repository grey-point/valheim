using System;
using System.Collections.Generic;
using System.Linq;
using UnityEngine;
using UnityEngine.Rendering;

namespace HaldorWagonMod
{
    // Render-only copies: never instantiate a donor's ZNetView, item, inventory,
    // Piece, destruction, fuel or attachment behaviours inside a wagon.
    internal sealed class ExpeditionGeometry
    {
        internal readonly Transform Root;
        internal readonly Material Wood, Iron, Leather;
        internal readonly GameObject Crate, Barrel;
        internal ExpeditionGeometry(GameObject wagon, GameObject cart)
        {
            Root = New(wagon.transform,"ExpeditionLivingSpace").transform;
            var beam = Find("wood_pole_log", "wood_pole_log_4", "wood_beam");
            var donor = beam != null ? Materials(beam).FirstOrDefault() : null;
            if (donor == null) donor = Materials(wagon.transform.Find("HaldorWagonVisual").gameObject).First();
            Wood = new Material(donor) { name="Expedition_NativeWood" };
            var metal = Find("Iron", "IronNails");
            Iron = Tint(metal!=null ? Materials(metal).FirstOrDefault()??Wood : Wood, new Color(.25f,.24f,.21f), "Expedition_Ironwork");
            var hide = Find("LeatherScraps", "DeerHide", "LoxPelt");
            Leather = Tint(hide!=null ? Materials(hide).FirstOrDefault()??Wood : Wood, new Color(.55f,.43f,.29f), "Expedition_Leather");
            var loads=cart.GetComponent<Vagon>().m_loadVis;
            Crate=loads.First(l=>l.m_gameobject!=null && l.m_gameobject.name=="default").m_gameobject;
            Barrel=loads.First(l=>l.m_gameobject!=null && l.m_gameobject.name=="barrel").m_gameobject;
            WagonLashings.Initialize(cart);
            HaldorWagonPlugin.Log.LogDebug("Nomad frame material="+donor.name+" shader="+donor.shader.name);
        }
        internal static IEnumerable<Material> Materials(GameObject go)
        { return ExpeditionDonors.SelectRenderers(go).SelectMany(r=>r.sharedMaterials).Where(ExpeditionDonors.IsSurface); }
        internal static GameObject Find(params string[] names)
        {
            foreach(var name in names)
            {
                var p=ZNetScene.instance!=null?ZNetScene.instance.GetPrefab(name):null;
                if(p==null && ObjectDB.instance!=null)p=ObjectDB.instance.GetItemPrefab(name);
                if(p==null)p=Resources.FindObjectsOfTypeAll<GameObject>().FirstOrDefault(o=>o.name==name);
                if(p!=null)return p;
            }
            return null;
        }
        private static Material Tint(Material source,Color color,string name)
        {
            var material=new Material(source){name=name};
            if(material.HasProperty("_Color"))material.SetColor("_Color",color);
            return material;
        }
        internal static GameObject New(Transform parent,string name)
        { var go=new GameObject(name);go.layer=parent.gameObject.layer;go.transform.SetParent(parent,false);return go; }
        internal static Mesh Mesh(string name,List<Vector3> vertices,List<Vector2> uv,List<int> triangles,List<Vector3> normals=null)
        {
            var m=new Mesh{name=name};if(vertices.Count>65535)m.indexFormat=IndexFormat.UInt32;
            m.SetVertices(vertices);m.SetUVs(0,uv);m.SetTriangles(triangles,0);
            m.colors=Enumerable.Repeat(Color.white,vertices.Count).ToArray();
            if(normals==null)m.RecalculateNormals();else m.SetNormals(normals);
            m.RecalculateTangents();m.RecalculateBounds();return m;
        }
        internal static GameObject Render(Transform parent,string name,Mesh mesh,Material material)
        {
            var go=New(parent,name);go.AddComponent<MeshFilter>().sharedMesh=mesh;
            var r=go.AddComponent<MeshRenderer>();r.sharedMaterial=material;r.shadowCastingMode=ShadowCastingMode.TwoSided;return go;
        }
        internal GameObject Tube(string name,Vector3[] path,float radius,bool solid=false,Material material=null,Transform parent=null)
        {
            const int sides=10;var vv=new List<Vector3>();var nn=new List<Vector3>();var uv=new List<Vector2>();var tt=new List<int>();float length=0;
            for(int i=0;i<path.Length;i++)
            {
                if(i>0)length+=Vector3.Distance(path[i-1],path[i]);
                var t=(path[Mathf.Min(i+1,path.Length-1)]-path[Mathf.Max(0,i-1)]).normalized;
                var a=Vector3.Cross(t,Vector3.forward).normalized;if(a.sqrMagnitude<.1f)a=Vector3.Cross(t,Vector3.up).normalized;
                var b=Vector3.Cross(t,a);
                for(int j=0;j<=sides;j++)
                {
                    float theta=j*2*Mathf.PI/sides;var n=a*Mathf.Cos(theta)+b*Mathf.Sin(theta);
                    vv.Add(path[i]+n*radius);nn.Add(n);uv.Add(new Vector2(j/(float)sides,length));
                    if(i>0&&j<sides){int p=i*(sides+1)+j,q=p-sides-1;tt.AddRange(new[]{q,p,q+1,q+1,p,p+1});}
                }
            }
            // Cap exposed wooden ends.
            for(int end=0;end<2;end++)for(int j=1;j<sides-1;j++)
            {int off=end*(path.Length-1)*(sides+1);if(end==0)tt.AddRange(new[]{off,off+j+1,off+j});else tt.AddRange(new[]{off,off+j,off+j+1});}
            var go=Render(parent??Root,name,Mesh(name,vv,uv,tt,nn),material??Wood);
            if(solid)for(int i=1;i<path.Length;i++)
            {
                var part=New(go.transform,"Contact"+i);part.transform.localPosition=(path[i]+path[i-1])*.5f;
                part.transform.localRotation=Quaternion.FromToRotation(Vector3.up,path[i]-path[i-1]);
                var c=part.AddComponent<CapsuleCollider>();c.radius=radius;c.height=Vector3.Distance(path[i],path[i-1])+2*radius;c.direction=1;
            }
            return go;
        }
        internal static GameObject ItemVisual(GameObject prefab)
        {
            if(prefab==null)return null;
            var attach=prefab.transform.Find("attach");
            return attach!=null?attach.gameObject:prefab;
        }
        internal GameObject Fit(string name,GameObject source,Vector3 center,Vector3 size,Vector3 angles,bool solid,int longAxis=-1,int thinAxis=-1)
        {
            string reason;
            var result=ExpeditionDonors.TryCopy(Root,name,source,center,size,angles,solid,out reason,true,longAxis,thinAxis);
            if(result==null)throw new InvalidOperationException("Cannot copy native "+name+": "+reason);
            return result;
        }
        internal static void Unpainted(GameObject shield)
        {
            // Style zero is the native unpainted wooden shield. Property blocks
            // keep the original shared asset/material untouched.
            foreach(var renderer in shield.GetComponentsInChildren<Renderer>(true))
            {var block=new MaterialPropertyBlock();renderer.GetPropertyBlock(block);block.SetInt("_Style",0);renderer.SetPropertyBlock(block);}
        }
    }
}
