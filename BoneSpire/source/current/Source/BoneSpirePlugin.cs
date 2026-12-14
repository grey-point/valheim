using System;
using System.IO;
using BepInEx;
using BepInEx.Logging;
using HarmonyLib;
using Jotunn.Configs;
using Jotunn.Entities;
using Jotunn.Managers;
using Jotunn.Utils;
using UnityEngine;

namespace GreyPoint.BoneSpire;

[BepInPlugin(BoneSpirePlugin.Guid, "Bone Spire", BoneSpirePlugin.Version)]
[BepInDependency("com.jotunn.jotunn", "2.30.2")]
[NetworkCompatibility(CompatibilityLevel.EveryoneMustHaveMod, VersionStrictness.Patch)]
public sealed class BoneSpirePlugin : BaseUnityPlugin
{
	public const string Guid = "greypoint.bonespire";

	public const string Version = "0.1.9";

	public const string GreaterName = "gp_bonespire_greater";

	public const string LesserName = "gp_bonespire_lesser";

	public const string TrophyName = "gp_bonespire_lesser_trophy";
	internal static ManualLogSource Log;

	internal static string AssetDirectory;

	internal static Material[] Palette;

	private Harmony _harmony;
	private SpireConfig _config;

	private void Awake()
	{
		Log = base.Logger;
		AssetDirectory = Path.Combine(Path.GetDirectoryName(base.Info.Location), "Assets");
		try
		{
			_config = new SpireConfig(Config);
			SpawnProtection.ValidateApi();
			_harmony = new Harmony("greypoint.bonespire");
			_harmony.PatchAll(typeof(BoneSpirePlugin).Assembly);
			PrefabManager.OnVanillaPrefabsAvailable += Register;
			Log.LogInfo("Bone Spire 0.1.9: hooks installed; waiting for vanilla prefabs");
		}
		catch (Exception ex)
		{
			_harmony?.UnpatchSelf();
			Log.LogError("Bone Spire initialization failed. No spires registered. " + ex);
		}
	}

	private void Update() => BoneMesh.AdvanceLoading();

	private void OnDestroy()
	{
		PrefabManager.OnVanillaPrefabsAvailable -= Register;
		_harmony?.UnpatchSelf();
		_config?.Dispose();
		SpireAtmosphere.Reset();
		MountVisual.Dispose();
		SpireThumbnail.Dispose();
		BoneMesh.Dispose();
		if (Palette != null)
		{
			Material[] palette = Palette;
			foreach (Material material in palette)
			{
				if (material != null)
				{
					UnityEngine.Object.Destroy(material);
				}
			}
		}
		SpawnProtection.Reset();
	}

	private void Register()
	{
		PrefabManager.OnVanillaPrefabsAvailable -= Register;
        var registered = new System.Collections.Generic.List<CustomPiece>();
        try
        {
            Palette = BoneMesh.BuildPalette();
            foreach (var piece in new[] { CreatePiece(true), CreatePiece(false), CreatePiece(false, true) })
            {
                if (!piece.IsValid() || !PieceManager.Instance.AddPiece(piece))
                    throw new InvalidOperationException("Failed to register " + piece.PiecePrefab.name);
                registered.Add(piece);
            }
            gameObject.AddComponent<SpireCoverage>();
            Log.LogInfo("Registered all three Bone Spires.");
        }
        catch (Exception ex)
        {
            foreach (var piece in registered) PieceManager.Instance.RemovePiece(piece);
            Log.LogError("Bone Spire registration failed. " + ex);
        }
    }

    private static CustomPiece CreatePiece(bool greater, bool trophy = false)
    {
        string text = greater ? GreaterName : trophy ? TrophyName : LesserName;
        string text2 = greater ? "Greater Bone Spire" : trophy ? "Lesser Trophy Spire" : "Lesser Bone Spire";
		PieceConfig pieceConfig = new PieceConfig();
		pieceConfig.Name = text2;
		pieceConfig.Description = greater ? "Store Bone Fragments to expand protection against hostile spawns." :
            trophy ? "Mount a trophy and extend the protection of nearby Greater Spires." :
            "Store Bone Fragments to extend the protection of nearby Greater Spires.";
		pieceConfig.PieceTable = "Hammer";
		pieceConfig.Category = "Misc";
		pieceConfig.Usage = new string[2] { "Misc", "Storage" };
		pieceConfig.AddRequirement("RoundLog", greater ? 28 : 3);
		CustomPiece customPiece = new CustomPiece(text, "piece_chest_wood", pieceConfig);
		GameObject piecePrefab = customPiece.PiecePrefab;
		if (piecePrefab == null)
		{
			throw new InvalidOperationException("Failed to clone chest for " + text);
		}
		Container component = piecePrefab.GetComponent<Container>();
		WearNTear component2 = piecePrefab.GetComponent<WearNTear>();
		ZNetView component3 = piecePrefab.GetComponent<ZNetView>();
		if (component == null || component2 == null || component3 == null)
		{
			throw new InvalidOperationException("Chest components missing");
		}
		component.m_name = text2;
		component.m_width = SpireRules.Width(greater);
		component.m_height = SpireRules.Rows(greater);
		component.m_privacy = Container.PrivacySetting.Public;
		component.m_autoDestroyEmpty = false;
		component.m_open = null;
		component.m_closed = null;
		component.m_defaultItems = new DropTable();
		component.m_destroyedLootPrefab = null;
		component3.m_persistent = true;
		Collider componentInChildren = piecePrefab.GetComponentInChildren<Collider>(includeInactive: true);
		int layer = ((componentInChildren != null) ? componentInChildren.gameObject.layer : piecePrefab.layer);
		Renderer[] componentsInChildren = piecePrefab.GetComponentsInChildren<Renderer>(includeInactive: true);
		for (int i = 0; i < componentsInChildren.Length; i++)
		{
			componentsInChildren[i].enabled = false;
		}
		Collider[] componentsInChildren2 = piecePrefab.GetComponentsInChildren<Collider>(includeInactive: true);
		for (int i = 0; i < componentsInChildren2.Length; i++)
		{
			UnityEngine.Object.DestroyImmediate(componentsInChildren2[i]);
		}
		EffectArea[] componentsInChildren3 = piecePrefab.GetComponentsInChildren<EffectArea>(includeInactive: true);
		for (int i = 0; i < componentsInChildren3.Length; i++)
		{
			UnityEngine.Object.DestroyImmediate(componentsInChildren3[i]);
		}
		Animator[] componentsInChildren4 = piecePrefab.GetComponentsInChildren<Animator>(includeInactive: true);
		for (int i = 0; i < componentsInChildren4.Length; i++)
		{
			componentsInChildren4[i].enabled = false;
		}
		LODGroup[] componentsInChildren5 = piecePrefab.GetComponentsInChildren<LODGroup>(includeInactive: true);
		for (int i = 0; i < componentsInChildren5.Length; i++)
		{
			componentsInChildren5[i].enabled = false;
		}
		component2.m_new = null;
		component2.m_worn = null;
		component2.m_broken = null;
		component2.m_wet = null;
		component2.m_noRoofWear = true;
		component2.m_noSupportWear = true;
		component2.m_autoCreateFragments = false;
		component2.m_fragmentRoots = Array.Empty<GameObject>();
		customPiece.Piece.m_groundOnly = true;
		customPiece.Piece.m_clipGround = true;
		GameObject gameObject = new GameObject("BS_Collision");
		gameObject.layer = layer;
		gameObject.transform.SetParent(piecePrefab.transform, worldPositionStays: false);
		BoxCollider growingBody = null;
		if (greater)
		{
			AddBox(gameObject, 0f, 4f, 4.7f);
			AddBox(gameObject, 4f, 8f, 3.9f);
			AddBox(gameObject, 8f, 12f, 3.1f);
			AddBox(gameObject, 12f, 16f, 2.3f);
			AddBox(gameObject, 16f, 20f, 1.5f);
		}
		else
		{
			growingBody = AddBox(gameObject, 0f, trophy ? 8f : 4f, 0.68f);
		}
		Transform transform = new GameObject("BS_CoreWood").transform;
		transform.SetParent(piecePrefab.transform, worldPositionStays: false);
		Transform[] array = null;
		Transform[] sockets = null;
		if (greater)
		{
			sockets = NativeTimber.BuildGreater(transform);
		}
		else
		{
			array = NativeTimber.BuildLesser(transform);
			if (trophy) NativeTimber.Show(array[0], true);
		}
		Transform transform2 = BoneMesh.Create(greater ? "greater.bsm" : "lesser.bsm", piecePrefab.transform);
		BoneMesh.SetModel(transform2, greater, 0, 0);
		SpireBehaviour spireBehaviour = piecePrefab.AddComponent<SpireBehaviour>();
		spireBehaviour.IsGreater = greater;
		spireBehaviour.IsTrophy = trophy;
		spireBehaviour.VisualRoot = transform2;
		spireBehaviour.GrowingBody = growingBody;
		spireBehaviour.UpperPost = ((array != null) ? array[0] : null);
		spireBehaviour.TopPost = ((array != null) ? array[1] : null);
        if (greater || trophy)
        {
            if (trophy) sockets = TrophyHalo.Build(spireBehaviour);
            var mounts = piecePrefab.AddComponent<SpireMounts>();
            mounts.Trophy = trophy;
            mounts.Sockets = sockets;
            if (trophy && SystemInfo.graphicsDeviceType != UnityEngine.Rendering.GraphicsDeviceType.Null)
            {
                var skull = PrefabManager.Instance.GetPrefab("TrophySkeleton");
                if (skull != null) mounts.EmptySkull = MountVisual.Trophy(skull, skull.GetComponent<ItemDrop>().m_itemData, sockets[0]);
            }
        }
        SpireThumbnail.Apply(piecePrefab, greater ? "greater" : trophy ? "trophy" : "lesser");
		return customPiece;
	}

	private static BoxCollider AddBox(GameObject obj, float bottom, float top, float width)
	{
		BoxCollider boxCollider = obj.AddComponent<BoxCollider>();
		boxCollider.center = new Vector3(0f, (bottom + top) * 0.5f, 0f);
		boxCollider.size = new Vector3(width, top - bottom, width);
		return boxCollider;
	}
}
