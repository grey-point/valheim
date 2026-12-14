using System;
using System.Collections.Generic;
using System.Linq;
using System.Reflection;
using UnityEngine;
using UnityEngine.Rendering;

namespace UnityEngine {
 public class GameObject {
  public string name;public bool activeSelf=true;public GameObject parent;public Transform transform;
  public bool activeInHierarchy=>activeSelf&&(parent==null||parent.activeInHierarchy);
  public List<GameObject> children=new List<GameObject>();public List<Component> components=new List<Component>();
  public GameObject(string n){name=n;transform=Add<Transform>();}
  public GameObject Child(string n){var g=new GameObject(n){parent=this};children.Add(g);return g;}
  public T Add<T>() where T:Component,new(){var c=new T{gameObject=this};components.Add(c);return c;}
  public T GetComponent<T>() where T:Component=>components.OfType<T>().FirstOrDefault();
  public T[] GetComponentsInChildren<T>(bool inactive) where T:Component=>Walk<T>(inactive,true).ToArray();
  private IEnumerable<T> Walk<T>(bool inactive,bool self) where T:Component {
   if(inactive||activeInHierarchy||self)foreach(var c in components.OfType<T>())yield return c;
   foreach(var child in children)foreach(var c in child.Walk<T>(inactive,false))yield return c;
  }
  public void SetActive(bool b){activeSelf=b;}
 }
 public class Component {
  public GameObject gameObject;public string name=>gameObject.name;public Transform transform=>gameObject.transform;
  public T GetComponent<T>() where T:Component=>gameObject.GetComponent<T>();
  public T GetComponentInParent<T>(bool inactive=false) where T:Component {for(var g=gameObject;g!=null;g=g.parent){if(g!=gameObject&&!inactive&&!g.activeInHierarchy)continue;var c=g.GetComponent<T>();if(c!=null)return c;}return null;}
  public T GetComponentInChildren<T>(bool inactive) where T:Component=>gameObject.GetComponentsInChildren<T>(inactive).FirstOrDefault();
 }
 public class Transform:Component {public Vector3 localPosition;public Quaternion localRotation;}
 public class Renderer:Component {public bool enabled=true;}
 public struct Vector3 {
  public float x,y,z;public Vector3(float x,float y,float z){this.x=x;this.y=y;this.z=z;}
  public static Vector3 one=>new Vector3(1,1,1);
  public static Vector3 operator +(Vector3 a,Vector3 b)=>new Vector3(a.x+b.x,a.y+b.y,a.z+b.z);
  public static Vector3 operator *(Vector3 a,float b)=>new Vector3(a.x*b,a.y*b,a.z*b);
 }
 public struct Quaternion {public Vector3 angles;public static Quaternion Euler(Vector3 a)=>new Quaternion{angles=a};}
 public class MonoBehaviour:Component {}
 public static class Time {public static float time;}
}
namespace UnityEngine.Rendering {public enum VertexAttributeFormat {Float32,Float16,UNorm8,SNorm8,UNorm16,SNorm16,UInt32}}
class Inventory {public List<object> items=new List<object>();public List<object> GetAllItems()=>items;}
class Container:Component {
 public Inventory inventory;public Inventory GetInventory()=>inventory;public object m_openEffects,m_closeEffects;public GameObject m_open,m_closed;
 public bool Interact(Humanoid user,bool hold,bool alt)=>true;public string GetHoverText()=>"Open chest";
}
class Humanoid:Component {}
class Vagon:Component {public Container m_container;public List<LoadData> m_loadVis=new List<LoadData>();public class LoadData{public GameObject m_gameobject;}}
class ZNetView:Component {public bool valid=true;public bool IsValid()=>valid;}
class Piece:Component {public string m_name;public object m_craftingStation;public Requirement[] m_resources;public class Requirement{public ItemDrop m_resItem;public int m_amount;public bool m_recover;}}
class PieceTable {public List<GameObject> m_pieces=new List<GameObject>();}
class ItemDrop:Component {public Data m_itemData=new Data();public class Data {public Shared m_shared=new Shared();}public class Shared {public PieceTable m_buildPieces;}}
class ObjectDB {public Dictionary<string,GameObject> items=new Dictionary<string,GameObject>();public object m_buildPieces=new object();public GameObject GetItemPrefab(string s)=>items.TryGetValue(s,out var g)?g:null;}
class AccessTools {public static FieldInfo Field(Type t,string n)=>t.GetField(n);}
class Logger {public void LogDebug(string s){}public void LogWarning(string s){throw new Exception(s);}public void LogError(string s){throw new Exception(s);}}
namespace HarmonyLib {class HarmonyPatch:Attribute {public HarmonyPatch(Type t,string name){}}}
namespace HaldorWagonMod {
 class ExpeditionCamp:Component {}
 class NomadChestData {public float[] center,size,angles;}
 static class ExpeditionGeometry {public static GameObject Donor;public static GameObject Find(string name)=>Donor;}
 static class ExpeditionStructure {public static Vector3 V(float[] a)=>new Vector3(a[0],a[1],a[2]);}
 class ExpeditionUse:Component {
  public enum Action{Storage}public Action Kind;public Vector3 Size;
  public static ExpeditionUse Make(GameObject wagon,string name,Vector3 center,Vector3 size,Action action){var c=wagon.Child(name).Add<ExpeditionUse>();c.transform.localPosition=center;c.Kind=action;c.Size=size;return c;}
 }
 static class HaldorWagonPlugin {
  internal static Logger Log=new Logger();
  static HashSet<PieceTable> RegisteredTables=new HashSet<PieceTable>();static HashSet<GameObject> RegisteredPrefabs=new HashSet<GameObject>();
  /* REGISTER */
  internal static void Register(ObjectDB db,GameObject p,bool nomad){RegisterBuildPiece(db,p,nomad);}
 }
 static class Wood {
  /* DECODE */
 }
 class Check {
  static int assertions;
  static void Assert(bool ok,string why){assertions++;if(!ok)throw new Exception(why);}
  static void Call(object o,string method){o.GetType().GetMethod(method,BindingFlags.Instance|BindingFlags.NonPublic).Invoke(o,null);}
  static void Tick(NomadCargoVisuals c){Time.time+=1;Call(c,"Update");}
  static NomadCargoVisuals Wagon(out GameObject root,out Vagon cart){root=new GameObject("Nomad");cart=root.Add<Vagon>();root.Add<ZNetView>();var c=root.Add<NomadCargoVisuals>();c.Stages=Enumerable.Range(0,12).Select(i=>new GameObject("Stage"+i)).ToArray();return c;}
  static void Main(){
   GameObject root;Vagon cart;var c=Wagon(out root,out cart);
   var hold=root.Child("Actual inventory").Add<Container>();hold.inventory=new Inventory();cart.m_container=hold;
   var interaction=root.Child("Structure").Child("Rear crate hotspot").Add<Component>();
   Assert(NomadStorage.Resolve(interaction)==hold,"rear crate must resolve sibling hold");
   Assert(c.GetComponent<Container>()==null,"fixture must reproduce child storage");
   // Reproduce construction before activation, including functional children
   // nested under a load-visual root. Never remove that original inventory.
   root.SetActive(false);var load=root.Child("default");var originalHold=load.Child("Container").Add<Container>();originalHold.inventory=new Inventory();
   var mesh=load.Child("mesh").Add<Renderer>();var inactiveMesh=load.Child("inactive mesh");inactiveMesh.SetActive(false);var hidden=inactiveMesh.Add<Renderer>();
   cart.m_loadVis.Add(new Vagon.LoadData{m_gameobject=load});cart.m_loadVis.Add(new Vagon.LoadData{m_gameobject=inactiveMesh});
   NomadStorage.Prepare(cart,originalHold);
   Assert(cart.m_loadVis.Count==0&&!mesh.enabled&&!hidden.enabled,"load visuals were not hidden");
   Assert(root.GetComponentsInChildren<Container>(true).Contains(originalHold)&&originalHold.inventory!=null,"original functional load child lost");
   Assert(!root.activeSelf&&load.activeSelf&&!inactiveMesh.activeSelf,"prefab or load activation was changed");
   Assert(NomadStorage.Resolve(root.transform)==originalHold,"inactive root inventory lookup");
   Assert(interaction.GetComponentInParent<Vagon>()==null,"fixture must skip inactive ancestors without opt-in");
   Assert(NomadStorage.Resolve(interaction)==originalHold,"inactive descendant inventory lookup");
   var chestVisual=root.Child("native chest");var opened=chestVisual.Child("NomadChestOpen");opened.SetActive(false);var closed=chestVisual.Child("NomadChestClosed");
   ExpeditionGeometry.Donor=new GameObject("piece_chest_wood");var donor=ExpeditionGeometry.Donor.Add<Container>();donor.m_openEffects=new object();donor.m_closeEffects=new object();
   NomadChest.Connect(root,originalHold,chestVisual,new NomadChestData{center=new[]{-.73f,2.69f,2.67f},size=new[]{.82f,.62f,.65f},angles=new float[3]});
   Assert(originalHold.m_open==opened&&originalHold.m_closed==closed,"chest lid state not wired to original inventory");
   Assert(originalHold.m_openEffects==donor.m_openEffects&&originalHold.m_closeEffects==donor.m_closeEffects,"native chest effects lost");
   var chestUses=root.GetComponentsInChildren<ExpeditionUse>(true);Assert(chestUses.Length==1&&chestUses[0].Kind==ExpeditionUse.Action.Storage,"rear inventory interaction missing");
   Assert(root.GetComponentsInChildren<Container>(true).Length==2,"chest added a second inventory");
   Assert(NomadStorage.Resolve(chestUses[0])==originalHold,"new chest does not resolve original inventory");
   Assert(!root.activeSelf,"chest connection activated network prefab");
   root.SetActive(true);cart.m_container=hold;
   Call(c,"Awake");Call(c,"OnEnable");
   int[] thresholds={1,3,5,7,9,11,13,15,17,19,22,24};
   foreach(var occupied in Enumerable.Range(0,25).Concat(Enumerable.Range(0,25).Reverse())){
    hold.inventory.items=Enumerable.Range(0,occupied).Select(i=>(object)i).ToList();Tick(c);
    for(int i=0;i<12;i++)Assert(c.Stages[i].activeSelf==(occupied>=thresholds[i]),"visibility wrong at "+occupied+" stage "+i);
   }
   hold.gameObject.SetActive(false);cart.m_container=null;Assert(NomadStorage.Resolve(c)==hold,"inactive-child fallback must resolve");
   GameObject lateRoot;Vagon lateCart;var late=Wagon(out lateRoot,out lateCart);Call(late,"Awake");Call(late,"OnEnable");Tick(late);
   var lateHold=lateRoot.Child("Late storage").Add<Container>();lateCart.m_container=lateHold;Tick(late);
   lateHold.inventory=new Inventory();lateHold.inventory.items.Add(new object());Tick(late);
   Assert(late.Stages[0].activeSelf&&!late.Stages[1].activeSelf,"late inventory did not wake cargo");
   var ordinary=new GameObject("Ordinary chest");var ordinaryHold=ordinary.Add<Container>();Assert(NomadStorage.Resolve(ordinary.Child("Use").Add<Component>())==ordinaryHold,"ordinary parent lookup");
   GameObject notifiedRoot;Vagon notifiedCart;var notified=Wagon(out notifiedRoot,out notifiedCart);
   var notifiedHold=notifiedRoot.Add<Container>();notifiedHold.inventory=new Inventory();notifiedCart.m_container=notifiedHold;
   notifiedHold.inventory.items.Add(new object());notified.Refresh();
   Assert(notified.Stages[0].activeSelf,"native inventory notification must initialize without Update");
   var db=new ObjectDB();var hammer=new GameObject("Hammer");var table=new PieceTable();hammer.Add<ItemDrop>().m_itemData.m_shared.m_buildPieces=table;db.items["Hammer"]=hammer;
   foreach(var n in new[]{"FineWood","RoundLog","IronNails","BarrelRings","LoxPelt","LinenThread"}){var item=new GameObject(n);item.Add<ItemDrop>();db.items[n]=item;}
   var cargo=new GameObject("greypoint_LoxWagon");cargo.Add<Piece>().m_name="Cargo Wagon";
   var nomad=new GameObject("greypoint_ExpeditionWagon");nomad.Add<Piece>().m_name="Nomad Wagon";
   var other=new GameObject("Unrelated piece");table.m_pieces.Add(other);
   HaldorWagonPlugin.Register(db,cargo,false);HaldorWagonPlugin.Register(db,nomad,true);
   Assert(table.m_pieces.SequenceEqual(new[]{other,cargo,nomad}),"both variants must register automatically");
   HaldorWagonPlugin.Register(db,nomad,true);HaldorWagonPlugin.Register(db,nomad,true);
   Assert(table.m_pieces.SequenceEqual(new[]{other,cargo,nomad}),"repeat registration missing or duplicated");
   Assert(nomad.GetComponent<Piece>().m_resources.Length==6,"Nomad recipe missing");
   Assert(nomad.GetComponent<Piece>().m_resources.Select(x=>x.m_amount).SequenceEqual(new[]{120,80,160,8,24,24}),"Nomad construction costs differ from the release recipe");
   Assert(cargo.GetComponent<Piece>().m_resources.Select(x=>x.m_amount).SequenceEqual(new[]{80,30,80,4,16,8}),"Cargo construction costs changed");
   Assert(nomad.GetComponent<Piece>().m_resources.All(x=>x.m_recover)&&cargo.GetComponent<Piece>().m_resources.All(x=>x.m_recover),"construction materials must remain recoverable");
   db.m_buildPieces=new object();HaldorWagonPlugin.Register(db,nomad,true);
   Assert(table.m_pieces.SequenceEqual(new[]{other,cargo,nomad})&&db.m_buildPieces==null,"automatic registration left a stale menu/cache");
   foreach(var h in new ushort[]{0,1,0x3c00,0xc000,0x7bff,0x8001}){
    float expected=(float)BitConverter.UInt16BitsToHalf(h),actual=Wood.Decode(BitConverter.GetBytes(h),0,VertexAttributeFormat.Float16);
    Assert(actual==expected,"half float decoder "+h);
   }
   Assert(float.IsPositiveInfinity(Wood.Decode(BitConverter.GetBytes((ushort)0x7c00),0,VertexAttributeFormat.Float16)),"half infinity");
   Assert(float.IsNaN(Wood.Decode(BitConverter.GetBytes((ushort)0x7e00),0,VertexAttributeFormat.Float16)),"half NaN");
   Assert(Wood.Decode(BitConverter.GetBytes(-.25f),0,VertexAttributeFormat.Float32)==-.25f,"float decoder");
   Assert(Wood.Decode(new byte[]{255},0,VertexAttributeFormat.UNorm8)==1,"unorm8");
   Assert(Wood.Decode(new byte[]{128},0,VertexAttributeFormat.SNorm8)==-1,"snorm8");
   Assert(Wood.Decode(BitConverter.GetBytes(ushort.MaxValue),0,VertexAttributeFormat.UNorm16)==1,"unorm16");
   Assert(Wood.Decode(BitConverter.GetBytes(short.MinValue),0,VertexAttributeFormat.SNorm16)==-1,"snorm16");
   Assert(Wood.Width(VertexAttributeFormat.Float32)==4&&Wood.Width(VertexAttributeFormat.Float16)==2&&Wood.Width(VertexAttributeFormat.SNorm8)==1,"attribute byte widths");
   bool rejected=false;try{Wood.Width(VertexAttributeFormat.UInt32);}catch(NotSupportedException){rejected=true;}Assert(rejected,"unsupported attribute accepted");
   Console.WriteLine("PASS: "+assertions+" production-code assertions: inactive prefab, retained load-child inventory, native chest connection, nested/delayed storage, filling/emptying the 24-slot hold, automatic Hammer registration, native UV decoding. Unity boundaries are simulated.");
  }
 }
}
