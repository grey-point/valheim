using GreyPoint.BoneSpire;
using UnityEngine;
int checks=0;
void Check(bool pass,string label){if(!pass)throw new Exception(label);checks++;}
ZDO Make(bool greater,float x,float z,int bones)=>new((greater?BoneSpirePlugin.GreaterName:BoneSpirePlugin.LesserName).GetStableHashCode(),new Vector3(x,0,z),bones);
Time.time=10;var world=new ZDOMan();ZDOMan.instance=world;
var greater=Make(true,0,0,450);world.Add(greater);SpawnProtection.ValidateApi();SpawnProtection.Reset();
Check(SpawnProtection.CurrentZones().Single().Radius==55,"Half-filled Greater protects 55m");
Check(SpawnProtection.IsProtected(new Vector3(55,200,0)), "Horizontal boundary included");
Check(!SpawnProtection.IsProtected(new Vector3(55.1f,0,0)), "Outside boundary remains unprotected");
var partial=Make(false,60,80,100);world.Add(partial);SpawnProtection.Invalidate();
Check(SpawnProtection.BonusAt(Vector3.zero)==2.5f, "Half-filled Lesser on 100m diagonal contributes");
Check(SpawnProtection.CurrentZones().Single().Radius==57.5f,"Partial bonus added to current protection");
Check(SpawnProtection.HasGreaterAt(new Vector3(60,0,80)) && !SpawnProtection.HasGreaterAt(new Vector3(100.01f,0,0)), "Fixed link boundary");
var outside=Make(false,104,0,200);world.Add(outside);greater.Bones=900;partial.Bones=500;SpawnProtection.Invalidate();
Check(SpawnProtection.CurrentZones().Single().Radius==105,"Overfull Lesser capped, expanded protection cannot recruit outside Lesser");
partial.Bones=0;SpawnProtection.Invalidate();
Check(!SpawnProtection.IsProtected(new Vector3(101,0,0)), "Withdrawal reduces suppression radius");
world.Remove(partial);greater.Bones=0;SpawnProtection.Invalidate();
Check(SpawnProtection.CurrentZones().Single().Radius==10, "Empty Greater keeps 10m");
var shared=Make(false,20,0,200);var second=Make(true,-20,0,900);world.Add(shared);world.Add(second);SpawnProtection.Invalidate();
Check(SpawnProtection.CurrentZones().First(z=>z.Id==greater).Radius==15 && SpawnProtection.CurrentZones().First(z=>z.Id==second).Radius==105,"One Lesser contributes to overlapping Greaters");
StorageRules.StackSize=100;greater.Bones=900;SpawnProtection.Invalidate();
Check(SpawnProtection.CurrentZones().First(z=>z.Id==greater).Radius==57.5f,"Modified stack capacities and proportional bonuses");
var hostile=new SpawnSystem.SpawnData{m_prefab=new GameObject{Character=new Character{m_faction=Character.Faction.Monsters}}};
var wildlife=new SpawnSystem.SpawnData{m_prefab=new GameObject{Character=new Character{m_faction=Character.Faction.AnimalsVeg}}};
Check(SpawnProtection.Reject(hostile,Vector3.zero),"Natural hostile spawn blocked");
Check(!SpawnProtection.Reject(wildlife,Vector3.zero),"Ordinary wildlife allowed");
Check(SpawnProtection.Reject(wildlife,Vector3.zero,true),"Raid attacker blocked despite neutral faction");
Check(!SpawnProtection.Reject(hostile,new Vector3(500,0,0),true),"Raid spawn outside protection allowed");
Check(!SpawnProtection.Reject(null,Vector3.zero),"Null spawn data tolerated");
foreach (string name in new[] {"Boar","Deer","Neck","Hare"})
{
    var animal = new SpawnSystem.SpawnData {m_prefab = new GameObject {name=name,Character=new Character {m_faction=Character.Faction.Monsters}}};
    Check(!SpawnProtection.Reject(animal,Vector3.zero),name+" can spawn naturally");
    Check(SpawnProtection.Reject(animal,Vector3.zero,true),name+" event is suppressed");
    Check(!SpawnProtection.Reject(animal,new Vector3(500,0,0),true),name+" event outside protection");
}
ZDOMan.instance=new ZDOMan();
SpireRules.Protection=new ProtectionValues(20,80,2,8,40);
var trophy = new ZDO("gp_bonespire_lesser_trophy".GetStableHashCode(),Vector3.zero,200);
StorageRules.StackSize=50;
ZDOMan.instance.Add(trophy);
Check(!SpawnProtection.IsProtected(Vector3.zero),"Trophy Spire has no independent protection");
var left=Make(true,-40,0,0);var right=Make(true,40,0,900);
ZDOMan.instance.Add(left);ZDOMan.instance.Add(right);SpawnProtection.Invalidate();
Check(SpawnProtection.CurrentZones().Single(z=>z.Id==left).Radius==28 && SpawnProtection.CurrentZones().Single(z=>z.Id==right).Radius==88,"Multiple Greaters at configured link boundary");
trophy.Bones=100;SpawnProtection.Invalidate();
Check(SpawnProtection.CurrentZones().Single(z=>z.Id==left).Radius==25,"Trophy Spire scales with individual fragment count");
SpireRules.Protection=new ProtectionValues(10,100,0,5,100);
ZDOMan.instance=new ZDOMan();Check(SpawnProtection.CurrentZones().Count==0&&!SpawnProtection.IsProtected(Vector3.zero),"World switch discards prior zones");
Check(BoneSpirePlugin.Log.Errors.Count==0,"Saved-world index completed without fallback errors");
Console.WriteLine($"PASS: {checks} saved-world protection checks against actual SpawnProtection using ZDO and clock doubles.");
Console.WriteLine("No live Valheim world or multiplayer network is executed.");
namespace UnityEngine
{
 public struct Vector3{public float x,y,z;public Vector3(float a,float b,float c){x=a;y=b;z=c;}public static Vector3 zero=>new(0,0,0);}
 public static class Time{public static float time;}
 public class GameObject{public string name;public Character Character;public T GetComponent<T>()where T:class=>Character as T;}
}
namespace GreyPoint.BoneSpire
{
 public static class BoneSpirePlugin{public const string GreaterName="gp_bonespire_greater",LesserName="gp_bonespire_lesser";public static Logger Log=new();}
 public class Logger{public List<string> Errors=new();public void LogError(object message)=>Errors.Add(message.ToString());}
 public static class SpireBehaviour{internal const string CountKey="gp_bs_bones_v1";}
 public static class StorageRules{public static int StackSize=50;internal static int BoneStackSize()=>StackSize;}
}
public static class StableHash{public static int GetStableHashCode(this string value){unchecked{int h=17;foreach(char c in value)h=h*31+c;return h;}}}
public struct ZDOID{public int Value;}
public class ZDO
{
 int prefab;Vector3 position;public int Bones;
 public ZDO(int p,Vector3 point,int count){prefab=p;position=point;Bones=count;}public int GetPrefab()=>prefab;public Vector3 GetPosition()=>position;
 public int GetInt(string key,int fallback=0)=>key==SpireBehaviour.CountKey?Bones:fallback;
}
public class ZDOMan
{
 public static ZDOMan instance;private Dictionary<ZDOID,ZDO> m_objectsByID=new();int next;
 public void Add(ZDO z)=>m_objectsByID.Add(new ZDOID{Value=++next},z);
 public void Remove(ZDO z){var key=m_objectsByID.Single(p=>p.Value==z).Key;m_objectsByID.Remove(key);}
}
public class Character{public enum Faction{Players,AnimalsVeg,Dverger,PlayerSpawned,TrainingDummy,Monsters}public Faction m_faction;}
public class SpawnSystem
{
 public class SpawnData{public GameObject m_prefab;}
 public bool IsSpawnPointGood(SpawnData data,ref Vector3 point)=>true;
 public void Spawn(SpawnData data,Vector3 point,bool raid){}
}
