using System;
using System.Collections.Generic;
using System.Linq;
using Jotunn.Managers;
using UnityEngine;

namespace GreyPoint.BoneSpire;

internal static class NativeTimber
{
	internal const float PoleRadius = 0.143f;

	private static Transform Pole(Transform parent, Vector3 bottom, Vector3 direction, float span, float radius)
	{
		int length = ((span <= 2.05f) ? 2 : 4);
		return NativePole(parent, bottom, direction, length, span, radius);
	}

	private static Transform NativePole(Transform parent, Vector3 bottom, Vector3 direction, int length, float span, float radius)
	{
		GameObject source = PrefabManager.Instance.GetPrefab((length == 4) ? "wood_pole_log_4" : "wood_pole_log");
		if (source == null)
		{
			throw new InvalidOperationException("Native Core Wood pole unavailable: " + length + "m");
		}
		WearNTear component = source.GetComponent<WearNTear>();
		MeshRenderer[] array = (from r in ((component != null && component.m_new != null) ? component.m_new : source).GetComponentsInChildren<MeshRenderer>(includeInactive: true)
			where r.GetComponent<MeshFilter>()?.sharedMesh != null && !Damaged(r.transform, source.transform)
			select r).ToArray();
		if (array.Length == 0)
		{
			throw new InvalidOperationException("Native Core Wood visual missing.");
		}
		Bounds bounds = default(Bounds);
		bool flag = true;
		MeshRenderer[] array2 = array;
		foreach (MeshRenderer meshRenderer in array2)
		{
			Bounds bounds2 = meshRenderer.GetComponent<MeshFilter>().sharedMesh.bounds;
			for (int num2 = 0; num2 < 8; num2++)
			{
				Vector3 position = bounds2.center + Vector3.Scale(bounds2.extents, new Vector3(((num2 & 1) != 0) ? 1 : (-1), ((num2 & 2) != 0) ? 1 : (-1), ((num2 & 4) != 0) ? 1 : (-1)));
				position = source.transform.InverseTransformPoint(meshRenderer.transform.TransformPoint(position));
				if (flag)
				{
					bounds = new Bounds(position, Vector3.zero);
					flag = false;
				}
				else
				{
					bounds.Encapsulate(position);
				}
			}
		}
		Vector3 vector = bounds.center - Vector3.up * ((float)length * 0.5f);
		float num3 = (float)Math.Sqrt((double)bounds.extents.x * (double)bounds.extents.x + (double)bounds.extents.z * (double)bounds.extents.z);
		if (array.All((MeshRenderer r) => r.GetComponent<MeshFilter>().sharedMesh.isReadable))
		{
			float num4 = 0f;
			array2 = array;
			foreach (MeshRenderer meshRenderer2 in array2)
			{
				Vector3[] vertices = meshRenderer2.GetComponent<MeshFilter>().sharedMesh.vertices;
				foreach (Vector3 position2 in vertices)
				{
					Vector3 vector2 = source.transform.InverseTransformPoint(meshRenderer2.transform.TransformPoint(position2)) - bounds.center;
					num4 = Mathf.Max(num4, vector2.x * vector2.x + vector2.z * vector2.z);
				}
			}
			num3 = (float)Math.Sqrt(num4);
		}
		if (num3 <= 0.001f)
		{
			throw new InvalidOperationException("Invalid native Core Wood bounds.");
		}
		Transform transform = new GameObject("CoreWood_" + length + "m").transform;
		transform.SetParent(parent, worldPositionStays: false);
		transform.localPosition = bottom;
		transform.localRotation = Quaternion.FromToRotation(Vector3.up, direction.normalized);
		transform.localScale = new Vector3(radius / num3, span / (float)length, radius / num3);
		Dictionary<Renderer, Renderer> map = new Dictionary<Renderer, Renderer>();
		array2 = array;
		foreach (MeshRenderer meshRenderer3 in array2)
		{
			GameObject gameObject = new GameObject(meshRenderer3.name);
			gameObject.layer = parent.gameObject.layer;
			gameObject.transform.SetParent(transform, worldPositionStays: false);
			gameObject.transform.localPosition = source.transform.InverseTransformPoint(meshRenderer3.transform.position) - vector;
			gameObject.transform.localRotation = Quaternion.Inverse(source.transform.rotation) * meshRenderer3.transform.rotation;
			Vector3 lossyScale = source.transform.lossyScale;
			Vector3 lossyScale2 = meshRenderer3.transform.lossyScale;
			gameObject.transform.localScale = new Vector3(lossyScale2.x / lossyScale.x, lossyScale2.y / lossyScale.y, lossyScale2.z / lossyScale.z);
			Mesh sharedMesh = meshRenderer3.GetComponent<MeshFilter>().sharedMesh;
			gameObject.AddComponent<MeshFilter>().sharedMesh = sharedMesh;
			gameObject.AddComponent<NativeTimberPart>().Geometry = sharedMesh;
			MeshRenderer meshRenderer4 = gameObject.AddComponent<MeshRenderer>();
			meshRenderer4.sharedMaterials = meshRenderer3.sharedMaterials;
			meshRenderer4.shadowCastingMode = meshRenderer3.shadowCastingMode;
			meshRenderer4.receiveShadows = meshRenderer3.receiveShadows;
			map.Add(meshRenderer3, meshRenderer4);
		}
		LODGroup[] componentsInChildren = source.GetComponentsInChildren<LODGroup>(includeInactive: true);
		foreach (LODGroup lODGroup in componentsInChildren)
		{
			LOD[] array3 = (from l in lODGroup.GetLODs()
				select new LOD(l.screenRelativeTransitionHeight, (from r in l.renderers
					where r != null && map.ContainsKey(r)
					select map[r]).ToArray())).ToArray();
			if (array3.Any((LOD l) => l.renderers.Length != 0))
			{
				LODGroup lODGroup2 = transform.gameObject.AddComponent<LODGroup>();
				lODGroup2.fadeMode = lODGroup.fadeMode;
				lODGroup2.animateCrossFading = lODGroup.animateCrossFading;
				lODGroup2.SetLODs(array3);
				lODGroup2.RecalculateBounds();
				break;
			}
		}
		return transform;
	}

	private static bool Damaged(Transform node, Transform stop)
	{
		while (node != null && node != stop)
		{
			string text = node.name.ToLowerInvariant();
			if (text.Contains("worn") || text.Contains("broken") || text.Contains("damaged"))
			{
				return true;
			}
			node = node.parent;
		}
		return false;
	}

	internal static Transform[] BuildLesser(Transform parent)
	{
		Pole(parent, Vector3.zero, Vector3.up, 4f, 0.143f);
		Transform transform = Pole(parent, Vector3.up * 4f, Vector3.up, 4f, 0.143f);
		Transform transform2 = Pole(parent, Vector3.up * 8f, Vector3.up, 4f, 0.143f);
		Show(transform, visible: false);
		Show(transform2, visible: false);
		return new Transform[2] { transform, transform2 };
	}

	internal static void Show(Transform root, bool visible)
	{
		if (!(root == null))
		{
			NativeTimberPart[] componentsInChildren = root.GetComponentsInChildren<NativeTimberPart>(includeInactive: true);
			foreach (NativeTimberPart nativeTimberPart in componentsInChildren)
			{
				nativeTimberPart.GetComponent<MeshFilter>().sharedMesh = (visible ? nativeTimberPart.Geometry : BoneMesh.Empty);
			}
		}
	}

	internal static float GreaterRadius(float y)
	{
		return 2.55f * (1f - 0.79f * Mathf.Pow(Mathf.Clamp01(y / 20f), 0.982f));
	}

	private static Vector3 At(float angle, float y, float inset = 0.1f)
	{
		return new Vector3(Mathf.Sin(angle), 0f, Mathf.Cos(angle)) * Mathf.Max(0.1f, GreaterRadius(y) - inset) + Vector3.up * y;
	}

	private static void Beam(Transform parent, Vector3 a, Vector3 b, float radius)
	{
		Vector3 direction = b - a;
		Pole(parent, a, direction, direction.magnitude, radius);
	}

	internal static Transform[] BuildGreater(Transform parent)
	{
        var sockets = new List<Transform>();
		for (int i = 0; i < 8; i++)
		{
			float num = (float)i * MathF.PI / 4f + 0.13f;
			for (int j = 0; j < 5; j++)
			{
				Beam(parent, At(num, j * 4), At(num, (j == 4) ? (20f - 0.28f * (float)(i % 3)) : ((float)((j + 1) * 4))), Mathf.Lerp(0.15f, 0.095f, (float)j / 4f));
			}
			float[] array = new float[5] { 1.8f, 5.8f, 9.8f, 13.8f, 17.8f };
			foreach (float num2 in array)
			{
				Beam(parent, At(num, num2), At(num + MathF.PI / 4f, num2), 0.055f);
				if (i % 2 == 0)
				{
					Beam(parent, At(num, num2), At(num + MathF.PI / 4f, num2 + 1.6f), 0.065f);
				}
			}
			if (i % 2 == 0)
			{
				float y = 4.2f + (float)i * 1.8f;
				Vector3 vector = new Vector3(Mathf.Sin(num), 0f, Mathf.Cos(num));
				Vector3 vector2 = At(num, y);
				Beam(parent, vector2 - vector * 0.25f, vector2 + vector * 1.1f + Vector3.up * 0.35f, 0.075f);
                var socket = new GameObject("gp_bs_lantern_post_" + i).transform;
                socket.SetParent(parent, false);
                socket.localPosition = vector2 + vector * 1.025f + Vector3.up * .253f;
                socket.localRotation = Quaternion.LookRotation(vector, Vector3.up);
                sockets.Add(socket);
			}
		}
		for (int l = 0; l < 4; l++)
		{
			float f = (float)l * MathF.PI / 2f + MathF.PI / 4f;
			for (int m = 0; m < 5; m++)
			{
				Vector3 vector3 = new Vector3(Mathf.Sin(f), 0f, Mathf.Cos(f));
				Vector3 a = vector3 * Mathf.Lerp(1.05f, 0.2f, (float)m / 5f) + Vector3.up * (m * 4);
				Vector3 b = vector3 * Mathf.Lerp(1.05f, 0.2f, (float)(m + 1) / 5f) + Vector3.up * ((m == 4) ? (19.45f - 0.12f * (float)l) : ((float)((m + 1) * 4)));
				Beam(parent, a, b, 0.085f);
			}
		}
        return sockets.ToArray();
	}
}
