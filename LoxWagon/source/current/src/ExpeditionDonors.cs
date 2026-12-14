using System;
using System.Collections.Generic;
using System.Linq;
using UnityEngine;

namespace HaldorWagonMod
{
    // Prefab render state is not live visibility. In particular, WearNTear and
    // Container can leave intact/closed meshes inactive until their first update.
    // Inspect authored state references without activating or cloning behaviours.
    internal static class ExpeditionDonors
    {
        internal static bool IsSurface(Material material)
        {
            return material != null && material.shader != null
                && material.name.IndexOf("snow", StringComparison.OrdinalIgnoreCase) < 0
                && material.shader.name.IndexOf("snow", StringComparison.OrdinalIgnoreCase) < 0;
        }

        private static bool Under(Transform child, GameObject parent)
        { return parent != null && (child == parent.transform || child.IsChildOf(parent.transform)); }

        internal static Renderer[] SelectRenderers(GameObject source,bool includeOpen=false,bool bannerOnly=false)
        {
            if (source == null) return new Renderer[0];
            var wear = source.GetComponentsInChildren<WearNTear>(true);
            var containers = source.GetComponentsInChildren<Container>(true);
            var candidates = source.GetComponentsInChildren<Renderer>(true).Where(r =>
            {
                if (!(r is MeshRenderer) && !(r is SkinnedMeshRenderer)) return false;
                if (!r.sharedMaterials.Any(IsSurface)) return false;
                foreach (var w in wear)
                {
                    if (r == w.m_snow || r == w.m_snowWorn || r == w.m_snowBroken) return false;
                    if (!Under(r.transform, w.m_new) && (Under(r.transform, w.m_worn)
                        || Under(r.transform, w.m_broken) || Under(r.transform, w.m_wet))) return false;
                }
                foreach (var c in containers)
                    if (!includeOpen && Under(r.transform, c.m_open) && !Under(r.transform, c.m_closed)) return false;
                if(bannerOnly&&!r.sharedMaterials.Any(m=>IsSurface(m)&&(m.name.IndexOf("banner",StringComparison.OrdinalIgnoreCase)>=0||m.shader.name.IndexOf("cloth",StringComparison.OrdinalIgnoreCase)>=0)))return false;
                // Do not gate on activeSelf, activeInHierarchy or renderer.enabled.
                // Uninstantiated prefabs and their LODs need not be active.
                return true;
            }).ToArray();
            var eligible = new HashSet<Renderer>(candidates);
            var rejectedLods = new HashSet<Renderer>();
            foreach (var group in source.GetComponentsInChildren<LODGroup>(true))
            {
                var levels = group.GetLODs();
                // Filter first: an early snow-only LOD is not a usable model.
                var selected = levels.Select(l => l.renderers.Where(r => r != null && eligible.Contains(r)).ToArray())
                    .FirstOrDefault(l => l.Length > 0) ?? new Renderer[0];
                foreach (var renderer in levels.SelectMany(l => l.renderers))
                    if (renderer != null && !selected.Contains(renderer)) rejectedLods.Add(renderer);
            }
            return candidates.Where(r => !rejectedLods.Contains(r)).Distinct().ToArray();
        }

        private sealed class Part
        {
            internal Renderer Renderer;
            internal Mesh Mesh;
            internal Matrix4x4 Matrix;
        }

        private static bool Finite(Vector3 value)
        {
            return !(float.IsNaN(value.x) || float.IsNaN(value.y) || float.IsNaN(value.z)
                || float.IsInfinity(value.x) || float.IsInfinity(value.y) || float.IsInfinity(value.z));
        }

        internal static GameObject TryCopy(Transform parent, string name, GameObject source,
            Vector3 center, Vector3 size, Vector3 angles, bool solid, out string reason, bool uniform = false, int longAxis = -1, int thinAxis = -1, bool chest = false, bool bannerOnly = false, Quaternion? orientation = null, bool nativeScale = false)
        {
            reason = null;
            if (source == null) { reason = "donor not found"; return null; }
            var baked = new List<Mesh>();
            GameObject result = null;
            bool complete = false;
            try
            {
                var renderers = SelectRenderers(source,chest,bannerOnly);
                var chestDonor=chest?source.GetComponent<Container>():null;
                var parts = new List<Part>();
                var bounds = new Bounds();
                bool first = true;
                foreach (var renderer in renderers)
                {
                    Mesh mesh;
                    var skinned = renderer as SkinnedMeshRenderer;
                    if (skinned != null)
                    {
                        if (skinned.sharedMesh == null) continue;
                        mesh = new Mesh { name = name + "_StaticPose" };
                        baked.Add(mesh);
                        // The relative transform below carries scale once.
                        skinned.BakeMesh(mesh, false);
                        mesh.RecalculateBounds();
                    }
                    else
                    {
                        var filter = renderer.GetComponent<MeshFilter>();
                        if (filter == null || filter.sharedMesh == null) continue;
                        mesh = filter.sharedMesh;
                    }
                    if (mesh.vertexCount == 0 || !Finite(mesh.bounds.center) || !Finite(mesh.bounds.size)) continue;
                    var matrix = source.transform.worldToLocalMatrix * renderer.transform.localToWorldMatrix;
                    if(orientation.HasValue)matrix=Matrix4x4.Rotate(orientation.Value)*matrix;
                    var points = new List<Vector3>();
                    var b = mesh.bounds;
                    foreach (int x in new[] { -1, 1 }) foreach (int y in new[] { -1, 1 }) foreach (int z in new[] { -1, 1 })
                        points.Add(matrix.MultiplyPoint3x4(b.center + Vector3.Scale(b.extents, new Vector3(x, y, z))));
                    if (!points.All(Finite)) continue;
                    foreach (var point in points)
                        if(chestDonor!=null&&Under(renderer.transform,chestDonor.m_open)&&!Under(renderer.transform,chestDonor.m_closed))continue;
                        else if (first) { bounds = new Bounds(point, Vector3.zero); first = false; } else bounds.Encapsulate(point);
                    parts.Add(new Part { Renderer = renderer, Mesh = mesh, Matrix = matrix });
                }
                if (first || (!bannerOnly&&(bounds.size.x < .001f || bounds.size.y < .001f || bounds.size.z < .001f)))
                {
                    reason = source.name + ": " + renderers.Length + " selected renderers, "
                        + parts.Count + " mesh parts; bounds=" + bounds.size;
                    return null;
                }
                // Item/prop donors can use different authored axes. Orient by
                // their bounds before fitting, while retaining their UVs/materials.
                if (longAxis >= 0 || thinAxis >= 0)
                {
                    var ext = new[] { bounds.size.x, bounds.size.y, bounds.size.z };
                    int from = Array.IndexOf(ext, longAxis >= 0 ? ext.Max() : ext.Min());
                    int to = longAxis >= 0 ? longAxis : thinAxis;
                    var axes = new[] { Vector3.right, Vector3.up, Vector3.forward };
                    var rotation = Matrix4x4.Rotate(Quaternion.FromToRotation(axes[from], axes[to]));
                    first = true;
                    foreach (var part in parts)
                    {
                        part.Matrix = rotation * part.Matrix;
                        var b = part.Mesh.bounds;
                        foreach (int x in new[] { -1, 1 }) foreach (int y in new[] { -1, 1 }) foreach (int z in new[] { -1, 1 })
                        {
                            var point = part.Matrix.MultiplyPoint3x4(b.center + Vector3.Scale(b.extents, new Vector3(x,y,z)));
                            if (first) { bounds = new Bounds(point, Vector3.zero); first = false; } else bounds.Encapsulate(point);
                        }
                    }
                }
                // Banner cloth may be perfectly planar in its rest mesh.
                if(bannerOnly)bounds=new Bounds(bounds.center,new Vector3(Mathf.Max(bounds.size.x,.005f),Mathf.Max(bounds.size.y,.005f),Mathf.Max(bounds.size.z,.005f)));
                result = ExpeditionGeometry.New(parent, name);
                result.transform.localPosition = center;
                result.transform.localRotation = Quaternion.Euler(angles);
                var shape = ExpeditionGeometry.New(result.transform, "NativeMeshOnly");
                shape.transform.localScale = new Vector3(size.x / bounds.size.x, size.y / bounds.size.y, size.z / bounds.size.z);
                if (uniform)
                {
                    float scale = Mathf.Min(shape.transform.localScale.x, shape.transform.localScale.y, shape.transform.localScale.z);
                    shape.transform.localScale = Vector3.one * scale;
                }
                if(nativeScale)shape.transform.localScale=source.transform.localScale;
                var fittedSize = Vector3.Scale(bounds.size, shape.transform.localScale);
                var open=chest?ExpeditionGeometry.New(shape.transform,"NomadChestOpen"):null;
                var closed=chest?ExpeditionGeometry.New(shape.transform,"NomadChestClosed"):null;
                foreach (var part in parts)
                {
                    var stateParent=shape.transform;
                    if(chestDonor!=null){if(Under(part.Renderer.transform,chestDonor.m_open))stateParent=open.transform;else if(Under(part.Renderer.transform,chestDonor.m_closed))stateParent=closed.transform;}
                    var go = ExpeditionGeometry.New(stateParent, part.Renderer.name);
                    var m = part.Matrix;
                    go.transform.localPosition = (Vector3)m.GetColumn(3) - bounds.center;
                    go.transform.localRotation = Quaternion.LookRotation(m.GetColumn(2), m.GetColumn(1));
                    go.transform.localScale = new Vector3(m.GetColumn(0).magnitude, m.GetColumn(1).magnitude, m.GetColumn(2).magnitude);
                    go.AddComponent<MeshFilter>().sharedMesh = part.Mesh;
                    var materials = part.Renderer.sharedMaterials;
                    var surface = materials.First(IsSurface);
                    go.AddComponent<MeshRenderer>().sharedMaterials = materials.Select(mat => IsSurface(mat) ? mat : surface).ToArray();
                }
                if(open!=null)open.SetActive(false);
                if (solid) result.AddComponent<BoxCollider>().size = fittedSize;
                complete = true;
                HaldorWagonPlugin.Log.LogDebug("Nomad mesh donor: " + name + " <- " + source.name
                    + " parts=" + parts.Count + " baked=" + baked.Count);
                return result;
            }
            catch (Exception e)
            {
                reason = source.name + ": " + e.GetType().Name + ": " + e.Message;
                return null;
            }
            finally
            {
                if (!complete)
                {
                    if (result != null) UnityEngine.Object.DestroyImmediate(result);
                    foreach (var mesh in baked) UnityEngine.Object.DestroyImmediate(mesh);
                }
            }
        }
    }
}
