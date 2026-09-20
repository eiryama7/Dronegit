#if UNITY_EDITOR || (DEVELOPMENT_BUILD && UNITY_STANDALONE)
using System;
using System.Collections;
using System.Linq;
using Unity.Netcode;
using Unity.Netcode.Transports.UTP;
using Unity.Services.Authentication;
using Unity.Services.Core;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace DroneExpress.Online
{
    // Opt-in regression probe. Excluded from release/WebGL builds.
    // relay-host/relay-client explicitly use dedicated UGS test profiles and private rooms.
    public sealed class OnlineSmokeProbe : MonoBehaviour
    {
        private bool host;
        private bool relay;
        private int failures;
        private float started;
        private bool complete;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
        private static void Boot()
        {
            var arg = Environment.GetCommandLineArgs().FirstOrDefault(a => a.StartsWith("--online-smoke="));
            if (arg == null) return;
            var probe = new GameObject("OnlineSmokeProbe").AddComponent<OnlineSmokeProbe>();
            probe.host = arg.EndsWith("host");
            probe.relay = arg.Contains("relay");
            DontDestroyOnLoad(probe.gameObject);
        }

        private void OnEnable() => Application.logMessageReceived += OnLog;
        private void OnDisable() => Application.logMessageReceived -= OnLog;
        private void OnLog(string message, string trace, LogType type)
        {
            if (type == LogType.Exception || type == LogType.Error || type == LogType.Assert) failures++;
        }
        private void Check(bool value, string name)
        {
            if (!value) { failures++; Debug.LogWarning("SMOKE FAIL: " + name); }
            else Debug.Log("SMOKE PASS: " + name);
        }
        private async void Update()
        {
            if (!complete && started > 0 && Time.realtimeSinceStartup - started > 180f)
            {
                Debug.LogError("SMOKE TIMEOUT");
                complete = true;
                try
                {
                    if (relay && OnlineSessionController.Instance != null)
                        await OnlineSessionController.Instance.LeaveCurrentSessionAsync(true);
                }
                finally { Application.Quit(2); }
            }
        }
        private IEnumerator Start()
        {
            started = Time.realtimeSinceStartup;
            while (NetworkManager.Singleton == null) yield return null;
            var net = NetworkManager.Singleton;
            var rulesArgument = Environment.GetCommandLineArgs().FirstOrDefault(a => a.StartsWith("--online-rules="));
            var expectedSettings = rulesArgument == null ? OnlineMatchSettings.Default : OnlineMatchSettings.Decode(rulesArgument.Substring(15));
            if (relay)
            {
                var init = UnityServices.InitializeAsync(new InitializationOptions().SetProfile(host ? "online_smoke_host" : "online_smoke_client"));
                while (!init.IsCompleted) yield return null;
                Check(!init.IsFaulted, "initialize UGS profile");
                var controller = OnlineSessionController.Instance;
                if (host) controller.CreateRoom();
                else controller.JoinRoomWithCode(Environment.GetCommandLineArgs().Single(a => a.StartsWith("--online-code=")).Substring(14));
                while (OnlineSessionController.CurrentSession == null) yield return null;
                if (host && rulesArgument != null)
                {
                    // Exercise the same save action as the lobby UI without shipping a test setter.
                    var flags = System.Reflection.BindingFlags.Instance | System.Reflection.BindingFlags.NonPublic;
                    var busy = typeof(OnlineSessionController).GetField("busy", flags);
                    while ((bool)busy.GetValue(controller)) yield return null;
                    typeof(OnlineSessionController).GetField("draftSettings", flags).SetValue(controller, expectedSettings);
                    controller.SaveMatchSettings();
                    while ((bool)busy.GetValue(controller)) yield return null;
                    Check(controller.RoomSettings.Equals(expectedSettings), "host applies custom lobby settings");
                }
                while (!controller.RoomSettings.Equals(expectedSettings)) yield return null;
                Check(controller.RoomSettings.Equals(expectedSettings), "lobby settings received");
                if (host) Debug.Log("SMOKE ROOM CODE: " + OnlineSessionController.CurrentSession.Code);
                while (OnlineSessionController.CurrentSession.PlayerCount != 2) yield return null;
                controller.ToggleReady();
            }
            else
            {
                var transport = net.GetComponent<UnityTransport>();
                transport.UseWebSockets = false;
                transport.SetConnectionData("127.0.0.1", 18777, "127.0.0.1");
                Check(host ? net.StartHost() : net.StartClient(), "start transport");
                if (host)
                {
                    while (net.ConnectedClientsIds.Count != 2) yield return null;
                    Check(net.SceneManager.LoadScene("1-1Online", LoadSceneMode.Single) == SceneEventProgressStatus.Started, "load arena");
                }
            }
            while (OnlineMatchManager.Instance == null || OnlineMatchManager.Instance.GetPlayer(host ? 0 : 1) == null) yield return null;
            var match = OnlineMatchManager.Instance;
            var readyPlayer = match.GetPlayer(host ? 0 : 1);
            while (!readyPlayer.SceneReady.Value) yield return null;
            Check(match.Settings.Value.Equals(expectedSettings), "all match settings replicated");
            Check(readyPlayer.Hp.Value == expectedSettings.MaxHp, "configured initial HP");
            Check(Mathf.Approximately(match.RemainingSeconds.Value, expectedSettings.MatchSeconds), "configured match duration");
            var waitingPosition = readyPlayer.transform.position;
            var waitingRotation = readyPlayer.transform.rotation;
            OnlineControlInput.SetTestInput(new OnlineControlState(0, 1, 0, false, false));
            yield return new WaitForSecondsRealtime(host ? 1f : 2f);
            Check(match.Phase.Value == OnlineMatchPhase.Waiting && Vector3.Distance(waitingPosition, readyPlayer.transform.position) < .01f, "no movement before explicit ready");
            OnlineControlInput.ClearTestInput();
            readyPlayer.ConfirmMatchReady();
            while (match.Phase.Value == OnlineMatchPhase.Waiting) yield return null;
            Check(match.Phase.Value == OnlineMatchPhase.Countdown, "both confirmations start countdown");
            while (!match.CanPlay()) yield return null;
            Check(match.GetPlayer(0) != null && match.GetPlayer(1) != null, "both players replicated");
            var local = match.GetPlayer(host ? 0 : 1);
            Check(local.IsOwner && local.LocalCamera.enabled && local.LocalCamera.rect == new Rect(0,0,1,1), "owned full-screen camera");
            Check(Camera.allCameras.Length == 1, "exactly one rendering camera");
            Check(local.transform.position.x > 600f, "world-space arena spawn");
            var localBody = local.GetComponent<Rigidbody>();
            Check(localBody != null && !localBody.isKinematic, "owned rigidbody accepts input");
            Check((localBody.constraints & RigidbodyConstraints.FreezeRotation) == RigidbodyConstraints.FreezeRotation, "all physics rotation frozen");
            var movementStart = local.transform.position;
            OnlineControlInput.SetTestInput(new OnlineControlState(0f, 1f, 0f, false, false));
            yield return new WaitForSecondsRealtime(0.75f);
            OnlineControlInput.ClearTestInput();
            Check(Vector3.Distance(movementStart, local.transform.position) > 0.1f, "local movement input moves owned player");
            Check(FindObjectsByType<OnlineCargo>(FindObjectsSortMode.None).Length == 5, "five initial cargo");
            var opponent = match.GetPlayer(1);
            if (host)
            {
                opponent.Alive.OnValueChanged += (before, after) => Debug.Log($"SMOKE alive event: {before}->{after} realtime={Time.realtimeSinceStartup} respawnAt={opponent.RespawnAt.Value} server={net.ServerTime.Time} hp={opponent.Hp.Value}");
                yield return new WaitForSecondsRealtime(1f);
                var cargo = FindObjectsByType<OnlineCargo>(FindObjectsSortMode.None).First(c => c.Kind.Value == OnlineCargoKind.Light && !c.IsSpecial.Value);
                Check(!cargo.TryCarryServer(local), "distant cargo pickup rejected");
                cargo.transform.position = local.transform.position + Vector3.down * .7f;
                cargo.GetComponent<Rigidbody>().linearVelocity = Vector3.zero;
                while (local.CarriedCargo != cargo) yield return null;
                Check(cargo.CarrierSlot.Value == 0, "host contact auto pickup");
                cargo.DeliverServer(0);
                Check(cargo.IsSpawned && match.GetScore(0) == 0, "tethered cargo cannot score");
                local.ReleaseCargo();
                yield return new WaitForSecondsRealtime(.1f);
                Check(cargo.IsAvailable && local.CarriedCargo == null, "cargo drop");
                Check(!cargo.TryCarryServer(local), "release blocks instant pickup");
                cargo.DeliverServer(0);
                Check(match.GetScore(0) == 100, "delivery score");
                var guestCargo = FindObjectsByType<OnlineCargo>(FindObjectsSortMode.None).First(c => c.IsAvailable && c.Kind.Value == OnlineCargoKind.Fragile && !c.IsSpecial.Value);
                guestCargo.transform.position = opponent.transform.position + Vector3.down * .7f;
                guestCargo.GetComponent<Rigidbody>().linearVelocity = Vector3.zero;
                var pickupDeadline = Time.realtimeSinceStartup + 8f;
                while (guestCargo.Phase.Value != OnlineCargoPhase.Carried)
                {
                    if (Time.realtimeSinceStartup > pickupDeadline)
                    {
                        Debug.LogError($"SMOKE pickup stalled: cargo={guestCargo.transform.position} player={opponent.transform.position} phase={guestCargo.Phase.Value} near={guestCargo.IsWithinPickupRange(opponent)}");
                        pickupDeadline = float.PositiveInfinity;
                    }
                    yield return null;
                }
                Check(guestCargo.CarrierSlot.Value == 1, "guest contact pickup validated by host");
                while (guestCargo.Phase.Value == OnlineCargoPhase.Carried) yield return null;
                Check(guestCargo.IsAvailable, "guest release RPC");
                var combatAssets = Resources.Load<OnlineNetworkAssets>("OnlineNetworkAssets");
                int hitsNeeded = opponent.Hp.Value;
                for (var i=0; i<hitsNeeded; i++)
                {
                    var hpBefore = opponent.Hp.Value;
                    var shotStart = Time.realtimeSinceStartup;
                    var bullet = Instantiate(combatAssets.ProjectilePrefab, opponent.transform.position + Vector3.up * 5, Quaternion.identity);
                    bullet.GetComponent<OnlineProjectile>().InitializeServer(0, Vector3.down);
                    bullet.GetComponent<NetworkObject>().Spawn(true);
                    yield return new WaitForSecondsRealtime(.3f);
                    Debug.Log($"SMOKE hit timing: shot={i} elapsed={Time.realtimeSinceStartup-shotStart} before={hpBefore} after={opponent.Hp.Value} alive={opponent.Alive.Value} position={opponent.transform.position}");
                    Check(opponent.Hp.Value == hpBefore - 1, "swept projectile deals exactly one damage");
                    if (opponent.Alive.Value) Check(opponent.IsHindered, "projectile slows target");
                    yield return new WaitForSecondsRealtime(.55f);
                }
                Check(!opponent.Alive.Value, "death");
                Check(opponent.RespawnRemaining > 0 && opponent.RespawnRemaining <= expectedSettings.RespawnSeconds, "authoritative respawn countdown");
                yield return new WaitForSecondsRealtime(expectedSettings.RespawnSeconds + .5f);
                Check(opponent.Alive.Value && opponent.Hp.Value == expectedSettings.MaxHp, "configured respawn time and HP");
                Check(!opponent.ApplyProjectileHitServer() && !opponent.IsHindered, "respawn shield rejects damage and slow");
                Check(FindObjectsByType<OnlineCargo>(FindObjectsSortMode.None).Count(c => !c.IsSpecial.Value) == 5, "cargo replacement");
                var assets = Resources.Load<OnlineNetworkAssets>("OnlineNetworkAssets");
                var shot = Instantiate(assets.ProjectilePrefab, local.transform.position + Vector3.up * 20f, Quaternion.identity);
                shot.GetComponent<OnlineProjectile>().InitializeServer(0, Vector3.up);
                shot.GetComponent<NetworkObject>().Spawn(true);
                yield return new WaitForSecondsRealtime(4f);
                Check(shot == null, "projectile lifetime");
                while (match.Phase.Value != OnlineMatchPhase.Reconnecting) yield return null;
                Check(opponent != null && opponent.IsSpawned, "guest survives disconnect");
                while (!match.CanPlay()) yield return null;
                Check(opponent.SceneReady.Value && opponent.OwnerClientId != NetworkManager.ServerClientId, "reconnected ownership");
                yield return new WaitForSecondsRealtime(2f);
                match.RemainingSeconds.Value = 0;
                yield return null;
                Check(match.Phase.Value == OnlineMatchPhase.Finished && match.WinnerSlot.Value == 0, "match result");
                yield return new WaitForSecondsRealtime(3f);
            }
            else
            {
                OnlineCargo held = null;
                while (held == null)
                {
                    held = FindObjectsByType<OnlineCargo>(FindObjectsSortMode.None).FirstOrDefault(c => c.CarrierSlot.Value == 1);
                    yield return null;
                }
                Check(held.transform.parent == local.transform, "guest sees carried cargo parent");
                var carriedStart = local.transform.position;
                OnlineControlInput.SetTestInput(new OnlineControlState(0, 1, 0, false, false));
                yield return new WaitForSecondsRealtime(.75f);
                OnlineControlInput.ClearTestInput();
                Debug.Log($"SMOKE carry metrics: moved={Vector3.Distance(carriedStart, local.transform.position)} cargoDistance={Vector3.Distance(held.transform.position, local.transform.position)} kinematic={local.GetComponent<Rigidbody>().isKinematic} phase={match.Phase.Value} alive={local.Alive.Value} localOffset={held.transform.localPosition}");
                Check(Vector3.Distance(carriedStart, local.transform.position) > .1f, "guest can fly while carrying");
                Check(held.IsOwner && !held.GetComponent<Rigidbody>().isKinematic, "guest owns carried cargo physics");
                var rope = held.GetComponent<SpringJoint>();
                Check(rope != null && rope.connectedBody == local.GetComponent<Rigidbody>(), "cargo is suspended from guest by joint");
                Check(held.GetComponent<LineRenderer>().positionCount == 2, "rope is visible");
                Check(Vector3.Distance(held.transform.position, local.transform.position) < 12f, "suspended cargo stays near guest");
                // Real owner-side contact callbacks, including an already touching
                // cargo/wall pair pressed again by the tether. No direct damage RPC.
                var wall = GameObject.CreatePrimitive(PrimitiveType.Cube);
                wall.name = "SmokeFragileContactWall";
                wall.transform.localScale = new Vector3(.1f, 8f, 8f);
                var cargoBody = held.GetComponent<Rigidbody>();
                var trace = held.gameObject.AddComponent<OnlineSmokeContactTrace>();
                var droneConstraints = localBody.constraints;
                var cargoConstraints = cargoBody.constraints;
                localBody.constraints = RigidbodyConstraints.FreezeAll;
                cargoBody.constraints = RigidbodyConstraints.FreezeRotation | RigidbodyConstraints.FreezePositionY | RigidbodyConstraints.FreezePositionZ;
                Physics.IgnoreCollision(wall.GetComponent<Collider>(), local.GetComponent<Collider>());
                var cargoBounds = held.GetComponent<Collider>().bounds;
                wall.transform.position = cargoBounds.center + Vector3.right * (cargoBounds.extents.x + .2f);
                Physics.SyncTransforms(); // Test fixture teleport, never a gameplay per-frame call.
                int damageBefore = held.DamageLevel.Value;
                for (int step = 0; step < 90; step++)
                {
                    cargoBody.linearVelocity = Vector3.right * 15;
                    yield return new WaitForFixedUpdate();
                }
                Debug.Log($"SMOKE fragile contacts: enter={trace.Enters} stay={trace.Stays} maxImpulse={trace.MaxImpulse} mass={cargoBody.mass} damage={damageBefore}->{held.DamageLevel.Value}");
                Check(held.DamageLevel.Value >= Mathf.Min(3, damageBefore + 2), "fragile tether reacts to initial and sustained contact impacts");
                int settledDamage = held.DamageLevel.Value;
                cargoBody.linearVelocity = Vector3.zero;
                yield return new WaitForSecondsRealtime(1.2f);
                Check(held.DamageLevel.Value == settledDamage, "resting contact does not damage fragile cargo");
                Destroy(wall);
                localBody.constraints = droneConstraints;
                cargoBody.constraints = cargoConstraints;
                cargoBody.linearVelocity = Vector3.zero;
                Destroy(trace);
                // Isolate projectile tests from the real arena's roofs/walls and
                // flight drift. Only this opt-in probe pins the target temporarily.
                localBody.constraints = RigidbodyConstraints.FreezeAll;
                var combatPosition = new Vector3(722f, 150f, 89f);
                local.transform.position = combatPosition;
                localBody.position = combatPosition;
                localBody.linearVelocity = Vector3.zero;
                local.GetComponent<Unity.Netcode.Components.NetworkTransform>().Teleport(combatPosition, local.transform.rotation, local.transform.localScale);
                yield return new WaitForSecondsRealtime(.5f);
                local.ReleaseCargo();
                while (held.Phase.Value == OnlineCargoPhase.Carried) yield return null;
                Check(held.CarrierSlot.Value == -1, "guest release replicated");
                yield return new WaitForSecondsRealtime(17f);
                localBody.constraints = droneConstraints;
                Check(match.GetScore(0) == 100 && local.Hp.Value == expectedSettings.MaxHp, "score and respawn replicated");
                if (relay)
                {
                    // Force a real transport disconnect; normal session recovery owns the retry.
                    net.GetComponent<UnityTransport>().DisconnectLocalClient();
                }
                else net.Shutdown();
                while (net.ShutdownInProgress) yield return null;
                yield return new WaitForSecondsRealtime(1f);
                if (!relay) Check(net.StartClient(), "restart client transport");
                while (OnlineMatchManager.Instance == null || !OnlineMatchManager.Instance.CanPlay()) yield return null;
                match = OnlineMatchManager.Instance;
                Check(match.GetPlayer(1).IsOwner && match.GetPlayer(1).LocalCamera.enabled, "reconnected client camera");
                while (match.Phase.Value != OnlineMatchPhase.Finished) yield return null;
                Check(match.WinnerSlot.Value == 0, "result replicated");
            }
            local = match.GetPlayer(host ? 0 : 1);
            Check(match.RoundNumber.Value == 1 && match.Phase.Value == OnlineMatchPhase.Finished, "single rematch vote cannot restart alone");
            int oldSceneHandle = SceneManager.GetActiveScene().handle;
            var oldPlayer = local;
            var resetSentinel = new GameObject("SmokeSceneResetSentinel");
            local.RequestRematch();
            while (OnlineMatchManager.Instance == null || OnlineMatchManager.Instance.RoundNumber.Value < 2 ||
                   OnlineMatchManager.Instance.Phase.Value == OnlineMatchPhase.Waiting) yield return null;
            match = OnlineMatchManager.Instance;
            local = match.GetPlayer(host ? 0 : 1);
            Check(oldPlayer == null && resetSentinel == null && SceneManager.GetActiveScene().handle != oldSceneHandle, "rematch truly reloads scene and replaces players");
            Check(Vector3.Distance(waitingPosition, local.transform.position) < .1f && Quaternion.Angle(waitingRotation, local.transform.rotation) < .1f,
                "rematch restores original spawn position and rotation");
            Check(local.IsOwner && local.LocalCamera.enabled && Camera.allCameras.Length == 1, "rematch restores one owned full-screen camera");
            Check(match.Phase.Value == OnlineMatchPhase.Countdown, "both rematch votes start countdown");
            Check(match.PlayerOneScore.Value == 0 && match.PlayerTwoScore.Value == 0 && match.WinnerSlot.Value == -2, "rematch resets result and scores");
            Check(local.Alive.Value && local.Hp.Value == expectedSettings.MaxHp && local.RespawnAt.Value == 0, "rematch resets health and death timers");
            Check(match.Settings.Value.Equals(expectedSettings), "rematch preserves host settings");
            while (!match.CanPlay()) yield return null;
            var roundCargo = FindObjectsByType<OnlineCargo>(FindObjectsSortMode.None).Where(c => c.IsSpawned).ToArray();
            yield return null;
            var specialStatus = FindObjectsByType<OnlineMatchControls>(FindObjectsSortMode.None).Single()
                .GetComponentsInChildren<TMPro.TMP_Text>(true).Single(t => t.name == "SpecialStatus");
            Check(!specialStatus.gameObject.activeSelf, "long special delivery countdown is hidden");
            Check(roundCargo.Length == 5 && roundCargo.Select(c => c.Kind.Value).Distinct().Count() == 3, "rematch creates five cargo in three kinds");
            var restartPosition = local.transform.position;
            OnlineControlInput.SetTestInput(new OnlineControlState(0, 1, 0, false, false));
            yield return new WaitForSecondsRealtime(.5f);
            OnlineControlInput.ClearTestInput();
            Check(Vector3.Distance(restartPosition, local.transform.position) > .1f, "rematch unlocks movement");
            if (host)
            {
                match.NextSpecialSeconds.Value = .1f; // Accelerate the event clock only in the test.
                while (!match.SpecialActive.Value) yield return null;
                Check(FindObjectsByType<OnlineCargo>(FindObjectsSortMode.None).Count(c => c.IsSpecial.Value) == 1, "only one special delivery spawned");
                var firstSpecial = FindObjectsByType<OnlineCargo>(FindObjectsSortMode.None).Single(c => c.IsSpecial.Value);
                int firstSpecialPoint = firstSpecial.SpawnPointId.Value;
                firstSpecial.transform.position = match.GetPlayer(1).transform.position + Vector3.down * .7f;
                firstSpecial.GetComponent<Rigidbody>().linearVelocity = Vector3.zero;
                while (firstSpecial.CarrierSlot.Value != 1) yield return null;
                yield return new WaitForSecondsRealtime(4f);
                Check(firstSpecial.GetComponent<LineRenderer>().positionCount == 2, "host sees guest special cargo rope");
                match.SpecialSeconds.Value = .1f;
                while (match.SpecialActive.Value) yield return null;
                yield return null;
                Check(!FindObjectsByType<OnlineCargo>(FindObjectsSortMode.None).Any(c => c.IsSpecial.Value), "expired special cargo removed");
                Check(match.GetScore(0) == 0 && match.GetScore(1) == 0, "expiry grants no score");
                match.NextSpecialSeconds.Value = .1f;
                while (!match.SpecialActive.Value) yield return null;
                var special = FindObjectsByType<OnlineCargo>(FindObjectsSortMode.None).Single(c => c.IsSpecial.Value);
                Check(special.SpawnPointId.Value != firstSpecialPoint, "special delivery avoids repeating available spawn point");
                special.transform.position = local.transform.position + Vector3.down * .7f;
                special.GetComponent<Rigidbody>().linearVelocity = Vector3.zero;
                while (local.CarriedCargo != special) yield return null;
                yield return new WaitForSecondsRealtime(1f);
                CheckSpecialRope(special, local);
                yield return new WaitForEndOfFrame(); // Capture while still tethered, before the release below.
                special.DeliverServer(0);
                Check(match.GetScore(0) == 0, "special cargo cannot score while tethered");
                local.ReleaseCargo();
                yield return new WaitForSecondsRealtime(.1f);
                special.DeliverServer(0);
                Check(match.GetScore(0) == OnlineCargoRules.SpecialScore && !match.SpecialActive.Value, "released special delivery awards bonus once");
                yield return new WaitForSecondsRealtime(4f);
                Check(FindObjectsByType<OnlineCargo>(FindObjectsSortMode.None).Count(c => c.IsSpawned) == 5, "special delivery does not replace regular cargo");
                match.RemainingSeconds.Value = 0;
            }
            else
            {
                while (!match.SpecialActive.Value) yield return null;
                Check(match.SpecialSeconds.Value > 0, "special timer replicated");
                OnlineCargo special = null;
                while (special == null)
                {
                    special = FindObjectsByType<OnlineCargo>(FindObjectsSortMode.None).FirstOrDefault(c => c.IsSpecial.Value && c.CarrierSlot.Value == 1);
                    yield return null;
                }
                yield return new WaitForSecondsRealtime(1f);
                CheckSpecialRope(special, local);
                while (match.GetScore(0) < OnlineCargoRules.SpecialScore) yield return null;
                Check(!match.SpecialActive.Value, "special completion replicated");
            }
            while (match.Phase.Value != OnlineMatchPhase.Finished) yield return null;
            Check(match.WinnerSlot.Value == 0 && match.RoundNumber.Value == 2, "second round completes normally");
            yield return new WaitForSecondsRealtime(2f);
            if (relay)
            {
                // Guest leaves first; avoid testing a simultaneous room deletion
                // while also measuring gameplay regressions.
                if (host) yield return new WaitForSecondsRealtime(3f);
                var leaving = OnlineSessionController.Instance.LeaveCurrentSessionAsync(true);
                while (!leaving.IsCompleted) yield return null;
                Check(!leaving.IsFaulted, "leave UGS session");
            }
            else net.Shutdown();
            while (net.ShutdownInProgress) yield return null;
            yield return SceneManager.LoadSceneAsync("menue");
            Check(SceneManager.GetActiveScene().name == "menue", "return to menu");
            complete = true;
            Debug.Log("SMOKE COMPLETE " + (host ? "HOST" : "CLIENT") + " failures=" + failures);
            if (!Application.isEditor) Application.Quit(failures == 0 ? 0 : 1);
        }

        private void CheckSpecialRope(OnlineCargo item, OnlinePlayerController carrier)
        {
            var line = item.GetComponent<LineRenderer>();
            var joint = item.GetComponent<SpringJoint>();
            Check(line.enabled && line.positionCount == 2 && line.sharedMaterial != null, "special cargo has enabled rope renderer");
            Check(joint != null && joint.connectedBody == carrier.GetComponent<Rigidbody>(), "special cargo has physical rope joint");
            Debug.Log($"SMOKE special rope: slot={carrier.Slot} distance={Vector3.Distance(item.transform.position, carrier.transform.position)} visible={line.isVisible} scale={item.transform.lossyScale}");
            ScreenCapture.CaptureScreenshot("/private/tmp/drone-special-rope-" + (host ? "host" : "client") + ".png");
        }
    }

    public sealed class OnlineSmokeContactTrace : MonoBehaviour
    {
        public int Enters, Stays;
        public float MaxImpulse;
        private void OnCollisionEnter(Collision collision) { Enters++; MaxImpulse = Mathf.Max(MaxImpulse, collision.impulse.magnitude); }
        private void OnCollisionStay(Collision collision) { Stays++; MaxImpulse = Mathf.Max(MaxImpulse, collision.impulse.magnitude); }
    }
}
#endif
