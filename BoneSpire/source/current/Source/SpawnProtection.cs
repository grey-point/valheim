using System;
using System.Collections.Generic;
using System.Reflection;
using HarmonyLib;
using UnityEngine;

namespace GreyPoint.BoneSpire;

internal static class SpawnProtection
{
	internal sealed class Zone
	{
		public ZDO Id;

		public Vector3 Position;

		public float Radius;
	}

	private sealed class Contributor
	{
		public Vector3 Position;

		public float Bonus;
	}

	private static readonly FieldInfo ObjectsField = AccessTools.Field(typeof(ZDOMan), "m_objectsByID");

	private static readonly int GreaterHash = "gp_bonespire_greater".GetStableHashCode();

	private static readonly int TrophyHash = "gp_bonespire_lesser_trophy".GetStableHashCode();
	private static readonly int LesserHash = "gp_bonespire_lesser".GetStableHashCode();

	private static readonly List<Zone> Zones = new List<Zone>();

	private static readonly List<Contributor> Lesser = new List<Contributor>();

	private static ZDOMan _world;

	private static float _nextRefresh;

	private static bool _warned;

	internal static void ValidateApi()
	{
		if (ObjectsField == null || ObjectsField.FieldType != typeof(Dictionary<ZDOID, ZDO>))
		{
			throw new MissingFieldException("ZDOMan.m_objectsByID contract changed; update Bone Spire for this game version.");
		}
		if (AccessTools.Method(typeof(SpawnSystem), "IsSpawnPointGood", new Type[2]
		{
			typeof(SpawnSystem.SpawnData),
			typeof(Vector3).MakeByRefType()
		}) == null || AccessTools.Method(typeof(SpawnSystem), "Spawn", new Type[3]
		{
			typeof(SpawnSystem.SpawnData),
			typeof(Vector3),
			typeof(bool)
		}) == null)
		{
			throw new MissingMethodException("SpawnSystem hook signatures changed.");
		}
	}

	internal static void Reset()
	{
		_world = null;
		Zones.Clear();
		Lesser.Clear();
		_nextRefresh = 0f;
		_warned = false;
	}

	internal static void Invalidate()
	{
		_nextRefresh = 0f;
	}

	private static void Refresh()
	{
		ZDOMan instance = ZDOMan.instance;
		if (instance != _world)
		{
			Reset();
			_world = instance;
		}
		if (instance == null || Time.time < _nextRefresh)
		{
			return;
		}
		_nextRefresh = Time.time + 2f;
		Zones.Clear();
		Lesser.Clear();
		try
		{
			foreach (ZDO value in ((Dictionary<ZDOID, ZDO>)ObjectsField.GetValue(instance)).Values)
			{
				if (value == null)
				{
					continue;
				}
				int prefab = value.GetPrefab();
				if (prefab == GreaterHash)
				{
					Zones.Add(new Zone
					{
						Id = value,
						Position = value.GetPosition()
					});
				}
				else if (prefab == LesserHash || prefab == TrophyHash)
				{
					float num = SpireRules.LesserBonus(value.GetInt(SpireBehaviour.CountKey), SpireRules.Capacity(greater: false, StorageRules.BoneStackSize()));
					if (num > 0f)
					{
						Lesser.Add(new Contributor
						{
							Position = value.GetPosition(),
							Bonus = num
						});
					}
				}
			}
			foreach (Zone zone in Zones)
			{
				zone.Radius = SpireRules.Radius(zone.Id.GetInt(SpireBehaviour.CountKey), SpireRules.Capacity(greater: true, StorageRules.BoneStackSize()), SumBonuses(zone.Position));
			}
		}
		catch (Exception ex)
		{
			Zones.Clear();
			Lesser.Clear();
			if (!_warned)
			{
				_warned = true;
				BoneSpirePlugin.Log.LogError("Spawn protection index failed: " + ex);
			}
		}
	}

	private static float SumBonuses(Vector3 center)
	{
		double num = 0;
		foreach (Contributor item in Lesser)
		{
			if (SpireRules.Within(center.x, center.z, item.Position.x, item.Position.z, SpireRules.LinkRadius))
			{
				num += item.Bonus;
			}
		}
		return (float)Math.Min(float.MaxValue, num);
	}

	internal static float BonusAt(Vector3 center)
	{
		Refresh();
		return SumBonuses(center);
	}

	internal static IReadOnlyList<Zone> CurrentZones()
	{
		Refresh();
		return Zones;
	}

	internal static bool HasGreaterAt(Vector3 position)
	{
		Refresh();
		foreach (Zone zone in Zones)
		{
			if (SpireRules.Within(zone.Position.x, zone.Position.z, position.x, position.z, SpireRules.LinkRadius))
			{
				return true;
			}
		}
		return false;
	}

	internal static bool IsProtected(Vector3 position)
	{
		Refresh();
		foreach (Zone zone in Zones)
		{
			if (zone.Radius > 0f && SpireRules.Within(zone.Position.x, zone.Position.z, position.x, position.z, zone.Radius))
			{
				return true;
			}
		}
		return false;
	}

	internal static bool IsHostile(GameObject prefab)
	{
		Character character = ((prefab != null) ? prefab.GetComponent<Character>() : null);
		if (character == null)
		{
			return false;
		}
		switch (prefab.name)
        {
            case "Boar": case "Deer": case "Neck": case "Hare": return false;
        }
		switch (character.m_faction)
		{
			case Character.Faction.Players:
			case Character.Faction.AnimalsVeg:
			case Character.Faction.Dverger:
			case Character.Faction.PlayerSpawned:
			case Character.Faction.TrainingDummy: return false;
			default: return true;
		}
	}

	internal static bool Reject(SpawnSystem.SpawnData spawn, Vector3 position, bool raid = false)
	{
		if (spawn == null)
		{
			return false;
		}
		bool flag = IsHostile(spawn.m_prefab);
		if (!flag && !raid)
		{
			return false;
		}
		return SpireRules.ShouldSuppressSpawn(IsProtected(position), flag, raid);
	}
}
