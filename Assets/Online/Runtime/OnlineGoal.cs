using Unity.Netcode;
using UnityEngine;

namespace DroneExpress.Online
{
    public sealed class OnlineGoal : MonoBehaviour
    {
        [SerializeField, Range(0, 1)] private int scoringSlot;
        private BoxCollider deliveryZone;
        private Collider landingPad;
        public int ScoringSlot => scoringSlot;
        public Vector3 DeliveryPoint => deliveryZone != null ? deliveryZone.bounds.center : transform.position;

        private void Awake()
        {
            // Keep the solid landing pad. A separate trigger also detects remote,
            // kinematic cargo; static mesh collisions alone cannot do that.
            var mesh = GetComponent<MeshCollider>();
            landingPad = mesh;
            if (mesh == null || mesh.sharedMesh == null) return;
            var bounds = mesh.sharedMesh.bounds;
            deliveryZone = gameObject.AddComponent<BoxCollider>();
            deliveryZone.isTrigger = true;
            float height = 3f / Mathf.Max(.001f, Mathf.Abs(transform.lossyScale.y));
            deliveryZone.center = bounds.center + Vector3.up * (bounds.extents.y + height * .5f);
            deliveryZone.size = new Vector3(bounds.size.x, height, bounds.size.z);
        }

        public void Configure(int slot)
        {
            scoringSlot = Mathf.Clamp(slot, 0, 1);
        }

        private void OnTriggerEnter(Collider other)
        {
            TryDeliver(other.GetComponentInParent<OnlineCargo>());
        }

        private void OnTriggerStay(Collider other) => TryDeliver(other.GetComponentInParent<OnlineCargo>());

        private void OnCollisionEnter(Collision collision)
        {
            TryDeliver(collision.gameObject.GetComponentInParent<OnlineCargo>());
        }
        private void OnCollisionStay(Collision collision) => TryDeliver(collision.gameObject.GetComponentInParent<OnlineCargo>());

        private void TryDeliver(OnlineCargo cargo)
        {
            if (NetworkManager.Singleton == null || !NetworkManager.Singleton.IsServer || cargo == null || !cargo.CanDeliver)
            {
                return;
            }

            // The tall trigger only locates candidates. Require the released box to
            // actually reach the solid pad, rather than score while flying above it.
            if (IsOnLandingPad(cargo.GetComponent<Collider>(), landingPad)) cargo.DeliverServer(scoringSlot);
        }

        internal static bool IsOnLandingPad(Collider cargo, Collider pad)
        {
            if (cargo == null || pad == null || !cargo.enabled || !pad.enabled) return false;
            var bounds = cargo.bounds;
            var origin = bounds.center;
            return pad.Raycast(new Ray(origin, Vector3.down), out var hit, bounds.extents.y + .18f) && hit.normal.y > .5f;
        }
    }
}
