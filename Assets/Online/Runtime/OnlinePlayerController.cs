using System.Collections;
using System.Linq;
using Unity.Netcode;
using UnityEngine;

namespace DroneExpress.Online
{
    [RequireComponent(typeof(NetworkObject), typeof(Rigidbody))]
    public sealed class OnlinePlayerController : NetworkBehaviour
    {
        [SerializeField, Range(0, 1)] private int slot;
        [SerializeField] private float maxSpeed = 20f;
        [SerializeField] private float crashDamageSpeed = 12f;
        [SerializeField] private Transform muzzle;
        [SerializeField] private Camera localCamera;

        public readonly NetworkVariable<int> Hp = new(OnlineMatchRules.MaxHp);
        public readonly NetworkVariable<bool> Alive = new(true);
        public readonly NetworkVariable<double> InvulnerableUntil = new(0d);
        public readonly NetworkVariable<bool> SceneReady = new(false);
        public readonly NetworkVariable<bool> MatchReady = new(false);
        public readonly NetworkVariable<double> RespawnAt = new(0d);
        public readonly NetworkVariable<double> HinderedUntil = new(0d);

        private Rigidbody body;
        private Vector3 spawnPosition;
        private Quaternion spawnRotation;
        private double lastDamageTime = -100d;
        private double lastFireTime = -100d;
        private bool controlsLocked;
        private bool readyReported;
        private readonly SceneOneFlightMotor flightMotor = new();
        private OnlineMatchControls matchControls;
        private double pickupBlockedUntil;
        private float nextPickupRequest;
        private OnlinePlayerFeedback feedback;
        private float lastCollisionFeedback = -10f;
        private double nextLocalShot;
        private OnlineCargo carriedView;
        private float nextCarrySearch;

        public int Slot => slot;
        public Camera LocalCamera => localCamera;
        public OnlineCargo CarriedCargo { get; private set; }
        public int MaxHp => OnlineMatchManager.Instance != null ? OnlineMatchManager.Instance.Settings.Value.MaxHp : OnlineMatchRules.MaxHp;
        public float RespawnRemaining => IsSpawned && !Alive.Value ? SecondsRemaining(RespawnAt.Value, NetworkManager.ServerTime.Time) : 0f;
        public bool IsHindered => IsSpawned && Alive.Value && NetworkManager.ServerTime.Time < HinderedUntil.Value;
        internal static float SecondsRemaining(double deadline, double now) => (float)System.Math.Max(0d, deadline - now);

        private void Awake()
        {
            body = GetComponent<Rigidbody>();
            body.constraints |= RigidbodyConstraints.FreezeRotation;
            flightMotor.Reset(body);
            spawnPosition = transform.position;
            spawnRotation = transform.rotation;
            CacheLocalCamera();
            feedback = gameObject.AddComponent<OnlinePlayerFeedback>();
            feedback.Initialize(this);
        }

        public void Configure(int playerSlot, Transform firePoint)
        {
            slot = Mathf.Clamp(playerSlot, 0, 1);
            muzzle = firePoint;
            CacheLocalCamera();
        }

        public override void OnNetworkSpawn()
        {
            NetworkObject.DontDestroyWithOwner = true;
            readyReported = false;
            Hp.OnValueChanged += OnHpChanged;
            Alive.OnValueChanged += OnAliveChanged;
            feedback.SetBroken(!Alive.Value, false);
            StartCoroutine(RegisterWhenManagerReady());
            ApplyLocalOwnershipState();
        }

        public override void OnGainedOwnership()
        {
            readyReported = false;
            ApplyLocalOwnershipState();
        }

        public override void OnNetworkDespawn()
        {
            StopAllCoroutines();
            Hp.OnValueChanged -= OnHpChanged;
            Alive.OnValueChanged -= OnAliveChanged;
            feedback.SetBroken(false, false);
            OnlineMatchManager.Instance?.UnregisterPlayer(this);
            foreach (var camera in GetComponentsInChildren<Camera>(true)) camera.enabled = false;
            foreach (var listener in GetComponentsInChildren<AudioListener>(true)) listener.enabled = false;
            RemoveLocalControls();
        }

        public override void OnLostOwnership()
        {
            ApplyLocalOwnershipState();
        }

        private IEnumerator RegisterWhenManagerReady()
        {
            while (IsSpawned && OnlineMatchManager.Instance == null)
            {
                yield return null;
            }

            if (IsSpawned) OnlineMatchManager.Instance?.RegisterPlayer(this);
        }

        private void ApplyLocalOwnershipState()
        {
            CacheLocalCamera();
            var hasLocalControl = HasLocalControl();
            if (hasLocalControl && matchControls == null) matchControls = OnlineMatchControls.Create(this);
            else if (!hasLocalControl) RemoveLocalControls();
            if (body != null)
            {
                body.isKinematic = !hasLocalControl;
                body.interpolation = hasLocalControl ? RigidbodyInterpolation.Interpolate : RigidbodyInterpolation.None;
            }

            var cameras = GetComponentsInChildren<Camera>(true);
            for (var i = 0; i < cameras.Length; i++)
            {
                var isLocalCamera = hasLocalControl && cameras[i] == localCamera;
                cameras[i].rect = new Rect(0f, 0f, 1f, 1f);
                cameras[i].enabled = isLocalCamera;
                cameras[i].gameObject.SetActive(isLocalCamera);
                if (cameras[i].TryGetComponent<AudioListener>(out var listener))
                {
                    listener.enabled = isLocalCamera;
                }
            }
        }

        private void CacheLocalCamera()
        {
            if (localCamera != null)
            {
                return;
            }

            var cameras = GetComponentsInChildren<Camera>(true);
            localCamera = cameras.FirstOrDefault(camera => camera.name == "Main Camera") ?? cameras.FirstOrDefault();
        }

        private bool HasLocalControl()
        {
            if (!IsSpawned || !IsOwner || NetworkManager == null)
            {
                return false;
            }

            return NetworkManager.IsServer ? slot == 0 : slot == 1;
        }

        private void RemoveLocalControls()
        {
            if (matchControls != null)
            {
                Destroy(matchControls.gameObject);
                matchControls = null;
                OnlineTouchInput.Reset();
            }
        }

        private bool CanControl() => HasLocalControl() && !controlsLocked && Alive.Value &&
            !(OnlineSessionController.Instance?.MobileInputBlocked ?? false) &&
            OnlineMatchManager.Instance != null && OnlineMatchManager.Instance.CanPlay();

        private void Update()
        {
            if (!HasLocalControl()) return;
            if (!readyReported && OnlineMatchManager.Instance != null && localCamera != null)
            {
                readyReported = true;
                ReportSceneReadyServerRpc();
            }
            if (OnlineControlInput.ReadyPressed) ConfirmMatchReady();
            if (!CanControl()) return;
            if (OnlineControlInput.FirePressed) Fire();
            if (OnlineControlInput.CargoPressed) ReleaseCargo();
            if (OnlineControlInput.CameraPressed) CycleCamera();
        }

        public void ConfirmMatchReady()
        {
            if (HasLocalControl() && OnlineMatchManager.Instance != null &&
                OnlineMatchManager.Instance.Phase.Value == OnlineMatchPhase.Waiting)
                ConfirmMatchReadyServerRpc();
        }

        public void RequestRematch()
        {
            if (HasLocalControl() && OnlineMatchManager.Instance != null)
                RequestRematchServerRpc(OnlineMatchManager.Instance.RoundNumber.Value);
        }

        [ServerRpc]
        private void RequestRematchServerRpc(int round) => OnlineMatchManager.Instance?.VoteRematchServer(this, round);

        [ServerRpc]
        private void ConfirmMatchReadyServerRpc()
        {
            if (IsSpawned && SceneReady.Value && OnlineMatchManager.Instance != null &&
                OnlineMatchManager.Instance.Phase.Value == OnlineMatchPhase.Waiting)
                MatchReady.Value = true;
        }

        public void Fire()
        {
            if (!CanControl()) return;
            if (NetworkManager.ServerTime.Time < nextLocalShot) return;
            nextLocalShot = NetworkManager.ServerTime.Time + OnlineMatchRules.FireCooldownSeconds;
            var fireTransform = muzzle != null ? muzzle : transform;
            RequestFireServerRpc(fireTransform.position + transform.forward * 2.5f, transform.forward);
        }

        public void ReleaseCargo()
        {
            if (CanControl()) ToggleCargoServerRpc();
        }

        public void CycleCamera()
        {
            if (!CanControl()) return;
            var cameras = GetComponentsInChildren<Camera>(true);
            if (cameras.Length == 0) return;
            var next = (System.Array.IndexOf(cameras, localCamera) + 1) % cameras.Length;
            localCamera = cameras[next];
            ApplyLocalOwnershipState();
        }

        private void FixedUpdate()
        {
            if (!HasLocalControl() || body == null) return;
            if (!CanControl())
            {
                flightMotor.Reset(body);
                body.linearVelocity = Vector3.zero;
                body.angularVelocity = Vector3.zero;
                return;
            }
            var input = OnlineControlInput.Read();
            if (Time.unscaledTime >= nextCarrySearch)
            {
                nextCarrySearch = Time.unscaledTime + .2f;
                carriedView = FindObjectsByType<OnlineCargo>(FindObjectsSortMode.None).FirstOrDefault(c =>
                    c.IsSpawned && c.Phase.Value == OnlineCargoPhase.Carried && c.CarrierSlot.Value == slot);
            }
            float cargoScale = carriedView != null && carriedView.IsSpawned && carriedView.CarrierSlot.Value == slot &&
                carriedView.Phase.Value == OnlineCargoPhase.Carried ? OnlineCargoRules.MoveScale(carriedView.Kind.Value) : 1f;
            float moveScale = Mathf.Min(cargoScale, IsHindered ? OnlineMatchRules.HitMoveScale : 1f);
            if (moveScale < 1f)
            {
                input = new OnlineControlState(input.Horizontal * moveScale, input.Vertical * moveScale,
                    input.Yaw, input.Lift, input.Descend, input.Slow, input.KeyboardLift, input.KeyboardDescent);
                var horizontal = Vector3.ClampMagnitude(new Vector3(body.linearVelocity.x, 0, body.linearVelocity.z), maxSpeed * moveScale);
                body.linearVelocity = new Vector3(horizontal.x, body.linearVelocity.y, horizontal.z);
            }
            flightMotor.Step(body, input, Time.fixedDeltaTime, Time.time);
        }

        private void OnCollisionStay(Collision collision) => TryContactPickup(collision);

        private void TryContactPickup(Collision collision)
        {
            if (!CanControl() || Time.unscaledTime < nextPickupRequest) return;
            var cargo = collision.gameObject.GetComponentInParent<OnlineCargo>();
            if (cargo == null || !cargo.IsAvailable) return;
            nextPickupRequest = Time.unscaledTime + 0.15f;
            RequestPickupServerRpc(new NetworkObjectReference(cargo.NetworkObject));
        }

        [ServerRpc]
        private void RequestPickupServerRpc(NetworkObjectReference cargoReference)
        {
            if (!IsSpawned || !Alive.Value || NetworkManager.ServerTime.Time < pickupBlockedUntil ||
                OnlineMatchManager.Instance == null || !OnlineMatchManager.Instance.CanPlay()) return;
            if (cargoReference.TryGet(out var obj) && obj.TryGetComponent<OnlineCargo>(out var cargo))
                cargo.TryCarryServer(this);
        }

        public bool CanPickupServer => IsServer && IsSpawned && Alive.Value &&
            NetworkManager.ServerTime.Time >= pickupBlockedUntil;

        private void OnCollisionEnter(Collision collision)
        {
            TryContactPickup(collision);
            if (!CanControl() || collision.gameObject.GetComponentInParent<OnlineCargo>() != null ||
                collision.gameObject.GetComponentInParent<OnlineProjectile>() != null)
            {
                return;
            }

            if (collision.relativeVelocity.magnitude >= 2f && Time.unscaledTime - lastCollisionFeedback >= .3f)
            {
                lastCollisionFeedback = Time.unscaledTime;
                feedback.Impact(collision.contactCount > 0 ? collision.GetContact(0).point : transform.position);
                matchControls?.ShowNotice("衝突！", new Color(1f, .65f, .15f), .5f);
            }
            if (collision.relativeVelocity.magnitude >= crashDamageSpeed)
            {
                RequestCrashDamageServerRpc(collision.relativeVelocity.magnitude);
            }
        }

        [ServerRpc]
        private void ReportSceneReadyServerRpc()
        {
            SceneReady.Value = true;
        }

        public void ResetConnectionServer()
        {
            if (!IsServer || !IsSpawned) return;
            SceneReady.Value = false;
            ForceDropCargoServer();
        }

        [ServerRpc]
        private void RequestCrashDamageServerRpc(float impactSpeed)
        {
            if (impactSpeed >= crashDamageSpeed && impactSpeed <= maxSpeed * 4f)
            {
                ApplyDamageServer(1);
            }
        }

        [ServerRpc]
        private void RequestFireServerRpc(Vector3 origin, Vector3 direction)
        {
            if (!IsSpawned || !Alive.Value || OnlineMatchManager.Instance == null || !OnlineMatchManager.Instance.CanPlay() ||
                !IsFinite(origin) || !IsFinite(direction) || direction.sqrMagnitude < 0.01f)
            {
                return;
            }

            var now = NetworkManager.ServerTime.Time;
            if (now - lastFireTime < OnlineMatchRules.FireCooldownSeconds || Vector3.Distance(origin, transform.position) > 10f)
            {
                return;
            }

            var assets = Resources.Load<OnlineNetworkAssets>("OnlineNetworkAssets");
            if (assets == null || assets.ProjectilePrefab == null)
            {
                return;
            }

            lastFireTime = now;
            var projectileObject = Instantiate(assets.ProjectilePrefab, origin, Quaternion.LookRotation(direction.normalized));
            var projectile = projectileObject.GetComponent<OnlineProjectile>();
            projectile.InitializeServer(slot, direction.normalized);
            projectileObject.GetComponent<NetworkObject>().Spawn(true);
            ShotFeedbackClientRpc();
        }

        [ServerRpc]
        private void ToggleCargoServerRpc()
        {
            if (!IsSpawned || !Alive.Value || OnlineMatchManager.Instance == null ||
                !OnlineMatchManager.Instance.CanPlay()) return;
            // Like 1-1: contact picks up automatically; R / south button releases only.
            ForceDropCargoServer();
        }

        public bool ApplyProjectileHitServer()
        {
            if (!ApplyDamageServer(1)) return false;
            if (Alive.Value) HinderedUntil.Value = NetworkManager.ServerTime.Time + OnlineMatchRules.HitSlowSeconds;
            ForceDropCargoServer();
            return true;
        }

        private bool ApplyDamageServer(int amount)
        {
            if (!IsServer || !IsSpawned || !Alive.Value || OnlineMatchManager.Instance == null || !OnlineMatchManager.Instance.CanPlay())
            {
                return false;
            }

            var now = NetworkManager.ServerTime.Time;
            if (now < InvulnerableUntil.Value || now - lastDamageTime < OnlineMatchRules.DamageCooldownSeconds)
            {
                return false;
            }

            lastDamageTime = now;
            Hp.Value = Mathf.Max(0, Hp.Value - Mathf.Max(1, amount));
            if (Hp.Value == 0)
            {
                StartCoroutine(RespawnServer());
            }
            return true;
        }

        private IEnumerator RespawnServer()
        {
            RespawnAt.Value = NetworkManager.ServerTime.Time + OnlineMatchManager.Instance.Settings.Value.RespawnSeconds;
            HinderedUntil.Value = 0;
            Alive.Value = false;
            ForceDropCargoServer();
            SetControlLockClientRpc(true);
            yield return new WaitForSecondsRealtime(OnlineMatchManager.Instance.Settings.Value.RespawnSeconds);

            if (!IsServer || !IsSpawned || OnlineMatchManager.Instance == null || OnlineMatchManager.Instance.Phase.Value == OnlineMatchPhase.Finished)
            {
                yield break;
            }

            transform.SetPositionAndRotation(spawnPosition, spawnRotation);
            TeleportOwnerClientRpc(spawnPosition, spawnRotation);
            if (body != null && !body.isKinematic)
            {
                body.linearVelocity = Vector3.zero;
                body.angularVelocity = Vector3.zero;
            }
            Hp.Value = MaxHp;
            Alive.Value = true;
            RespawnAt.Value = 0;
            InvulnerableUntil.Value = NetworkManager.ServerTime.Time + OnlineMatchRules.RespawnInvulnerabilitySeconds;
            SetControlLockClientRpc(false);
        }

        private void OnHpChanged(int before, int after)
        {
            if (after >= before || OnlineMatchManager.Instance == null || !OnlineMatchManager.Instance.CanPlay()) return;
            feedback.Damage();
            if (IsOwner) matchControls?.ShowNotice($"被弾・ダメージ！  HP −{before - after}", Color.red, .8f);
        }
        private void OnAliveChanged(bool before, bool after) => feedback.SetBroken(!after, true);

        [ClientRpc]
        private void ShotFeedbackClientRpc() { if (IsOwner) feedback.PlayShot(); }

        public void ReportHitServer(bool destroyed)
        {
            if (IsServer && IsSpawned) HitConfirmedClientRpc(destroyed);
        }

        public void PresentDelivery(int scoringSlot, int points)
        {
            if (!HasLocalControl()) return;
            matchControls?.ShowDelivery(points, scoringSlot == slot);
            if (scoringSlot == slot) feedback.PlayDelivery();
        }

        public void PresentSpecialNotice(bool started)
        {
            if (!HasLocalControl()) return;
            matchControls?.ShowNotice(started ? "特別配送が出現！ 中央の金色の荷物へ" : "特別配送の受付終了", new Color(1f, .8f, .2f), 3f);
            if (started) feedback.PlayHitConfirm();
        }
        [ClientRpc]
        private void HitConfirmedClientRpc(bool destroyed)
        {
            if (!IsOwner) return;
            feedback.PlayHitConfirm();
            matchControls?.ShowNotice(destroyed ? "撃墜！" : "命中！  相手が減速", new Color(1f, .85f, .2f), 1f);
        }

        [ClientRpc]
        private void TeleportOwnerClientRpc(Vector3 position, Quaternion rotation)
        {
            if (!IsOwner)
            {
                return;
            }

            transform.SetPositionAndRotation(position, rotation);
            var networkTransform = GetComponent<Unity.Netcode.Components.NetworkTransform>();
            if (networkTransform != null && networkTransform.CanCommitToTransform)
                networkTransform.Teleport(position, rotation, transform.localScale);
            flightMotor.Reset(body);
            if (body != null)
            {
                body.linearVelocity = Vector3.zero;
                body.angularVelocity = Vector3.zero;
            }
        }

        [ClientRpc]
        private void SetControlLockClientRpc(bool locked)
        {
            controlsLocked = locked;
        }

        public void SetCarriedCargoServer(OnlineCargo value)
        {
            if (IsServer)
            {
                CarriedCargo = value;
            }
        }

        public void ForceDropCargoServer()
        {
            if (!IsServer || CarriedCargo == null)
            {
                return;
            }

            var item = CarriedCargo;
            pickupBlockedUntil = NetworkManager.ServerTime.Time + 1.0d;
            CarriedCargo = null;
            item.DropServer();
        }

        public void SetMatchFinishedServer()
        {
            if (!IsServer || !IsSpawned)
            {
                return;
            }

            SetControlLockClientRpc(true);
            ForceDropCargoServer();
        }

        private void OnGUI()
        {
            if (!HasLocalControl() || !IsSpawned || OnlineMobileSupport.IsNativeMobile ||
                (OnlineMatchManager.Instance != null && OnlineMatchManager.Instance.Phase.Value == OnlineMatchPhase.Finished))
            {
                return;
            }

            var oldSkin = GUI.skin;
            if (OnlineSessionController.Instance != null) GUI.skin = OnlineSessionController.Instance.GetOnlineSkin(oldSkin);
            try { DrawHud(); }
            finally { GUI.skin = oldSkin; }
        }

        private void DrawHud()
        {
            var manager = OnlineMatchManager.Instance;
            if (manager != null)
            {
                GUI.Box(new Rect(20f, 20f, 260f, 100f),
                    $"HP {Hp.Value}/{MaxHp}\n得点 {manager.GetScore(slot)}\n{GetPhaseLabel(manager)}");

                if (GUI.Button(new Rect(20f, 130f, 260f, 48f), "オンラインルームを退出"))
                {
                    OnlineSessionController.Instance?.LeaveRoom();
                }
            }


        }

        private static bool IsFinite(Vector3 value) =>
            !float.IsNaN(value.x) && !float.IsInfinity(value.x) &&
            !float.IsNaN(value.y) && !float.IsInfinity(value.y) &&
            !float.IsNaN(value.z) && !float.IsInfinity(value.z);

        internal static string GetPhaseLabel(OnlineMatchManager manager)
        {
            return manager.Phase.Value switch
            {
                OnlineMatchPhase.Countdown => $"開始まで {Mathf.CeilToInt(manager.PhaseSeconds.Value)}",
                OnlineMatchPhase.Playing => $"残り {Mathf.CeilToInt(manager.RemainingSeconds.Value)}秒",
                OnlineMatchPhase.Overtime => $"延長 残り {Mathf.CeilToInt(manager.RemainingSeconds.Value)}秒",
                OnlineMatchPhase.Reconnecting => $"再接続待ち {Mathf.CeilToInt(manager.PhaseSeconds.Value)}秒",
                OnlineMatchPhase.Finished => manager.WinnerSlot.Value < 0 ? "引き分け" : $"Player {manager.WinnerSlot.Value + 1} 勝利",
                _ => "待機中"
            };
        }
    }

}
