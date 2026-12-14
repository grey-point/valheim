using System.Reflection;
using GreyPoint.BoneSpire;
using UnityEngine;
int checks=0;
void Check(bool value,string reason){if(!value)throw new Exception(reason);checks++;}
void Call(object target,string method)=>target.GetType().GetMethod(method,BindingFlags.NonPublic|BindingFlags.Instance).Invoke(target,null);
var player=new GameObject("local").Add<Player>();
Player.m_localPlayer=player;
var env=new EnvMan();
var rain=new EnvSetup{name="Rain",intensity=1,rain=true};
var clear=new EnvSetup{name="Clear",intensity=.8f};
var dark=new EnvSetup{name="Darklands_dark",intensity=.1f};
env.presets[dark.name]=dark;
var patch=typeof(SpireAtmosphere).GetMethod("Prefix",BindingFlags.Static|BindingFlags.NonPublic);
EnvSetup Frame(EnvSetup input,float delta=3f,string force="")
{
    Time.unscaledTime+=delta;
    object[] args={env,input,delta,force}; patch.Invoke(null,args);return (EnvSetup)args[1];
}
var lesser=new GameObject("Lesser").Add<SpireBehaviour>();SpireAtmosphere.Register(lesser);
Check(Frame(rain)==rain,"Lesser has no atmosphere");
var greater=new GameObject("Greater").Add<SpireBehaviour>();greater.IsGreater=true;SpireAtmosphere.Register(greater);
player.transform.position=new(40,500,0);
var crossing=Frame(rain,.6f);
Check(crossing.intensity<rain.intensity && crossing.intensity>dark.intensity,"Native transition from rain");
Check(Frame(rain)==dark && !dark.rain && rain.rain,"Full unmodified preset, horizontal inclusive radius");
Check(Frame(clear)==dark,"Underlying natural weather can change");
var second=new GameObject("Greater2").Add<SpireBehaviour>();second.IsGreater=true;SpireAtmosphere.Register(second);
SpireAtmosphere.Unregister(greater);Check(Frame(rain)==dark,"Overlap survives unload");
player.transform.position=new(41,0,0);
Check(Frame(clear)==clear,"Outside returns to current weather");
player.transform.position=new(0,0,0);Check(Frame(rain)==dark,"Re-entry");
EnvMan.night=false;Check(Frame(clear)==clear,"Dawn restores weather");
EnvMan.night=true;Check(Frame(rain)==dark,"Re-entry next night");
Check(Frame(clear,.2f,"Debug") == clear,"Existing explicit weather wins");
SpireConfig.NightPreset="Missing";Check(Frame(rain)==rain,"Unavailable environment");
SpireConfig.NightPreset=dark.name;Check(Frame(clear)==dark,"New preset");
SpireConfig.NightEnabled=false;Check(Frame(rain)==rain,"Disabled");
SpireConfig.NightEnabled=true;SpireConfig.NightRadius=4;player.transform.position=new(4.1f,0,0);Check(Frame(rain)==rain,"Configured radius");
player.transform.position=default;Check(Frame(clear)==dark,"Near configured radius");
var outside=new GameObject("second client").Add<Player>();outside.transform.position=new(80,0,0);Player.m_localPlayer=outside;
Check(Frame(clear)==clear,"Independent viewer");Player.m_localPlayer=player;
Check(Frame(rain)==dark,"First viewer sees its own preset");SpireAtmosphere.Unregister(second);Check(Frame(rain)==rain,"Last Greater unloads");

var boss=ObjectDB.instance.Create("TrophySeekerQueen",true);var lamp=ObjectDB.instance.Create("Lantern");var wood=ObjectDB.instance.Create("Wood");
ItemDrop.ItemData Give(GameObject source)
{
    var item=source.GetComponent<ItemDrop>().m_itemData.Clone();
    item.m_stack=2;item.m_quality=3;item.m_variant=7;item.m_durability=37;
    item.m_customData["marker"]="original";player.inventory.GetAllItems().Add(item);return item;
}
(SpireMounts m,ZNetView v,Container c) Make(bool trophy,ZDO state,long id)
{
    var go=new GameObject("spire");go.Add<SpireBehaviour>().IsGreater=!trophy;
    var view=go.Add<ZNetView>();view.peer=id;view.state=state;
    var container=go.Add<Container>();var mounts=go.Add<SpireMounts>();mounts.Trophy=trophy;
    mounts.Sockets=(trophy?new[] {new Vector3(0,5.65f,.265f)}:new[]{new Vector3(0,4,1),new Vector3(1,8,0),new Vector3(0,12,-1),new Vector3(-1,16,0)})
        .Select((p,i)=>new Transform{name=(trophy?"trophy":"beam")+i,position=p}).ToArray();
    if(trophy)mounts.EmptySkull=new("skull");Call(mounts,"Start");return(mounts,view,container);
}
foreach(bool trophy in new[]{true,false})
{
    ItemDrop.drops.Clear();
    player.transform.position=new(0,0,2);
    var state=new ZDO();var owner=Make(trophy,state,1);var peer=Make(trophy,state,2);
    var item=Give(trophy?boss:lamp);var wrong=Give(wood);int count=item.m_stack;
    Check(!peer.m.Offer(player,wrong) && wrong.m_stack==2,"Wrong item unaffected");
    PrivateArea.allow=false;peer.m.Offer(player,item);PrivateArea.allow=true;
    SpireAccess.reach=false;peer.m.Offer(player,item);SpireAccess.reach=true;
    peer.c.busy=true;peer.m.Offer(player,item);peer.c.busy=false;
    Check(item.m_stack==count && state.strings.Count==0,"Ward, reach and busy guards");
    peer.v.remote=owner.v.handler;peer.m.Offer(player,item);
    Check(item.m_stack==count && state.owner==2,"Ownership received before spending");
    Call(peer.m,"Update");
    Check(item.m_stack==count-1,"Only one item consumed");
    Check(peer.m.Hover().Contains(trophy?boss.name:"1/4"),"Correct occupancy and name");
    if(trophy)Check(!peer.m.EmptySkull.active,"Mount replaces skull");
    peer.m.Offer(player,item);Check(item.m_stack==count-1,"Duplicate offer cannot spend twice");
    var restored=Make(trophy,state,2);Call(restored.m,"Update");
    Check(restored.m.Hover().Contains(trophy?boss.name:"1/4"),"Fresh client restores serialized state");
    if(!trophy)
    {
        player.transform.position=new(2,0,0);
        var secondLantern=Give(lamp);restored.m.Offer(player,secondLantern);
        Check(restored.m.Hover().Contains("2/4"),"Independent beam");
        player.transform.position=new(0,0,2);
    }
    Check(restored.m.Take(player),"Ground-level removal");
    Check(!restored.m.Take(player),"Duplicate removal ignored");
    Check(ItemDrop.drops.Count==1 && ItemDrop.drops[0].m_quality==3 && ItemDrop.drops[0].m_variant==7 &&
        ItemDrop.drops[0].m_customData["marker"]=="original" && ItemDrop.drops[0].m_stack==1,"Original item metadata returned once");
    Call(restored.m,"Update");if(trophy)Check(restored.m.EmptySkull.active,"Skull restored");
    restored.m.Offer(player,item);owner.m.DropAll();
    Check(ItemDrop.drops.Count==1,"Non-owner destruction cannot drop");
    restored.m.DropAll();restored.m.DropAll();
    Check(ItemDrop.drops.Count==(trophy?2:3),"Destruction returns each attachment once");
    var late=Make(trophy,new ZDO{owner=8},3);var pending=Give(trophy?boss:lamp);
    late.m.Offer(player,pending);Time.unscaledTime+=4;Call(late.m,"Update");late.v.state.owner=3;Call(late.m,"Update");
    Check(pending.m_stack==2 && late.v.state.strings.Count==0,"Expired ownership request does not consume");
}
Console.WriteLine($"PASS {checks} mount and atmosphere checks using simulated peers and native API doubles.");
