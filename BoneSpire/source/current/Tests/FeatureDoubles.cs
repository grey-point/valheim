using System.Text;
using System.Text.Json;
using UnityEngine;

namespace UnityEngine
{
    public class Object { public static implicit operator bool(Object o) => o != null; }
    public class GameObject:Object
    {
        public string name;
        public readonly Transform transform = new();
        public bool active = true;
        private readonly Dictionary<Type,Component> components = new();
        public GameObject(string name="") {this.name=name;}
        public T Add<T>() where T:Component,new() {var c=new T {gameObject=this};components[typeof(T)]=c;return c;}
        public T GetComponent<T>() where T:class => components.Values.OfType<T>().FirstOrDefault();
        public void SetActive(bool value) => active=value;
    }
    public class Component:Object
    {
        public GameObject gameObject;
        public Transform transform => gameObject.transform;
        public bool isActiveAndEnabled => gameObject.active;
        public T GetComponent<T>() where T:class => gameObject.GetComponent<T>();
        public bool TryGetComponent<T>(out T component) where T:class {component=GetComponent<T>();return component!=null;}
    }
    public class MonoBehaviour:Component {protected static void Destroy(GameObject o)=>o.SetActive(false);}
    public class Transform
    {
        public string name; public Vector3 position; public Quaternion rotation;
        public Vector3 InverseTransformPoint(Vector3 world)=>world-position;
    }
    public struct Quaternion {public static Quaternion identity=>default; public static Quaternion Euler(float x,float y,float z)=>default;}
    public struct Vector3
    {
        public float x,y,z;
        public Vector3(float x,float y,float z){this.x=x;this.y=y;this.z=z;}
        public static Vector3 up=>new(0,1,0);
        public Vector3 normalized {get {float n=MathF.Sqrt(Dot(this,this));return n>0?this*(1/n):default;}}
        public static Vector3 operator +(Vector3 a,Vector3 b)=>new(a.x+b.x,a.y+b.y,a.z+b.z);
        public static Vector3 operator -(Vector3 a,Vector3 b)=>new(a.x-b.x,a.y-b.y,a.z-b.z);
        public static Vector3 operator *(Vector3 a,float b)=>new(a.x*b,a.y*b,a.z*b);
        public static float Dot(Vector3 a,Vector3 b)=>a.x*b.x+a.y*b.y+a.z*b.z;
    }
    public static class Mathf {public static float Min(float a,float b)=>MathF.Min(a,b);public static float Max(float a,float b)=>MathF.Max(a,b);}
    public static class Time {public static float unscaledTime;}
    public static class Random {public static Vector3 insideUnitSphere=>default;public static int Range(int a,int b)=>a;}
    public static class SystemInfo{public static Rendering.GraphicsDeviceType graphicsDeviceType;}
}
namespace UnityEngine.Rendering {public enum GraphicsDeviceType {Mock,Null}}
public class Humanoid:Component {}
public class Player:Humanoid
{
    public static Player m_localPlayer;
    public Inventory inventory=new("",null,8,4);public Inventory GetInventory()=>inventory;
    public void UnequipItem(ItemDrop.ItemData item)=>item.m_equipped=false;
    public void Message(MessageHud.MessageType t,string s) {}
    public static Player GetClosestPlayer(Vector3 p,float r)=>null;
    public void AddNoise(float n) {}
}
public partial class Container:Component {public bool busy;public bool IsInUse()=>busy;}
public class MessageHud {public enum MessageType {Center}}
public static class PrivateArea {public static bool allow=true;public static bool CheckAccess(Vector3 p,float r=0,bool flash=true)=>allow;}
public class Localization {public static Localization instance=new();public string Localize(string s)=>s;}
public readonly record struct Vector2i(int x,int y);
public static class Utils {public static string GetPrefabName(GameObject obj)=>obj.name;}
public static class Hash { public static int GetStableHashCode(this string s)=>StringComparer.Ordinal.GetHashCode(s); }
public class ZPackage
{
    internal string json="";
    public ZPackage() {}
    public ZPackage(byte[] data)=>json=Encoding.UTF8.GetString(data);
    public byte[] GetArray()=>Encoding.UTF8.GetBytes(json);
    public ZPackage(string encoded)=>json=Encoding.UTF8.GetString(Convert.FromBase64String(encoded));
    public string GetBase64()=>Convert.ToBase64String(Encoding.UTF8.GetBytes(json));
}
public class ItemDrop:Component
{
    public ItemData m_itemData;
    public class Shared {public string m_name="";public int m_maxStackSize=50;}
    public class ItemData
    {
        public int m_stack=1,m_quality=1,m_variant;public float m_durability;public bool m_equipped;
        public Vector2i m_gridPos;
        public GameObject m_dropPrefab;public Shared m_shared=new();public Dictionary<string,string> m_customData=new();
        public ItemData Clone(){var copy=(ItemData)MemberwiseClone();copy.m_customData=new(m_customData);return copy;}
    }
    public static List<ItemData> drops=new();
    public static ItemDrop DropItem(ItemData item,int n,Vector3 p,Quaternion r){drops.Add(item.Clone());return new ItemDrop();}
}
public class Inventory
{
    private int m_width,m_height;
    private readonly List<ItemDrop.ItemData> items=new();
    public Action m_onChanged;
    public Inventory(string name,object background,int width,int height){m_width=width;m_height=height;}
    public int GetWidth()=>m_width;
    public int GetHeight()=>m_height;
    public ItemDrop.ItemData GetItemAt(int x,int y)=>GetAllItems().Find(i=>i.m_gridPos.x==x && i.m_gridPos.y==y);
    public List<ItemDrop.ItemData> GetAllItems()=>items;
    public bool ContainsItem(ItemDrop.ItemData it)=>items.Contains(it);
    public bool RemoveOneItem(ItemDrop.ItemData item){if(!items.Contains(item))throw new Exception("Missing");if(--item.m_stack==0)items.Remove(item);return true;}
    public void RemoveAll()=>items.Clear();
    public void MoveItemToThis(Inventory i,ItemDrop.ItemData v) {}
    public bool MoveItemToThis(Inventory i,ItemDrop.ItemData v,int n,int x,int y)=>true;
    private record Row(string name,int stack,int quality,int variant,float durability,int x,int y,Dictionary<string,string> tags);
    public void Save(ZPackage pkg)=>pkg.json=JsonSerializer.Serialize(items.Select(i=>new Row(i.m_dropPrefab.name,i.m_stack,i.m_quality,
        i.m_variant,i.m_durability,i.m_gridPos.x,i.m_gridPos.y,i.m_customData)));
    public void Load(ZPackage pkg)
    {
        items.Clear();
#if RECOVERY
        GreyPoint.BoneSpire.StorageRules.BeginLoad(this);
        try {
#endif
        foreach(var row in JsonSerializer.Deserialize<Row[]>(pkg.json))
        {
            var prefab=ObjectDB.instance.GetItemPrefab(row.name);
            if(prefab==null || row.x<0 || row.y<0 || row.x>=m_width || row.y>=m_height)continue;
            var item=prefab.GetComponent<ItemDrop>().m_itemData.Clone();
            item.m_dropPrefab=prefab;item.m_stack=row.stack;item.m_quality=row.quality;item.m_variant=row.variant;
            item.m_durability=row.durability;item.m_gridPos=new(row.x,row.y);item.m_customData=row.tags;
#if RECOVERY
            if (!GreyPoint.BoneSpire.StorageRules.Allows(this,item,item.m_stack))continue;
#endif
            items.Add(item);
        }
#if RECOVERY
        } finally {GreyPoint.BoneSpire.StorageRules.EndLoad(this);}
#endif
    }
}
public class ObjectDB
{
    public static ObjectDB instance=new();public Dictionary<string,GameObject> all=new();
    public GameObject GetItemPrefab(string name)=>all.GetValueOrDefault(name);
    public GameObject Create(string name)
    {
        var go=new GameObject(name);all[name]=go;
        go.Add<ItemDrop>().m_itemData=new ItemDrop.ItemData {m_dropPrefab=go,m_shared=new() {m_name=name}};
        return go;
    }
}
public class ZDO
{
    public long owner=1,m_uid=10;public uint DataRevision;
    public Dictionary<int,string> strings=new();public Dictionary<int,int> ints=new();public Dictionary<int,float> floats=new();
    public string GetString(int key,string fallback="")=>strings.GetValueOrDefault(key,fallback);
    public int GetInt(int key)=>ints.GetValueOrDefault(key,0);
    public float GetFloat(int key,float fallback)=>floats.GetValueOrDefault(key,fallback);
    public void Set(int key,byte[] data)=>Set(key,Convert.ToBase64String(data));
    public byte[] GetByteArray(int key)=>strings.ContainsKey(key)?Convert.FromBase64String(strings[key]):null;
    public void Set(int key,string value){strings[key]=value;DataRevision++;}
    public void Set(int key,int value){ints[key]=value;DataRevision++;}
    public void Set(int key,float value){floats[key]=value;DataRevision++;}
    public void SetOwner(long id)=>owner=id;
}
public class ZNetView:Component
{
    public const long Everybody=0;
    public long peer=1;public ZDO state=new();public bool valid=true;public Action<long,int,int> handler,remote;
    public bool IsOwner()=>state.owner==peer;public ZDO GetZDO()=>state;public bool IsValid()=>valid;
    public void Register<A,B>(string name,Action<long,A,B> fn)=>handler=(s,a,b)=>fn(s,(A)(object)a,(B)(object)b);
    public void InvokeRPC(string name,params object[] args)=>remote?.Invoke(peer,(int)args[0],(int)args[1]);
    public void InvokeRPC(long peer,string name,params object[] args) {}
}
public class ZDOMan {public static ZDOMan instance=new();public void ForceSendZDO(long peer,long id) {}}
public class EnvSetup {public string name;public float intensity;public bool rain;}
public class EnvMan
{
    public static bool night=true;public static bool IsNight()=>night;
    public Dictionary<string,EnvSetup> presets=new();
    private EnvSetup GetEnv(string name)=>presets.GetValueOrDefault(name);
    private EnvSetup InterpolateEnvironment(EnvSetup a,EnvSetup b,float t)=>new(){name=b.name,intensity=a.intensity+(b.intensity-a.intensity)*t,rain=t<.5f?a.rain:b.rain};
}
namespace GreyPoint.BoneSpire
{
    public class SpireBehaviour:MonoBehaviour {public bool IsGreater;public int Capacity=>SpireRules.Capacity(IsGreater,50);}
    internal static class SpireConfig {internal static bool NightEnabled=true;internal static float NightRadius=40;internal static string NightPreset="Darklands_dark";}
    internal static class SpireAccess {internal static bool reach=true;internal static bool CanAimAt(SpireBehaviour s,Humanoid h)=>reach;}
    internal static class MountVisual
    {
        internal static GameObject Lantern(GameObject p,Transform t)=>new(p.name);
    }
    public static class BoneSpirePlugin {public static Logger Log=new();public class Logger {public HashSet<string> warnings=new();public void LogWarning(string s)=>warnings.Add(s);}}
}
