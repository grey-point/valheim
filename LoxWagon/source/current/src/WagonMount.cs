using UnityEngine;

namespace HaldorWagonMod
{
    // The active saddle is toggled when the rider equips or removes it.  Use the
    // saddle reference on the animal instead so hitching can precede saddling.
    internal static class WagonMount
    {
        internal static readonly Vector3 LoxAnchor = new Vector3(0f, 1.25f, 0f);

        internal static bool Eligible(Character animal)
        {
            if (animal == null || animal is Player || animal.IsDead() || !animal.IsTamed()) return false;
            var tame = animal.GetComponent<Tameable>();
            return (tame != null && tame.m_saddle != null) || IsLox(animal.gameObject);
        }

        private static bool IsLox(GameObject go) { return Utils.GetPrefabName(go) == "Lox"; }

        // Joint anchors are local to the connected body.  Use the stable body
        // capsule, never the animated rider, and limit the shaft pitch on slopes.
        internal static Vector3 Anchor(GameObject go)
        {
            if (IsLox(go)) return LoxAnchor;
            var capsule = go.GetComponent<CapsuleCollider>();
            if (capsule == null) return LoxAnchor;
            var point = capsule.center;
            float scale = Mathf.Max(.01f, Mathf.Abs(go.transform.lossyScale.y));
            point.y = Mathf.Clamp(point.y * scale, .85f, 1.45f) / scale;
            return point;
        }

        // PhysX scales *inverse* mass for just this joint.  Split the mass
        // disadvantage of a lighter mount, capped at 2x effective pulling mass.
        // Never change the actual mount, its movement stats, or the load.
        internal static void FitJoint(ConfigurableJoint joint)
        {
            var body = joint.connectedBody;
            if (body == null || IsLox(body.gameObject) || ZNetScene.instance == null) return;
            var prefab = ZNetScene.instance.GetPrefab("Lox");
            var reference = prefab != null ? prefab.GetComponent<Rigidbody>() : null;
            if (reference == null || reference.mass <= 0f) return;
            joint.connectedMassScale = Mathf.Clamp(Mathf.Sqrt(body.mass / reference.mass), .5f, 1f);
        }

        internal static void DrawRope(Vagon cart, GameObject go, LineRenderer rope)
        {
            var left = cart.m_lineAttachPoints0.position;
            var right = cart.m_lineAttachPoints1.position;
            var t = go.transform;
            var capsule = go.GetComponent<CapsuleCollider>();
            if (capsule == null || IsLox(go))
            {
                rope.positionCount = 3;
                rope.SetPosition(0, left);
                rope.SetPosition(1, t.position + cart.m_lineAttachOffset);
                rope.SetPosition(2, right);
                return;
            }

            // Approach the near flank on each side even when the animal and
            // wagon face opposite local directions.  Follow the chest in turns.
            var center = Anchor(go);
            float radius = capsule.radius * 1.02f;
            float side = Vector3.Dot(right - left, t.right) >= 0 ? radius : -radius;
            rope.positionCount = 7;
            rope.SetPosition(0, left);
            rope.SetPosition(1, t.TransformPoint(center + new Vector3(-side, 0, 0)));
            rope.SetPosition(2, t.TransformPoint(center + new Vector3(-side * .7071f, 0, radius * .7071f)));
            rope.SetPosition(3, t.TransformPoint(center + new Vector3(0, 0, radius)));
            rope.SetPosition(4, t.TransformPoint(center + new Vector3(side * .7071f, 0, radius * .7071f)));
            rope.SetPosition(5, t.TransformPoint(center + new Vector3(side, 0, 0)));
            rope.SetPosition(6, right);
        }
    }
}
