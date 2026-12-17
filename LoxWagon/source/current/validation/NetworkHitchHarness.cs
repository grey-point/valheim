// Runs the ACTUAL WagonNetworkHitch.cs and WagonMount.cs controller against deterministic fake
// Unity/network boundaries. This tests lifecycle decisions, not PhysX or transport.
using System;
using System.Collections.Generic;
using System.Reflection;
using System.Reflection.Emit;
using HaldorWagonMod;
using UnityEngine;
namespace UnityEngine {
 public class Object { public static void DestroyImmediate(Object o) {} }
 public class GameObject:Object { public string name; public Transform transform=new Transform(); public Dictionary<Type,object> parts=new Dictionary<Type,object>(); public T GetComponent<T>() where T:class {return parts.TryGetValue(typeof(T),out var x)?x as T:null;} public T Add<T>(T c) where T:Component {c.gameObject=this;parts[typeof(T)]=c;return c;} }
 public class Component:Object {public GameObject gameObject; public T GetComponent<T>() where T:class{return gameObject.GetComponent<T>();}}
 public class Transform {public Vector3 position,lossyScale=new Vector3(1,1,1),right=new Vector3(1,0,0);
 public Vector3 TransformPoint(Vector3 v)=>position+v;}
 public struct Vector3 {public float x,y,z;
 public Vector3(float x,float y,float z){this.x=x;this.y=y;this.z=z;}
 public static Vector3 operator+(Vector3 a,Vector3 b)=>new Vector3(a.x+b.x,a.y+b.y,a.z+b.z);
 public static Vector3 operator-(Vector3 a,Vector3 b)=>new Vector3(a.x-b.x,a.y-b.y,a.z-b.z);
 public static float Dot(Vector3 a,Vector3 b)=>a.x*b.x+a.y*b.y+a.z*b.z;}
 public class Rigidbody:Component {public float mass=100;}
 public class CapsuleCollider:Component {public float radius;public Vector3 center;}
 public static class Mathf {
  public static float Clamp(float v,float lo,float hi)=>Math.Max(lo,Math.Min(v,hi));
  public static float Abs(float v)=>Math.Abs(v);
  public static float Max(float a,float b)=>Math.Max(a,b);
  public static float Sqrt(float v)=>(float)Math.Sqrt(v);
 }
 public class ConfigurableJoint:Object {public Rigidbody connectedBody;public float connectedMassScale=1;}
 public class LineRenderer:Component {public bool enabled;public int positionCount;public Vector3[] points=new Vector3[7];public void SetPosition(int i,Vector3 p){points[i]=p;}}
 public static class Time {public static float time=10,deltaTime=.02f;}
}
namespace HarmonyLib {
 [AttributeUsage(AttributeTargets.Class)] public class HarmonyPatch:Attribute {public HarmonyPatch(Type t,string s){}}
 public static class AccessTools {public static MethodInfo Method(Type t,string n)=>t.GetMethod(n,BindingFlags.Public|BindingFlags.NonPublic|BindingFlags.Static|BindingFlags.Instance);public static FieldInfo Field(Type t,string n)=>t.GetField(n,BindingFlags.Public|BindingFlags.NonPublic|BindingFlags.Static|BindingFlags.Instance);}
 public class CodeInstruction {public OpCode opcode;public object operand;public CodeInstruction(OpCode c,object o){opcode=c;operand=o;}public bool Calls(MethodInfo m)=>Equals(operand,m);}
}
public struct ZDOID {public int id;public static ZDOID None=new ZDOID();public static bool operator==(ZDOID a,ZDOID b)=>a.id==b.id;public static bool operator!=(ZDOID a,ZDOID b)=>a.id!=b.id;public override bool Equals(object o)=>o is ZDOID z&&this==z;public override int GetHashCode()=>id;}
public class ZDO {public ZDOID m_uid;public long owner=1;public Dictionary<string,ZDOID> ids=new Dictionary<string,ZDOID>();public bool attached;public ZDOID GetZDOID(string k)=>ids.TryGetValue(k,out var v)?v:ZDOID.None;public void Set(string k,ZDOID v){ids[k]=v;}public void Set(int k,bool v){attached=v;}public long GetOwner()=>owner;public void SetOwner(long v){owner=v;}}
public class ZNetView:Component {public ZDO z=new ZDO();public long localPeer=1;public bool IsValid()=>true;public bool IsOwner()=>z.owner==localPeer;public ZDO GetZDO()=>z;}
public class ZNetScene {public GameObject reference;public GameObject GetPrefab(string name)=>name=="Lox"?reference:null;public static ZNetScene instance=new ZNetScene();public Dictionary<ZDOID,GameObject> objects=new Dictionary<ZDOID,GameObject>();public GameObject FindInstance(ZDOID id)=>objects.TryGetValue(id,out var go)?go:null;}
public class Character:Component {public bool dead;public bool tamed=true;public bool IsDead()=>dead;public bool IsTamed()=>tamed;public ZDOID GetZDOID()=>GetComponent<ZNetView>().z.m_uid;}
public class Tameable:Component {public object m_saddle;}
public class Player:Character {}
public static class Utils {public static string GetPrefabName(GameObject go)=>go.name;}
public static class ZDOVars {public static int s_attachJointHash=4;}
public class Vagon:Component {
public static List<Vagon> m_instances=new List<Vagon>();
 public ConfigurableJoint m_attachJoin;public GameObject m_attachedObject;public Transform m_lineAttachPoints0=new Transform(),m_lineAttachPoints1=new Transform();public Vector3 m_attachOffset,m_lineAttachOffset;public bool canAttach=true;public int creates,detaches;
 public bool IsAttached()=>m_attachJoin!=null||GetComponent<ZNetView>().z.attached;
 public bool CanAttach(GameObject go)=>canAttach;
 public void UpdateAudio(float dt){}
 public static void DetachAll(){foreach(var v in m_instances)v.Detach();}
 public void AttachTo(GameObject go){LoxWagonController.PrepareAttach(this);m_attachJoin=new ConfigurableJoint{connectedBody=go.GetComponent<Rigidbody>()};m_attachedObject=go;creates++;GetComponent<ZNetView>().z.attached=true;}
 public void Detach(){var c=GetComponent<LoxWagonController>();if(!c.BeforeDetach())return;detaches++;m_attachJoin=null;m_attachedObject=null;GetComponent<ZNetView>().z.attached=false;}
}
namespace HaldorWagonMod {
 public class Flag {public bool Value;}
 public class Logger {public void LogDebug(object s){}public void LogError(object s){throw new Exception(s.ToString());}}
 public static class HaldorWagonPlugin {public static Flag AllowHumanPulling=new Flag();public static Logger Log=new Logger();}
 public class ArticulatedChassis:Component {public bool PhysicsReady=true;public int snapshots;public void PublishForHandoff(){snapshots++;}}
 public sealed partial class LoxWagonController:Component {
  private Vagon _cart;private ZNetView _net;private bool _hadJoint;
  private static readonly MethodInfo Attach=HarmonyLib.AccessTools.Method(typeof(Vagon),"AttachTo"),Detach=HarmonyLib.AccessTools.Method(typeof(Vagon),"Detach");
  private static readonly FieldInfo JointField=HarmonyLib.AccessTools.Field(typeof(Vagon),"m_attachJoin");
  private ConfigurableJoint HitchJoint=>_cart.m_attachJoin;
  public void ReleaseCollisionPairs(){}public void LogDetach(){}
  public void Init(){_cart=GetComponent<Vagon>();_net=GetComponent<ZNetView>();}
  public void Tick(){TickNetworkHitch();}
  public bool Had=>_hadJoint;
 }
}
class Harness {
 static int count;static void Check(bool v,string m){if(!v)throw new Exception(m);count++;}
 static void Main(){
  var wagon=new GameObject{name="Wagon"};var net=wagon.Add(new ZNetView());var cart=wagon.Add(new Vagon());var chassis=wagon.Add(new ArticulatedChassis());var c=wagon.Add(new LoxWagonController());c.Init();
  var lox=new GameObject{name="Lox"};var ln=lox.Add(new ZNetView());ln.z.m_uid=new ZDOID{id=2};var lc=lox.Add(new Character());lox.Add(new Rigidbody());ZNetScene.instance.objects[ln.z.m_uid]=lox;
  c.RequestHitch(lc);Check(cart.creates==1&&c.Had,"initial hitch");Check(c.HitchTarget==ln.z.m_uid,"target persisted");
  net.z.owner=2;c.Tick();Check(cart.m_attachJoin==null&&net.z.attached,"loss removes only local joint");Check(c.HitchTarget==ln.z.m_uid,"loss preserves ID");
  for(int i=0;i<100;i++){c.Tick();c.BeforeDetach();}Check(cart.detaches==0,"non-owner never runs real detach");
  net.z.owner=1;Time.time+=2;c.Tick();Check(cart.creates==2&&cart.m_attachJoin!=null,"regain restores joint");
  ZNetScene.instance.objects.Clear();c.Tick();Check(cart.m_attachJoin==null&&net.z.attached,"stream-out retains intent");
  ZNetScene.instance.objects[ln.z.m_uid]=lox;Time.time+=2;c.Tick();Check(cart.creates==3,"stream-in restores");
  ln.z.owner=2;c.Tick();Check(net.z.owner==2&&chassis.snapshots==1,"authority follows lox with snapshot");Check(c.HitchTarget==ln.z.m_uid&&cart.m_attachJoin==null,"handoff keeps target");
  net.localPeer=2;Time.time+=2;c.Tick();Check(cart.creates==4,"new owner restores");
  cart.m_attachJoin=null;c.Tick();Check(c.HitchTarget==ZDOID.None&&!net.z.attached&&cart.detaches==1,"broken joint detaches once");
  for(int i=0;i<100;i++)c.Tick();Check(cart.detaches==1,"no idle detach loop");
  Time.time+=2;c.RequestHitch(lc);lc.dead=true;c.Tick();Check(c.HitchTarget==ZDOID.None,"dead lox detaches");lc.dead=false;
  net.z.attached=true;c.Tick();Check(!net.z.attached,"legacy boolean cleared once");
  chassis.PhysicsReady=false;c.RequestHitch(lc);Check(cart.m_attachJoin==null&&net.z.attached,"wait for chassis initialization");chassis.PhysicsReady=true;Time.time+=2;c.Tick();Check(cart.m_attachJoin!=null,"deferred attach resumes");
  cart.Detach();Check(c.HitchTarget==ZDOID.None&&!net.z.attached,"explicit detach clears persistence");
  cart.canAttach=false;Time.time+=2;c.RequestHitch(lc);Check(c.HitchTarget==ZDOID.None,"unsafe restore detaches");
  var other=new GameObject();var ov=other.Add(new Vagon());Vagon.m_instances.Add(ov);LoxWagonController.PrepareAttach(cart);Check(ov.detaches==0,"wagon attach does not detach another cart");
  cart.canAttach=true;
  ZNetScene.instance.reference=lox;
  var line=new LineRenderer();
  cart.m_lineAttachPoints0.position=new Vector3(-1.65f,1,0);
  cart.m_lineAttachPoints1.position=new Vector3(1.65f,1,0);
  foreach(int k in new[]{3,4}){
   var go=new GameObject{name="TestMount"+k};
   var animal=go.Add(new Character());
   var view=go.Add(new ZNetView());view.z.m_uid=new ZDOID{id=k};view.z.owner=2;
   ZNetScene.instance.objects[view.z.m_uid]=go;
   var body=go.Add(new Rigidbody{mass=k==3?25:80});
   var tame=go.Add(new Tameable());
   var capsule=go.Add(new CapsuleCollider{center=new Vector3(0,k==3?1:1.7f,.1f),radius=k==3?.55f:1f});
   Check(!WagonMount.Eligible(animal),"ordinary tame rejected");
   tame.m_saddle=new object();
   animal.tamed=false;Check(!WagonMount.Eligible(animal),"wild mount rejected");
   animal.tamed=true;Check(WagonMount.Eligible(animal),"rideable before saddle equipped");
   c.RequestHitch(animal);
   Check(c.Had && cart.m_attachJoin.connectedBody==body,"new mount hitched");
   float height=k==3?1:1.45f;
   Check(cart.m_attachOffset.y==height,"body-specific anchor");
   WagonMount.FitJoint(cart.m_attachJoin);
   Check(cart.m_attachJoin.connectedMassScale>=.5f && cart.m_attachJoin.connectedMassScale<1 && body.mass==(k==3?25:80),"bounded joint scaling only");
   WagonMount.DrawRope(cart,go,line);
   Check(line.positionCount==7 && line.points[1].x<0 && line.points[5].x>0 && line.points[3].z>capsule.radius,"rope follows both flanks");
   view.z.owner=1;c.Tick();Check(!c.Had && net.z.owner==1,"mount owner handoff");
   net.localPeer=1;cart.m_attachOffset=new Vector3();Time.time+=2;c.Tick();
   Check(c.Had && cart.m_attachOffset.y==height,"new owner restores correct anchor");
   animal.tamed=false;c.Tick();Check(c.HitchTarget==ZDOID.None && !c.Had,"lost taming releases hitch");
   net.localPeer=net.z.owner=2;
  }
  c.RequestHitch(lc);
  WagonMount.DrawRope(cart,lox,line);
  WagonMount.FitJoint(cart.m_attachJoin);
  Check(cart.m_attachOffset.y==1.25f && line.positionCount==3 && cart.m_attachJoin.connectedMassScale==1,"lox settings restored");
  Console.WriteLine("PASS: "+count+" actual-controller lifecycle assertions. Fake network/Unity boundaries; no live PhysX coverage.");
 }
}
