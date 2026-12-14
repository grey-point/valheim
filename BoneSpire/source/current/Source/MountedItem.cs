namespace GreyPoint.BoneSpire;

// Each attachment uses one versioned native inventory payload, including item-specific metadata.
internal static class MountedItem
{
    internal static string Name(string payload)
    {
        if (string.IsNullOrEmpty(payload)) return "";
        int split = payload.IndexOf('\n');
        return split > 0 ? payload.Substring(0,split) : "";
    }
    internal static string Pack(ItemDrop.ItemData original)
    {
        var item = original.Clone();
        item.m_stack = 1; item.m_equipped = false; item.m_gridPos = new Vector2i(0,0);
        var slot = new Inventory("Spire mount",null,1,1);
        slot.GetAllItems().Add(item);
        var package = new ZPackage();
        slot.Save(package);
        return Utils.GetPrefabName(item.m_dropPrefab) + "\n" + package.GetBase64();
    }
    internal static ItemDrop.ItemData Unpack(string payload)
    {
        string name = Name(payload);
        if (name.Length == 0) return null;
        var slot = new Inventory("Spire mount",null,1,1);
        slot.Load(new ZPackage(payload.Substring(name.Length+1)));
        var items = slot.GetAllItems();
        if (items.Count != 1 || items[0].m_stack != 1 || items[0].m_dropPrefab == null ||
            Utils.GetPrefabName(items[0].m_dropPrefab) != name) return null;
        return items[0];
    }
}
