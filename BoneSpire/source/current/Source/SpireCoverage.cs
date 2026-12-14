using System.Collections.Generic;
using System.Reflection;
using HarmonyLib;
using Jotunn.Managers;
using UnityEngine;
using Object = UnityEngine.Object;

namespace GreyPoint.BoneSpire;

public sealed class SpireCoverage : MonoBehaviour
{
    private sealed class Marker
    {
        internal GameObject Root;
        internal CircleProjector Protection;
        internal CircleProjector Link;
        internal bool IsAlive => Root != null && Protection != null && Link != null;
    }

    private static readonly FieldInfo Ghost = AccessTools.Field(typeof(Player), "m_placementGhost");
    private readonly Dictionary<ZDO, Marker> _markers = new Dictionary<ZDO, Marker>();
    private readonly HashSet<ZDO> _visible = new HashSet<ZDO>();
    private readonly List<ZDO> _retired = new List<ZDO>();
    private readonly List<Material> _materials = new List<Material>();
    private ZDOMan _world;
    private CircleProjector _native;
    private GameObject _templates;
    private GameObject _linkSegment;
    private Marker _preview;
    private float _nextRefresh;
    private float _nextTemplateLookup;

    private bool EnsureTemplates()
    {
        if (_native != null && _native.m_prefab != null && _templates != null && _linkSegment != null)
            return true;
        ClearMarkers();
        if (Time.unscaledTime < _nextTemplateLookup) return false;
        _nextTemplateLookup = Time.unscaledTime + 2f;
        ClearTemplates();
        var workbench = PrefabManager.Instance.GetPrefab("piece_workbench");
        var station = workbench != null ? workbench.GetComponent<CraftingStation>() : null;
        if (station == null || station.m_areaMarker == null) return false;
        _native = station.m_areaMarker.GetComponentInChildren<CircleProjector>(true);
        if (_native == null || _native.m_prefab == null) return false;

        _templates = new GameObject("BS_CoverageTemplates");
        _templates.SetActive(false);
        _templates.transform.SetParent(transform, false);
        _linkSegment = Object.Instantiate(_native.m_prefab, _templates.transform);
        _linkSegment.SetActive(true);
        Color amber = new Color(1f, 0.62f, 0.12f, 0.8f);
        foreach (var renderer in _linkSegment.GetComponentsInChildren<Renderer>(true))
        {
            var materials = renderer.sharedMaterials;
            for (int i = 0; i < materials.Length; i++)
            {
                if (materials[i] == null) continue;
                var material = new Material(materials[i]);
                if (material.HasProperty("_Color")) material.SetColor("_Color", amber);
                if (material.HasProperty("_TintColor")) material.SetColor("_TintColor", amber);
                materials[i] = material;
                _materials.Add(material);
            }
            renderer.sharedMaterials = materials;
        }
        return true;
    }

    private CircleProjector Projector(Transform parent, GameObject segment, string name)
    {
        var child = new GameObject(name);
        child.SetActive(false);
        child.transform.SetParent(parent, false);
        var circle = child.AddComponent<CircleProjector>();
        circle.m_prefab = segment;
        circle.m_mask = _native.m_mask;
        circle.m_speed = 0f;
        circle.m_turns = 1f;
        circle.m_start = 0f;
        circle.m_sliceLines = false;
        return circle;
    }

    private Marker EnsureMarker(Marker marker)
    {
        if (marker != null && marker.IsAlive) return marker;
        DestroyMarker(marker);
        var root = new GameObject("BS_Coverage");
        root.transform.SetParent(transform, false);
        return new Marker {
            Root = root,
            Protection = Projector(root.transform, _native.m_prefab, "Protection"),
            Link = Projector(root.transform, _linkSegment, "LinkRange")
        };
    }

    private static void SetVisible(GameObject obj, bool active)
    {
        if (obj != null && obj.activeSelf != active) obj.SetActive(active);
    }

    private static void Show(Marker marker, Vector3 position, float radius, bool linking)
    {
        marker.Root.transform.position = position;
        marker.Protection.m_radius = radius;
        marker.Protection.m_nrOfSegments = Mathf.Clamp(Mathf.CeilToInt(Mathf.Min(radius,128f)*1.2f), 24, 128);
        marker.Link.m_radius = SpireRules.LinkRadius;
        marker.Link.m_nrOfSegments = Mathf.Clamp(Mathf.CeilToInt(Mathf.Min(SpireRules.LinkRadius,128f)),24,128);
        SetVisible(marker.Protection.gameObject, radius > 0f);
        SetVisible(marker.Link.gameObject, linking && SpireRules.LinkRadius > 0f && radius != SpireRules.LinkRadius);
        SetVisible(marker.Root, true);
    }

    private void Update()
    {
        if (Time.unscaledTime < _nextRefresh) return;
        _nextRefresh = Time.unscaledTime + 0.25f;
        var world = ZDOMan.instance;
        if (!ReferenceEquals(_world, world))
        {
            ClearMarkers();
            ClearTemplates();
            _nextTemplateLookup = 0f;
            _world = world;
        }
        var player = Player.m_localPlayer;
        if (player == null || world == null)
        {
            ClearMarkers();
            return;
        }
        if (!player.InPlaceMode())
        {
            foreach (var marker in _markers.Values) SetVisible(marker.Root, false);
            if (_preview != null) SetVisible(_preview.Root, false);
            return;
        }
        if (!EnsureTemplates()) return;

        var piece = player.GetSelectedPiece();
        var selected = piece != null ? piece.GetComponent<SpireBehaviour>() : null;
        Vector3 here = player.transform.position;
        _visible.Clear();
        foreach (var zone in SpawnProtection.CurrentZones())
        {
            float reach = Mathf.Max(SpireRules.LinkRadius, zone.Radius) + 20f;
            if (!SpireRules.Within(zone.Position.x, zone.Position.z, here.x, here.z, reach)) continue;
            _visible.Add(zone.Id);
            _markers.TryGetValue(zone.Id, out var marker);
            marker = EnsureMarker(marker);
            _markers[zone.Id] = marker;
            Show(marker, zone.Position, zone.Radius, selected != null);
        }
        _retired.Clear();
        foreach (var pair in _markers)
            if (!_visible.Contains(pair.Key)) _retired.Add(pair.Key);
        foreach (var id in _retired)
        {
            var marker = _markers[id];
            _markers.Remove(id);
            DestroyMarker(marker);
        }

        var ghost = selected != null && selected.IsGreater ? Ghost?.GetValue(player) as GameObject : null;
        if (ghost != null && ghost.activeInHierarchy)
        {
            _preview = EnsureMarker(_preview);
            var position = ghost.transform.position;
            Show(_preview, position, SpireRules.Radius(0,1,SpawnProtection.BonusAt(position)), true);
        }
        else if (_preview != null) SetVisible(_preview.Root, false);
    }

    private static void DestroyMarker(Marker marker)
    {
        if (marker != null && marker.Root != null) Object.Destroy(marker.Root);
    }

    private void ClearMarkers()
    {
        foreach (var marker in _markers.Values) DestroyMarker(marker);
        _markers.Clear();
        _visible.Clear();
        _retired.Clear();
        DestroyMarker(_preview);
        _preview = null;
    }

    private void ClearTemplates()
    {
        if (_templates != null) Object.Destroy(_templates);
        foreach (var material in _materials)
            if (material != null) Object.Destroy(material);
        _materials.Clear();
        _templates = null;
        _linkSegment = null;
        _native = null;
    }

    private void OnDestroy()
    {
        ClearMarkers();
        ClearTemplates();
    }
}
