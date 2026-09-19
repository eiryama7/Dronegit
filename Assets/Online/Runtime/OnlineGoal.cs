using Unity.Netcode;
using UnityEngine;

namespace DroneExpress.Online
{
    public sealed class OnlineGoal : MonoBehaviour
    {
        [SerializeField, Range(0, 1)] private int scoringSlot;
        private BoxCollider deliveryZone;
        public int ScoringSlot => scoringSlot;
        public Vector3 DeliveryPoint => deliveryZone != null ? deliveryZone.bounds.center : transform.position;

        private void Awake()
        {
            // Keep the solid landing pad. A separate trigger also detects remote,
            // kinematic cargo; static mesh collisions alone cannot do that.
            var mesh = GetComponent<MeshCollider>();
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

        private void TryDeliver(OnlineCargo cargo)
        {
            if (NetworkManager.Singleton == null || !NetworkManager.Singleton.IsServer || cargo == null)
            {
                return;
            }

            cargo.DeliverServer(scoringSlot);
        }
    }
}
