using HarmonyLib;

namespace GreyPoint.BoneSpire;

[HarmonyPatch(typeof(Container), "GetHoverText")]
internal static class SpireHoverPatch
{
	private static void Postfix(Container __instance, ref string __result)
	{
		SpireBehaviour component = __instance.GetComponent<SpireBehaviour>();
		if (component != null)
		{
			__result = (SpireAccess.CanAimAt(component, Player.m_localPlayer) ? (__result + component.Status()) : string.Empty);
		}
	}
}
