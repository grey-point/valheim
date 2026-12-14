// Production idle-foothold code with deterministic transforms and contact inputs.
// These boundaries do not simulate Unity/PhysX.
using System;
using System.Collections.Generic;
using System.Linq;
using System.Reflection;
using UnityEngine;
namespace HarmonyLib {public class HarmonyPatch:Attribute {public HarmonyPatch(Type t,string n){}}}
namespace UnityEngine {
 public class Component {public GameObject gameObject;public Transform transform=>gameObject.transform;public T GetComponent<T>() where T:Component=>gameObject.GetComponent<T>();}
 public class MonoBehaviour:Component {}
 public class GameObject {public Transform transform=new Transform();readonly List<Component> components=new List<Component>();public T AddComponent<T>() where T:Component,new(){var c=new T{gameObject=this};components.Add(c);return c;}public T GetComponent<T>() where T:Component=>components.OfType<T>().FirstOrDefault();}
 public struct Vector3 {
  public float x,y,z;public Vector3(float a,float b,float c){x=a;y=b;z=c;}public static Vector3 zero=>new Vector3();public float sqrMagnitude=>x*x+y*y+z*z;
  public static Vector3 operator +(Vector3 a,Vector3 b)=>new Vector3(a.x+b.x,a.y+b.y,a.z+b.z);public static Vector3 operator -(Vector3 a,Vector3 b)=>new Vector3(a.x-b.x,a.y-b.y,a.z-b.z);public static Vector3 operator *(Vector3 a,float k)=>new Vector3(a.x*k,a.y*k,a.z*k);
  public static float Dot(Vector3 a,Vector3 b)=>a.x*b.x+a.y*b.y+a.z*b.z;public static Vector3 ClampMagnitude(Vector3 v,float max)=>v.sqrMagnitude>max*max?v*(max/(float)Math.Sqrt(v.sqrMagnitude)):v;
 }
 public class Transform {
  public Vector3 position,up=new Vector3(0,1,0);public float yaw;
  Vector3 Rotate(Vector3 p,float a)=>new Vector3(p.x*(float)Math.Cos(a)+p.z*(float)Math.Sin(a),p.y,-p.x*(float)Math.Sin(a)+p.z*(float)Math.Cos(a));
  public Vector3 TransformPoint(Vector3 p)=>position+Rotate(p,yaw);public Vector3 InverseTransformPoint(Vector3 p)=>Rotate(p-position,-yaw);
 }
 public class Rigidbody:Component {public Vector3 position,linearVelocity;public Vector3 GetPointVelocity(Vector3 p)=>linearVelocity;}
 public class Collider:Component {}
 public static class Time {public static float time;}
}
public class Character:Component {public bool grounded=true,attached,dead,dodging;public bool IsOnGround()=>grounded;public bool IsAttached()=>attached;public bool IsDead()=>dead;public bool InDodge()=>dodging;}
public class Player:Character {public static Player m_localPlayer;}
namespace HaldorWagonMod {
 public class ExpeditionCamp:Component {public bool inside=true;public bool Contains(Vector3 point)=>inside;}
 class FootingHarness {
  static int checks;static void Check(bool b,string why){if(!b)throw new Exception(why);checks++;}
  static bool Near(Vector3 a,Vector3 b)=>(a-b).sqrMagnitude<1e-8;
  static readonly MethodInfo Patch=typeof(NomadIdleFooting).GetMethod("Postfix",BindingFlags.NonPublic|BindingFlags.Static);
  static Vector3 Apply(Player player,Rigidbody ground,Rigidbody body,Vector3 movement,Vector3 desired,float timer=0){object[] args={player,desired,movement,ground,new GameObject().AddComponent<Collider>(),body,movement,ground.transform.up,timer};Patch.Invoke(null,args);return (Vector3)args[1];}
  static void Main(){
   var wagon=new GameObject();var ground=wagon.AddComponent<Rigidbody>();var camp=wagon.AddComponent<ExpeditionCamp>();
   var go=new GameObject();var player=go.AddComponent<Player>();Player.m_localPlayer=player;var body=go.AddComponent<Rigidbody>();body.position=new Vector3(.2f,2.4f,1);
   var desired=new Vector3(0,-.17f,0);var zero=Vector3.zero;
   Check(Near(Apply(player,ground,body,zero,desired),desired),"first contact must not snap");
   body.position+=new Vector3(.04f,0,-.03f);var v=Apply(player,ground,body,zero,desired);Check(v.x<0&&v.z>0&&v.y==desired.y,"restore local footing without altering vertical velocity");
   // Persistent ordinary-slope drift must converge, not accumulate.
   var reference=new Vector3(.2f,2.4f,1);for(int i=0;i<600;i++){Time.time+=.02f;body.position+=Apply(player,ground,body,zero,zero)*.02f+new Vector3(.001f,0,-.0008f);}
   Check((body.position-reference).sqrMagnitude<.0001f,"parked drift accumulates");
   var move=new Vector3(1,0,0);Check(Near(Apply(player,ground,body,move,move),move),"walking changed");body.position=new Vector3(.7f,2.4f,1.4f);Check(Near(Apply(player,ground,body,zero,desired),desired),"standing after walking snapped to old point");
   // An idle point follows translation and rotation of its own wagon.
   var local=ground.transform.InverseTransformPoint(body.position);ground.transform.position=new Vector3(.02f,0,.015f);ground.transform.yaw=.02f;
   var expected=ground.transform.TransformPoint(local)-body.position;v=Apply(player,ground,body,zero,zero);Check(Near(v,expected*10f),"moving/turning platform lost its local anchor");
   Action<string,Action,Action> guard=(label,change,restore)=>{change();Check(Near(Apply(player,ground,body,zero,desired),desired),label);restore();Apply(player,ground,body,zero,zero);body.position+=new Vector3(.015f,0,0);};
   guard("jump suppressed",()=>body.linearVelocity=new Vector3(0,4,0),()=>body.linearVelocity=zero);
   guard("knockback suppressed",()=>body.linearVelocity=new Vector3(5,0,0),()=>body.linearVelocity=zero);
   guard("airborne corrected",()=>player.grounded=false,()=>player.grounded=true);
   guard("sleep attachment corrected",()=>player.attached=true,()=>player.attached=false);
   guard("dodge corrected",()=>player.dodging=true,()=>player.dodging=false);
   guard("dead player corrected",()=>player.dead=true,()=>player.dead=false);
   guard("outside cabin corrected",()=>camp.inside=false,()=>camp.inside=true);
   guard("severe slope corrected",()=>ground.transform.up=new Vector3(.66f,.75f,0),()=>ground.transform.up=new Vector3(0,1,0));
   guard("remote player corrected",()=>Player.m_localPlayer=null,()=>Player.m_localPlayer=player);
   Check(Near(Apply(player,ground,body,zero,desired,1),desired),"ground-force cooldown ignored");
   Apply(player,ground,body,zero,zero);body.position+=new Vector3(2,0,0);Check(Near(Apply(player,ground,body,zero,desired),desired),"teleport caused snap back");
   var cargo=new GameObject().AddComponent<Rigidbody>();Check(Near(Apply(player,cargo,body,zero,desired),desired),"non-Nomad behavior changed");
   Console.WriteLine("PASS: "+checks+" production footing assertions: idle drift, moving/turning platform, walk release, jump, knockback, airborne, sleep, dodge, death, cabin bounds, severe slope, local ownership, cooldown, teleport and unrelated bodies.");
  }
 }
}
