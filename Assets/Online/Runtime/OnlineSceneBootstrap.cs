using System.Collections;
using System.Linq;
using Unity.Netcode;
using UnityEngine;

namespace DroneExpress.Online
{
    /// <summary>
    /// Spawns every networked scene actor from registered prefabs. Keeping NetworkObjects
    /// out of the scene avoids scene-object hash mismatches between Editor and WebGL builds.
    /// </summary>
    public sealed class OnlineSceneBootstrap : MonoBehaviour
    {
        private bool spawned;
        private Camera loadingCamera;
        private float loadingStarted;

        private void Awake()
        {
            loadingStarted = Time.realtimeSinceStartup;
            var view = new GameObject("OnlineLoadingCamera");
            view.transform.SetParent(transform, false);
            loadingCamera = view.AddComponent<Camera>();
            loadingCamera.clearFlags = CameraClearFlags.SolidColor;
            loadingCamera.backgroundColor = new Color(0.05f, 0.08f, 0.12f);
            loadingCamera.cullingMask = 0;
            loadingCamera.depth = -100f;
        }

        private void LateUpdate()
        {
            var manager = OnlineMatchManager.Instance;
            var network = NetworkManager.Singleton;
            var player = manager != null && network != null ? manager.GetPlayer(network.IsServer ? 0 : 1) : null;
            loadingCamera.enabled = player == null || !player.IsSpawned || !player.IsOwner ||
                                    player.LocalCamera == null || !player.LocalCamera.isActiveAndEnabled;
        }

        private void OnGUI()
        {
            if (loadingCamera == null || !loadingCamera.enabled) return;
            var oldSkin = GUI.skin;
            var oldMatrix = GUI.matrix;
            var safe = OnlineMobileSupport.SafeArea;
            float scale = OnlineMobileSupport.IsNativeMobile ? OnlineMobileSupport.FitScale(safe.size, new Vector2(700, 600)) : 1f;
            GUI.matrix = Matrix4x4.TRS(new Vector3(safe.x, Screen.height - safe.yMax, 0), Quaternion.identity, Vector3.one * scale);
            if (OnlineSessionController.Instance != null) GUI.skin = OnlineSessionController.Instance.GetOnlineSkin(oldSkin);
            try
            {
                var label = Time.realtimeSinceStartup - loadingStarted < 60f
                    ? "対戦画面を準備しています…" : "画面の同期を確認できませんでした。退出して再接続してください。";
                GUI.Box(new Rect(20, 20, Mathf.Min(650, safe.width / scale - 40), 90), label);
                if (GUI.Button(new Rect(20, 125, 300, 60), "オンラインルームを退出"))
                    OnlineSessionController.Instance?.LeaveRoom();
            }
            finally { GUI.skin = oldSkin; GUI.matrix = oldMatrix; }
        }

        private IEnumerator Start()
        {
            while (NetworkManager.Singleton == null || !NetworkManager.Singleton.IsListening)
            {
                yield return null;
            }

            if (!NetworkManager.Singleton.IsServer || spawned)
            {
                yield break;
            }

            while (NetworkManager.Singleton != null && NetworkManager.Singleton.IsServer &&
                   NetworkManager.Singleton.ConnectedClientsIds.Count < OnlineMatchRules.MaxPlayers)
                yield return null;
            if (NetworkManager.Singleton == null || !NetworkManager.Singleton.IsServer) yield break;

            var assets = Resources.Load<OnlineNetworkAssets>("OnlineNetworkAssets");
            if (assets == null || assets.MatchManagerPrefab == null ||
                assets.PlayerOnePrefab == null || assets.PlayerTwoPrefab == null)
            {
                Debug.LogError("Online network prefabs are not configured. Run Drone Express/Online/Setup Online Mode.");
                yield break;
            }

            spawned = true;
            Spawn(assets.MatchManagerPrefab);
            Spawn(assets.PlayerOnePrefab);
            Spawn(assets.PlayerTwoPrefab);
        }

        private static void Spawn(GameObject prefab)
        {
            var instance = Instantiate(prefab, prefab.transform.position, prefab.transform.rotation);
            var networkObject = instance.GetComponent<NetworkObject>();
            if (networkObject == null)
            {
                Debug.LogError($"{prefab.name} does not contain a NetworkObject.");
                Destroy(instance);
                return;
            }

            var player = instance.GetComponent<OnlinePlayerController>();
            var owner = player != null && player.Slot == 1
                ? NetworkManager.Singleton.ConnectedClientsIds.First(id => id != NetworkManager.ServerClientId)
                : NetworkManager.ServerClientId;
            networkObject.SpawnWithOwnership(owner, true);
        }
    }
}
