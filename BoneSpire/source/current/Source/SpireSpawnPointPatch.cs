using System;
using HarmonyLib;
using UnityEngine;

namespace GreyPoint.BoneSpire;

[HarmonyPatch(typeof(SpawnSystem), "IsSpawnPointGood", new Type[]
{
	typeof(SpawnSystem.SpawnData),
	typeof(Vector3)
}, new ArgumentType[]
{
	ArgumentType.Normal,
	ArgumentType.Ref
})]
internal static class SpireSpawnPointPatch
{
	private static void Postfix(SpawnSystem.SpawnData __0, ref Vector3 __1, ref bool __result)
	{
		if (__result && SpawnProtection.Reject(__0, __1))
		{
			__result = false;
		}
	}
}
