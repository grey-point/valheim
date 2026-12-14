using System;
using HarmonyLib;
using UnityEngine;

namespace GreyPoint.BoneSpire;

[HarmonyPatch(typeof(SpawnSystem), "Spawn", new Type[]
{
	typeof(SpawnSystem.SpawnData),
	typeof(Vector3),
	typeof(bool)
})]
internal static class SpireSpawnPatch
{
	private static bool Prefix(SpawnSystem.SpawnData __0, Vector3 __1, bool __2)
	{
		return !SpawnProtection.Reject(__0, __1, __2);
	}
}
