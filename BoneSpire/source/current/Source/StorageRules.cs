using System;
using System.Collections.Generic;
using System.Linq;
using System.Reflection;
using System.Runtime.CompilerServices;
using HarmonyLib;
using UnityEngine;

namespace GreyPoint.BoneSpire
{
    internal static class StorageRules
    {
        private sealed class State { public State() { } public SpireBehaviour Spire; public int Loading; public bool Repacking; }
        private static readonly ConditionalWeakTable<Inventory, State> States = new ConditionalWeakTable<Inventory, State>();
        private static readonly FieldInfo WidthField = AccessTools.Field(typeof(Inventory), "m_width");
        private static readonly FieldInfo HeightField = AccessTools.Field(typeof(Inventory), "m_height");
        internal static int BoneStackSize()
        {
            var prefab = ObjectDB.instance != null ? ObjectDB.instance.GetItemPrefab("BoneFragments") : null;
            return prefab != null ? Math.Max(1, prefab.GetComponent<ItemDrop>().m_itemData.m_shared.m_maxStackSize) : 50;
        }
        internal static bool IsSpire(Inventory inv) => inv!=null && States.TryGetValue(inv,out var state) && state.Spire!=null && state.Loading==0;
        internal static bool IsRecovering(Inventory inv) => inv != null && States.TryGetValue(inv, out var state) && state.Spire != null &&
            inv.GetAllItems().Count > SpireRules.Width(state.Spire.IsGreater) * SpireRules.Rows(state.Spire.IsGreater);
        internal static void PrepareLoad(Container container)
        {
            var spire = container.GetComponent<SpireBehaviour>(); var inv = container.GetInventory();
            if (spire == null || inv == null) return;
            Track(inv, spire);
            // Accept every historic grid, including a previous recovery save with all
            // 120 stacks laid out in the narrower columns. Repack after native Load.
            WidthField.SetValue(inv, Math.Max(8, inv.GetWidth()));
            HeightField.SetValue(inv, Math.Max(SpireRules.RecoveryRows(false, 120), inv.GetHeight()));
        }
        internal static void Repack(Inventory inv, bool notify)
        {
            if (inv == null || !States.TryGetValue(inv, out var state) || state.Spire == null || state.Loading > 0 || state.Repacking) return;
            state.Repacking = true;
            try
            {
                int width = SpireRules.Width(state.Spire.IsGreater);
                var items = inv.GetAllItems().OrderBy(i => i.m_gridPos.y).ThenBy(i => i.m_gridPos.x).ToArray();
                int neededRows = SpireRules.RecoveryRows(state.Spire.IsGreater, items.Length);
                WidthField.SetValue(inv, width); HeightField.SetValue(inv, neededRows);
                // Leave valid layouts alone. Reflow only when an old coordinate
                // would be inaccessible after the resize, or overlaps another.
                var occupied = new HashSet<long>();
                bool needsReflow = items.Any(i => i.m_gridPos.x < 0 || i.m_gridPos.x >= width || i.m_gridPos.y < 0 || i.m_gridPos.y >= neededRows ||
                    !occupied.Add((long)i.m_gridPos.y * width + i.m_gridPos.x));
                if (!needsReflow) return;
                bool moved = false;
                for (int i = 0; i < items.Length; i++)
                {
                    var pos = new Vector2i(i % width, i / width);
                    if (items[i].m_gridPos.x != pos.x || items[i].m_gridPos.y != pos.y) { items[i].m_gridPos = pos; moved = true; }
                }
                if (moved && notify) inv.m_onChanged?.Invoke();
            }
            finally { state.Repacking = false; }
        }
        internal static void Track(Inventory inv, SpireBehaviour spire) => States.GetOrCreateValue(inv).Spire = spire;
        internal static void Untrack(Inventory inv) { if (States.TryGetValue(inv, out var s)) s.Spire = null; }
        internal static bool IsLoading(Inventory inv) => inv != null && States.TryGetValue(inv, out var state) && state.Loading > 0;
        internal static void BeginLoad(Inventory inv) => States.GetOrCreateValue(inv).Loading++;
        internal static void EndLoad(Inventory inv) { if (States.TryGetValue(inv, out var s)) s.Loading = Math.Max(0, s.Loading - 1); }
        internal static bool IsBone(ItemDrop.ItemData item)
        {
            if (item == null) return false;
            return item.m_dropPrefab != null ? Utils.GetPrefabName(item.m_dropPrefab) == "BoneFragments"
                : item.m_shared != null && item.m_shared.m_name == "$item_bonefragments";
        }
        internal static int Count(Inventory inv)
        {
            long count = 0;
            if (inv != null) foreach (var item in inv.GetAllItems()) if (IsBone(item)) count += Math.Max(0, item.m_stack);
            return (int)Math.Min(int.MaxValue, count);
        }
        internal static bool Allows(Inventory inv, ItemDrop.ItemData item, int amount)
        {
            if (inv == null || !States.TryGetValue(inv, out var s) || s.Spire == null || s.Loading > 0) return true;
            // Rearranging items already inside must remain possible, including
            // foreign items recovered from an older prototype save.
            if (item != null && inv.ContainsItem(item)) return true;
            if (IsRecovering(inv)) return false;
            return SpireRules.CanDeposit(IsBone(item), Count(inv), amount < 0 ? item?.m_stack ?? 0 : amount, s.Spire.Capacity);
        }
        internal static bool CheckArgs(Inventory inv, object[] args)
        {
            var item = args[0] as ItemDrop.ItemData;
            if (args[0] is GameObject prefab) item = prefab.GetComponent<ItemDrop>()?.m_itemData;
            int amount = args.Length > 1 && args[1] is int count ? count : -1;
            return Allows(inv, item, amount);
        }
    }

    [HarmonyPatch(typeof(Container), "Load")]
    internal static class BoneContainerResizePatch
    {
        private static void Prefix(Container __instance) => StorageRules.PrepareLoad(__instance);
        private static void Postfix(Container __instance)
        {
            if (__instance.GetComponent<SpireBehaviour>() == null) return;
            var view = __instance.GetComponent<ZNetView>();
            StorageRules.Repack(__instance.GetInventory(), view != null && view.IsValid() && view.IsOwner());
        }
    }

    // These guards return before vanilla mutates either inventory. The original
    // transfer, persistence and network methods still perform successful moves.
    [HarmonyPatch]
    internal static class BoneInventoryAddPatch
    {
        private static IEnumerable<MethodBase> TargetMethods() => typeof(Inventory).GetMethods(AccessTools.all)
            .Where(m => (m.Name == "AddItem" || m.Name == "CanAddItem") && m.ReturnType == typeof(bool)
                && m.GetParameters().Length > 0 && (m.GetParameters()[0].ParameterType == typeof(ItemDrop.ItemData)
                    || m.GetParameters()[0].ParameterType == typeof(GameObject)));
        private static bool Prefix(Inventory __instance, object[] __args, ref bool __result)
        {
            if (StorageRules.CheckArgs(__instance, __args)) return true;
            __result = false; return false;
        }
    }

    [HarmonyPatch(typeof(Inventory), nameof(Inventory.MoveItemToThis), new[] { typeof(Inventory), typeof(ItemDrop.ItemData) })]
    internal static class BoneInventoryMovePatch
    {
        private static bool Prefix(Inventory __instance, Inventory __0, ItemDrop.ItemData __1)
            => ReferenceEquals(__instance, __0) || StorageRules.Allows(__instance, __1, -1);
    }

    [HarmonyPatch(typeof(Inventory), nameof(Inventory.MoveItemToThis), new[] { typeof(Inventory), typeof(ItemDrop.ItemData), typeof(int), typeof(int), typeof(int) })]
    internal static class BoneInventoryMoveAtPatch
    {
        private static bool Prefix(Inventory __instance, Inventory __0, ItemDrop.ItemData __1, int __2, ref bool __result)
        {
            if (ReferenceEquals(__instance, __0) || StorageRules.Allows(__instance, __1, __2)) return true;
            __result = false; return false;
        }
    }

    [HarmonyPatch(typeof(InventoryGrid), nameof(InventoryGrid.DropItem))]
    internal static class BoneInventoryDropPatch
    {
        private static bool Prefix(InventoryGrid __instance, Inventory __0, ItemDrop.ItemData __1, int __2, Vector2i __3, ref bool __result)
        {
            var target = __instance.GetInventory();
            // Reject a reverse swap before the game removes either stack.
            if (!ReferenceEquals(target,__0) && StorageRules.IsSpire(__0) && target!=null && __1!=null && __2==__1.m_stack)
            {
                var other=target.GetItemAt(__3.x,__3.y);
                if(other!=null && (!StorageRules.IsBone(other)||!StorageRules.IsBone(__1)))
                {
                    Player.m_localPlayer?.Message(MessageHud.MessageType.Center,"Move the stack to an empty slot.");
                    __result=false;
                    return false;
                }
            }
            if (ReferenceEquals(target, __0) || StorageRules.Allows(target, __1, __2)) return true;
            Player.m_localPlayer?.Message(MessageHud.MessageType.Center,
                StorageRules.IsBone(__1) ? "Bone storage is full. Split the stack to fit the remaining capacity." : "Bone Spires only accept Bone Fragments.");
            __result = false; return false;
        }
    }

    [HarmonyPatch]
    internal static class BoneInventoryLoadPatch
    {
        private static IEnumerable<MethodBase> TargetMethods() => typeof(Inventory).GetMethods(AccessTools.all).Where(m => m.Name == "Load");
        private static void Prefix(Inventory __instance) => StorageRules.BeginLoad(__instance);
        private static void Finalizer(Inventory __instance) => StorageRules.EndLoad(__instance);
    }
}
