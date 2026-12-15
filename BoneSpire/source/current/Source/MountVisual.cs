using System.Collections.Generic;
using Jotunn.Managers;
using UnityEngine;
using Object = UnityEngine.Object;

namespace GreyPoint.BoneSpire;

internal static class MountVisual
{
    private static Mesh chain;
    private static Material iron;
    private static bool lightWarning;

    private static GameObject Group(Transform parent,string name)
    {
        var group = new GameObject(name);
        group.SetActive(false);
        group.transform.SetParent(parent,false);
        return group;
    }
    // Clone in an inactive hierarchy so pickups and network views cannot register.
    private static GameObject CopyArt(GameObject source,Transform parent)
    {
        var model = Object.Instantiate(source,parent,false);
        foreach (var script in model.GetComponentsInChildren<MonoBehaviour>(true))
        {
            if (script == null) continue;
            string type = script.GetType().Name;
            if (script is LightFlicker || script is LightLod ||
                type == "LightScaler" || type == "Billboard") continue;
            Object.DestroyImmediate(script);
        }
        foreach (var joint in model.GetComponentsInChildren<Joint>(true)) Object.DestroyImmediate(joint);
        foreach (var collider in model.GetComponentsInChildren<Collider>(true)) Object.DestroyImmediate(collider);
        foreach (var body in model.GetComponentsInChildren<Rigidbody>(true)) Object.DestroyImmediate(body);
        model.SetActive(true);
        return model;
    }

    internal static GameObject Lantern(GameObject item,Transform socket)
    {
        var group = Group(socket,"Hanging Dvergr lantern");
        var attach = ItemStand.GetAttachPrefab(item);
        var prop = PrefabManager.Instance.GetPrefab("dvergrprops_lantern");
        var fixture = PrefabManager.Instance.GetPrefab("piece_dvergr_lantern");
        var source = attach != null ? ItemStand.GetAttachGameObject(attach) : (item.transform.Find("visual")?.gameObject ?? prop ?? item);
        var model = CopyArt(source,group.transform);
        model.transform.localPosition = Vector3.zero;
        model.transform.localRotation = Quaternion.identity;
        var bounds = BoundsIn(model,group.transform);
        // Work in the socket's vertical frame. Transfer the signed up direction
        // from a matching *placed* asset without copying the wall or bracket.
        Vector3 up = PlacedUp(model,group.transform,fixture);
        if (up.sqrMagnitude < .5f) up=PlacedUp(model,group.transform,prop);
        if (up.sqrMagnitude < .5f)
        {
            var extent=bounds.size;
            int axis=LanternFit.Axis(extent.x,extent.y,extent.z);
            up=axis==2 ? Vector3.back : axis==0 ? Vector3.right : Vector3.up;
        }
        model.transform.localRotation=Quaternion.FromToRotation(up,Vector3.up);
        bounds=BoundsIn(model,group.transform);
        var size=bounds.size;
        model.transform.localScale*=LanternFit.Scale(size.x,size.y,size.z);
        bounds=BoundsIn(model,group.transform);
        model.transform.localPosition -= new Vector3(bounds.center.x,bounds.max.y+LanternFit.Drop,bounds.center.z);
        MakeChain(group.transform);
        LightMaterials(model,prop,fixture);
        var point = PointLight(model);
        if (point == null)
        {
            var donor = PointLight(prop) ?? PointLight(fixture) ?? PointLight(item);
            if (donor != null)
            {
                var light = CopyArt(donor.gameObject,group.transform);
                light.transform.localPosition = Vector3.up*(-LanternFit.Drop - bounds.size.y*.5f);
                point = light.GetComponent<Light>();
            }
        }
        if (point != null)
        {
            for (var t=point.transform; t!=group.transform && t!=null; t=t.parent) t.gameObject.SetActive(true);
            point.enabled = true;
            if (point.GetComponent<LightLod>() == null) point.gameObject.AddComponent<LightLod>();
            foreach (var extra in group.GetComponentsInChildren<Light>(true))
            {
                if (extra == point) continue;
                foreach (var script in extra.GetComponents<MonoBehaviour>())
                    if (script is LightLod || script is LightFlicker) script.enabled = false;
                extra.enabled = false;
            }
        }
        else if (!lightWarning)
        {
            lightWarning = true;
            BoneSpirePlugin.Log.LogWarning("The loaded Dvergr Lantern prefabs contain no point light.");
        }
        group.SetActive(true);
        return group;
    }
    private static Vector3 PlacedUp(GameObject model,Transform root,GameObject donor)
    {
        if (donor==null) return Vector3.zero;
        var parts=donor.GetComponentsInChildren<MeshFilter>(true);
        float largest=0;
        Vector3 up=Vector3.zero;
        foreach (var visible in model.GetComponentsInChildren<MeshFilter>(true))
        {
            var mesh=visible.sharedMesh;
            if (mesh==null || mesh.bounds.size.sqrMagnitude<=largest) continue;
            foreach (var part in parts)
            {
                if (part.sharedMesh!=mesh) continue;
                var local=part.transform.InverseTransformDirection(donor.transform.up);
                var candidate=root.InverseTransformDirection(visible.transform.TransformDirection(local));
                var size=BoundsIn(model,root).size;
                var axis=LanternFit.Axis(size.x,size.y,size.z);
                if (Mathf.Abs(candidate[axis])<.90f) continue;
                largest=mesh.bounds.size.sqrMagnitude;
                up=candidate.normalized;
                break;
            }
        }
        return up;
    }

    private static Light PointLight(GameObject prefab)
    {
        if (prefab != null)
            foreach (var light in prefab.GetComponentsInChildren<Light>(true))
                if (light.type == LightType.Point) return light;
        return null;
    }
    private static void LightMaterials(GameObject model,params GameObject[] donors)
    {
        Material lit=null;
        foreach (var donor in donors)
        {
            if (donor == null) continue;
            foreach (var renderer in donor.GetComponentsInChildren<MeshRenderer>(true))
                foreach (var mat in renderer.sharedMaterials)
                    if (mat != null && mat.name=="DvergrTownLantern_mat") lit=mat;
            if (lit != null) break;
        }
        if (lit == null) return;
        foreach (var renderer in model.GetComponentsInChildren<MeshRenderer>(true))
        {
            var materials=renderer.sharedMaterials;
            bool changed=false;
            for (int i=0;i<materials.Length;i++)
                if (materials[i]!=null && materials[i].name=="DvergrTownLanternItem_off") { materials[i]=lit; changed=true; }
            if (changed) renderer.sharedMaterials=materials;
        }
    }

    private static Bounds BoundsIn(GameObject model,Transform root)
    {
        var result = new Bounds();
        bool started = false;
        foreach (var filter in model.GetComponentsInChildren<MeshFilter>(true))
        {
            if (filter.sharedMesh == null) continue;
            var bounds = filter.sharedMesh.bounds;
            for (int mask=0; mask<8; mask++)
            {
                var sign = new Vector3((mask&1)==0?-1:1,(mask&2)==0?-1:1,(mask&4)==0?-1:1);
                var p = root.InverseTransformPoint(filter.transform.TransformPoint(bounds.center + Vector3.Scale(bounds.extents,sign)));
                if (started) result.Encapsulate(p);
                else {result = new Bounds(p,Vector3.zero); started = true;}
            }
        }
        return result;
    }
    private static void MakeChain(Transform parent)
    {
        if (iron == null)
        {
            var source = PrefabManager.Instance.GetPrefab("Chain");
            if (source != null)
                foreach (var r in source.GetComponentsInChildren<MeshRenderer>(true))
                    if (r.sharedMaterial != null) { iron = r.sharedMaterial; break; }
        }
        if (chain == null)
        {
            const int steps=16, sides=6;
            var vertices=new List<Vector3>(); var triangles=new List<int>();
            for (int link=0;link<LanternFit.Links;link++)
            {
                int start=vertices.Count;
                var turn=Quaternion.Euler(0f,90f*link,0f);
                for (int i=0;i<steps;i++)
                {
                    float a=i*2*Mathf.PI/steps;
                    var center=new Vector3(.042f*Mathf.Cos(a),.059f*Mathf.Sin(a),0f);
                    var side=new Vector3(Mathf.Cos(a)/.042f,Mathf.Sin(a)/.059f,0f).normalized;
                    for (int j=0;j<sides;j++)
                    {
                        float b=j*2*Mathf.PI/sides;
                        vertices.Add(turn*(center+.012f*(side*Mathf.Cos(b)+Vector3.forward*Mathf.Sin(b)))-Vector3.up*(link*LanternFit.Pitch+.012f));
                        int p=start+i*sides+j, q=start+((i+1)%steps)*sides+j;
                        int p1=start+i*sides+(j+1)%sides, q1=start+((i+1)%steps)*sides+(j+1)%sides;
                        triangles.AddRange(new[]{p,q,q1,p,q1,p1});
                    }
                }
            }
            chain=new Mesh{name="Hanging chain"};
            chain.SetVertices(vertices); chain.SetTriangles(triangles,0); chain.RecalculateNormals(); chain.RecalculateBounds();
        }
        var hanger=new GameObject("Chain"); hanger.transform.SetParent(parent,false);
        hanger.AddComponent<MeshFilter>().sharedMesh=chain;
        hanger.AddComponent<MeshRenderer>().sharedMaterial=iron!=null ? iron : BoneSpirePlugin.Palette[3];
    }
    internal static void Dispose()
    {
        if (chain!=null) Object.Destroy(chain);
        chain=null; iron=null; lightWarning=false;
    }
}
