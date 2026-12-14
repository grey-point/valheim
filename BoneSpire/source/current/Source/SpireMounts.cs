using System;
using HarmonyLib;
using UnityEngine;

namespace GreyPoint.BoneSpire;

public sealed class SpireMounts : MonoBehaviour
{
    public bool Trophy;
    public Transform[] Sockets;
    public GameObject EmptySkull;
    private const string Request = "GP_BS_MountOwner_v1";
    private ZNetView view;
    private Container container;
    private SpireBehaviour spire;
    private int[] itemKeys, versions;
    private string[] shown;
    private GameObject[] visuals;
    private uint lastData;
    private bool current, changing;
    private float nextRefresh, expires;
    private int pending = -1, expectedVersion;
    private string previousName;
    private ItemDrop.ItemData offered;
    private Player actor;

    private void Start() => Initialize();
    private bool Initialize()
    {
        if (view != null && itemKeys != null) return view.IsValid();
        view = GetComponent<ZNetView>();
        if (view == null || !view.IsValid() || Sockets == null || Sockets.Length == 0) return false;
        spire = GetComponent<SpireBehaviour>();
        container = GetComponent<Container>();
        itemKeys = new int[Sockets.Length]; versions = new int[Sockets.Length];
        shown = new string[Sockets.Length]; visuals = new GameObject[Sockets.Length];
        for (int i=0; i<Sockets.Length; i++)
        {
            itemKeys[i] = (Sockets[i].name + "_item_v1").GetStableHashCode();
            versions[i] = (Sockets[i].name + "_rev_v1").GetStableHashCode();
        }
        view.Register<int,int>(Request,RequestOwnership);
        return true;
    }

    private string StateAt(int slot) => view.GetZDO().GetString(itemKeys[slot],"");
    private string NameAt(int slot) => MountedItem.Name(StateAt(slot));
    private int VersionAt(int slot) => view.GetZDO().GetInt(versions[slot]);
    private int Nearest(Player player)
    {
        if (Trophy) return 0;
        var local = transform.InverseTransformPoint(player.transform.position);
        local.y = 0f;
        int nearest = 0;
        float best = float.NegativeInfinity;
        for (int i=0; i<Sockets.Length; i++)
        {
            var direction = transform.InverseTransformPoint(Sockets[i].position);
            direction.y = 0f;
            float dot = Vector3.Dot(local,direction.normalized);
            if (dot > best) { best = dot; nearest = i; }
        }
        return nearest;
    }
    private bool Accepts(ItemDrop.ItemData item) => item?.m_dropPrefab != null && item.m_shared != null &&
        (Trophy ? item.m_shared.m_itemType == ItemDrop.ItemData.ItemType.Trophy : Utils.GetPrefabName(item.m_dropPrefab) == "Lantern");

    internal bool Offer(Humanoid user, ItemDrop.ItemData item)
    {
        if (!Accepts(item)) return false;
        Begin(user,item);
        return true;
    }
    internal bool Take(Humanoid user)
    {
        if (!Initialize() || !(user is Player player) || player != Player.m_localPlayer) return false;
        if (NameAt(Nearest(player)).Length == 0) return false;
        Begin(player,null);
        return true;
    }
    private void Begin(Humanoid user, ItemDrop.ItemData item)
    {
        if (!Initialize() || !(user is Player player) || player != Player.m_localPlayer || pending >= 0 ||
            !SpireAccess.CanAimAt(spire,user) || !PrivateArea.CheckAccess(transform.position)) return;
        int slot = Nearest(player);
        var existing = NameAt(slot);
        if (item != null && existing.Length != 0) { player.Message(MessageHud.MessageType.Center,"This mount is occupied."); return; }
        if (item == null && existing.Length == 0) return;
        if (container.IsInUse()) { player.Message(MessageHud.MessageType.Center,"$msg_inuse"); return; }
        actor = player; pending = slot; offered = item; previousName = existing;
        expectedVersion = VersionAt(slot);
        expires = Time.unscaledTime + 3f;
        if (view.IsOwner()) Commit();
        else view.InvokeRPC(Request,slot,expectedVersion);
    }
    private void RequestOwnership(long sender,int slot,int version)
    {
        if (!view.IsValid() || !view.IsOwner() || changing || pending >= 0 || container.IsInUse() ||
            slot < 0 || slot >= Sockets.Length || VersionAt(slot) != version) return;
        var data = view.GetZDO();
        ZDOMan.instance.ForceSendZDO(sender,data.m_uid);
        data.SetOwner(sender);
    }
    private void Commit()
    {
        int slot = pending;
        var item = offered;
        var player = actor;
        pending = -1; offered = null; actor = null;
        if (slot < 0 || changing || !view.IsValid() || !view.IsOwner() || player == null || player != Player.m_localPlayer ||
            container.IsInUse() || VersionAt(slot) != expectedVersion || NameAt(slot) != previousName || Nearest(player) != slot ||
            !SpireAccess.CanAimAt(spire,player) || !PrivateArea.CheckAccess(transform.position)) return;
        changing = true;
        try
        {
            if (item == null) { Drop(slot,player.transform.position + Vector3.up*.5f); return; }
            var inventory = player.GetInventory();
            if (!Accepts(item) || item.m_stack <= 0 || !inventory.ContainsItem(item) || NameAt(slot).Length != 0) return;
            string payload = MountedItem.Pack(item);
            player.UnequipItem(item);
            inventory.RemoveOneItem(item);
            SetState(slot,payload);
        }
        finally { changing = false; }
    }
    private void SetState(int slot,string payload)
    {
        var data = view.GetZDO();
        data.Set(itemKeys[slot],payload);
        data.Set(versions[slot],unchecked(VersionAt(slot)+1));
        current = false;
        nextRefresh = 0;
    }
    private void Drop(int slot,Vector3 location)
    {
        string payload = StateAt(slot);
        if (payload.Length == 0) return;
        var item = MountedItem.Unpack(payload);
        if (item == null) { BoneSpirePlugin.Log.LogWarning("Unavailable mounted item: " + MountedItem.Name(payload)); return; }
        if (ItemDrop.DropItem(item,1,location,Quaternion.identity) != null) SetState(slot,"");
    }
    internal void DropAll()
    {
        if (!Initialize() || !view.IsOwner() || changing) return;
        changing = true;
        try
        {
            for (int i=0; i<Sockets.Length; i++)
            {
                var direction = Sockets[i].position - transform.position;
                direction.y = 0f;
                try { Drop(i,transform.position + direction.normalized*(Trophy ? .6f : 2.7f) + Vector3.up*.6f); }
                catch (Exception error) { BoneSpirePlugin.Log.LogWarning("Could not recover mounted item at " + Sockets[i].name + ": " + error.Message); }
            }
        }
        finally { changing = false; }
    }
    private void Update()
    {
        if (itemKeys == null || view == null || !view.IsValid()) return;
        if (pending >= 0)
        {
            if (Time.unscaledTime >= expires || actor != Player.m_localPlayer)
            {
                if (actor != null) actor.Message(MessageHud.MessageType.Center,"Mount unavailable. Try again.");
                pending = -1; offered = null; actor = null;
            }
            else if (view.IsOwner()) Commit();
        }
        if (Time.unscaledTime < nextRefresh || SystemInfo.graphicsDeviceType == UnityEngine.Rendering.GraphicsDeviceType.Null) return;
        nextRefresh = Time.unscaledTime + .35f;
        var data = view.GetZDO();
        if (current && lastData == data.DataRevision) return;
        current = true; lastData = data.DataRevision;
        for (int i=0; i<Sockets.Length; i++)
        {
            string payload = StateAt(i);
            if (shown[i] == payload) continue;
            shown[i] = payload;
            if (visuals[i] != null) Destroy(visuals[i]);
            visuals[i] = null;
            string name = MountedItem.Name(payload);
            if (Trophy && EmptySkull != null) EmptySkull.SetActive(name.Length == 0);
            if (name.Length == 0) continue;
            var item = MountedItem.Unpack(payload);
            if (item == null) continue;
            visuals[i] = Trophy ? MountVisual.Trophy(item.m_dropPrefab,item,Sockets[i]) : MountVisual.Lantern(item.m_dropPrefab,Sockets[i]);
        }
    }

    internal string Hover()
    {
        var player = Player.m_localPlayer;
        if (player == null || !Initialize()) return "";
        int slot = Nearest(player);
        string name = NameAt(slot), info = "";
        if (!Trophy)
        {
            int occupied = 0;
            for (int i=0; i<Sockets.Length; i++) if (NameAt(i).Length != 0) occupied++;
            info = "\nLanterns: " + occupied + "/" + Sockets.Length + " posts occupied";
        }
        if (!PrivateArea.CheckAccess(transform.position,0f,false)) return info;
        if (Trophy && name.Length != 0)
        {
            var item = ObjectDB.instance.GetItemPrefab(name)?.GetComponent<ItemDrop>();
            if (item != null) info += "\n" + Localization.instance.Localize(item.m_itemData.m_shared.m_name);
        }
        string action = name.Length != 0 ? "[$KEY_AltPlace + $KEY_Use] " + (Trophy ? "Remove trophy" : "Remove lantern") :
            (Trophy ? "Use a trophy from your hotbar" : "Use a Dvergr lantern from your hotbar");
        return info + "\n" + Localization.instance.Localize((Trophy ? "" : "Post " + (slot+1) + " · ") + action);
    }
}

[HarmonyPatch(typeof(Container),"UseItem")]
internal static class SpireMountOfferPatch
{
    private static bool Prefix(Container __instance, Humanoid __0, ItemDrop.ItemData __1, ref bool __result)
    {
        if (!__instance.TryGetComponent<SpireMounts>(out var mounts) || !mounts.Offer(__0,__1)) return true;
        __result = true; return false;
    }
}
[HarmonyPatch(typeof(Container),"Interact")]
internal static class SpireMountTakePatch
{
    private static bool Prefix(Container __instance, Humanoid __0, bool __1, bool __2, ref bool __result)
    {
        if (__1 || !__2 || !__instance.TryGetComponent<SpireMounts>(out var mounts) || !mounts.Take(__0)) return true;
        __result = true; return false;
    }
}
