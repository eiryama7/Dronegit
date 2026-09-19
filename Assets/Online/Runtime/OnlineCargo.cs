using Unity.Netcode;
using Unity.Netcode.Components;
using UnityEngine;

namespace DroneExpress.Online
{
    [RequireComponent(typeof(NetworkObject), typeof(Rigidbody))]
    public sealed class OnlineCargo : NetworkBehaviour
    {
        public readonly NetworkVariable<OnlineCargoPhase> Phase = new(OnlineCargoPhase.Spawned);
        public readonly NetworkVariable<int> CarrierSlot = new(-1);
        public readonly NetworkVariable<int> SpawnPointId = new(-1);
        private readonly NetworkVariable<Vector3> motionVelocity = new(Vector3.zero,
            NetworkVariableReadPermission.Everyone, NetworkVariableWritePermission.Owner);

        private Rigidbody body;
        private int initialSpawnPointId = -1;
        private Collider[] cargoColliders;
        private float originalMass;
        private SpringJoint ropeJoint;
        private LineRenderer ropeLine;
        private Material ropeMaterial;

        public bool IsAvailable => IsSpawned && (Phase.Value == OnlineCargoPhase.Spawned || Phase.Value == OnlineCargoPhase.Dropped);

        private void Awake()
        {
            body = GetComponent<Rigidbody>();
            // Configure old generated prefabs too, before any NetworkBehaviour spawns.
            // Cargo and drone must share the same physics authority while jointed.
            var networkTransform = GetComponent<NetworkTransform>();
            if (networkTransform != null)
            {
                networkTransform.UseUnreliableDeltas = false;
                networkTransform.SwitchTransformSpaceWhenParented = true;
                networkTransform.AuthorityMode = NetworkTransform.AuthorityModes.Owner;
            }
            var networkBody = GetComponent<NetworkRigidbody>();
            if (networkBody != null) networkBody.AutoUpdateKinematicState = false;
            NetworkObject.DontDestroyWithOwner = true;
            cargoColliders = GetComponentsInChildren<Collider>();
            var bounds = GetComponent<Collider>().bounds;
            originalMass = Mathf.Max(.01f, bounds.size.x * bounds.size.y * bounds.size.z);
            body.mass = originalMass;
            body.angularDamping = .05f;
            body.isKinematic = true;
            ropeLine = GetComponent<LineRenderer>() ?? gameObject.AddComponent<LineRenderer>();
            ropeLine.useWorldSpace = true;
            ropeLine.startWidth = ropeLine.endWidth = .125f;
            ropeLine.startColor = ropeLine.endColor = new Color(.5333333f, .4f, .2666667f);
            ropeLine.positionCount = 0;
            var shader = Resources.Load<Shader>("OnlineRope");
            if (shader != null) { ropeMaterial = new Material(shader); ropeLine.sharedMaterial = ropeMaterial; }
        }

        public void InitializeServer(int spawnPointId)
        {
            initialSpawnPointId = spawnPointId;
        }

        public override void OnNetworkSpawn()
        {
            Phase.OnValueChanged += OnPhaseChanged;
            ApplyCarryPhysics();
            if (!IsServer) return;
            SpawnPointId.Value = initialSpawnPointId;
            Phase.Value = OnlineCargoPhase.Spawned;
            CarrierSlot.Value = -1;
        }

        public override void OnNetworkDespawn()
        {
            Phase.OnValueChanged -= OnPhaseChanged;
            RemoveJoint();
            ropeLine.positionCount = 0;
        }

        public override void OnGainedOwnership() => ApplyCarryPhysics();
        public override void OnLostOwnership() { RemoveJoint(); body.isKinematic = true; }
        public override void OnDestroy()
        {
            if (ropeMaterial != null) Destroy(ropeMaterial);
            base.OnDestroy();
        }

        private void FixedUpdate()
        {
            if (!IsSpawned) return;
            ApplyCarryPhysics();
            if (IsOwner && !body.isKinematic) motionVelocity.Value = body.linearVelocity;
        }

        private void LateUpdate()
        {
            var carrier = IsSpawned && Phase.Value == OnlineCargoPhase.Carried
                ? OnlineMatchManager.Instance?.GetPlayer(CarrierSlot.Value) : null;
            ropeLine.positionCount = carrier != null && carrier.IsSpawned ? 2 : 0;
            if (ropeLine.positionCount == 2)
            {
                ropeLine.SetPosition(0, transform.position);
                ropeLine.SetPosition(1, carrier.transform.position);
            }
        }

        private void RemoveJoint()
        {
            if (ropeJoint == null) return;
            // Disable forces immediately; Destroy is deferred until the end of the frame.
            ropeJoint.spring = ropeJoint.damper = 0f;
            ropeJoint.connectedBody = null;
            Destroy(ropeJoint);
            ropeJoint = null;
        }

        private void OnCollisionEnter(Collision collision) => TryContactPickup(collision);
        private void OnCollisionStay(Collision collision) => TryContactPickup(collision);
        private void TryContactPickup(Collision collision)
        {
            // Cargo physics belongs to the host. A short collision can finish before
            // the interpolated cargo reaches the guest, so do not rely only on its RPC.
            if (!IsServer || !IsAvailable) return;
            var player = collision.gameObject.GetComponentInParent<OnlinePlayerController>();
            if (player != null) TryCarryServer(player);
        }

        private void OnPhaseChanged(OnlineCargoPhase previous, OnlineCargoPhase next) => ApplyCarryPhysics();
        private void ApplyCarryPhysics()
        {
            bool carried = Phase.Value == OnlineCargoPhase.Carried;
            body.isKinematic = !IsOwner || (carried && (OnlineMatchManager.Instance == null || !OnlineMatchManager.Instance.CanPlay()));
            body.useGravity = true;
            if (carried && IsOwner)
            {
                var carrier = OnlineMatchManager.Instance?.GetPlayer(CarrierSlot.Value);
                if (ropeJoint == null && carrier != null && carrier.IsSpawned && carrier.IsOwner)
                    ropeJoint = OnlineRopePhysics.Attach(body, carrier.GetComponent<Rigidbody>());
            }
            else
            {
                RemoveJoint();
                body.mass = originalMass;
                body.linearDamping = 0f;
            }
        }

        public bool IsWithinPickupRange(OnlinePlayerController player)
        {
            // Validate contact on the server with a small tolerance for owner-transform latency.
            var playerCollider = player.GetComponent<Collider>();
            if (playerCollider == null) return false;
            foreach (var collider in cargoColliders)
            {
                if (!collider.enabled || collider.isTrigger) continue;
                var bounds = collider.bounds;
                bounds.Expand(1.5f);
                if (bounds.Intersects(playerCollider.bounds)) return true;
            }
            return false;
        }

        public bool TryCarryServer(OnlinePlayerController player)
        {
            if (!IsServer || player == null || !player.CanPickupServer || !IsAvailable || player.CarriedCargo != null ||
                !IsWithinPickupRange(player) ||
                OnlineMatchManager.Instance == null || !OnlineMatchManager.Instance.CanPlay())
            {
                return false;
            }

            if (!NetworkObject.TrySetParent(player.NetworkObject, true)) return false;
            CarrierSlot.Value = player.Slot;
            Phase.Value = OnlineCargoPhase.Carried;
            NetworkObject.ChangeOwnership(player.OwnerClientId);
            ApplyCarryPhysics();
            player.SetCarriedCargoServer(this);
            return true;
        }

        public void DropServer()
        {
            if (!IsServer || !IsSpawned || Phase.Value != OnlineCargoPhase.Carried)
            {
                return;
            }

            var formerCarrier = OnlineMatchManager.Instance?.GetPlayer(CarrierSlot.Value);
            formerCarrier?.SetCarriedCargoServer(null);
            var velocity = Vector3.ClampMagnitude(motionVelocity.Value, 100f);
            Phase.Value = OnlineCargoPhase.Dropped;
            CarrierSlot.Value = -1;
            NetworkObject.TryRemoveParent(true);
            NetworkObject.RemoveOwnership();
            ApplyCarryPhysics();
            body.linearVelocity = velocity;
            body.WakeUp();
            // Keep the release position and momentum; never teleport behind the drone.
        }

        public void DeliverServer(int scoringSlot)
        {
            if (!IsServer || !IsSpawned || Phase.Value == OnlineCargoPhase.Delivered || Phase.Value == OnlineCargoPhase.Respawning)
            {
                return;
            }

            OnlineMatchManager.Instance?.DeliverCargo(scoringSlot, this);
        }

        public void MarkDeliveredServer()
        {
            if (!IsServer)
            {
                return;
            }

            var formerCarrier = OnlineMatchManager.Instance?.GetPlayer(CarrierSlot.Value);
            formerCarrier?.SetCarriedCargoServer(null);
            Phase.Value = OnlineCargoPhase.Delivered;
            CarrierSlot.Value = -1;
            if (NetworkObject.IsSpawned)
            {
                NetworkObject.Despawn(true);
            }
        }
    }
}
