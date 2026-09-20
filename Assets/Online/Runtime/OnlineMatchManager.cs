using System.Collections;
using System.Collections.Generic;
using System.Linq;
using Unity.Netcode;
using UnityEngine;

namespace DroneExpress.Online
{
    [RequireComponent(typeof(NetworkObject))]
    public sealed class OnlineMatchManager : NetworkBehaviour
    {
        public static OnlineMatchManager Instance { get; private set; }

        [SerializeField] private GameObject cargoPrefab;
        [SerializeField] private float playerSpawnClearance = 14f;
        [SerializeField] private float cargoSpawnClearance = 7f;

        public readonly NetworkVariable<OnlineMatchPhase> Phase = new(OnlineMatchPhase.Waiting);
        public readonly NetworkVariable<float> RemainingSeconds = new(OnlineMatchRules.MatchSeconds);
        public readonly NetworkVariable<float> PhaseSeconds = new(0f);
        public readonly NetworkVariable<int> PlayerOneScore = new(0);
        public readonly NetworkVariable<int> PlayerTwoScore = new(0);
        public readonly NetworkVariable<int> WinnerSlot = new(-2);
        public readonly NetworkVariable<OnlineMatchSettings> Settings = new(OnlineMatchSettings.Default);
        public readonly NetworkVariable<int> RematchVotes = new(0);
        public readonly NetworkVariable<int> RoundNumber = new(1);
        public readonly NetworkVariable<bool> SpecialActive = new(false);
        public readonly NetworkVariable<float> SpecialSeconds = new(0);
        public readonly NetworkVariable<float> NextSpecialSeconds = new(OnlineCargoRules.SpecialInterval);
        public readonly NetworkVariable<Vector3> SpecialPosition = new(Vector3.zero);
        private OnlineCargo specialCargo;

        private readonly Dictionary<int, OnlinePlayerController> players = new();
        private readonly List<OnlineCargo> cargo = new();
        private List<CargoSpawnPoint> initialPoints;
        private List<CargoSpawnPoint> respawnPoints;
        private OnlineMatchPhase phaseBeforeReconnect;
        private bool resumeAfterCountdown;
        private readonly System.Random spawnRandom = new();
        private int previousSpecialPointId = -1;
        private int cargoSequence;

        public override void OnNetworkSpawn()
        {
            Instance = this;
            initialPoints = FindObjectsByType<CargoSpawnPoint>(FindObjectsSortMode.None)
                .Where(point => point.IsInitial).OrderBy(point => point.Id).ToList();
            respawnPoints = FindObjectsByType<CargoSpawnPoint>(FindObjectsSortMode.None)
                .Where(point => !point.IsInitial).OrderBy(point => point.Id).ToList();

            if (!IsServer)
            {
                return;
            }

            NetworkManager.OnClientDisconnectCallback += OnClientDisconnected;
            NetworkManager.OnClientConnectedCallback += OnClientConnected;
            var session = OnlineSessionController.Instance;
            Settings.Value = (session?.RematchSettings ?? session?.RoomSettings ?? OnlineMatchSettings.Default).Clamped();
            RoundNumber.Value = session?.MatchRound ?? 1;
            RemainingSeconds.Value = Settings.Value.MatchSeconds;
            Phase.Value = OnlineMatchPhase.Waiting;
            PhaseSeconds.Value = 60f;
            SpawnInitialCargo();
        }

        public override void OnNetworkDespawn()
        {
            StopAllCoroutines();
            if (Instance == this)
            {
                Instance = null;
            }

            if (NetworkManager != null)
            {
                NetworkManager.OnClientDisconnectCallback -= OnClientDisconnected;
                NetworkManager.OnClientConnectedCallback -= OnClientConnected;
            }
        }

        private void Update()
        {
            if (!IsServer || !IsSpawned)
            {
                return;
            }

            if (CanPlay()) UpdateSpecialDelivery(Time.unscaledDeltaTime);

            switch (Phase.Value)
            {
                case OnlineMatchPhase.Waiting:
                    if (BothPlayersReady() && players.Values.All(player => player.MatchReady.Value)) BeginCountdown();
                    else if (!BothPlayersReady())
                    {
                        PhaseSeconds.Value = Mathf.Max(0f, PhaseSeconds.Value - Time.unscaledDeltaTime);
                        if (PhaseSeconds.Value <= 0f) Finish(-1);
                    }
                    break;
                case OnlineMatchPhase.Countdown:
                    PhaseSeconds.Value = Mathf.Max(0f, PhaseSeconds.Value - Time.unscaledDeltaTime);
                    if (PhaseSeconds.Value <= 0f)
                    {
                        Phase.Value = resumeAfterCountdown ? phaseBeforeReconnect : OnlineMatchPhase.Playing;
                        resumeAfterCountdown = false;
                    }
                    break;
                case OnlineMatchPhase.Playing:
                    RemainingSeconds.Value = Mathf.Max(0f, RemainingSeconds.Value - Time.unscaledDeltaTime);
                    if (RemainingSeconds.Value <= 0f)
                    {
                        if (OnlineMatchRules.ShouldFinishRegulation(PlayerOneScore.Value, PlayerTwoScore.Value))
                        {
                            Finish(OnlineMatchRules.ResolveWinner(PlayerOneScore.Value, PlayerTwoScore.Value));
                        }
                        else if (Settings.Value.OvertimeSeconds > 0)
                        {
                            Phase.Value = OnlineMatchPhase.Overtime;
                            RemainingSeconds.Value = Settings.Value.OvertimeSeconds;
                        }
                        else Finish(-1);
                    }
                    break;
                case OnlineMatchPhase.Overtime:
                    RemainingSeconds.Value = Mathf.Max(0f, RemainingSeconds.Value - Time.unscaledDeltaTime);
                    if (RemainingSeconds.Value <= 0f)
                    {
                        Finish(-1);
                    }
                    break;
                case OnlineMatchPhase.Reconnecting:
                    if (BothPlayersReady())
                    {
                        resumeAfterCountdown = phaseBeforeReconnect != OnlineMatchPhase.Waiting;
                        if (resumeAfterCountdown) BeginCountdown();
                        else { Phase.Value = OnlineMatchPhase.Waiting; PhaseSeconds.Value = 60f; }
                        break;
                    }
                    PhaseSeconds.Value = Mathf.Max(0f, PhaseSeconds.Value - Time.unscaledDeltaTime);
                    if (PhaseSeconds.Value <= 0f)
                    {
                        Finish(0);
                    }
                    break;
            }
        }

        public void RegisterPlayer(OnlinePlayerController player)
        {
            players[player.Slot] = player;
            if (IsServer && Phase.Value == OnlineMatchPhase.Waiting)
            {
                player.Hp.Value = Settings.Value.MaxHp;
                // The two rematch votes already confirmed readiness; still wait for
                // both newly spawned owners to report their cameras/input ready.
                if (RoundNumber.Value > 1) player.MatchReady.Value = true;
            }
        }

        public void UnregisterPlayer(OnlinePlayerController player)
        {
            if (GetPlayer(player.Slot) == player) players.Remove(player.Slot);
        }

        private bool BothPlayersReady() =>
            NetworkManager.ConnectedClientsIds.Count == OnlineMatchRules.MaxPlayers &&
            players.Count == OnlineMatchRules.MaxPlayers &&
            players.Values.All(player => player != null && player.IsSpawned && player.SceneReady.Value);

        public int ConfirmedPlayerCount => players.Values.Count(player => player != null && player.IsSpawned && player.MatchReady.Value);
        public bool CanRequestRematch => IsSpawned && Phase.Value == OnlineMatchPhase.Finished &&
            players.Count == 2 && players.Values.All(p => p != null && p.IsSpawned && p.SceneReady.Value) &&
            (IsServer ? NetworkManager.ConnectedClientsIds.Count == 2 : NetworkManager.IsConnectedClient);

        public void VoteRematchServer(OnlinePlayerController player, int round)
        {
            if (!IsServer || !CanRequestRematch || round != RoundNumber.Value || player == null || GetPlayer(player.Slot) != player) return;
            RematchVotes.Value |= 1 << player.Slot;
            if (RematchVotes.Value == 3) RestartRoundServer();
        }

        private void RestartRoundServer()
        {
            // NGO reloads the arena on both peers, destroying all old physics,
            // map state, actors, coroutines and presentation. Keep only the room
            // and settings on OnlineRuntime, outside the scene.
            if (OnlineSessionController.Instance == null ||
                !OnlineSessionController.Instance.ReloadMatchServer(RoundNumber.Value + 1, Settings.Value))
                RematchVotes.Value = 0;
        }

        private void BeginCountdown()
        {
            Phase.Value = OnlineMatchPhase.Countdown;
            PhaseSeconds.Value = OnlineMatchRules.CountdownSeconds;
        }

        public OnlinePlayerController GetPlayer(int slot)
        {
            return players.TryGetValue(slot, out var player) ? player : null;
        }

        public int GetScore(int slot)
        {
            return slot == 0 ? PlayerOneScore.Value : PlayerTwoScore.Value;
        }

        public bool CanPlay()
        {
            return OnlineMatchRules.IsMatchActive(Phase.Value);
        }

        public void Configure(GameObject onlineCargoPrefab)
        {
            cargoPrefab = onlineCargoPrefab;
        }

        public void DeliverCargo(int scoringSlot, OnlineCargo deliveredCargo)
        {
            if (!IsServer || !IsSpawned || !CanPlay() || deliveredCargo == null || !deliveredCargo.CanDeliver ||
                scoringSlot < 0 || scoringSlot >= OnlineMatchRules.MaxPlayers || !cargo.Contains(deliveredCargo))
            {
                return;
            }

            if (scoringSlot == 0)
            {
                PlayerOneScore.Value += deliveredCargo.DeliveryScore;
            }
            else
            {
                PlayerTwoScore.Value += deliveredCargo.DeliveryScore;
            }

            cargo.Remove(deliveredCargo);
            DeliveryCompletedClientRpc(scoringSlot, deliveredCargo.DeliveryScore, deliveredCargo.transform.position);
            bool wasSpecial = deliveredCargo.IsSpecial.Value;
            if (wasSpecial) ResetSpecialSchedule();
            var previousPoint = deliveredCargo.SpawnPointId.Value;
            deliveredCargo.MarkDeliveredServer();

            if (Phase.Value == OnlineMatchPhase.Overtime)
            {
                Finish(scoringSlot);
                return;
            }

            if (!wasSpecial) StartCoroutine(RespawnCargoAfterDelay(previousPoint));
        }

        private void ResetSpecialSchedule()
        {
            specialCargo = null;
            SpecialActive.Value = false;
            SpecialSeconds.Value = 0;
            NextSpecialSeconds.Value = OnlineCargoRules.SpecialInterval;
        }

        private void UpdateSpecialDelivery(float delta)
        {
            if (SpecialActive.Value)
            {
                SpecialSeconds.Value = Mathf.Max(0, SpecialSeconds.Value - delta);
                if (specialCargo != null && specialCargo.IsSpawned) SpecialPosition.Value = specialCargo.transform.position;
                if (SpecialSeconds.Value > 0 && specialCargo != null && specialCargo.IsSpawned) return;
                if (specialCargo != null && specialCargo.IsSpawned)
                {
                    var carrier = GetPlayer(specialCargo.CarrierSlot.Value);
                    if (carrier != null && carrier.CarriedCargo == specialCargo) carrier.ForceDropCargoServer();
                    cargo.Remove(specialCargo);
                    specialCargo.NetworkObject.Despawn(true);
                }
                ResetSpecialSchedule();
                SpecialNoticeClientRpc(false);
                return;
            }
            NextSpecialSeconds.Value = Mathf.Max(0, NextSpecialSeconds.Value - delta);
            if (NextSpecialSeconds.Value > 0 || initialPoints.Count == 0) return;
            // Random central candidate, avoiding the previous one when possible.
            // Retain the existing central-area rule, rather than a fixed first spot.
            var selected = OnlineMatchRules.SelectRespawnPoint(
                initialPoints.Select(p => p.transform.position + Vector3.up * 3).ToList(),
                players.Values.Where(p => p != null).Select(p => p.transform.position).ToList(),
                cargo.Where(c => c != null && c.IsSpawned).Select(c => c.transform.position).ToList(),
                initialPoints.FindIndex(p => p.Id == previousSpecialPointId), playerSpawnClearance, 3f, spawnRandom.Next());
            if (selected < 0) { NextSpecialSeconds.Value = 3; return; }
            var point = initialPoints[selected];
            previousSpecialPointId = point.Id;
            var instance = Instantiate(cargoPrefab, point.transform.position + Vector3.up * 3, point.transform.rotation);
            specialCargo = instance.GetComponent<OnlineCargo>();
            specialCargo.InitializeServer(point.Id, OnlineCargoKind.Light, true);
            instance.GetComponent<NetworkObject>().Spawn(true);
            cargo.Add(specialCargo);
            SpecialPosition.Value = specialCargo.transform.position;
            SpecialSeconds.Value = OnlineCargoRules.SpecialLifetime;
            SpecialActive.Value = true;
            SpecialNoticeClientRpc(true);
        }

        [ClientRpc]
        private void SpecialNoticeClientRpc(bool started)
        {
            foreach (var player in players.Values) if (player != null) player.PresentSpecialNotice(started);
        }

        [ClientRpc]
        private void DeliveryCompletedClientRpc(int scoringSlot, int points, Vector3 position)
        {
            OnlineDeliveryEffect.Play(position, new Color(1f, .85f, .2f));
            foreach (var player in players.Values) if (player != null) player.PresentDelivery(scoringSlot, points);
        }

        private void SpawnInitialCargo()
        {
            if (cargoPrefab == null)
            {
                Debug.LogError("Online cargo prefab is not assigned.");
                return;
            }

            var count = Mathf.Min(OnlineMatchRules.InitialCargoCount, initialPoints.Count);
            for (var i = 0; i < count; i++)
            {
                SpawnCargo(initialPoints[i]);
            }
        }

        private IEnumerator RespawnCargoAfterDelay(int previousPointId)
        {
            yield return new WaitForSecondsRealtime(OnlineMatchRules.CargoRespawnSeconds);
            if (!IsServer || !IsSpawned || Phase.Value == OnlineMatchPhase.Finished)
            {
                yield break;
            }

            var points = respawnPoints.Select(point => point.transform.position).ToList();
            var playerPositions = players.Values.Where(player => player != null)
                .Select(player => player.transform.position).ToList();
            var cargoPositions = cargo.Where(item => item != null && item.IsSpawned)
                .Select(item => item.transform.position).ToList();
            var previousIndex = respawnPoints.FindIndex(point => point.Id == previousPointId);
            var selected = OnlineMatchRules.SelectRespawnPoint(
                points,
                playerPositions,
                cargoPositions,
                previousIndex,
                playerSpawnClearance,
                cargoSpawnClearance,
                spawnRandom.Next());

            if (selected >= 0)
            {
                SpawnCargo(respawnPoints[selected]);
            }
            else
            {
                Debug.LogWarning("No safe cargo respawn point was available.");
                StartCoroutine(RespawnCargoAfterDelay(previousPointId));
            }
        }

        private void SpawnCargo(CargoSpawnPoint point)
        {
            var instance = Instantiate(cargoPrefab, point.transform.position, point.transform.rotation);
            var onlineCargo = instance.GetComponent<OnlineCargo>();
            onlineCargo.InitializeServer(point.Id, (OnlineCargoKind)(cargoSequence++ % 3));
            instance.GetComponent<NetworkObject>().Spawn(true);
            cargo.Add(onlineCargo);
        }

        private void Finish(int winner)
        {
            WinnerSlot.Value = winner;
            Phase.Value = OnlineMatchPhase.Finished;
            RemainingSeconds.Value = 0f;
            foreach (var player in players.Values)
            {
                if (player != null && player.IsSpawned)
                {
                    player.SetMatchFinishedServer();
                }
            }
        }

        private void OnClientDisconnected(ulong clientId)
        {
            if (!IsServer || !IsSpawned || clientId == NetworkManager.ServerClientId)
            {
                return;
            }
            RematchVotes.Value = 0;
            if (Phase.Value == OnlineMatchPhase.Finished) { GetPlayer(1)?.ResetConnectionServer(); return; }

            if (Phase.Value != OnlineMatchPhase.Reconnecting)
                phaseBeforeReconnect = Phase.Value == OnlineMatchPhase.Waiting ? OnlineMatchPhase.Waiting :
                    Phase.Value == OnlineMatchPhase.Overtime ? OnlineMatchPhase.Overtime : OnlineMatchPhase.Playing;
            Phase.Value = OnlineMatchPhase.Reconnecting;
            PhaseSeconds.Value = OnlineMatchRules.DisconnectGraceSeconds;
            GetPlayer(1)?.ResetConnectionServer();
        }

        private void OnClientConnected(ulong clientId)
        {
            if (!IsServer || !IsSpawned || clientId == NetworkManager.ServerClientId)
            {
                return;
            }

            var player = GetPlayer(1);
            if (player != null && player.IsSpawned)
            {
                player.ResetConnectionServer();
                player.NetworkObject.ChangeOwnership(clientId);
            }
        }
    }
}
