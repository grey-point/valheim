// Executes the shipping state/RPC controller against explicit network boundaries.
// This is not a Unity or multiplayer integration test.
using System;
using System.Collections.Generic;
using System.Linq;
using System.Reflection;
using UnityEngine;
namespace UnityEngine {
 public class Component {public GameObject gameObject;public Transform transform=>gameObject.transform;public T GetComponent<T>() where T:Component=>gameObject.GetComponent<T>();}
 public class MonoBehaviour:Component {}
 public class GameObject {
  public string name;public Transform transform;public bool activeSelf=true;public List<Component> components=new List<Component>();
  public GameObject(string name="object"){this.name=name;transform=new Transform{gameObject=this};components.Add(transform);}
  public T AddComponent<T>() where T:Component,new(){var c=new T{gameObject=this};components.Add(c);return c;}
  public T GetComponent<T>() where T:Component=>components.OfType<T>().FirstOrDefault();
  public void SetActive(bool value){activeSelf=value;}
 }
 public class Transform:Component {public Vector3 position,localPosition;}
 public struct Vector3 {
  public float x,y,z;public Vector3(float x,float y,float z){this.x=x;this.y=y;this.z=z;}
  public static Vector3 zero=>new Vector3();public static Vector3 operator +(Vector3 a,Vector3 b)=>new Vector3(a.x+b.x,a.y+b.y,a.z+b.z);
  public static Vector3 operator -(Vector3 a,Vector3 b)=>new Vector3(a.x-b.x,a.y-b.y,a.z-b.z);
  public static float Distance(Vector3 a,Vector3 b)=>(float)Math.Sqrt((a.x-b.x)*(a.x-b.x)+(a.y-b.y)*(a.y-b.y)+(a.z-b.z)*(a.z-b.z));
 }
 public struct Bounds {public Vector3 max;}
 public static class Time {public static float time;}
}
public struct ZDOID {public long value;public ZDOID(long n){value=n;}}
public class ZDO {
 public long owner=7;public Dictionary<int,object> values=new Dictionary<int,object>();
 public long GetOwner()=>owner;
 public bool GetBool(int key,bool fallback)=>values.TryGetValue(key,out var v)?(bool)v:fallback;
 public string GetString(int key,string fallback)=>values.TryGetValue(key,out var v)?(string)v:fallback;
 public void Set(int key,bool value){values[key]=value;}public void Set(int key,string value){values[key]=value;}
}
public class ZNetView:Component {
 public bool valid=true,owner=true;public ZDO zdo=new ZDO();public Action<long,ZDOID,int> rpc;public long sender=7;public int sends;
 public bool IsValid()=>valid;public bool IsOwner()=>owner;public ZDO GetZDO()=>zdo;
 public void Register<T,U>(string name,Action<long,T,U> handler){rpc=(Action<long,ZDOID,int>)(object)handler;}
 public void InvokeRPC(string name,params object[] values){sends++;rpc?.Invoke(sender,(ZDOID)values[0],(int)values[1]);}
}
public class ZNetScene {
 public static ZNetScene instance=new ZNetScene();public List<GameObject> m_prefabs=new List<GameObject>();public Dictionary<long,GameObject> players=new Dictionary<long,GameObject>();
 public GameObject FindInstance(ZDOID id)=>players.TryGetValue(id.value,out var p)?p:null;
}
public class Player:Component {public bool dead;public bool IsDead()=>dead;public ZDOID GetZDOID()=>new ZDOID(12);public Vector3 GetCenterPoint()=>transform.position;}
public class Piece:Component {public string m_name;}
public static class Stable {public static int GetStableHashCode(this string s){unchecked{int n=23;foreach(char c in s)n=n*31+c;return n;}}}
namespace HaldorWagonMod {
 public class ExpeditionGeometry {}
 public class ExpeditionUse:Component {public enum Action{Banner}public static ExpeditionUse Make(GameObject wagon,string name,Vector3 position,Vector3 size,Action action){var go=new GameObject(name);go.transform.position=position;return go.AddComponent<ExpeditionUse>();}}
 internal static class NomadBanner {
  internal static List<(string source,Vector3 top,Vector3 size)> Calls=new List<(string,Vector3,Vector3)>();
  internal static GameObject Build(Transform parent,GameObject source,Vector3 top,Vector3 size,out string reason){Calls.Add((source.name,top,size));reason=null;return new GameObject(source.name);}
 }
 public static class HaldorWagonPlugin {public static Logger Log=new Logger();}public class Logger{public void LogWarning(string s){}}
 class ControlHarness {
  static int checks;
  static void Check(bool condition,string message){if(!condition)throw new Exception(message);checks++;}
  static void Call(object obj,string method)=>obj.GetType().GetMethod(method,BindingFlags.NonPublic|BindingFlags.Instance).Invoke(obj,null);
  static NomadCustomization Wagon(ZDO saved,bool owner=true){var go=new GameObject("wagon");var net=go.AddComponent<ZNetView>();net.zdo=saved;net.owner=owner;
   var c=go.AddComponent<NomadCustomization>();c.Cover=new GameObject("cover");c.Extension=new GameObject("extension");c.BannerIds=new[]{"piece_banner01","piece_banner02","piece_banner11"};c.BannerNames=new[]{"Black","Blue","White"};c.Banners=c.BannerIds.Select(x=>new GameObject(x)).ToArray();c.BannerControl=new GameObject("selector").transform;c.CoverControl=new GameObject("roll").transform;Call(c,"Awake");return c;}
  static void Main(){
   var person=new GameObject("player");var p=person.AddComponent<Player>();person.AddComponent<ZNetView>();ZNetScene.instance.players[12]=person;
   var zdo=new ZDO();var c=Wagon(zdo);var net=c.GetComponent<ZNetView>();
   Check(c.CoverOn&&c.Cover.activeSelf,"cover default");Check(c.BannerId==""&&!c.Extension.activeSelf&&c.Banners.All(x=>!x.activeSelf),"new wagon must have no banner or extension");
   c.Change(p,true);Check(c.BannerId=="piece_banner01"&&c.Extension.activeSelf&&c.Banners[0].activeSelf,"first style/extension");
   c.Change(p,true);Check(c.BannerId=="piece_banner01","debounce");
   Time.time=1;c.Change(p,true);Check(c.BannerId=="piece_banner02"&&c.Banners.Count(x=>x.activeSelf)==1,"cycle one visible banner");
   Time.time=2;c.Change(p,true);Check(c.BannerId=="piece_banner11","last available banner");
   Time.time=3;c.Change(p,true);Check(c.BannerId==""&&!c.Extension.activeSelf,"cycle back to none retracts extension");
   Time.time=4;c.Change(p,false);Check(!c.CoverOn&&!c.Cover.activeSelf,"cover off");
   var saved=Wagon(zdo);Check(!saved.CoverOn&&!saved.Cover.activeSelf&&!saved.Extension.activeSelf,"saved/reloaded cover and banner state");
   Time.time=5;c.Change(p,true);var remote=Wagon(zdo,false);Check(remote.Banners[0].activeSelf&&remote.Extension.activeSelf,"remote state reconstruction");
   Time.time=6;remote.Change(p,true);Check(c.BannerId=="piece_banner01","non-owner cannot write");
   net.sender=999;Time.time=7;c.Change(p,false);Check(!c.CoverOn,"forged player ownership rejected");net.sender=7;
   p.transform.position=new Vector3(20,0,0);Time.time=8;c.Change(p,false);Check(!c.CoverOn,"remote interaction rejected");p.transform.position=Vector3.zero;
   p.dead=true;Time.time=9;c.Change(p,false);Check(!c.CoverOn,"dead player rejected");p.dead=false;
   Time.time=10;net.rpc(7,p.GetZDOID(),2);Check(!c.CoverOn,"unknown control rejected");
   c.Change(p,false);Check(c.CoverOn,"legitimate owner restores cover");Call(remote,"Update");Check(remote.Cover.activeSelf,"remote applies updated cover");
   Time.time=11;c.Change(p,true);Call(remote,"Update");Check(remote.Banners[1].activeSelf&&!remote.Banners[0].activeSelf,"remote style updates");
   net.valid=false;int sends=net.sends;c.Change(p,true);Check(net.sends==sends,"invalid view sends no RPC");
   foreach(var name in new[]{"piece_banner01","piece_banner02","piece_banner11","piece_banner_pole"}){var prefab=new GameObject(name);prefab.AddComponent<Piece>().m_name=name;ZNetScene.instance.m_prefabs.Add(prefab);}
   var anchor=new Vector3(-1.06f,4.82f,3.30f);var top=new Vector3(anchor.x,anchor.y-.045f,anchor.z+.5055f);var size=new Vector3(.649f,.968f,.165f);c.BuildBanners(c.gameObject,new ExpeditionGeometry(),c.Extension.transform,anchor,top,size);
   Check(NomadBanner.Calls.Select(x=>x.source).SequenceEqual(new[]{"piece_banner01","piece_banner02","piece_banner11"}),"banner registry must exclude unrelated support and preserve order");
   Check(c.BannerIds.SequenceEqual(NomadBanner.Calls.Select(x=>x.source)),"selector must use successfully built native variants");
   Check(!c.Extension.activeSelf&&c.Banners.All(x=>!x.activeSelf),"banner initialization defaults to no extension");
   Console.WriteLine("PASS: "+checks+" production control assertions: none/default, full banner cycle, saved/reloaded and remote state, cover toggle, ownership, reach, dead-player, debounce and invalid-view guards.");
  }
 }
}
