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

        private readonly Dictionary<int, OnlinePlayerController> players = new();
        private readonly List<OnlineCargo> cargo = new();
        private List<CargoSpawnPoint> initialPoints;
        private List<CargoSpawnPoint> respawnPoints;
        private OnlineMatchPhase phaseBeforeReconnect;
        private bool resumeAfterCountdown;
        private int spawnSequence;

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
            RemainingSeconds.Value = OnlineMatchRules.MatchSeconds;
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
                        else
                        {
                            Phase.Value = OnlineMatchPhase.Overtime;
                            RemainingSeconds.Value = OnlineMatchRules.OvertimeSeconds;
                        }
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
            if (!IsServer || !IsSpawned || !CanPlay() || deliveredCargo == null || !deliveredCargo.IsSpawned ||
                scoringSlot < 0 || scoringSlot >= OnlineMatchRules.MaxPlayers || !cargo.Contains(deliveredCargo))
            {
                return;
            }

            if (scoringSlot == 0)
            {
                PlayerOneScore.Value += OnlineMatchRules.DeliveryScore;
            }
            else
            {
                PlayerTwoScore.Value += OnlineMatchRules.DeliveryScore;
            }

            cargo.Remove(deliveredCargo);
            var previousPoint = deliveredCargo.SpawnPointId.Value;
            deliveredCargo.MarkDeliveredServer();

            if (Phase.Value == OnlineMatchPhase.Overtime)
            {
                Finish(scoringSlot);
                return;
            }

            StartCoroutine(RespawnCargoAfterDelay(previousPoint));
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
                ++spawnSequence * 7919);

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
            onlineCargo.InitializeServer(point.Id);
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
            if (!IsServer || !IsSpawned || clientId == NetworkManager.ServerClientId || Phase.Value == OnlineMatchPhase.Finished)
            {
                return;
            }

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
