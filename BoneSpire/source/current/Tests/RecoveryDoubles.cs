using GreyPoint.BoneSpire;
using UnityEngine;
public static class ZDOVars { public const int s_items=1,s_health=2,s_support=3; }
public partial class Container
{
    private ZNetView m_nview=>GetComponent<ZNetView>();
    public Inventory m_inventory;
    private bool m_loading;
    public bool Loading=>m_loading;
    private uint m_lastRevision=uint.MaxValue;
    private bool m_inUse=false;
    private void UpdateRows() => typeof(Inventory).GetField("m_height",System.Reflection.BindingFlags.NonPublic|System.Reflection.BindingFlags.Instance).SetValue(m_inventory,Math.Max(m_inventory.GetHeight(),m_inventory.GetAllItems().Select(i=>i.m_gridPos.y+1).DefaultIfEmpty().Max()));
    public GameObject m_destroyedLootPrefab;
    public Inventory GetInventory()=>m_inventory;
    public bool Load()
    {
        StorageRules.PrepareLoad(this);
        bool changed=LoadNative();
        StorageRules.Repack(m_inventory,m_nview.IsOwner());
        return changed;
    }
    public void NotifyDestruction()=>OnDestroyed();
    private void DropAllItems(GameObject obj)=>throw new Exception("Unexpected overflow chest");
}
public partial class WearNTear:Component
{
    private ZNetView m_nview=>GetComponent<ZNetView>();
    private float m_health=50,m_support,m_destroyNoise=0;
    public float Support=>m_support;
    private bool m_autoCreateFragments=false;
    private Piece m_piece=new();
    private EffectList m_destroyedEffect=new();
    public Action m_onDestroyed;
    public void Hammer()=>RPC_Remove(1,false);
    private void ClearCachedSupport() {}
}
public class InventoryGrid {public Inventory GetInventory()=>null; public bool DropItem(Inventory i,ItemDrop.ItemData v,int a,Vector2i p)=>true;}
public struct ZDOID {public static ZDOID None=>default;}
public class Attacker {public ZDOID GetZDOID()=>default;}
public class HitData {public Attacker GetAttacker()=>null;public enum HitType {CinderFire} public HitType m_hitType;}
public class Game {public static Game instance;public void RemoveCustomSpawnPoint(Vector3 p) {}}
public class Bed:Component {public Vector3 GetSpawnPoint()=>default;}
public static class Terminal {public static bool m_showTests=false;public static Dictionary<string,int> m_testList=new();public static void Log(string s) {}}
public class EffectList {public void Create(Vector3 p,Quaternion r,Transform t,float a,int b,ZDOID c) {}}
public class Piece:Component {public void DropResources(HitData hit) {}}
public class ZNetScene {public static ZNetScene instance=new();public void Destroy(GameObject obj) {}}
