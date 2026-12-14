// Execute the production donor selector/copier with deterministic Unity boundaries.
// Native mesh baking and live prefab assets are NOT simulated by these tests.
using System;
using System.Collections.Generic;
using System.Linq;
using N = System.Numerics;

namespace UnityEngine
{
    public class Object
    {
        public virtual string name { get; set; }
        public bool destroyed;
        public static int DestroyedMeshes;
        public static void DestroyImmediate(Object o)
        {
            o.destroyed = true;
            if (o is Mesh) DestroyedMeshes++;
            if (o is GameObject go) go.transform.SetParent(null, false);
        }
    }
    public class Component : Object
    {
        public GameObject gameObject;
        public Transform transform => gameObject.transform;
        public override string name { get => gameObject.name; set => gameObject.name = value; }
        public T GetComponent<T>() where T : Component => gameObject.GetComponent<T>();
    }
    public class GameObject : Object
    {
        public Transform transform;
        public int layer;
        public bool activeSelf = true;
        public List<Component> components = new List<Component>();
        public GameObject(string n) { name = n; transform = new Transform { gameObject = this }; components.Add(transform); }
        public void SetActive(bool value){activeSelf=value;}
        public T AddComponent<T>() where T : Component, new() { var c = new T { gameObject = this }; components.Add(c); return c; }
        public T GetComponent<T>() where T : Component => components.OfType<T>().FirstOrDefault();
        public T[] GetComponentsInChildren<T>(bool includeInactive) where T : Component
        {
            if (!includeInactive && !activeSelf) return new T[0];
            return components.OfType<T>().Concat(transform.children.SelectMany(c => c.gameObject.GetComponentsInChildren<T>(includeInactive))).ToArray();
        }
    }
    public class Transform : Component
    {
        public Transform parent;
        public List<Transform> children = new List<Transform>();
        public Vector3 localPosition, localScale = new Vector3(1, 1, 1);
        public Quaternion localRotation;
        public void SetParent(Transform p, bool worldPositionStays) { parent?.children.Remove(this); parent = p; p?.children.Add(this); }
        public bool IsChildOf(Transform p) { for (var t = parent; t != null; t = t.parent) if (t == p) return true; return false; }
        public Matrix4x4 localToWorldMatrix => (parent == null ? Matrix4x4.identity : parent.localToWorldMatrix) * new Matrix4x4(N.Matrix4x4.CreateScale(localScale.x, localScale.y, localScale.z) * N.Matrix4x4.CreateTranslation(localPosition.x, localPosition.y, localPosition.z));
        public Matrix4x4 worldToLocalMatrix { get { N.Matrix4x4.Invert(localToWorldMatrix.value, out var v); return new Matrix4x4(v); } }
    }
    public struct Vector3
    {
        public float x, y, z;
        public Vector3(float a, float b, float c) { x = a; y = b; z = c; }
        public static Vector3 zero => new Vector3();
        public static Vector3 one=>new Vector3(1,1,1);public static Vector3 right=>new Vector3(1,0,0);public static Vector3 up=>new Vector3(0,1,0);public static Vector3 forward=>new Vector3(0,0,1);
        public static Vector3 Scale(Vector3 a, Vector3 b) => new Vector3(a.x * b.x, a.y * b.y, a.z * b.z);
        public static Vector3 operator +(Vector3 a, Vector3 b) => new Vector3(a.x + b.x, a.y + b.y, a.z + b.z);
        public static Vector3 operator -(Vector3 a, Vector3 b) => new Vector3(a.x - b.x, a.y - b.y, a.z - b.z);
        public static Vector3 operator *(Vector3 a, float f) => new Vector3(a.x * f, a.y * f, a.z * f);
        public override string ToString() => $"({x}, {y}, {z})";
    }
    public struct Vector4
    {
        public float x, y, z, w;
        public Vector4(float a, float b, float c, float d) { x = a; y = b; z = c; w = d; }
        public float magnitude => MathF.Sqrt(x*x + y*y + z*z + w*w);
        public static implicit operator Vector3(Vector4 v) => new Vector3(v.x, v.y, v.z);
    }
    public struct Quaternion
    {
        internal N.Quaternion value;
        public static Quaternion FromToRotation(Vector3 a,Vector3 b){var av=new N.Vector3(a.x,a.y,a.z);var bv=new N.Vector3(b.x,b.y,b.z);var cross=N.Vector3.Cross(av,bv);return new Quaternion{value=N.Quaternion.Normalize(new N.Quaternion(cross,1+N.Vector3.Dot(av,bv)))};}
        public static Quaternion Euler(Vector3 v) => new Quaternion{value=N.Quaternion.Identity};
        public static Quaternion LookRotation(Vector3 forward, Vector3 up) => new Quaternion();
    }
    public struct Matrix4x4
    {
        internal N.Matrix4x4 value;
        internal Matrix4x4(N.Matrix4x4 v) { value = v; }
        public static Matrix4x4 Rotate(Quaternion q)=>new Matrix4x4(N.Matrix4x4.CreateFromQuaternion(q.value));
        public static Matrix4x4 identity => new Matrix4x4(N.Matrix4x4.Identity);
        public static Matrix4x4 operator *(Matrix4x4 a, Matrix4x4 b) => new Matrix4x4(b.value * a.value);
        public Vector3 MultiplyPoint3x4(Vector3 v) { var p = N.Vector3.Transform(new N.Vector3(v.x, v.y, v.z), value); return new Vector3(p.X, p.Y, p.Z); }
        public Vector4 GetColumn(int i)
        {
            if (i == 0) return new Vector4(value.M11, value.M12, value.M13, value.M14);
            if (i == 1) return new Vector4(value.M21, value.M22, value.M23, value.M24);
            if (i == 2) return new Vector4(value.M31, value.M32, value.M33, value.M34);
            return new Vector4(value.M41, value.M42, value.M43, value.M44);
        }
    }
    public struct Bounds
    {
        public Vector3 center, size;
        public Vector3 extents => size * .5f;
        public Bounds(Vector3 c, Vector3 s) { center = c; size = s; }
        public void Encapsulate(Vector3 p)
        {
            var lo = center - extents; var hi = center + extents;
            lo = new Vector3(Math.Min(lo.x, p.x), Math.Min(lo.y, p.y), Math.Min(lo.z, p.z));
            hi = new Vector3(Math.Max(hi.x, p.x), Math.Max(hi.y, p.y), Math.Max(hi.z, p.z));
            center = (lo + hi) * .5f; size = hi - lo;
        }
    }
    public static class Mathf{public static float Min(params float[] v)=>v.Min();public static float Max(float a,float b)=>Math.Max(a,b);}
    public class Shader : Object { }
    public class Material : Object { public Shader shader; }
    public class Renderer : Component { public Material[] sharedMaterials = new Material[0]; public bool enabled = true; }
    public class MeshRenderer : Renderer { }
    public class Mesh : Object { public int vertexCount; public Bounds bounds; public void RecalculateBounds() { } }
    public class MeshFilter : Component { public Mesh sharedMesh; }
    public class SkinnedMeshRenderer : Renderer
    {
        public Mesh sharedMesh;
        public bool throwOnBake, baked, usedScale;
        public void BakeMesh(Mesh output, bool useScale)
        {
            if (throwOnBake) throw new InvalidOperationException("fixture unavailable bake");
            baked = true; usedScale = useScale; output.bounds = sharedMesh.bounds; output.vertexCount = sharedMesh.vertexCount;
        }
    }
    public class BoxCollider : Component { public Vector3 size; }
    public struct LOD { public Renderer[] renderers; public LOD(params Renderer[] rr) { renderers = rr; } }
    public class LODGroup : Component { public LOD[] levels; public LOD[] GetLODs() => levels; }
}
public class WearNTear : UnityEngine.Component
{
    public UnityEngine.GameObject m_new, m_worn, m_broken, m_wet;
    public UnityEngine.MeshRenderer m_snow, m_snowWorn, m_snowBroken;
}
public class Container : UnityEngine.Component { public UnityEngine.GameObject m_open, m_closed; }
namespace HaldorWagonMod
{
    using UnityEngine;
    internal class Logger { internal void LogDebug(string s) { } }
    internal class HaldorWagonPlugin { internal static Logger Log = new Logger(); }
    internal class ExpeditionGeometry
    {
        internal static GameObject New(Transform parent, string name)
        { var go = new GameObject(name); go.transform.SetParent(parent, false); return go; }
    }
    class DonorHarness
    {
        static int checks;
        static void Check(bool condition, string message) { if (!condition) throw new Exception(message); checks++; }
        static void Near(Vector3 a, Vector3 b, string message) => Check(Math.Abs(a.x-b.x)<.0001 && Math.Abs(a.y-b.y)<.0001 && Math.Abs(a.z-b.z)<.0001, message + a + " != " + b);
        static Material Mat(string name, string shader = "Custom/Piece") => new Material { name = name, shader = new Shader { name = shader } };
        static MeshRenderer MeshAt(GameObject parent, string name, bool active = true)
        {
            var go = ExpeditionGeometry.New(parent.transform, name); go.activeSelf = active;
            go.AddComponent<MeshFilter>().sharedMesh = new Mesh { vertexCount = 8, bounds = new Bounds(Vector3.zero, new Vector3(2, 2, 2)) };
            var r = go.AddComponent<MeshRenderer>(); r.sharedMaterials = new[] { Mat("wood") }; return r;
        }
        static GameObject Copy(GameObject source, GameObject parent, out string reason) => ExpeditionDonors.TryCopy(parent.transform, "chest", source, new Vector3(3, 4, 5), new Vector3(.73f, .67f, .86f), Vector3.zero, true, out reason);
        static void Main()
        {
            var chest = new GameObject("piece_chest_wood") { activeSelf = false };
            var closed = MeshAt(chest, "closed", false); closed.enabled = false;
            var opened = MeshAt(chest, "open");
            var container = chest.AddComponent<Container>(); container.m_closed = closed.gameObject; container.m_open = opened.gameObject;
            Check(ExpeditionDonors.SelectRenderers(chest).SequenceEqual(new Renderer[] { closed }), "inactive closed state must be selected, not open state");
            var target = new GameObject("target"); string reason;
            var copied = Copy(chest, target, out reason);
            Check(copied != null && reason == null, "inactive chest must copy");
            Check(!chest.activeSelf && !closed.gameObject.activeSelf && !closed.enabled, "donor state mutated");
            Check(copied.GetComponentsInChildren<Container>(true).Length == 0, "copied a storage behaviour");
            Check(copied.GetComponentsInChildren<MeshRenderer>(true).Length == 1, "unexpected renderer count");

            // Both chest states use CLOSED bounds; the opened lid must not be squashed.
            opened.GetComponent<MeshFilter>().sharedMesh.bounds=new Bounds(new Vector3(0,1,0),new Vector3(2,4,2));
            var both=ExpeditionDonors.TryCopy(target.transform,"statefulChest",chest,Vector3.zero,new Vector3(1,1,1),Vector3.zero,true,out reason,false,-1,-1,true);
            Check(both!=null&&both.GetComponentsInChildren<MeshRenderer>(true).Length==2,"both chest states retained");
            var stateNodes=both.GetComponentsInChildren<Transform>(true);
            Check(!stateNodes.Single(x=>x.name=="NomadChestOpen").gameObject.activeSelf,"chest opens by default");
            Near(stateNodes.Single(x=>x.name=="NativeMeshOnly").localScale,new Vector3(.5f,.5f,.5f),"open state changed chest fit");
            var banner=new GameObject("piece_banner01");var cloth=MeshAt(banner,"cloth");
            cloth.sharedMaterials=new[]{Mat("Banner_Border_BlackWhite_mat","Custom/Vegetation")};
            cloth.GetComponent<MeshFilter>().sharedMesh.bounds=new Bounds(Vector3.zero,new Vector3(1,2,0));
            var pole=MeshAt(banner,"support");
            Check(ExpeditionDonors.SelectRenderers(banner,false,true).SequenceEqual(new Renderer[]{cloth}),"banner wood support must be excluded");
            var flag=ExpeditionDonors.TryCopy(target.transform,"flag",banner,Vector3.zero,new Vector3(.59f,.88f,.15f),Vector3.zero,false,out reason,true,-1,2,false,true);
            Check(flag!=null&&flag.GetComponentsInChildren<MeshRenderer>(true).Length==1,"planar native banner cloth rejected");
            var wood = new GameObject("wood_beam"); var wear = wood.AddComponent<WearNTear>();
            var snow = MeshAt(wood, "snow_first"); snow.sharedMaterials = new[] { Mat("snow_flat", "Valheim/Snow Mesh") }; wear.m_snow = snow;
            var intact = MeshAt(wood, "intact", false); wear.m_new = intact.gameObject;
            wear.m_worn = MeshAt(wood, "worn").gameObject; wear.m_broken = MeshAt(wood, "broken").gameObject; wear.m_wet = MeshAt(wood, "wet").gameObject;
            Check(ExpeditionDonors.SelectRenderers(wood).SequenceEqual(new Renderer[] { intact }), "choose intact wood, exclude snow/damage/wet states");
            Check(!ExpeditionDonors.IsSurface(Mat("normal", "Valheim/Snow Mesh")) && !ExpeditionDonors.IsSurface(Mat("SNOW_flat")), "snow material/shader filtering");
            Check(!ExpeditionDonors.IsSurface(null) && !ExpeditionDonors.IsSurface(new Material()), "invalid material filtering");

            var lodSource = new GameObject("lod_chest");
            var overlay = MeshAt(lodSource, "snow"); overlay.sharedMaterials = snow.sharedMaterials;
            var high = MeshAt(lodSource, "high", false); var low = MeshAt(lodSource, "low"); var latch = MeshAt(lodSource, "ungrouped_latch");
            var group = lodSource.AddComponent<LODGroup>(); group.levels = new[] { new LOD(overlay), new LOD(high), new LOD(low) };
            Check(ExpeditionDonors.SelectRenderers(lodSource).SequenceEqual(new Renderer[] { high, latch }), "filter LODs before selection and retain ungrouped parts");

            var skinSource = new GameObject("skinned_chest"); var skinGo = ExpeditionGeometry.New(skinSource.transform, "skin"); skinGo.activeSelf = false;
            var skin = skinGo.AddComponent<SkinnedMeshRenderer>(); skin.sharedMesh = new Mesh { vertexCount = 8, bounds = new Bounds(new Vector3(1, 2, 3), new Vector3(2, 4, 6)) }; skin.sharedMaterials = new[] { Mat("wood") };
            skin.transform.localScale = new Vector3(2, 3, 4); skin.transform.localPosition = new Vector3(-10, 20, 30);
            skinSource.transform.localPosition = new Vector3(100, 200, 300); skinSource.transform.localScale = new Vector3(2, 2, 2);
            copied = Copy(skinSource, target, out reason);
            Check(copied != null && skin.baked && !skin.usedScale, "skinned-only chest uses a static snapshot without double scaling");
            Check(copied.GetComponentsInChildren<SkinnedMeshRenderer>(true).Length == 0, "no rig copied");
            var f = copied.GetComponentsInChildren<MeshFilter>(true).Single();
            var outputBounds = new Bounds(); bool first = true;
            foreach(int x in new[]{-1,1}) foreach(int y in new[]{-1,1}) foreach(int z in new[]{-1,1})
            { var b=f.sharedMesh.bounds; var p=f.transform.localToWorldMatrix.MultiplyPoint3x4(b.center+Vector3.Scale(b.extents,new Vector3(x,y,z))); if(first){outputBounds=new Bounds(p,Vector3.zero); first=false;}else outputBounds.Encapsulate(p); }
            Near(outputBounds.size, new Vector3(.73f, .67f, .86f), "normalized dimensions");
            Near(outputBounds.center, new Vector3(3, 4, 5), "normalized position");
            Near(copied.GetComponent<BoxCollider>().size, new Vector3(.73f, .67f, .86f), "storage collision dimensions");

            var tall=new GameObject("lantern");var native=MeshAt(tall,"visual");
            native.GetComponent<MeshFilter>().sharedMesh.bounds=new Bounds(Vector3.zero,new Vector3(4,1,2));
            var fitted=ExpeditionDonors.TryCopy(target.transform,"fit",tall,Vector3.zero,new Vector3(2,3,2),Vector3.zero,true,out reason,true,1);
            Near(fitted.GetComponent<BoxCollider>().size,new Vector3(.75f,3,1.5f),"longest axis becomes vertical with preserved aspect ratio");
            var flat=ExpeditionDonors.TryCopy(target.transform,"shield",tall,Vector3.zero,new Vector3(1,1,.2f),Vector3.zero,true,out reason,true,-1,2);
            Near(flat.GetComponent<BoxCollider>().size,new Vector3(.8f,.4f,.2f),"thin shield axis and uniform scaling");
            Check(native.sharedMaterials[0].name=="wood", "native material preserved");
            int before = target.transform.children.Count;
            Check(Copy(null, target, out reason) == null && reason != null, "missing donor returns failure for fallback");
            var invalid = new GameObject("empty"); var bad = MeshAt(invalid,"zero"); bad.GetComponent<MeshFilter>().sharedMesh.bounds = new Bounds();
            Check(Copy(invalid, target, out reason) == null && reason.Contains("bounds="), "zero-volume donor returns diagnostics for fallback");
            bad.GetComponent<MeshFilter>().sharedMesh.bounds = new Bounds(new Vector3(float.NaN,0,0),new Vector3(2,2,2));
            Check(Copy(invalid, target, out reason) == null, "non-finite mesh rejected");
            skin.throwOnBake = true; int destroyed = UnityEngine.Object.DestroyedMeshes;
            Check(Copy(skinSource, target, out reason) == null && reason.Contains("fixture unavailable bake"), "baking failure returns fallback instead of aborting prefab construction");
            Check(UnityEngine.Object.DestroyedMeshes == destroyed + 1, "failed snapshot cleaned up");
            Check(target.transform.children.Count == before, "failed copies left partial geometry");
            Console.WriteLine("PASS: " + checks + " assertions on production donor selection/copying. Unity boundaries are simulated; native rendering remains untested.");
        }
    }
}
