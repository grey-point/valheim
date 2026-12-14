using System.Collections.Generic;
using System.Linq;
using System.Reflection;
using System.Reflection.Emit;
using HarmonyLib;

namespace GreyPoint.BoneSpire;

[HarmonyPatch(typeof(InventoryGui), "UpdateContainer")]
internal static class SpireContainerRangePatch
{
    private static readonly FieldInfo CloseDistance = AccessTools.Field(typeof(InventoryGui), "m_autoCloseDistance");
    private static readonly FieldInfo Current = AccessTools.Field(typeof(InventoryGui), "m_currentContainer");
    private static readonly MethodInfo Adjust = AccessTools.Method(typeof(SpireAccess), nameof(SpireAccess.OpenContainerDistance));

    private static IEnumerable<CodeInstruction> Transpiler(IEnumerable<CodeInstruction> instructions)
    {
        var code = instructions.ToList();
        // The incoming stack holds the distance computed by Valheim or a wagon mod.
        // Intercept the comparison at its limit load and leave its distance call intact.
        int limit = -1;
        for (int i = 1; i < code.Count; i++)
        {
            if (code[i - 1].opcode != OpCodes.Ldarg_0 || !code[i].LoadsField(CloseDistance)) continue;
            if (limit >= 0) { limit = -1; break; }
            limit = i - 1;
        }
        if (limit < 0 || Current == null)
        {
            BoneSpirePlugin.Log?.LogWarning("Inventory range comparison could not be located. Open spire inventories will use the game's closing distance.");
            return code;
        }
        var loadGui = new CodeInstruction(OpCodes.Ldarg_0);
        loadGui.labels.AddRange(code[limit].labels);
        code[limit].labels.Clear();
        loadGui.blocks.AddRange(code[limit].blocks);
        code[limit].blocks.Clear();
        code.InsertRange(limit, new[] {
            loadGui,
            new CodeInstruction(OpCodes.Ldfld, Current),
            new CodeInstruction(OpCodes.Ldarg_1),
            new CodeInstruction(OpCodes.Call, Adjust)
        });
        return code;
    }
}
