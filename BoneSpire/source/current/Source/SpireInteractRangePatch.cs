using HarmonyLib;

namespace GreyPoint.BoneSpire;

[HarmonyPatch(typeof(Container), "Interact")]
internal static class SpireInteractRangePatch
{
	private static bool Prefix(Container __instance, Humanoid __0, ref bool __result)
	{
		SpireBehaviour component = __instance.GetComponent<SpireBehaviour>();
		if (component == null || SpireAccess.CanAimAt(component, __0))
		{
			return true;
		}
		__result = false;
		return false;
	}
}
