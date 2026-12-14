using System;
using System.Collections.Generic;
using System.IO;
using UnityEngine;
using UnityEngine.Rendering;

namespace GreyPoint.BoneSpire;

public static class BoneMesh
{
	private sealed class Part
	{
		public int Tier;

		public int Material;

		public int Kind;

		public Mesh Mesh;
	}

	private static readonly Dictionary<string, List<Part>> Cache = new Dictionary<string, List<Part>>();

	private static Mesh _empty;

	internal static Mesh Empty
	{
		get
		{
			if (!(_empty != null))
			{
				Mesh obj = new Mesh
				{
					name = "BS_EmptyStage"
				};
				_empty = obj;
				return obj;
			}
			return _empty;
		}
	}

	public static Material[] BuildPalette()
	{
		return NativeMaterials.Build();
	}

    private static readonly Queue<string> Pending = new Queue<string>();
    private static readonly HashSet<string> Scheduled = new HashSet<string>();
    private static readonly List<Part> Preparing = new List<Part>();
    private static string loading;
    private static System.Threading.Tasks.Task<List<BakedMeshData>> decode;
    private static readonly System.Diagnostics.Stopwatch Clock = new System.Diagnostics.Stopwatch();
    private static int nextPart;

    private static string Filename(bool greater, int detail, int variant) =>
        (greater ? "greater" : variant > 0 ? "lesser_v" + Math.Min(variant,2) : "lesser") +
        (detail == 0 ? "" : detail == 1 ? "_lod1" : "_lod2") + ".bsm";

    internal static float CoveringTop(int variant,int stage)
    {
        float top=0;
        foreach (var part in Get(Filename(false,0,variant)))
            if (part.Kind == 2 && part.Tier <= stage) top=Mathf.Max(top,part.Mesh.bounds.max.y);
        return top;
    }
    internal static void SetOrnament(Transform root,int stage)
    {
        foreach (var part in Get("trophy-halo.bsm"))
        {
            bool show = part.Kind == 1 && part.Tier > 0 ? part.Tier == stage : part.Tier <= stage;
            root.Find(PartName(part)).GetComponent<MeshFilter>().sharedMesh = show ? part.Mesh : Empty;
        }
    }

    internal static bool Ready(bool greater,int detail,int variant)
    {
        if (detail == 0 || detail == 3) return true;
        var file = Filename(greater,detail,variant);
        if (Cache.ContainsKey(file)) return true;
        if (Scheduled.Add(file)) Pending.Enqueue(file);
        return false;
    }
    // File IO and decoding may use a worker. All Unity mesh calls stay on the main thread.
    internal static void AdvanceLoading()
    {
        if (loading == null)
        {
            if (Pending.Count == 0) return;
            loading = Pending.Dequeue();
            string path=Path.Combine(BoneSpirePlugin.AssetDirectory,loading);
            decode=System.Threading.Tasks.Task.Run(() => BakedMeshData.Read(path));
        }
        if (!decode.IsCompleted) return;
        try
        {
            var models = decode.GetAwaiter().GetResult();
            Clock.Restart();
            do
            {
                Preparing.Add(BuildPart(loading,models[nextPart]));
                models[nextPart++] = null;
            } while (nextPart < models.Count && Clock.Elapsed.TotalMilliseconds < 2);
            if (nextPart < models.Count) return;
            Cache.Add(loading,new List<Part>(Preparing));
            Preparing.Clear();
        }
        catch (Exception error) { BoneSpirePlugin.Log.LogWarning("Could not load " + loading + ". " + error.Message); }
        ClearPending();
    }
    private static void ClearPending()
    {
        foreach (var part in Preparing) UnityEngine.Object.Destroy(part.Mesh);
        Preparing.Clear(); loading=null; decode=null; nextPart=0;
    }
    private static List<Part> Get(string name)
    {
        if (Cache.TryGetValue(name,out var cached)) return cached;
        var result=new List<Part>();
        try
        {
            foreach (var part in BakedMeshData.Read(Path.Combine(BoneSpirePlugin.AssetDirectory,name)))
                result.Add(BuildPart(name,part));
            Cache.Add(name,result);
            return result;
        }
        catch { foreach (var part in result) UnityEngine.Object.Destroy(part.Mesh); throw; }
    }
    private static Part BuildPart(string filename,BakedMeshData item)
    {
				int vertexCount = item.VertexCount;
				Vector3[] array = new Vector3[vertexCount];
				Vector3[] array2 = new Vector3[vertexCount];
				Vector2[] array3 = new Vector2[vertexCount];
				Color32[] array4 = new Color32[vertexCount];
				int[] array5 = new int[vertexCount];
				for (int i = 0; i < vertexCount; i += 3)
				{
					int num = i * 6;
					Vector3 normalized = new Vector3(item.Vertices[num + 3], item.Vertices[num + 4], item.Vertices[num + 5]).normalized;
					int num2 = ((Mathf.Abs(normalized.y) > 0.7f) ? 1 : ((!(Mathf.Abs(normalized.x) > Mathf.Abs(normalized.z))) ? 2 : 0));
					float num3 = ((item.Kind == 1) ? 3f : ((item.Kind >= 2) ? 1.6f : 0.6f));
					for (int j = 0; j < 3; j++)
					{
						int num4 = (i + j) * 6;
						Vector3 vector = (array[i + j] = new Vector3(item.Vertices[num4], item.Vertices[num4 + 1], item.Vertices[num4 + 2]));
						array2[i + j] = normalized;
						array3[i + j] = num2 switch
						{
							0 => new Vector2(vector.z, vector.y), 
							1 => new Vector2(vector.x, vector.z), 
							_ => new Vector2(vector.x, vector.y), 
						} * num3;
						array4[i + j] = new Color32(byte.MaxValue, byte.MaxValue, byte.MaxValue, byte.MaxValue);
						array5[i + j] = i + j;
					}
				}
				Mesh mesh = new Mesh();
				mesh.name = filename + " tier " + item.Tier + " material " + item.Material + " kind " + item.Kind;
				mesh.indexFormat = IndexFormat.UInt32;
				Mesh mesh2 = mesh;
				var part = new Part
				{
					Tier = item.Tier,
					Material = item.Material,
					Kind = item.Kind,
					Mesh = mesh2
				};
				try
                {
                mesh2.vertices = array;
				mesh2.normals = array2;
				mesh2.uv = array3;
				mesh2.colors32 = array4;
				mesh2.triangles = array5;
				mesh2.RecalculateBounds();
				mesh2.RecalculateTangents();
				mesh2.UploadMeshData(markNoLongerReadable: true);
                    return part;
                }
                catch { UnityEngine.Object.Destroy(mesh); throw; }
    }

	public static Transform Create(string filename, Transform parent)
	{
		List<Part> list = new List<Part>(Get(filename));
		if (filename == "lesser.bsm")
		{
			for (int i = 1; i < 3; i++)
			{
				foreach (Part part in Get("lesser_v" + i + ".bsm"))
				{
					if (!list.Exists((Part p) => PartName(p) == PartName(part)))
					{
						list.Add(part);
					}
				}
			}
		}
		GameObject gameObject = new GameObject("BS_Visual");
		gameObject.transform.SetParent(parent, worldPositionStays: false);
		foreach (Part item in list)
		{
			GameObject gameObject2 = new GameObject(PartName(item));
			gameObject2.layer = parent.gameObject.layer;
			gameObject2.transform.SetParent(gameObject.transform, worldPositionStays: false);
			gameObject2.AddComponent<MeshFilter>().sharedMesh = item.Mesh;
			SpireMeshPart spireMeshPart = gameObject2.AddComponent<SpireMeshPart>();
			spireMeshPart.Geometry = item.Mesh;
			spireMeshPart.Tier = item.Tier;
			MeshRenderer meshRenderer = gameObject2.AddComponent<MeshRenderer>();
			meshRenderer.sharedMaterial = BoneSpirePlugin.Palette[item.Material];
			meshRenderer.shadowCastingMode = ShadowCastingMode.TwoSided;
		}
		return gameObject.transform;
	}

	private static string PartName(Part p)
	{
		return "Tier_" + p.Tier + "_Material_" + p.Material + "_Kind_" + p.Kind;
	}

	public static void SetModel(Transform root, bool greater, int maxTier, int detail, int variant = 0)
	{
		if (root == null)
		{
			return;
		}
		string filename = Filename(greater,detail,variant);
		List<Part> list = ((detail == 3) ? null : Get(filename));
		SpireMeshPart[] componentsInChildren = root.GetComponentsInChildren<SpireMeshPart>(includeInactive: true);
		for (int i = 0; i < componentsInChildren.Length; i++)
		{
			componentsInChildren[i].GetComponent<MeshFilter>().sharedMesh = Empty;
		}
		if (list == null)
		{
			return;
		}
		foreach (Part item in list)
		{
			Transform transform = root.Find(PartName(item));
			if (transform == null)
			{
				throw new InvalidDataException("Growth/LOD has an unknown renderer slot: " + PartName(item));
			}
			transform.GetComponent<MeshFilter>().sharedMesh = ((item.Tier <= maxTier) ? item.Mesh : Empty);
		}
	}

	public static void Dispose()
    {
        Pending.Clear(); Scheduled.Clear();
        decode?.ContinueWith(t => { var ignored=t.Exception; },System.Threading.Tasks.TaskContinuationOptions.OnlyOnFaulted);
        ClearPending();
        if (TrophyHalo.ArrowMesh != null) UnityEngine.Object.Destroy(TrophyHalo.ArrowMesh);
        TrophyHalo.ArrowMesh=null;
		foreach (List<Part> value in Cache.Values)
		{
			foreach (Part item in value)
			{
				UnityEngine.Object.Destroy(item.Mesh);
			}
		}
		Cache.Clear();
		if (_empty != null)
		{
			UnityEngine.Object.Destroy(_empty);
		}
		_empty = null;
	}
}
