using GreyPoint.BoneSpire;
using UnityEngine;
int checks=0;
void Check(bool pass,string message){if(!pass)throw new Exception(message);checks++;}
var bone=new GameObject("BoneFragments");var drop=new ItemDrop();bone.Components.Add(drop);drop.m_itemData.m_shared.m_maxStackSize=50;
ObjectDB.instance=new ObjectDB{Bone=bone};
ItemDrop.ItemData Item(int x,int y,int amount=50,bool isBone=true)=>new(){m_dropPrefab=isBone?bone:new GameObject("Wood"),m_stack=amount,m_gridPos=new Vector2i(x,y)};
foreach (bool greater in new[] { false, true })
{
    int width = SpireRules.Width(greater), rows = SpireRules.Rows(greater), capacity = width * rows;
    foreach (var dimensions in new[] { (3, 2), (4, 3), (8, 4), (7, 3), (8, 15), (3, 40), (2, 60), (6, 20) })
    {
        var inv = new Inventory(width, rows);
        var spire = new SpireBehaviour { IsGreater = greater };
        var container = new Container(inv);
        container.Components.Add(spire);
        StorageRules.PrepareLoad(container);
        StorageRules.BeginLoad(inv);
        Check(inv.GetWidth() >= dimensions.Item1 && inv.GetHeight() >= dimensions.Item2, "All saved coordinates readable during load");
        for (int y=0; y<dimensions.Item2; y++)
            for (int x=0; x<dimensions.Item1; x++) inv.Items.Add(Item(x, y));
        inv.Items[0] = Item(0, 0, 3, false);
        Check(StorageRules.Allows(inv, inv.Items[0], 3), "Foreign legacy items may load");
        var originals = inv.Items.ToArray();
        StorageRules.Repack(inv, true);
        Check(inv.GetWidth() >= 8, "No resize in the middle of native load");
        StorageRules.EndLoad(inv);
        int notifications = 0;
        inv.m_onChanged = () => { notifications++; StorageRules.Repack(inv, true); };
        StorageRules.Repack(inv, true);
        Check(notifications <= 1, "Bounded repack notification");
        Check(inv.GetWidth()==width && inv.GetHeight()==SpireRules.RecoveryRows(greater, originals.Length), "Recovery grid has space for every stack");
        Check(inv.Items.SequenceEqual(originals) && StorageRules.Count(inv)==(originals.Length-1)*50, "All items and fragment counts survive migration");
        Check(inv.Items.All(i=>i.m_gridPos.x>=0 && i.m_gridPos.x<width && i.m_gridPos.y>=0 && i.m_gridPos.y<inv.GetHeight()), "All stacks in bounds");
        Check(inv.Items.Select(i=>(i.m_gridPos.x,i.m_gridPos.y)).Distinct().Count()==originals.Length, "No overlapping stacks");
        if (originals.Length > capacity)
        {
            Check(StorageRules.IsRecovering(inv) && !StorageRules.Allows(inv, Item(0,0,1), 1), "Recovery accepts withdrawals and blocks fresh deposits");
            inv.Items.RemoveRange(capacity, inv.Items.Count-capacity);
        }
        StorageRules.Repack(inv,true);
        Check(inv.GetHeight()==rows && !StorageRules.IsRecovering(inv), "Grid contracts after excess withdrawn");
        inv.Items.RemoveAt(0);
        Check(StorageRules.Allows(inv, Item(0,0), 50), "Fresh deposit permitted once space available");
        Check(!StorageRules.Allows(inv, Item(0,0,1,false),1), "Foreign deposit blocked");
    }
}
var normal = new Inventory(2,2);
var normalSpire = new SpireBehaviour();
StorageRules.Track(normal,normalSpire);
normal.Items.Add(Item(1,1,50));
normal.Items.Add(Item(0,0,50));
StorageRules.Repack(normal,true);
Check(normal.Items[0].m_gridPos.x==1 && normal.Items[0].m_gridPos.y==1, "Player layout preserved");
int stage = SpireRules.Stage(StorageRules.Count(normal),false,normalSpire.Capacity);
normal.Items.Clear();
for (int i=0;i<4;i++) normal.Items.Add(Item(i%2,i/2,25));
Check(SpireRules.Stage(StorageRules.Count(normal),false,normalSpire.Capacity)==stage && stage==10, "Different number of occupied slots, same growth");
Check(SpireRules.LesserBonus(StorageRules.Count(normal),normalSpire.Capacity)==2.5f, "Half-filled Lesser provides 2.5m");
normal.Items.Clear();normal.Items.Add(Item(0,0,int.MaxValue));normal.Items.Add(Item(1,0,int.MaxValue));
Check(StorageRules.Count(normal)==int.MaxValue && !StorageRules.Allows(normal,Item(0,0,1),1), "Integer overflow cannot bypass capacity");
drop.m_itemData.m_shared.m_maxStackSize=100;
Check(normalSpire.Capacity==400 && SpireRules.Capacity(true,100)==1800, "Modified stack size supported");
StorageRules.Untrack(normal);
Check(StorageRules.Allows(normal,Item(0,0,1,false),1), "Vanilla inventory unaffected");
{
 var origin=new Inventory(2,2);var pack=new Inventory(5,2);
 StorageRules.Track(origin,new SpireBehaviour());
 var stack=Item(0,0);origin.Items.Add(stack);pack.Items.Add(Item(1,0,2,false));
 var hook=typeof(BoneInventoryDropPatch).GetMethod("Prefix",System.Reflection.BindingFlags.Static|System.Reflection.BindingFlags.NonPublic);
 bool Allow(Inventory from,int x)=>(bool)hook.Invoke(null,new object[]{new InventoryGrid{Target=pack},from,stack,50,new Vector2i(x,0),false});
 Check(!Allow(origin,1),"Block reverse swaps onto wood");
 Check(Allow(origin,2),"Permit withdrawal into a free slot");
 Check(Allow(new Inventory(2,2),1),"Vanilla containers unaffected");
 Check(origin.Items.Single()==stack && stack.m_stack==50 && pack.Items.Single().m_stack==2,"No stack loss");
}
Console.WriteLine($"PASS {checks} storage checks.");

namespace UnityEngine
{
 public class Component {public List<object> Components=new();public T GetComponent<T>()where T:class=>Components.OfType<T>().FirstOrDefault();}
 public class GameObject:Component {public string name;public GameObject(string n){name=n;}}
}
namespace GreyPoint.BoneSpire
{
 public class SpireBehaviour:Component {public bool IsGreater;public int Capacity=>SpireRules.Capacity(IsGreater,StorageRules.BoneStackSize());}
}
public struct Vector2i{public int x,y;public Vector2i(int a,int b){x=a;y=b;}}
public class ItemDrop:Component
{
 public ItemData m_itemData=new();
 public class SharedData{public string m_name="$item_bonefragments";public int m_maxStackSize=50;}
 public class ItemData{public GameObject m_dropPrefab;public SharedData m_shared=new();public int m_stack;public Vector2i m_gridPos;}
}
public class Inventory
{
 private int m_width,m_height;public List<ItemDrop.ItemData> Items=new();public Action m_onChanged;
 public Inventory(int w,int h){m_width=w;m_height=h;}public int GetWidth()=>m_width;public int GetHeight()=>m_height;
 public ItemDrop.ItemData GetItemAt(int x,int y)=>GetAllItems().Find(i=>i.m_gridPos.x==x && i.m_gridPos.y==y);
    public List<ItemDrop.ItemData> GetAllItems()=>Items;public bool ContainsItem(ItemDrop.ItemData item)=>Items.Contains(item);
 public bool MoveItemToThis(Inventory source,ItemDrop.ItemData item)=>true;
 public bool MoveItemToThis(Inventory source,ItemDrop.ItemData item,int amount,int x,int y)=>true;
 public void Load(){}
}
public class Container:Component{Inventory inv;public Container(Inventory i){inv=i;}public Inventory GetInventory()=>inv;public bool Load()=>true;}
public class ZNetView:Component{public bool IsValid()=>true;public bool IsOwner()=>true;}
public class ObjectDB{public static ObjectDB instance;public GameObject Bone;public GameObject GetItemPrefab(string name)=>Bone;}
public static class Utils{public static string GetPrefabName(GameObject obj)=>obj.name;}
public class InventoryGrid{public Inventory Target;public Inventory GetInventory()=>Target;public bool DropItem(Inventory inv,ItemDrop.ItemData item,int amount,Vector2i pos)=>true;}
public class Player{public static Player m_localPlayer;public void Message(MessageHud.MessageType type,string message){}}
public class MessageHud{public enum MessageType{Center}}
