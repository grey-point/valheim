using UnityEngine;

namespace UnityEngine
{
    // In Unity a destroyed native object compares equal to null while its managed
    // wrapper survives. Throw on SetActive after destruction to reproduce the fault.
    public class Object
    {
        internal bool destroyed;
        public static bool operator ==(Object a, Object b) =>
            ReferenceEquals(a,b) || ((ReferenceEquals(a,null) || a.destroyed) && (ReferenceEquals(b,null) || b.destroyed));
        public static bool operator !=(Object a, Object b) => !(a==b);
        public override bool Equals(object other) => ReferenceEquals(this,other);
        public override int GetHashCode() => base.GetHashCode();
        public static void Destroy(Object obj)
        {
            if (obj==null) return;
            obj.destroyed=true;
            if (obj is GameObject go)
            {
                foreach (var c in go.Components) c.destroyed=true;
                foreach (var child in go.transform.Children.ToArray()) Destroy(child.gameObject);
            }
        }
        public static GameObject Instantiate(GameObject original,Transform parent)
        { var copy=new GameObject(original.name);copy.transform.SetParent(parent,false);return copy; }
    }
    public class GameObject : Object
    {
        public string name;
        public readonly Transform transform;
        public readonly List<Component> Components=new();
        public bool activeSelf=true;
        public int Toggles;
        public bool activeInHierarchy=>activeSelf && (transform.Parent==null || transform.Parent.gameObject.activeInHierarchy);
        public GameObject(string name="") {this.name=name;transform=new Transform(this);}
        public void SetActive(bool value)
        {
            if (destroyed) throw new InvalidOperationException("SetActive on a destroyed Unity object");
            Toggles++;activeSelf=value;
        }
        public T AddComponent<T>() where T:Component,new()
        {var instance=new T();instance.gameObject=this;Components.Add(instance);return instance;}
        public T GetComponent<T>() where T:Component => Components.OfType<T>().FirstOrDefault(c=>c!=null);
        public T[] GetComponentsInChildren<T>(bool includeInactive=false) where T:Component =>
            Components.OfType<T>().Where(c=>c!=null).Concat(transform.Children.Where(c=>c.gameObject!=null)
            .SelectMany(c=>c.gameObject.GetComponentsInChildren<T>(includeInactive))).ToArray();
        public T GetComponentInChildren<T>(bool includeInactive=false) where T:Component => GetComponentsInChildren<T>(includeInactive).FirstOrDefault();
    }
    public class Transform
    {
        public GameObject gameObject;
        public Transform Parent;
        public readonly List<Transform> Children=new();
        public Vector3 position,forward=new(0,0,1);
        public Transform(GameObject go){gameObject=go;}
        public void SetParent(Transform parent,bool preserve){Parent=parent;parent.Children.Add(this);}
    }
    public class Component : Object
    {
        public GameObject gameObject; public Transform transform=>gameObject.transform;
        public T GetComponent<T>() where T:Component=>gameObject.GetComponent<T>();
        public T[] GetComponentsInChildren<T>(bool includeInactive=false) where T:Component=>gameObject.GetComponentsInChildren<T>(includeInactive);
        public bool TryGetComponent<T>(out T found) where T:Component {found=GetComponent<T>();return found!=null;}
    }
    public class MonoBehaviour : Component {}
    public struct Vector3
    {
        public float x,y,z;
        public Vector3(float x,float y,float z){this.x=x;this.y=y;this.z=z;}
        public static Vector3 operator -(Vector3 a,Vector3 b)=>new(a.x-b.x,a.y-b.y,a.z-b.z);
        public float sqrMagnitude=>x*x+y*y+z*z;
        public static float Distance(Vector3 a,Vector3 b)=>MathF.Sqrt((a-b).sqrMagnitude);
        internal System.Numerics.Vector3 V=>new(x,y,z);
    }
    public static class Mathf
    {
        public static float Min(float a,float b)=>MathF.Min(a,b);public static float Max(float a,float b)=>MathF.Max(a,b);
        public static float Abs(float a)=>MathF.Abs(a);public static int CeilToInt(float a)=>(int)MathF.Ceiling(a);
        public static int Clamp(int a,int lo,int hi)=>Math.Clamp(a,lo,hi);public static float Sqrt(float a)=>MathF.Sqrt(a);
    }
    public struct Ray
    {
        internal Vector3 origin,dir;
        public Ray(Vector3 origin,Vector3 direction)
        {this.origin=origin;var d=System.Numerics.Vector3.Normalize(direction.V);dir=new(d.X,d.Y,d.Z);}
    }
    public struct RaycastHit {public float distance;public Vector3 point;}
    public class Rigidbody:Component {}
    public class Collider:Component
    {
        public bool enabled=true,isTrigger; public Rigidbody attachedRigidbody;
        public Vector3 min,max;
        public Vector3 ClosestPoint(Vector3 p)=>new(Math.Clamp(p.x,min.x,max.x),Math.Clamp(p.y,min.y,max.y),Math.Clamp(p.z,min.z,max.z));
        public bool Raycast(Ray ray,out RaycastHit hit,float limit)
        {
            hit=default;float near=0,far=limit;
            foreach (var pair in new[]{(ray.origin.x,ray.dir.x,min.x,max.x),(ray.origin.y,ray.dir.y,min.y,max.y),(ray.origin.z,ray.dir.z,min.z,max.z)})
            {
                var (o,d,lo,hi)=pair;
                if(MathF.Abs(d)<1e-7f){if(o<lo || o>hi)return false;continue;}
                float a=(lo-o)/d,b=(hi-o)/d;
                near=MathF.Max(near,MathF.Min(a,b));far=MathF.Min(far,MathF.Max(a,b));
                if(near>far)return false;
            }
            var point=ray.origin.V+near*ray.dir.V;
            hit=new RaycastHit{distance=near,point=new(point.X,point.Y,point.Z)};return true;
        }
    }
    public struct Color{public Color(float r,float g,float b,float a){}}
    public class Material:Object
    {public Material(Material donor){} public bool HasProperty(string n)=>false;public void SetColor(string n,Color c){}}
    public class Renderer:Component {public Material[] sharedMaterials=Array.Empty<Material>();}
    public static class Time {public static float unscaledTime;}
}
public class ZDO {}
public class ZDOMan {public static ZDOMan instance;}
public class Container:Component {}
public class CircleProjector:Component
{
    public GameObject m_prefab;public float m_speed,m_turns,m_start,m_radius;public int m_mask,m_nrOfSegments;public bool m_sliceLines;
}
public class CraftingStation:Component {public GameObject m_areaMarker;}
public class Piece:Component {}
public class Humanoid:Component {}
public class Player:Humanoid
{
    public static Player m_localPlayer;public float m_maxInteractDistance=5;public Vector3 eye;
    public GameObject m_placementGhost;public Piece selected;public bool building;
    public Vector3 GetEyePoint()=>eye;public bool InPlaceMode()=>building;public Piece GetSelectedPiece()=>selected;
}
public class GameCamera:Component {public static GameCamera instance;}
public class InventoryGui
{
    public static InventoryGui instance;
    public float m_autoCloseDistance=4;private Container m_currentContainer;
    public void SetContainer(Container value)=>m_currentContainer=value;
}
namespace Jotunn.Managers
{
    public class PrefabManager
    {public static PrefabManager Instance=new();public GameObject bench;public GameObject GetPrefab(string key)=>bench;}
}
namespace GreyPoint.BoneSpire
{
    public class SpireBehaviour:Component
    {public Collider[] BodyColliders;public bool IsGreater;public string Status()=>"\nSpire contents";}
    public static class SpawnProtection
    {
        public sealed class Zone{public Vector3 Position;public float Radius;public ZDO Id=new();}
        public static List<Zone> Zones=new();public static List<Zone> CurrentZones()=>Zones;
        public static float BonusAt(Vector3 point)=>2.5f;
    }
    public class Logger {public void LogWarning(string message){}}
    public static class BoneSpirePlugin {public static Logger Log=new();}
}
namespace HaldorWagonMod {public class LoxWagonController:Component {}}
