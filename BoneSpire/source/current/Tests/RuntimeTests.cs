using System.Reflection;
using System.Reflection.Emit;
using GreyPoint.BoneSpire;
using HarmonyLib;
using Jotunn.Managers;
using UnityEngine;
using UObj=UnityEngine.Object;

int checks=0;
void Check(bool condition,string message)
{
    if (!condition) throw new Exception(message);
    checks++;
}
T Component<T>() where T:UnityEngine.Component,new()=>new GameObject().AddComponent<T>();
var player=Player.m_localPlayer=Component<Player>();
var camera=GameCamera.instance=Component<GameCamera>();
var gui=InventoryGui.instance=new InventoryGui();
var box=Component<Collider>();box.min=new(-2,0,-2);box.max=new(2,4,2);
var top=Component<Collider>();top.min=new(-1,4,-1);top.max=new(1,20,1);
var spire=Component<SpireBehaviour>();spire.BodyColliders=new[]{box,top};
var container=spire.gameObject.AddComponent<Container>();
gui.SetContainer(container);
void Aim(Vector3 eye,Vector3 target,float standBack=0)
{
    player.eye=eye;
    camera.transform.position=new(eye.x,eye.y,eye.z-standBack);
    camera.transform.forward=target-camera.transform.position;
}
float OpenDistance()=>SpireAccess.OpenContainerDistance(99f,container,player);
Aim(new(0,1.6f,-5.9f),new(0,1.6f,0),3f);
Check(SpireAccess.CanAimAt(spire,player) && Math.Abs(OpenDistance()-3.9f)<.0001f,"Third-person reach starts at the eye and reaches the near face");
Aim(new(0,1.6f,-6.01f),new(0,1.6f,0));
Check(!SpireAccess.CanAimAt(spire,player) && OpenDistance()>4,"Both actions refuse an unreachable face");
Aim(new(0,12,-4.99f),new(0,12,0));
Check(SpireAccess.CanAimAt(spire,player) && OpenDistance()<4,"Greater upper section reachable from a platform");
spire.BodyColliders=new[]{top};
top.max=new(1,12,1);top.min=new(-1,0,-1);
Check(SpireAccess.CanAimAt(spire,player),"Grown Lesser upper section reachable");
top.max=new(1,4,1);
Check(!SpireAccess.CanAimAt(spire,player) && OpenDistance()>4,"Withdrawals reduce Lesser collision height");
top.max=new(1,20,1);top.min=new(-1,4,-1);spire.BodyColliders=new[]{box,top};
Aim(new(0,1.6f,-3),new(0,16,0));
Check(!SpireAccess.CanAimAt(spire,player) && OpenDistance()<4,"Nearby base cannot authorize aiming at a distant upper face");
var hover=AccessTools.Method(typeof(SpireHoverPatch),"Postfix");
var interact=AccessTools.Method(typeof(SpireInteractRangePatch),"Prefix");
object[] textArgs={container,"[E] Open"};hover.Invoke(null,textArgs);
object[] actArgs={container,player,true};
Check((string)textArgs[1]=="" && !(bool)interact.Invoke(null,actArgs) && !(bool)actArgs[2],"No prompt or open request from an unreachable aim");
Aim(new(0,1.6f,-3),new(0,1.6f,-10));
Check(!SpireAccess.CanAimAt(spire,player) && OpenDistance()==1,"Turning away keeps an already-open inventory");
Aim(new(0,1.6f,-6),new(0,1.6f,0));
Check(SpireAccess.CanAimAt(spire,player) && OpenDistance()==4,"Both checks include the GUI boundary");
player.m_maxInteractDistance=3;
Check(!SpireAccess.CanAimAt(spire,player) && float.IsPositiveInfinity(OpenDistance()),"Shorter configured reach controls both actions");
player.m_maxInteractDistance=5;Aim(new(0,1.6f,-3),new(0,1.6f,0));
textArgs=new object[]{container,"[E] Open"};hover.Invoke(null,textArgs);
Check((string)textArgs[1]=="[E] Open\nSpire contents" && (bool)interact.Invoke(null,new object[]{container,player,false}),"Native prompt and permission checks retained when reachable");
box.isTrigger=true;top.enabled=false;
Check(!SpireAccess.CanAimAt(spire,player) && float.IsPositiveInfinity(OpenDistance()),"Triggers and disabled bodies excluded");
box.isTrigger=false;top.enabled=true;
Check(SpireAccess.OpenContainerDistance(123f,Component<Container>(),player)==123f,"Distance supplied by another container mod preserved");

var distance=AccessTools.Method(typeof(Vector3),"Distance");
var ours=AccessTools.Method(typeof(SpireContainerRangePatch),"Transpiler");
var limit=AccessTools.Field(typeof(InventoryGui),"m_autoCloseDistance");
var originalLabel=default(Label);
List<CodeInstruction> Initial()
{
    var anchor=new CodeInstruction(OpCodes.Ldarg_0);anchor.labels.Add(originalLabel);
    return new(){new(OpCodes.Ldarg_2),new(OpCodes.Ldarg_3),new(OpCodes.Call,distance),anchor,new(OpCodes.Ldfld,limit),new(OpCodes.Cgt),new(OpCodes.Ret)};
}
List<CodeInstruction> Apply(MethodInfo patch,List<CodeInstruction> input)=>
    ((IEnumerable<CodeInstruction>)patch.Invoke(null,new object[]{input})).ToList();
var spireOnly=Apply(ours,Initial());
Check(spireOnly.Count(i=>i.Calls(distance))==1 && spireOnly[3].labels.Contains(originalLabel),"Native distance remains available for other transpilers; branch destination retained");
Func<InventoryGui,Player,Vector3,Vector3,bool> Compile(List<CodeInstruction> code)
{
    var method=new DynamicMethod("OutOfRange",typeof(bool),new[]{typeof(InventoryGui),typeof(Player),typeof(Vector3),typeof(Vector3)},typeof(InventoryGui),true);
    ILGenerator il=method.GetILGenerator();
    foreach(var i in code) {
        if(i.operand is FieldInfo f)il.Emit(i.opcode,f);
        else if(i.operand is MethodInfo m)il.Emit(i.opcode,m);
        else il.Emit(i.opcode);
    }
    return (Func<InventoryGui,Player,Vector3,Vector3,bool>)method.CreateDelegate(typeof(Func<InventoryGui,Player,Vector3,Vector3,bool>));
}
var methods=new List<List<CodeInstruction>>{spireOnly};
#if LOXWAGON
var wagonMod=typeof(HaldorWagonMod.WagonInventoryRange);
var wagon=AccessTools.Method(wagonMod.GetNestedType("KeepCargoOpenAtBody",BindingFlags.NonPublic),"Transpiler");
methods.Add(Apply(ours,Apply(wagon,Initial())));
methods.Add(Apply(wagon,Apply(ours,Initial())));
#endif
foreach(var code in methods)
{
    var closes=Compile(code);
    gui.SetContainer(container);
    Check(!closes(gui,player,new(100,0,0),new(0,0,0)),"Patched comparison keeps a close spire open");
    player.eye=new(0,1.6f,-12);
    Check(closes(gui,player,new(0,0,0),new(0,0,0)),"Patched comparison closes a distant spire");
    player.eye=new(0,1.6f,-3);
    gui.SetContainer(Component<Container>());
    Check(closes(gui,player,new(20,0,0),new(0,0,0)) && !closes(gui,player,new(2,0,0),new(0,0,0)),"Vanilla chest retains native distance");
#if LOXWAGON
    if(code!=spireOnly)
    {
        var cargo=Component<Container>();cargo.gameObject.AddComponent<HaldorWagonMod.LoxWagonController>();
        var rigid=cargo.gameObject.AddComponent<Rigidbody>();
        var cargoBody=cargo.gameObject.AddComponent<Collider>();cargoBody.attachedRigidbody=rigid;
        cargoBody.min=new(9,0,-1);cargoBody.max=new(12,2,1);gui.SetContainer(cargo);
        Check(!closes(gui,player,new(0,0,0),new(11,0,0)),"Actual LoxWagon patch keeps reachable cargo open in either order");
    }
#endif
}

var coverage=Component<SpireCoverage>();
var update=AccessTools.Method(typeof(SpireCoverage),"Update");
void Tick(){Time.unscaledTime+=3;update.Invoke(coverage,null);}
var world=ZDOMan.instance=new ZDOMan();player.building=true;
Tick();
var bench=new GameObject("workbench");PrefabManager.Instance.bench=bench;
var station=bench.AddComponent<CraftingStation>();station.m_areaMarker=new GameObject();
station.m_areaMarker.AddComponent<CircleProjector>().m_prefab=new GameObject("segment");
var selected=Component<Piece>();selected.gameObject.AddComponent<SpireBehaviour>().IsGreater=true;
player.selected=selected;player.m_placementGhost=new GameObject();
var zone=new SpawnProtection.Zone{Radius=55,Position=new(0,0,0)};SpawnProtection.Zones.Add(zone);
GameObject[] Roots()=>coverage.transform.Children.Select(t=>t.gameObject).Where(g=>g!=null && g.name=="BS_Coverage").ToArray();
Tick();Check(Roots().Length==2,"Placed Greater and preview created after workbench becomes available");
var placed=Roots()[0];var preview=Roots()[1];
Check(placed.GetComponentsInChildren<CircleProjector>()[0].m_radius==55 && preview.GetComponentsInChildren<CircleProjector>()[0].m_radius==12.5f,"Separate real and placement radii");
Check(placed.GetComponentsInChildren<CircleProjector>()[1].m_radius==100,"Fixed linking ring");
int toggles=placed.Toggles;Tick();
Check(placed.Toggles==toggles && Roots()[0]==placed,"Steady refresh does not toggle an active root");
UObj.Destroy(placed);UObj.Destroy(preview);player.building=false;Tick();player.building=true;Tick();
Check(Roots().Length==2 && Roots().All(g=>g.activeSelf),"Destroyed roots rebuilt, including cached preview");
placed=Roots()[0];UObj.Destroy(placed.GetComponentsInChildren<CircleProjector>()[1]);Tick();
Check(placed==null && Roots().Length==2,"Partially destroyed projector replaced safely");
zone.Radius=100;Tick();
var real=Roots().Single(g=>g.GetComponentsInChildren<CircleProjector>()[0].m_radius==100);
Check(!real.GetComponentsInChildren<CircleProjector>()[1].gameObject.activeSelf,"Coincident ring shown only once");
player.m_placementGhost.SetActive(false);Tick();
Check(Roots().Count(g=>g.activeSelf)==1,"Inactive preview disappears");
SpawnProtection.Zones.Clear();Tick();
Check(Roots().All(g=>!g.activeSelf),"Removed Greater leaves no visible ring");
ZDOMan.instance=new ZDOMan();player.selected=null;Tick();
Check(Roots().Length==0,"World switch clears prior markers");
SpawnProtection.Zones.Add(zone);Tick();
var templates=coverage.transform.Children.Select(t=>t.gameObject).Single(g=>g!=null && g.name=="BS_CoverageTemplates");
UObj.Destroy(templates);Tick();
Check(Roots().Length==1 && Roots()[0].activeSelf,"Lost segment template and sibling rings recovered");
Player.m_localPlayer=null;Tick();Check(Roots().Length==0,"Logout retires all rings");
Console.WriteLine($"PASS {checks} access, inventory comparison, and coverage lifecycle checks.");
