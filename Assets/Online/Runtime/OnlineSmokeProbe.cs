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
            if (!complete && started > 0 && Time.realtimeSinceStartup - started > 100f)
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
            if (relay)
            {
                var init = UnityServices.InitializeAsync(new InitializationOptions().SetProfile(host ? "online_smoke_host" : "online_smoke_client"));
                while (!init.IsCompleted) yield return null;
                Check(!init.IsFaulted, "initialize UGS profile");
                var controller = OnlineSessionController.Instance;
                if (host) controller.CreateRoom();
                else controller.JoinRoomWithCode(Environment.GetCommandLineArgs().Single(a => a.StartsWith("--online-code=")).Substring(14));
                while (OnlineSessionController.CurrentSession == null) yield return null;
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
            var waitingPosition = readyPlayer.transform.position;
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
            var movementStart = local.transform.position;
            OnlineControlInput.SetTestInput(new OnlineControlState(0f, 1f, 0f, false, false));
            yield return new WaitForSecondsRealtime(0.75f);
            OnlineControlInput.ClearTestInput();
            Check(Vector3.Distance(movementStart, local.transform.position) > 0.1f, "local movement input moves owned player");
            Check(FindObjectsByType<OnlineCargo>(FindObjectsSortMode.None).Length == 5, "five initial cargo");
            var opponent = match.GetPlayer(1);
            if (host)
            {
                yield return new WaitForSecondsRealtime(1f);
                var cargo = FindObjectsByType<OnlineCargo>(FindObjectsSortMode.None)[0];
                Check(!cargo.TryCarryServer(local), "distant cargo pickup rejected");
                cargo.transform.position = local.transform.position + Vector3.down * .7f;
                cargo.GetComponent<Rigidbody>().linearVelocity = Vector3.zero;
                while (local.CarriedCargo != cargo) yield return null;
                Check(cargo.CarrierSlot.Value == 0, "host contact auto pickup");
                local.ReleaseCargo();
                yield return new WaitForSecondsRealtime(.1f);
                Check(cargo.IsAvailable && local.CarriedCargo == null, "cargo drop");
                Check(!cargo.TryCarryServer(local), "release blocks instant pickup");
                cargo.DeliverServer(0);
                Check(match.GetScore(0) == 100, "delivery score");
                var guestCargo = FindObjectsByType<OnlineCargo>(FindObjectsSortMode.None).First(c => c.IsAvailable);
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
                for (var i=0; i<3; i++) { opponent.ApplyProjectileHitServer(); yield return new WaitForSecondsRealtime(0.8f); }
                Check(!opponent.Alive.Value, "death");
                yield return new WaitForSecondsRealtime(5.5f);
                Check(opponent.Alive.Value && opponent.Hp.Value == 3, "respawn");
                Check(FindObjectsByType<OnlineCargo>(FindObjectsSortMode.None).Length == 5, "cargo replacement");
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
                local.ReleaseCargo();
                while (held.Phase.Value == OnlineCargoPhase.Carried) yield return null;
                Check(held.CarrierSlot.Value == -1, "guest release replicated");
                yield return new WaitForSecondsRealtime(17f);
                Check(match.GetScore(0) == 100 && local.Hp.Value == 3, "score and respawn replicated");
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
            if (relay)
            {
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
    }
}
#endif
