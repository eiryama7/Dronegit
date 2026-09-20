using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;
using Unity.Netcode;
using Unity.Netcode.Transports.UTP;
using Unity.Services.Authentication;
using Unity.Services.Core;
using Unity.Services.Multiplayer;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

namespace DroneExpress.Online
{
    public sealed class OnlineSessionController : MonoBehaviour
    {
        private const string SessionType = "drone-express-online-v1";
        private const string ReadyProperty = "ready";
        private const string RulesProperty = "match_rules_v5";
        private OnlineMatchSettings draftSettings = OnlineMatchSettings.Default;
        private const string OnlineSceneName = "1-1Online";

        private static RelayProtocol RelayProtocolForPlatform
        {
            get
            {
#if UNITY_WEBGL
                return RelayProtocol.WSS;
#else
                return RelayProtocol.DTLS;
#endif
            }
        }

        public static OnlineSessionController Instance { get; private set; }
        public static ISession CurrentSession { get; private set; }

        private NetworkManager networkManager;
        private string joinCode = string.Empty;
        private string status = "オンライン対戦を選択してください";
        private bool panelOpen;
        private bool busy;
        private bool localReady;
        private bool reconnecting;
        private bool startingMatch;
        private bool matchLoadRequested;
        internal int MatchRound { get; private set; } = 1;
        internal OnlineMatchSettings? RematchSettings { get; private set; }
        private bool readyCheckRequested;
        private bool leaving;
        private bool destroyed;
        private Task initializationTask;
        private Task leaveTask;
        private Action queuedAction;
        private Vector2 scroll;
        private Font uiFont;
        private GUISkin onlineSkin;
        private readonly List<Selectable> suppressedMenuControls = new();
        private TouchScreenKeyboard codeKeyboard;
        private bool applicationPaused, resumeCleanupPending;
        private int previousSleepTimeout;
        private bool keepingAwake;

        public bool IsHost => CurrentSession != null && CurrentSession.IsHost;
        public string Status => status;
        internal bool MobileInputBlocked => applicationPaused || resumeCleanupPending;
        private string RulesToken => CurrentSession != null && CurrentSession.Properties.TryGetValue(RulesProperty, out var property) ? property.Value ?? string.Empty : string.Empty;
        public OnlineMatchSettings RoomSettings
        {
            get { var token = RulesToken; int separator = token.IndexOf(':'); return OnlineMatchSettings.Decode(separator < 0 ? null : token.Substring(separator + 1)); }
        }
        private static string NewRulesToken(OnlineMatchSettings settings) => Guid.NewGuid().ToString("N") + ":" + settings.Clamped().Encode();
        private void RefreshLocalReady()
        {
            localReady = CurrentSession != null && CurrentSession.CurrentPlayer.Properties.TryGetValue(ReadyProperty, out var property) &&
                OnlineMatchSettings.IsReadyForRules(property.Value, RulesToken);
        }

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.BeforeSceneLoad)]
        private static void Bootstrap()
        {
            if (Instance != null)
            {
                return;
            }

            var root = new GameObject("OnlineRuntime");
            DontDestroyOnLoad(root);
            root.AddComponent<OnlineSessionController>();
        }

        private void Awake()
        {
            if (Instance != null && Instance != this)
            {
                Destroy(gameObject);
                return;
            }

            Instance = this;
            DontDestroyOnLoad(gameObject);
            EnsureNetworkManager();
            SceneManager.sceneLoaded += OnSceneLoaded;
        }

        private void Update()
        {
            UpdateMobileState();
            if (applicationPaused || resumeCleanupPending) return;
            if (!busy) RefreshLocalReady();
            var action = queuedAction;
            queuedAction = null;
            action?.Invoke();
            if (readyCheckRequested && !startingMatch)
            {
                readyCheckRequested = false;
                _ = StartMatchIfReadyAsync();
            }
        }

        private void OnDestroy()
        {
            destroyed = true;
            CloseCodeKeyboard();
            SetKeepAwake(false);
            RestoreMenuControls();
            SceneManager.sceneLoaded -= OnSceneLoaded;
            UnsubscribeSession();
            if (networkManager != null)
            {
                networkManager.OnClientDisconnectCallback -= OnClientDisconnected;
            }

            if (onlineSkin != null)
            {
                Destroy(onlineSkin);
            }
            if (Instance == this) { Instance = null; CurrentSession = null; }
            OnlineTouchInput.Reset();
        }

        private void EnsureNetworkManager()
        {
            networkManager = NetworkManager.Singleton;
            if (networkManager == null)
            {
                networkManager = gameObject.AddComponent<NetworkManager>();
            }

            if (networkManager.NetworkConfig == null)
            {
                networkManager.NetworkConfig = new NetworkConfig();
            }

            var transport = networkManager.GetComponent<UnityTransport>();
            if (transport == null)
            {
                transport = networkManager.gameObject.AddComponent<UnityTransport>();
            }

            transport.UseWebSockets = RelayProtocolForPlatform == RelayProtocol.WSS;
            networkManager.NetworkConfig.NetworkTransport = transport;
            networkManager.NetworkConfig.EnableSceneManagement = true;
            networkManager.NetworkConfig.TickRate = 30;
            networkManager.NetworkConfig.ProtocolVersion = 8;
            Application.runInBackground = true;
            networkManager.OnClientDisconnectCallback -= OnClientDisconnected;
            networkManager.OnClientDisconnectCallback += OnClientDisconnected;

            var assets = Resources.Load<OnlineNetworkAssets>("OnlineNetworkAssets");
            if (assets == null)
            {
                return;
            }

            uiFont = assets.UiFont;
            RegisterNetworkPrefab(assets.CargoPrefab);
            RegisterNetworkPrefab(assets.ProjectilePrefab);
            RegisterNetworkPrefab(assets.PlayerOnePrefab);
            RegisterNetworkPrefab(assets.PlayerTwoPrefab);
            RegisterNetworkPrefab(assets.MatchManagerPrefab);
        }

        private void RegisterNetworkPrefab(GameObject prefab)
        {
            if (prefab == null)
            {
                return;
            }

            try
            {
                networkManager.AddNetworkPrefab(prefab);
            }
            catch (Exception exception)
            {
                Debug.LogWarning($"Network prefab registration skipped for {prefab.name}: {exception.Message}");
            }
        }

        private Task InitializeServicesAsync()
        {
            if (initializationTask == null || initializationTask.IsFaulted || initializationTask.IsCanceled)
                initializationTask = InitializeServicesCoreAsync();
            return initializationTask;
        }

        private async Task InitializeServicesCoreAsync()
        {
            if (UnityServices.State == ServicesInitializationState.Uninitialized)
            {
                status = "オンラインサービスを初期化中…";
                await UnityServices.InitializeAsync();
            }

            if (!AuthenticationService.Instance.IsSignedIn)
            {
                await AuthenticationService.Instance.SignInAnonymouslyAsync();
            }

            status = "オンライン対戦を選択してください";
        }

        public async void CreateRoom()
        {
            if (busy)
            {
                return;
            }

            busy = true;
            SetPanelOpen(true);
            status = "部屋を作成中…";
            try
            {
                await InitializeServicesAsync();
                await LeaveCurrentSessionAsync(false);
                var options = new SessionOptions
                {
                    Name = "Drone Express Friend Match",
                    MaxPlayers = OnlineMatchRules.MaxPlayers,
                    IsPrivate = true,
                    Type = SessionType,
                    SessionProperties = new Dictionary<string, SessionProperty>
                    {
                        { RulesProperty, new SessionProperty(NewRulesToken(draftSettings), VisibilityPropertyOptions.Member) }
                    }
                }
                .WithRelayNetwork()
                .WithNetworkOptions(new NetworkOptions
                {
                    RelayProtocol = RelayProtocolForPlatform
                });

                CurrentSession = await MultiplayerService.Instance.CreateSessionAsync(options);
                SubscribeSession();
                joinCode = CurrentSession.Code;
                status = "相手の参加を待っています";
                localReady = false;
            }
            catch (Exception exception)
            {
                status = ToUserMessage(exception);
                Debug.LogException(exception);
            }
            finally
            {
                busy = false;
            }
        }

        public void JoinRoomWithCode(string code)
        {
            if (busy) return;
            joinCode = code ?? string.Empty;
            JoinRoom();
        }

        public async void JoinRoom()
        {
            if (busy)
            {
                return;
            }

            var requestedJoinCode = OnlineMobileSupport.NormalizeJoinCode(joinCode);
            if (string.IsNullOrWhiteSpace(requestedJoinCode))
            {
                status = "参加コードを入力してください";
                return;
            }

            busy = true;
            SetPanelOpen(true);
            status = "部屋へ参加中…";
            try
            {
                await InitializeServicesAsync();
                await LeaveCurrentSessionAsync(false);
                joinCode = requestedJoinCode;
                var options = new JoinSessionOptions { Type = SessionType }
                    .WithNetworkOptions(new NetworkOptions
                    {
                        RelayProtocol = RelayProtocolForPlatform
                    });
                CurrentSession = await MultiplayerService.Instance.JoinSessionByCodeAsync(requestedJoinCode, options);
                SubscribeSession();
                status = "参加しました。準備完了を押してください";
                localReady = false;
            }
            catch (Exception exception)
            {
                status = ToUserMessage(exception);
                Debug.LogException(exception);
            }
            finally
            {
                busy = false;
            }
        }

        public async void ToggleReady()
        {
            if (busy || startingMatch || matchLoadRequested || CurrentSession == null ||
                string.IsNullOrEmpty(RulesToken) || (IsHost && !draftSettings.Equals(RoomSettings)))
            {
                return;
            }

            busy = true;
            try
            {
                RefreshLocalReady();
                localReady = !localReady;
                CurrentSession.CurrentPlayer.SetProperty(
                    ReadyProperty,
                    new PlayerProperty(localReady ? RulesToken : "0", VisibilityPropertyOptions.Member));
                await CurrentSession.SaveCurrentPlayerDataAsync();
                status = localReady ? "準備完了。相手を待っています" : "準備を解除しました";
                readyCheckRequested = true;
            }
            catch (Exception exception)
            {
                localReady = false;
                status = ToUserMessage(exception);
                Debug.LogException(exception);
            }
            finally
            {
                busy = false;
            }
        }

        public async void LeaveRoom()
        {
            if (busy || leaving) return;
            busy = true;
            try { await LeaveCurrentSessionAsync(true); }
            catch (Exception exception) { status = ToUserMessage(exception); Debug.LogException(exception); }
            finally { busy = false; }
        }

        internal bool ReloadMatchServer(int nextRound, OnlineMatchSettings settings)
        {
            if (leaving || networkManager == null || !networkManager.IsServer ||
                networkManager.ConnectedClientsIds.Count != OnlineMatchRules.MaxPlayers) return false;
            int previousRound = MatchRound;
            var previousSettings = RematchSettings;
            MatchRound = nextRound;
            RematchSettings = settings;
            var result = networkManager.SceneManager.LoadScene(OnlineSceneName, LoadSceneMode.Single);
            if (result == SceneEventProgressStatus.Started) return true;
            MatchRound = previousRound;
            RematchSettings = previousSettings;
            Debug.LogWarning($"再戦シーンの読み込みを開始できませんでした: {result}。再戦ボタンから再試行できます。");
            return false;
        }

        public Task LeaveCurrentSessionAsync(bool loadMenu)
        {
            if (leaveTask == null || leaveTask.IsCompleted) leaveTask = LeaveSessionCoreAsync(loadMenu);
            return leaveTask;
        }

        private async Task LeaveSessionCoreAsync(bool loadMenu)
        {
            leaving = true;
            CloseCodeKeyboard();
            UnsubscribeSession();
            var session = CurrentSession;
            CurrentSession = null;
            if (session != null)
            {
                try
                {
                    if (session.IsHost) await session.AsHost().DeleteAsync();
                    else await session.LeaveAsync();
                }
                catch (Exception exception)
                {
                    Debug.LogWarning($"Could not leave online session cleanly: {exception.Message}");
                }
            }

            CurrentSession = null;
            localReady = false;
            matchLoadRequested = false;
            MatchRound = 1;
            RematchSettings = null;
            OnlineTouchInput.Reset();
            joinCode = string.Empty;
            if (networkManager != null && networkManager.IsListening)
            {
                networkManager.Shutdown();
            }
            while (!destroyed && networkManager != null && networkManager.ShutdownInProgress) await Task.Yield();
            leaving = false;
            if (destroyed) return;

            status = "オンライン対戦を選択してください";
            if (loadMenu)
            {
                SetPanelOpen(true);
            }
            if (loadMenu && SceneManager.GetActiveScene().name != "menue")
            {
                SceneManager.LoadScene("menue");
            }
        }

        private void SubscribeSession()
        {
            UnsubscribeSession();
            if (CurrentSession == null)
            {
                return;
            }

            CurrentSession.Changed += OnSessionChanged;
            CurrentSession.PlayerJoined += OnPlayerJoined;
            CurrentSession.PlayerHasLeft += OnPlayerLeft;
            CurrentSession.PlayerPropertiesChanged += OnPlayerPropertiesChanged;
            CurrentSession.Deleted += OnSessionDeleted;
            CurrentSession.SessionHostChanged += OnSessionHostChanged;
        }

        private void UnsubscribeSession()
        {
            if (CurrentSession == null)
            {
                return;
            }

            CurrentSession.Changed -= OnSessionChanged;
            CurrentSession.PlayerJoined -= OnPlayerJoined;
            CurrentSession.PlayerHasLeft -= OnPlayerLeft;
            CurrentSession.PlayerPropertiesChanged -= OnPlayerPropertiesChanged;
            CurrentSession.Deleted -= OnSessionDeleted;
            CurrentSession.SessionHostChanged -= OnSessionHostChanged;
        }

        private void OnSessionChanged()
        {
            if (!busy) RefreshLocalReady();
            readyCheckRequested = true;
            status = CurrentSession == null
                ? "部屋から退出しました"
                : $"参加者 {CurrentSession.PlayerCount}/{OnlineMatchRules.MaxPlayers}";
        }

        private void OnPlayerJoined(string playerId)
        {
            status = "相手が参加しました。準備完了を押してください";
        }

        private void OnPlayerLeft(string playerId)
        {
            status = "相手との接続が切れました";
        }

        private void OnPlayerPropertiesChanged()
        {
            readyCheckRequested = true;
        }

        private async Task StartMatchIfReadyAsync()
        {
            var session = CurrentSession;
            if (busy || startingMatch || matchLoadRequested || leaving || destroyed || MobileInputBlocked || session == null || !session.IsHost)
            {
                return;
            }

            startingMatch = true;
            try
            {
                // Player property events already update the session cache. Refreshing
                // once per ready event can exceed Lobby's GET rate limit (HTTP 429).
                if (CurrentSession != session || session.PlayerCount != OnlineMatchRules.MaxPlayers ||
                    SceneManager.GetActiveScene().name == OnlineSceneName)
                {
                    return;
                }

                var rulesToken = RulesToken;
                var allReady = session.Players.All(player =>
                    player.Properties.TryGetValue(ReadyProperty, out var property) && OnlineMatchSettings.IsReadyForRules(property.Value, rulesToken));
                if (!allReady)
                {
                    return;
                }

                status = "通信を準備しています…";
                var deadline = Time.realtimeSinceStartup + 10f;
                while ((networkManager == null || !networkManager.IsServer || networkManager.SceneManager == null ||
                        networkManager.ConnectedClientsIds.Count != OnlineMatchRules.MaxPlayers) &&
                       !destroyed && CurrentSession == session &&
                       Time.realtimeSinceStartup < deadline)
                {
                    await Task.Yield();
                }

                if (destroyed || CurrentSession != session) return;
                if (RulesToken != rulesToken || !session.Players.All(player =>
                    player.Properties.TryGetValue(ReadyProperty, out var ready) && OnlineMatchSettings.IsReadyForRules(ready.Value, rulesToken))) return;
                if (networkManager == null || !networkManager.IsServer || networkManager.SceneManager == null ||
                    networkManager.ConnectedClientsIds.Count != OnlineMatchRules.MaxPlayers)
                {
                    throw new InvalidOperationException("ホストのネットワーク開始を確認できませんでした。");
                }

                var hostSession = session.AsHost();
                hostSession.IsLocked = true;
                await hostSession.SavePropertiesAsync();
                if (destroyed || CurrentSession != session) return;
                if (session.PlayerCount != OnlineMatchRules.MaxPlayers || RulesToken != rulesToken || !session.Players.All(player =>
                    player.Properties.TryGetValue(ReadyProperty, out var ready) && OnlineMatchSettings.IsReadyForRules(ready.Value, rulesToken)))
                {
                    hostSession.IsLocked = false;
                    await hostSession.SavePropertiesAsync();
                    status = "準備状況が変わりました。全員の準備完了を待っています";
                    return;
                }
                status = "対戦を開始します";
                matchLoadRequested = true;
                SetPanelOpen(false);

                var loadStatus = networkManager.SceneManager.LoadScene(OnlineSceneName, LoadSceneMode.Single);
                if (loadStatus != SceneEventProgressStatus.Started)
                {
                    matchLoadRequested = false;
                    hostSession.IsLocked = false;
                    await hostSession.SavePropertiesAsync();
                    SetPanelOpen(true);
                    throw new InvalidOperationException($"オンラインシーンを開始できませんでした: {loadStatus}");
                }
            }
            catch (Exception exception)
            {
                status = ToUserMessage(exception);
                Debug.LogException(exception);
            }
            finally
            {
                startingMatch = false;
            }
        }

        private async void OnSessionDeleted()
        {
            if (leaving || destroyed || MobileInputBlocked) return;
            try
            {
                await LeaveCurrentSessionAsync(true);
                status = "部屋作成者との接続が終了しました";
            }
            catch (Exception exception) { status = ToUserMessage(exception); Debug.LogException(exception); }
        }

        private void OnSessionHostChanged(string hostId) => OnSessionDeleted();

        private async void OnClientDisconnected(ulong clientId)
        {
            if (CurrentSession == null || leaving || destroyed || MobileInputBlocked || reconnecting || networkManager == null || networkManager.IsServer)
            {
                return;
            }

            reconnecting = true;
            var session = CurrentSession;
            var deadline = Time.realtimeSinceStartup + OnlineMatchRules.DisconnectGraceSeconds;
            status = "再接続中…";
            // NGO raises disconnect before the end-of-frame shutdown has completed.
            // A synchronous lobby reconnect must not mistake the old connection for success.
            await Task.Yield();
            while (!destroyed && !leaving && CurrentSession == session && networkManager != null &&
                   (networkManager.IsListening || networkManager.ShutdownInProgress) && Time.realtimeSinceStartup < deadline)
                await Task.Yield();
            // MPS disposes its NetworkManagerSession on a scheduled frame AFTER NGO
            // stops. Let that callback restore cached settings before restarting NGO.
            var stoppedFrame = Time.frameCount;
            var disposeAfter = Time.realtimeSinceStartup + 0.1f;
            while (!destroyed && !leaving && CurrentSession == session &&
                   (Time.frameCount < stoppedFrame + 2 || Time.realtimeSinceStartup < disposeAfter))
                await Task.Yield();
            while (!destroyed && !leaving && CurrentSession == session && Time.realtimeSinceStartup < deadline)
            {
                try
                {
                    // Session reconnect only restores lobby membership in MPS 2.3.3.
                    // Restart NGO with the retained Relay transport configuration as well.
                    await session.ReconnectAsync();
                    while (!destroyed && !leaving && networkManager.ShutdownInProgress && Time.realtimeSinceStartup < deadline)
                        await Task.Yield();
                    if (destroyed || leaving || CurrentSession != session) break;
                    if (!networkManager.IsListening) networkManager.StartClient();
                    var attemptEnd = Mathf.Min(deadline, Time.realtimeSinceStartup + 5f);
                    while (!destroyed && !leaving && CurrentSession == session && !networkManager.IsConnectedClient && Time.realtimeSinceStartup < attemptEnd)
                        await Task.Yield();
                    if (!destroyed && !leaving && CurrentSession == session && networkManager.IsConnectedClient)
                    {
                        reconnecting = false;
                        status = "再接続しました";
                        return;
                    }
                    if (!destroyed && !leaving && CurrentSession == session) networkManager.Shutdown();
                }
                catch
                {
                    await Task.Delay(2000);
                }
            }

            reconnecting = false;
            if (destroyed || leaving || CurrentSession != session) return;
            await LeaveCurrentSessionAsync(true);
            status = "接続を復旧できなかったため退出しました";
        }

        private void OnSceneLoaded(Scene scene, LoadSceneMode mode)
        {
            if (scene.name != "menue")
            {
                RestoreMenuControls();
                panelOpen = false;
                return;
            }

            if (panelOpen || CurrentSession != null)
            {
                SuppressMenuControls();
            }
            else
            {
                RestoreMenuControls();
            }
        }

        private void OnGUI()
        {
            if (SceneManager.GetActiveScene().name != "menue")
            {
                return;
            }

            var oldSkin = GUI.skin;
            if (uiFont != null)
            {
                GUI.skin = GetOnlineSkin(oldSkin);
            }

            try
            {
                DrawOnlineGui();
            }
            finally
            {
                GUI.skin = oldSkin;
            }
        }

        private void DrawOnlineGui()
        {
            var safe = OnlineMobileSupport.SafeArea;
            var scale = OnlineMobileSupport.FitScale(safe.size, new Vector2(520, 600));
            if (!OnlineMobileSupport.IsNativeMobile) scale = Mathf.Min(scale, Mathf.Max(1f, Screen.height / 900f));
            var oldMatrix = GUI.matrix;
            GUI.matrix = Matrix4x4.TRS(new Vector3(safe.x, Screen.height - safe.yMax, 0), Quaternion.identity, new Vector3(scale, scale, 1f));
            var width = safe.width / scale;

            if (!panelOpen)
            {
                if (GUI.Button(new Rect(width - 250f, 24f, 220f, 54f), "オンライン対戦 (Beta)"))
                {
                    SetPanelOpen(true);
                }

                GUI.matrix = oldMatrix;
                return;
            }

            var rect = new Rect(width * 0.5f - 240f, 40f, 480f, 540f);
            GUI.Box(rect, "オンライン対戦");
            GUILayout.BeginArea(new Rect(rect.x + 24f, rect.y + 40f, rect.width - 48f, rect.height - 60f));
            scroll = GUILayout.BeginScrollView(scroll);
            GUILayout.Label(status, GUI.skin.box, GUILayout.Height(55f));
            GUILayout.Space(10f);

            if (CurrentSession == null)
            {
                GUI.enabled = !busy;
                if (GUILayout.Button("部屋を作る", GUILayout.Height(52f)))
                {
                    queuedAction = CreateRoom;
                }

                GUILayout.Space(18f);
                GUILayout.Label("参加コード");
                if (OnlineMobileSupport.IsNativeMobile)
                {
                    if (GUILayout.Button(string.IsNullOrEmpty(joinCode) ? "タップしてコードを入力" : joinCode, GUILayout.Height(52f)))
                        queuedAction = OpenCodeKeyboard;
                }
                else joinCode = GUILayout.TextField(joinCode, 12, GUILayout.Height(40f)).ToUpperInvariant();
                GUI.enabled = !busy && codeKeyboard == null && !string.IsNullOrWhiteSpace(joinCode);
                if (GUILayout.Button("コードで参加", GUILayout.Height(52f)))
                {
                    queuedAction = JoinRoom;
                }
                GUI.enabled = !busy;
            }
            else
            {
                GUILayout.Label($"参加コード: {CurrentSession.Code}", GUI.skin.box, GUILayout.Height(48f));
                GUILayout.Label($"参加者: {CurrentSession.PlayerCount}/{OnlineMatchRules.MaxPlayers}");
                DrawMatchSettings();
                GUI.enabled = !busy && !startingMatch && CurrentSession.PlayerCount == OnlineMatchRules.MaxPlayers &&
                    !string.IsNullOrEmpty(RulesToken) && (!IsHost || draftSettings.Equals(RoomSettings));
                if (GUILayout.Button(localReady ? "準備を解除" : "準備完了", GUILayout.Height(52f)))
                {
                    queuedAction = ToggleReady;
                }
                GUI.enabled = !busy;
                if (GUILayout.Button("部屋から退出", GUILayout.Height(42f)))
                {
                    queuedAction = LeaveRoom;
                }
                GUI.enabled = true;
            }

            GUILayout.Space(12f);
            GUI.enabled = !busy;
            if (GUILayout.Button("閉じる", GUILayout.Height(40f)))
            {
                SetPanelOpen(false);
            }

            GUILayout.EndScrollView();
            GUILayout.EndArea();
            GUI.enabled = true;
            GUI.matrix = oldMatrix;
        }

        private void SetPanelOpen(bool open)
        {
            if (!open) CloseCodeKeyboard();
            panelOpen = open;
            if ((open || CurrentSession != null) && SceneManager.GetActiveScene().name == "menue")
            {
                SuppressMenuControls();
            }
            else
            {
                RestoreMenuControls();
            }
        }

        private void DrawMatchSettings()
        {
            GUI.enabled = true;
            GUILayout.Label("対戦ルール（両プレイヤー共通）", GUI.skin.box);
            GUILayout.Label(RoomSettings.Summary);
            if (!IsHost) { GUILayout.Label("ホストが変更した場合は、もう一度準備完了を押してください"); return; }
            GUI.enabled = !busy && !localReady && !startingMatch && !matchLoadRequested;
            draftSettings.MatchSeconds = SettingStep("試合時間", draftSettings.MatchSeconds, 60, 600, 60, "秒");
            draftSettings.MaxHp = SettingStep("最大HP", draftSettings.MaxHp, 1, 10, 1, "");
            draftSettings.OvertimeSeconds = SettingStep("延長時間", draftSettings.OvertimeSeconds, 0, 180, 30, "秒");
            draftSettings.RespawnSeconds = SettingStep("復帰時間", draftSettings.RespawnSeconds, 1, 10, 1, "秒");
            GUI.enabled &= !draftSettings.Equals(RoomSettings);
            if (GUILayout.Button("設定を適用（全員の準備を解除）", GUILayout.Height(44))) queuedAction = SaveMatchSettings;
            GUI.enabled = true;
            if (localReady) GUILayout.Label("変更するには先に準備を解除してください");
        }

        private static int SettingStep(string label, int value, int min, int max, int step, string unit)
        {
            GUILayout.BeginHorizontal();
            GUILayout.Label($"{label}: {value}{unit}", GUILayout.Height(38));
            if (GUILayout.Button("−", GUILayout.Width(60), GUILayout.Height(38))) value -= step;
            if (GUILayout.Button("＋", GUILayout.Width(60), GUILayout.Height(38))) value += step;
            GUILayout.EndHorizontal();
            return Mathf.Clamp(value, min, max);
        }

        public async void SaveMatchSettings()
        {
            RefreshLocalReady();
            if (busy || !IsHost || localReady || startingMatch || matchLoadRequested || MobileInputBlocked ||
                SceneManager.GetActiveScene().name != "menue") return;
            var session = CurrentSession;
            var host = session.AsHost();
            var previousToken = RulesToken;
            busy = true;
            try
            {
                host.SetProperty(RulesProperty, new SessionProperty(NewRulesToken(draftSettings), VisibilityPropertyOptions.Member));
                await host.SavePropertiesAsync();
                if (CurrentSession != session) return;
                RefreshLocalReady();
                status = "設定を更新しました。全員、準備完了を押し直してください";
            }
            catch (Exception exception)
            {
                if (CurrentSession == session) host.SetProperty(RulesProperty, new SessionProperty(previousToken, VisibilityPropertyOptions.Member));
                status = ToUserMessage(exception);
                Debug.LogException(exception);
            }
            finally { busy = false; readyCheckRequested = true; }
        }

        private void SuppressMenuControls()
        {
            if (suppressedMenuControls.Count > 0)
            {
                return;
            }

            foreach (var control in FindObjectsByType<Selectable>(FindObjectsInactive.Include, FindObjectsSortMode.None))
            {
                if (control != null && control.enabled)
                {
                    control.enabled = false;
                    suppressedMenuControls.Add(control);
                }
            }
        }

        private void RestoreMenuControls()
        {
            foreach (var control in suppressedMenuControls)
            {
                if (control != null)
                {
                    control.enabled = true;
                }
            }

            suppressedMenuControls.Clear();
        }

        public GUISkin GetOnlineSkin(GUISkin source)
        {
            if (onlineSkin != null)
            {
                return onlineSkin;
            }

            onlineSkin = Instantiate(source);
            onlineSkin.name = "Drone Express Online Skin";
            onlineSkin.hideFlags = HideFlags.HideAndDontSave;
            onlineSkin.font = uiFont;
            onlineSkin.label.font = uiFont;
            onlineSkin.button.font = uiFont;
            onlineSkin.box.font = uiFont;
            onlineSkin.textField.font = uiFont;
            onlineSkin.textArea.font = uiFont;
            onlineSkin.toggle.font = uiFont;
            onlineSkin.window.font = uiFont;
            if (OnlineMobileSupport.IsNativeMobile)
            {
                onlineSkin.label.fontSize = onlineSkin.box.fontSize = 18;
                onlineSkin.button.fontSize = onlineSkin.textField.fontSize = 20;
                onlineSkin.label.wordWrap = onlineSkin.box.wordWrap = true;
            }
            return onlineSkin;
        }

        private void OpenCodeKeyboard()
        {
            if (busy || CurrentSession != null || !TouchScreenKeyboard.isSupported) return;
            CloseCodeKeyboard();
            codeKeyboard = TouchScreenKeyboard.Open(joinCode, TouchScreenKeyboardType.ASCIICapable,
                false, false, false, false, "参加コード", 12);
        }

        private void CloseCodeKeyboard()
        {
            if (codeKeyboard != null) codeKeyboard.active = false;
            codeKeyboard = null;
        }

        private void UpdateMobileState()
        {
            if (!OnlineMobileSupport.IsNativeMobile) return;
            SetKeepAwake(!applicationPaused && (busy || CurrentSession != null));
            if (codeKeyboard != null)
            {
                joinCode = OnlineMobileSupport.NormalizeJoinCode(codeKeyboard.text);
                if (codeKeyboard.status != TouchScreenKeyboard.Status.Visible) CloseCodeKeyboard();
            }
            if (!applicationPaused && resumeCleanupPending && !busy && !leaving)
                ResumeToMenu();
        }

        private void SetKeepAwake(bool awake)
        {
            if (!OnlineMobileSupport.IsNativeMobile || awake == keepingAwake) return;
            if (awake) { previousSleepTimeout = Screen.sleepTimeout; Screen.sleepTimeout = SleepTimeout.NeverSleep; }
            else Screen.sleepTimeout = previousSleepTimeout;
            keepingAwake = awake;
        }

        private void OnApplicationPause(bool paused)
        {
            if (!OnlineMobileSupport.IsNativeMobile) return;
            applicationPaused = paused;
            if (!paused) return;
            OnlineTouchInput.Reset();
            CloseCodeKeyboard();
            SetKeepAwake(false);
            // Mobile OS suspension cannot keep a player-hosted match alive.
            // Do not treat focus loss (e.g. the keyboard) as backgrounding.
            resumeCleanupPending |= CurrentSession != null || busy;
            queuedAction = null;
        }

        private async void ResumeToMenu()
        {
            busy = true;
            try
            {
                if (networkManager != null && networkManager.IsListening) networkManager.Shutdown();
                await LeaveCurrentSessionAsync(true);
                status = "アプリが中断されたため退出しました。もう一度部屋へ参加してください";
            }
            catch (Exception exception) { status = ToUserMessage(exception); Debug.LogException(exception); }
            finally { resumeCleanupPending = false; busy = false; }
        }

        private static string ToUserMessage(Exception exception)
        {
            if (exception is SessionException sessionException)
            {
                return $"オンライン接続に失敗しました: {sessionException.Error}";
            }

            return $"オンライン接続に失敗しました: {exception.Message}";
        }
    }
}
