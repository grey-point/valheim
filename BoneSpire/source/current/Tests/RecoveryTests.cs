using System.Reflection;
using GreyPoint.BoneSpire;
using UnityEngine;
int checks=0,scenes=0;
void Check(bool ok,string label){if(!ok)throw new Exception(label);checks++;}
var prefix=typeof(SpireDestructionPatch).GetMethod("Prefix",BindingFlags.Static|BindingFlags.NonPublic);
var bone=ObjectDB.instance.Create("BoneFragments");var wood=ObjectDB.instance.Create("Wood");
foreach (var kind in new[] {"Greater","Lesser","Trophy"})
foreach (var fill in new[] {"empty","partial","full","overflow","mixed legacy"})
foreach (bool dismantle in new[] {true,false})
{
    var go=new GameObject(kind);var spire=go.Add<SpireBehaviour>();spire.IsGreater=kind=="Greater";
    var view=go.Add<ZNetView>();var container=go.Add<Container>();var wear=go.Add<WearNTear>();
    int width=SpireRules.Width(spire.IsGreater),height=SpireRules.Rows(spire.IsGreater);
    int count=fill switch {"empty"=>0,"partial"=>2,"full"=>width*height,_=>120};
    int savedWidth=fill=="overflow"?8:fill=="mixed legacy"?2:width;
    var source=new Inventory("saved",null,savedWidth,60);
    for(int i=0;i<count;i++)
    {
        var item=(fill=="mixed legacy" && i%11==0?wood:bone).GetComponent<ItemDrop>().m_itemData.Clone();
        item.m_stack=fill=="full" || i%2==0?50:1+i%49;
        item.m_gridPos=new(i%savedWidth,i/savedWidth);item.m_customData["stack"]=i.ToString();
        source.GetAllItems().Add(item);
    }
    var saved=new ZPackage();source.Save(saved);view.state.Set(ZDOVars.s_items,saved.GetBase64());
    container.m_inventory=new("spire",null,width,height);
    var stale=bone.GetComponent<ItemDrop>().m_itemData.Clone();stale.m_customData["stack"]="stale";container.m_inventory.GetAllItems().Add(stale);
    void Destroy(){prefix.Invoke(null,new object[]{container});container.NotifyDestruction();}
    wear.m_onDestroyed=Destroy;ItemDrop.drops.Clear();
    view.peer=2;wear.Hammer();Destroy();
    Check(ItemDrop.drops.Count==0,"Non-owner emitted items");
    Check(view.state.GetString(ZDOVars.s_items)==saved.GetBase64(),"Non-owner changed saved inventory");
    view.peer=1;
    if(dismantle)wear.Hammer();else wear.ApplyDamage(1000);
    var expected=source.GetAllItems().Select(i=>(i.m_customData["stack"],i.m_dropPrefab.name,i.m_stack)).OrderBy(i=>i.Item1);
    var actual=ItemDrop.drops.Select(i=>(i.m_customData["stack"],i.m_dropPrefab.name,i.m_stack)).OrderBy(i=>i.Item1);
    Check(expected.SequenceEqual(actual),kind+" "+fill+" did not return exact contents");
    Check(container.GetInventory().GetAllItems().Count==0,"Inventory still has items");
    var after=new Inventory("",null,width,height);after.Load(new ZPackage(view.state.GetString(ZDOVars.s_items)));
    Check(after.GetAllItems().Count==0,"Reload resurrected items");
    Destroy();Check(ItemDrop.drops.Count==count,"Repeated callback duplicated loot");scenes++;
}
Console.WriteLine($"PASS {checks} destruction and recovery checks in {scenes} native method scenarios with simulated inventories and peers.");
