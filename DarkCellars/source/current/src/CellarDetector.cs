using System;
using System.Collections.Generic;
using System.Reflection;
using HarmonyLib;
using UnityEngine;

namespace DarkCellars
{
    internal struct CellarSample
    {
        public bool Sheltered;
        public float CoverPercentage, SkyExposure, OverheadOcclusion;
        public int StructuralLayers;
        public float LayerEvidence, FirstOverheadDistance, TerrainAbove, RawScore;
    }

    internal sealed class CellarDetector
    {
        private static readonly FieldInfo CoverField = AccessTools.Field(typeof(Player), "m_coverPercentage");
        private static readonly Vector3[] SkyDirections = BuildSkyDirections();
        private static readonly Vector3[] LayerOffsets = { Vector3.zero,
            new Vector3(0.6f,0f,0f), new Vector3(-0.6f,0f,0f),
            new Vector3(0f,0f,0.6f), new Vector3(0f,0f,-0.6f) };
        private static readonly Vector2[] TerrainDirections = {
            new Vector2(1,0), new Vector2(-1,0), new Vector2(0,1), new Vector2(0,-1),
            new Vector2(0.7071f,0.7071f), new Vector2(-0.7071f,0.7071f),
            new Vector2(0.7071f,-0.7071f), new Vector2(-0.7071f,-0.7071f) };
        private readonly RaycastHit[] _hits = new RaycastHit[64];
        private readonly List<float> _heights = new List<float>(32);
        private readonly Dictionary<int, float> _pieces = new Dictionary<int, float>();
        private readonly int[] _counts = new int[5];
        private readonly float[] _firstDistances = new float[5];
        private int _mask;

        internal CellarSample Sample(Player player, float scanDistance, float terrainRadius, bool requireShelter)
        {
            var result = new CellarSample();
            if (player == null || player.IsDead() || player.InInterior()) return result;
            if (_mask == 0)
            {
                _mask = LayerMask.GetMask("Default", "static_solid", "Default_small", "piece", "piece_nonsolid", "terrain");
                if (_mask == 0) throw new InvalidOperationException("No supported geometry collision layers were found.");
            }
            Vector3 position = player.transform.position;
            Vector3 origin = position + Vector3.up * 1.45f;
            float distance = Mathf.Max(6f, scanDistance);
            result.Sheltered = player.InShelter();
            result.CoverPercentage = CoverField != null ? Mathf.Clamp01((float)CoverField.GetValue(player))
                : result.Sheltered ? 1f : 0f;

            int blocked = 0;
            for (int i = 0; i < SkyDirections.Length; i++)
                if (IsSkyBlocked(origin, SkyDirections[i], distance)) blocked++;
            result.OverheadOcclusion = blocked / (float)SkyDirections.Length;
            result.SkyExposure = 1f - result.OverheadOcclusion;

            // Five nearby columns reduce sensitivity to beam edges, seams, and a single shelf.
            for (int i = 0; i < LayerOffsets.Length; i++)
                AnalyzeLayers(origin + LayerOffsets[i], distance, out _counts[i], out _firstDistances[i]);
            Array.Sort(_counts);
            Array.Sort(_firstDistances);
            result.StructuralLayers = _counts[2];
            result.FirstOverheadDistance = _firstDistances[2];
            result.LayerEvidence = CellarMath.LayerEvidence(result.StructuralLayers, result.FirstOverheadDistance);
            result.TerrainAbove = SampleTerrain(position, terrainRadius);
            result.RawScore = CellarMath.Score(result.OverheadOcclusion, result.CoverPercentage,
                Mathf.Max(result.TerrainAbove, result.LayerEvidence), result.Sheltered, requireShelter);
            return result;
        }

        private bool IsSkyBlocked(Vector3 origin, Vector3 direction, float distance)
        {
            RaycastHit[] hits;
            int count = Cast(origin, direction, distance, out hits);
            for (int i = 0; i < count; i++)
                if (hits[i].distance > 0.08f && IsStaticSolid(hits[i].collider)) return true;
            return false;
        }

        private int Cast(Vector3 origin, Vector3 direction, float distance, out RaycastHit[] hits)
        {
            int count = Physics.RaycastNonAlloc(origin, direction, _hits, distance, _mask, QueryTriggerInteraction.Ignore);
            hits = _hits;
            if (count == _hits.Length)
            {
                // A full buffer is not a complete result; avoid arbitrary loss in dense builds.
                hits = Physics.RaycastAll(origin, direction, distance, _mask, QueryTriggerInteraction.Ignore);
                count = hits.Length;
            }
            return count;
        }

        private static bool IsStaticSolid(Collider collider)
        {
            if (collider == null || collider.attachedRigidbody != null) return false;
            if (collider.GetComponentInParent<Character>() != null) return false;
            return true;
        }

        private void AnalyzeLayers(Vector3 origin, float distance, out int layers, out float first)
        {
            _heights.Clear();
            _pieces.Clear();
            RaycastHit[] hits;
            int count = Cast(origin, Vector3.up, distance, out hits);
            for (int i = 0; i < count; i++)
            {
                var hit = hits[i];
                if (hit.distance < 0.12f || hit.normal.y > -0.25f || !IsStaticSolid(hit.collider)) continue;
                Piece piece = hit.collider.GetComponentInParent<Piece>();
                if (piece == null) continue; // Trees, rocks, creatures, and terrain are not storeys.
                WearNTear structure = piece.GetComponent<WearNTear>();
                if (structure == null || !structure.m_supports) continue;
                int id = piece.GetInstanceID();
                float old;
                if (!_pieces.TryGetValue(id, out old) || hit.distance < old) _pieces[id] = hit.distance;
            }
            _heights.AddRange(_pieces.Values);
            _heights.Sort();
            layers = 0;
            first = _heights.Count == 0 ? distance : _heights[0];
            float previous = -100f;
            foreach (float height in _heights)
            {
                // Adjacent slab/beam colliders belong to one structural level.
                if (height - previous >= 1.25f) { layers++; previous = height; }
            }
        }

        private static float SampleTerrain(Vector3 position, float radius)
        {
            int valid = 0, above = 0;
            float r = Mathf.Max(3f, radius);
            for (int ring = 0; ring < 2; ring++)
            {
                float sampleRadius = r * (ring == 0 ? 0.6f : 1f);
                foreach (Vector2 direction in TerrainDirections)
                {
                    Vector3 point = position + new Vector3(direction.x * sampleRadius, 0f, direction.y * sampleRadius);
                    float height = 0f;
                    if (!Heightmap.GetHeight(point, out height)) continue;
                    valid++;
                    if (height > position.y + 1.25f) above++;
                }
            }
            return valid == 0 ? 0f : above / (float)valid;
        }

        private static Vector3[] BuildSkyDirections()
        {
            return new[] { Vector3.up,
                new Vector3(0.35f,0.94f,0).normalized, new Vector3(-0.35f,0.94f,0).normalized,
                new Vector3(0,0.94f,0.35f).normalized, new Vector3(0,0.94f,-0.35f).normalized,
                new Vector3(0.28f,0.92f,0.28f).normalized, new Vector3(-0.28f,0.92f,0.28f).normalized,
                new Vector3(0.28f,0.92f,-0.28f).normalized, new Vector3(-0.28f,0.92f,-0.28f).normalized,
                new Vector3(0.55f,0.83f,0).normalized, new Vector3(-0.55f,0.83f,0).normalized,
                new Vector3(0,0.83f,0.55f).normalized, new Vector3(0,0.83f,-0.55f).normalized };
        }
    }
}
