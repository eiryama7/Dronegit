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
        private Vector3 velocity;
        private Material trailMaterial;

        private void Awake()
        {
            body = GetComponent<Rigidbody>();
            var networkBody = GetComponent<Unity.Netcode.Components.NetworkRigidbody>();
            if (networkBody != null) networkBody.AutoUpdateKinematicState = false;
            body.isKinematic = true;
            var trail = gameObject.AddComponent<TrailRenderer>();
            trail.time = .18f;
            trail.startWidth = .18f;
            trail.endWidth = .02f;
            trail.minVertexDistance = .1f;
            trail.startColor = new Color(1f, .85f, .1f);
            trail.endColor = new Color(1f, .3f, .05f, 0);
            var shader = Resources.Load<Shader>("OnlineRope");
            if (shader != null) { trailMaterial = new Material(shader); trail.sharedMaterial = trailMaterial; }
        }

        public void InitializeServer(int firingSlot, Vector3 direction)
        {
            initialOwnerSlot = firingSlot;
            launchDirection = direction.normalized;
        }

        public override void OnNetworkSpawn()
        {
            body.isKinematic = true;
            if (!IsServer) return;
            body.useGravity = false;
            ownerSlot.Value = initialOwnerSlot;
            velocity = launchDirection * speed;
            StartCoroutine(DespawnAfterLifetime());
        }

        private void FixedUpdate()
        {
            if (!IsSpawned || !IsServer || consumed) return;
            var match = OnlineMatchManager.Instance;
            if (match == null || !match.CanPlay()) { NetworkObject.Despawn(true); return; }
            var target = match != null ? match.GetPlayer(1 - ownerSlot.Value) : null;
            if (target != null && target.IsSpawned && target.Alive.Value)
            {
                var offset = target.transform.position - body.position;
                if (!Physics.Raycast(body.position, offset.normalized, out var obstruction, offset.magnitude,
                    Physics.DefaultRaycastLayers, QueryTriggerInteraction.Ignore) || obstruction.collider.GetComponentInParent<OnlinePlayerController>() == target)
                    velocity = OnlineProjectileSteering.Turn(velocity, offset, Time.fixedDeltaTime);
            }
            var step = velocity * Time.fixedDeltaTime;
            if (FindFirstHit(body.position, step, ownerSlot.Value, out var hit)) ConsumeHit(hit);
            else body.MovePosition(body.position + step);
        }

        internal static bool FindFirstHit(Vector3 origin, Vector3 step, int shooter, out Collider hit)
        {
            // Include the starting volume: SphereCast alone does not report initial overlaps.
            foreach (var collider in Physics.OverlapSphere(origin, OnlineMatchRules.ProjectileRadius,
                Physics.DefaultRaycastLayers, QueryTriggerInteraction.Ignore))
                if (CanHit(collider, shooter)) { hit = collider; return true; }
            var hits = Physics.SphereCastAll(origin, OnlineMatchRules.ProjectileRadius, step.normalized, step.magnitude,
                Physics.DefaultRaycastLayers, QueryTriggerInteraction.Ignore);
            System.Array.Sort(hits, (a, b) => a.distance.CompareTo(b.distance));
            foreach (var candidate in hits)
                if (CanHit(candidate.collider, shooter)) { hit = candidate.collider; return true; }
            hit = null;
            return false;
        }
        private static bool CanHit(Collider other, int shooter)
        {
            if (other == null || other.isTrigger || other.GetComponentInParent<OnlineProjectile>() != null) return false;
            var player = other.GetComponentInParent<OnlinePlayerController>();
            return player == null || (player.Slot != shooter && player.Alive.Value);
        }

        private void OnTriggerEnter(Collider other)
        {
            if (IsServer && IsSpawned && !consumed && CanHit(other, ownerSlot.Value)) ConsumeHit(other);
        }
        private void ConsumeHit(Collider other)
        {
            if (consumed) return;
            consumed = true;
            var player = other.GetComponentInParent<OnlinePlayerController>();
            bool accepted = player != null && player.ApplyProjectileHitServer();
#if UNITY_EDITOR || (DEVELOPMENT_BUILD && UNITY_STANDALONE)
            if (FindFirstObjectByType<OnlineSmokeProbe>() != null)
                Debug.Log($"SMOKE projectile contact: collider={other.name} position={body.position} target={(player != null ? player.Slot : -1)} accepted={accepted} time={NetworkManager.ServerTime.Time}");
#endif
            if (accepted)
                OnlineMatchManager.Instance?.GetPlayer(ownerSlot.Value)?.ReportHitServer(!player.Alive.Value);
            if (NetworkObject.IsSpawned)
            {
                NetworkObject.Despawn(true);
            }
        }

        public override void OnDestroy()
        {
            if (trailMaterial != null) Destroy(trailMaterial);
            base.OnDestroy();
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
