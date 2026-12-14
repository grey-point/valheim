using UnityEngine;

namespace HaldorWagonMod
{
    // Uses the game's attachment lifecycle, including velocity and collision restoration.
    public sealed class WagonSeat : MonoBehaviour, Hoverable, Interactable
    {
        public Transform Anchor;
        public Vector3 ExitOffset;
        public string Label;
        private float lastUse = -10;

        internal static void Build(GameObject wagon)
        {
            for (int side = -1; side <= 1; side += 2)
            {
                var go = new GameObject(side < 0 ? "FrontSeatLeft" : "FrontSeatRight");
                go.layer = wagon.layer;
                go.transform.SetParent(wagon.transform, false);
                go.transform.localPosition = new Vector3(side * .62f, 2.13f, -2.55f);
                go.transform.localRotation = Quaternion.Euler(0, 180, 0);
                var hit = go.AddComponent<BoxCollider>();
                hit.isTrigger = true; hit.center = new Vector3(0, .30f, 0);
                hit.size = new Vector3(.85f, .75f, .65f);
                var seat = go.AddComponent<WagonSeat>();
                seat.Anchor = go.transform;
                // Anchor faces -Z, so local X is reversed. Exit beside the bench,
                // ahead of the front wheels and outside the shafts.
                seat.ExitOffset = new Vector3(-side * 1.55f, 0, 1.02f);
                seat.Label = "Seat";
            }
            var rear = new GameObject("RearSeat");
            rear.layer = wagon.layer;
            rear.transform.SetParent(wagon.transform, false);
            // Rear rim is y=1.89 in the exported mesh. The chair animation
            // places the hips about .5m above its anchor. Face +Z; no mesh changes.
            rear.transform.localPosition = new Vector3(0f, 1.40f, 3.22f);
            rear.transform.localRotation = Quaternion.identity;
            var rearHit = rear.AddComponent<BoxCollider>();
            rearHit.isTrigger = true; rearHit.center = new Vector3(0, .30f, .10f);
            rearHit.size = new Vector3(.85f, .75f, .65f);
            var rearSeat = rear.AddComponent<WagonSeat>();
            rearSeat.Anchor = rear.transform;
            rearSeat.ExitOffset = new Vector3(0f, 0f, 1.25f);
            rearSeat.Label = "Seat";
            HaldorWagonPlugin.Log.LogDebug("Two forward-facing seats and one rear-facing seat ready");
        }
        public float GetHoverOffset() { return 0f; }
        public string GetHoverName() { return Label; }
        public string GetHoverText() { return Localization.instance.Localize(Label + "\n[<color=yellow><b>$KEY_Use</b></color>] Sit"); }
        public bool UseItem(Humanoid user, ItemDrop.ItemData item) { return false; }
        public bool Interact(Humanoid user, bool hold, bool alt)
        {
            var player = user as Player;
            var net = GetComponentInParent<ZNetView>();
            if (hold || player == null || net == null || !net.IsValid() || Time.time-lastUse < 1f
                || Vector3.Distance(player.transform.position, Anchor.position) > 3f
                || player.IsEncumbered() || player.IsAttached()) return false;
            // Same occupancy check as vanilla Chair. Broader radius tolerates moving
            // remote player interpolation; anchors are 1.24m apart.
            if (Player.GetClosestPlayer(Anchor.position, .35f) != null)
            {
                player.Message(MessageHud.MessageType.Center, "$msg_blocked");
                return false;
            }
            lastUse = Time.time;
            player.AttachStart(Anchor, net.gameObject, true, false, false, "attach_chair", ExitOffset, null);
            HaldorWagonPlugin.Log.LogDebug("Wagon passenger attached: " + gameObject.name);
            return false;
        }
    }
}
