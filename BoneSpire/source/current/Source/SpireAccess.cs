using UnityEngine;

namespace GreyPoint.BoneSpire;

internal static class SpireAccess
{
    internal static bool CanAimAt(SpireBehaviour spire, Humanoid user)
    {
        if (!(user is Player player) || player != Player.m_localPlayer || GameCamera.instance == null) return false;
        var camera = GameCamera.instance.transform;
        Vector3 eye = player.GetEyePoint();
        float closeDistance = InventoryGui.instance != null ? InventoryGui.instance.m_autoCloseDistance : 4f;
        float reach = Mathf.Min(player.m_maxInteractDistance, closeDistance);
        if (reach <= 0f) return false;

        // Vanilla already picks the unobstructed hover target. Use the same camera ray
        // on this piece so aiming high cannot borrow the distance to its base.
        var ray = new Ray(camera.position, camera.forward);
        float nearest = Vector3.Distance(camera.position, eye) + reach + 0.01f;
        bool reachable = false;
        foreach (Collider surface in spire.BodyColliders)
        {
            if (!IsSolid(surface) || !surface.Raycast(ray, out var hit, nearest)) continue;
            nearest = hit.distance;
            reachable = (hit.point - eye).sqrMagnitude <= reach * reach;
        }
        return reachable;
    }

    internal static float OpenContainerDistance(float originalDistance, Container container, Player player)
    {
        if (container == null || !container.TryGetComponent<SpireBehaviour>(out var spire)) return originalDistance;
        if (player == null) return float.PositiveInfinity;

        // The inventory is open, so the player can turn away. All heights and sides
        // of the collision body remain usable, including grown Lesser sections.
        Vector3 eye = player.GetEyePoint();
        float nearestSquared = float.PositiveInfinity;
        foreach (Collider surface in spire.BodyColliders)
        {
            if (IsSolid(surface))
                nearestSquared = Mathf.Min(nearestSquared, (surface.ClosestPoint(eye) - eye).sqrMagnitude);
        }
        float distance = Mathf.Sqrt(nearestSquared);
        return distance <= player.m_maxInteractDistance ? distance : float.PositiveInfinity;
    }

    private static bool IsSolid(Collider surface) =>
        surface != null && surface.enabled && !surface.isTrigger && surface.gameObject.activeInHierarchy;
}
