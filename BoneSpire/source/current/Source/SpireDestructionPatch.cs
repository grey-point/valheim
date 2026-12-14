using System;
using HarmonyLib;

namespace GreyPoint.BoneSpire;

[HarmonyPatch(typeof(Container), "OnDestroyed")]
internal static class SpireDestructionPatch
{
    private static readonly Func<Container,bool> Load = AccessTools.MethodDelegate<Func<Container,bool>>(AccessTools.Method(typeof(Container),"Load"));
    private static void Prefix(Container __instance)
    {
        if (!__instance.TryGetComponent<SpireBehaviour>(out _)) return;
        var view = __instance.GetComponent<ZNetView>();
        if (view == null || !view.IsValid() || !view.IsOwner()) return;
        Load(__instance);
        __instance.GetComponent<SpireMounts>()?.DropAll();
        // The original container method emits the bone stacks once and saves the empty inventory.
    }
}
