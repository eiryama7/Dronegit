using System.Collections;
using Unity.Netcode;
using UnityEngine;

namespace DroneExpress.Online
{
    [RequireComponent(typeof(NetworkObject), typeof(Rigidbody), typeof(Collider))]
    public sealed class OnlineProjectile : NetworkBehaviour
    {
        [SerializeField] private float speed = 75f;

        private readonly NetworkVariable<int> ownerSlot = new(-1);
        private Vector3 launchDirection;
        private Rigidbody body;
        private bool consumed;
        private int initialOwnerSlot = -1;

        private void Awake()
        {
            body = GetComponent<Rigidbody>();
        }

        public void InitializeServer(int firingSlot, Vector3 direction)
        {
            initialOwnerSlot = firingSlot;
            launchDirection = direction.normalized;
        }

        public override void OnNetworkSpawn()
        {
            if (!IsServer)
            {
                body.isKinematic = true;
                return;
            }

            body.useGravity = false;
            ownerSlot.Value = initialOwnerSlot;
            body.collisionDetectionMode = CollisionDetectionMode.ContinuousDynamic;
            body.linearVelocity = launchDirection * speed;
            StartCoroutine(DespawnAfterLifetime());
        }

        private void FixedUpdate()
        {
            if (!IsSpawned || !IsServer || consumed) return;
            var match = OnlineMatchManager.Instance;
            var target = match != null ? match.GetPlayer(1 - ownerSlot.Value) : null;
            if (target == null || !target.IsSpawned || !target.Alive.Value) return;
            var offset = target.transform.position - body.position;
            if (Physics.Raycast(body.position, offset.normalized, out var hit, offset.magnitude,
                    Physics.DefaultRaycastLayers, QueryTriggerInteraction.Ignore) &&
                hit.collider.GetComponentInParent<OnlinePlayerController>() != target) return;
            body.linearVelocity = OnlineProjectileSteering.Turn(body.linearVelocity, offset, Time.fixedDeltaTime);
        }

        private void OnTriggerEnter(Collider other)
        {
            if (!IsServer || !IsSpawned || consumed || other.isTrigger)
            {
                return;
            }

            var player = other.GetComponentInParent<OnlinePlayerController>();
            if (player != null && player.Slot == ownerSlot.Value)
            {
                return;
            }

            consumed = true;
            player?.ApplyProjectileHitServer();
            if (NetworkObject.IsSpawned)
            {
                NetworkObject.Despawn(true);
            }
        }

        private IEnumerator DespawnAfterLifetime()
        {
            yield return new WaitForSecondsRealtime(OnlineMatchRules.ProjectileLifetimeSeconds);
            if (IsServer && NetworkObject.IsSpawned)
            {
                NetworkObject.Despawn(true);
            }
        }
    }
}
