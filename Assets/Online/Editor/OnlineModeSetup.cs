using System;
using System.Collections.Generic;
using System.Linq;
using DroneExpress.Online;
using Unity.Netcode;
using Unity.Netcode.Components;
using Unity.Pipeline.Commands;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace DroneExpress.Online.Editor
{
    public static class OnlineModeSetup
    {
        private const string SourceScene = "Assets/Scenes/1-1Player2.unity";
        private const string OnlineScene = "Assets/Scenes/1-1Online.unity";
        private const string GeneratedFolder = "Assets/Online/Generated";
        private const string ResourcesFolder = "Assets/Online/Resources";
        private const string CargoPrefabPath = GeneratedFolder + "/OnlineCargo.prefab";
        private const string ProjectilePrefabPath = GeneratedFolder + "/OnlineProjectile.prefab";
        private const string PlayerOnePrefabPath = GeneratedFolder + "/OnlinePlayer1.prefab";
        private const string PlayerTwoPrefabPath = GeneratedFolder + "/OnlinePlayer2.prefab";
        private const string MatchManagerPrefabPath = GeneratedFolder + "/OnlineMatchManager.prefab";
        private const string AssetsPath = ResourcesFolder + "/OnlineNetworkAssets.asset";
        private const string UiFontPath = "Assets/font/LINESeedJP_A_OTF_Bd.otf";

        [MenuItem("Drone Express/Online/Setup Online Mode")]
        [CliCommand("setup_online_mode", "Create the online arena, network prefabs, spawn points and build settings", MainThreadRequired = true)]
        public static string SetupOnlineMode()
        {
            if (EditorApplication.isPlayingOrWillChangePlaymode)
                throw new InvalidOperationException("Stop Play mode before generating online assets.");
            EnsureFolder("Assets/Online", "Generated");
            EnsureFolder("Assets/Online", "Resources");

            var cargoPrefab = CreateCargoPrefab();
            var projectilePrefab = CreateProjectilePrefab();
            var matchManagerPrefab = CreateMatchManagerPrefab(cargoPrefab);
            var playerPrefabs = CreateOnlineScene();
            CreateNetworkAssets(
                cargoPrefab,
                projectilePrefab,
                playerPrefabs.playerOne,
                playerPrefabs.playerTwo,
                matchManagerPrefab);
            AddSceneToBuildSettings();

            AssetDatabase.SaveAssets();
            AssetDatabase.Refresh();
            return "Online mode setup completed: Assets/Scenes/1-1Online.unity";
        }

        private static GameObject CreateCargoPrefab()
        {
            var sourcePath = AssetDatabase.GUIDToAssetPath("5a6ccbd537e7ac249afb4b6a0909fe34");
            var source = AssetDatabase.LoadAssetAtPath<GameObject>(sourcePath);
            if (source == null)
            {
                throw new InvalidOperationException("The existing luggage prefab could not be found.");
            }

            var instance = UnityEngine.Object.Instantiate(source);
            instance.name = "OnlineCargo";
            StripLegacyBehaviours(instance, "TestLuggega", "Boomgame", "Boomhani", "fall", "Rope");
            GetOrAdd<NetworkObject>(instance);
            var networkTransform = GetOrAdd<NetworkTransform>(instance);
            networkTransform.AuthorityMode = NetworkTransform.AuthorityModes.Owner;
            GetOrAdd<NetworkRigidbody>(instance).AutoUpdateKinematicState = false;
            GetOrAdd<OnlineCargo>(instance);

            var prefab = PrefabUtility.SaveAsPrefabAsset(instance, CargoPrefabPath);
            UnityEngine.Object.DestroyImmediate(instance);
            return prefab;
        }

        private static GameObject CreateProjectilePrefab()
        {
            var instance = GameObject.CreatePrimitive(PrimitiveType.Sphere);
            instance.name = "OnlineProjectile";
            instance.transform.localScale = Vector3.one * 0.45f;
            var collider = instance.GetComponent<SphereCollider>();
            collider.isTrigger = true;
            var body = instance.AddComponent<Rigidbody>();
            body.useGravity = false;
            body.mass = 0.1f;
            body.collisionDetectionMode = CollisionDetectionMode.ContinuousDynamic;
            GetOrAdd<NetworkObject>(instance);
            var networkTransform = GetOrAdd<NetworkTransform>(instance);
            networkTransform.AuthorityMode = NetworkTransform.AuthorityModes.Server;
            GetOrAdd<NetworkRigidbody>(instance);
            GetOrAdd<OnlineProjectile>(instance);

            var prefab = PrefabUtility.SaveAsPrefabAsset(instance, ProjectilePrefabPath);
            UnityEngine.Object.DestroyImmediate(instance);
            return prefab;
        }

        private static GameObject CreateMatchManagerPrefab(GameObject cargoPrefab)
        {
            var instance = new GameObject("OnlineMatchManager");
            instance.AddComponent<NetworkObject>();
            instance.AddComponent<OnlineMatchManager>().Configure(cargoPrefab);
            var prefab = PrefabUtility.SaveAsPrefabAsset(instance, MatchManagerPrefabPath);
            UnityEngine.Object.DestroyImmediate(instance);
            return prefab;
        }

        private static void CreateNetworkAssets(
            GameObject cargoPrefab,
            GameObject projectilePrefab,
            GameObject playerOnePrefab,
            GameObject playerTwoPrefab,
            GameObject matchManagerPrefab)
        {
            var uiFont = AssetDatabase.LoadAssetAtPath<Font>(UiFontPath);
            if (uiFont == null)
            {
                throw new InvalidOperationException($"The online UI font could not be found at {UiFontPath}.");
            }

            var assets = AssetDatabase.LoadAssetAtPath<OnlineNetworkAssets>(AssetsPath);
            if (assets == null)
            {
                assets = ScriptableObject.CreateInstance<OnlineNetworkAssets>();
                AssetDatabase.CreateAsset(assets, AssetsPath);
            }

            assets.Configure(
                cargoPrefab,
                projectilePrefab,
                playerOnePrefab,
                playerTwoPrefab,
                matchManagerPrefab,
                uiFont);
            EditorUtility.SetDirty(assets);
        }

        private static (GameObject playerOne, GameObject playerTwo) CreateOnlineScene()
        {
            var scene = EditorSceneManager.OpenScene(SourceScene, OpenSceneMode.Single);
            if (!EditorSceneManager.SaveScene(scene, OnlineScene, true))
            {
                throw new InvalidOperationException("Could not create the online scene.");
            }

            scene = EditorSceneManager.OpenScene(OnlineScene, OpenSceneMode.Single);
            StripLegacySceneBehaviours("SystemController", "Luggagecreate", "GoalConller", "fps", "Player2HPup");
            DisableLegacySplitScreenInterface();

            RemoveLegacyCargo();

            var playerOnePrefab = CreatePlayerPrefab(FindByName("Player1"), 0, PlayerOnePrefabPath);
            var playerTwoPrefab = CreatePlayerPrefab(FindByName("Player2"), 1, PlayerTwoPrefabPath);
            ConfigureGoal(FindByName("Goal1"), 0);
            ConfigureGoal(FindByName("Goal2"), 1);

            var oldRoot = GameObject.Find("OnlineMode");
            if (oldRoot != null)
            {
                UnityEngine.Object.DestroyImmediate(oldRoot);
            }

            var root = new GameObject("OnlineMode");
            root.AddComponent<OnlineSceneBootstrap>();
            CreateSpawnPoints(root.transform);

            EditorSceneManager.MarkSceneDirty(scene);
            EditorSceneManager.SaveScene(scene, OnlineScene);
            return (playerOnePrefab, playerTwoPrefab);
        }

        private static void RemoveLegacyCargo()
        {
            var legacyCargo = FindAll<MonoBehaviour>()
                .Where(behaviour => behaviour != null && behaviour.GetType().Name == "TestLuggega")
                .Select(behaviour => behaviour.gameObject)
                .Distinct()
                .ToArray();

            foreach (var cargo in legacyCargo)
            {
                UnityEngine.Object.DestroyImmediate(cargo);
            }
        }

        private static GameObject CreatePlayerPrefab(GameObject player, int slot, string prefabPath)
        {
            if (player == null)
            {
                throw new InvalidOperationException($"Player{slot + 1} was not found in {SourceScene}.");
            }

            // Preserve world coordinates when removing the source scene's parent.
            player.transform.SetParent(null, true);
            StripLegacyBehaviours(player, "PlayerContllerKeyboard", "PlayerControllerstick", "Luggagecreate", "SystemController", "fps", "sousaku", "fall");
            foreach (var camera in player.GetComponentsInChildren<Camera>(true))
            {
                camera.rect = new Rect(0f, 0f, 1f, 1f);
                camera.enabled = false;
                if (camera.TryGetComponent<AudioListener>(out var listener))
                {
                    listener.enabled = false;
                }

                EditorUtility.SetDirty(camera);
            }

            GetOrAdd<NetworkObject>(player).DontDestroyWithOwner = true;
            var body = player.GetComponent<Rigidbody>();
            body.useGravity = false;
            body.constraints = RigidbodyConstraints.FreezeRotationX | RigidbodyConstraints.FreezeRotationZ;
            foreach (var listener in player.GetComponentsInChildren<AudioListener>(true)) listener.enabled = false;
            var networkTransform = GetOrAdd<NetworkTransform>(player);
            networkTransform.AuthorityMode = NetworkTransform.AuthorityModes.Owner;
            GetOrAdd<NetworkRigidbody>(player);
            var muzzle = player.GetComponentsInChildren<Transform>(true)
                .FirstOrDefault(transform => transform.name.IndexOf("Tamahassya", StringComparison.OrdinalIgnoreCase) >= 0);
            var controller = GetOrAdd<OnlinePlayerController>(player);
            controller.Configure(slot, muzzle);
            if (controller.LocalCamera != null)
                GetOrAdd<AudioListener>(controller.LocalCamera.gameObject).enabled = false;
            EditorUtility.SetDirty(player);

            player.name = $"OnlinePlayer{slot + 1}";
            var prefab = PrefabUtility.SaveAsPrefabAsset(player, prefabPath);
            UnityEngine.Object.DestroyImmediate(player);
            return prefab;
        }

        private static void ConfigureGoal(GameObject goal, int slot)
        {
            if (goal == null)
            {
                Debug.LogWarning($"Goal{slot + 1} was not found; create it before testing online scoring.");
                return;
            }

            goal.tag = "Goal";
            GetOrAdd<OnlineGoal>(goal).Configure(slot);
            EditorUtility.SetDirty(goal);
        }

        private static void CreateSpawnPoints(Transform root)
        {
            var pointsRoot = new GameObject("CargoSpawnPoints").transform;
            pointsRoot.SetParent(root);

            var initial = new[]
            {
                new Vector3(722f, 63f, 89f),
                new Vector3(712f, 63f, 89f),
                new Vector3(732f, 63f, 89f),
                new Vector3(722f, 63f, 77f),
                new Vector3(722f, 63f, 101f)
            };

            var respawn = new[]
            {
                new Vector3(688f, 63f, 58f), new Vector3(710f, 63f, 55f),
                new Vector3(734f, 63f, 55f), new Vector3(756f, 63f, 58f),
                new Vector3(684f, 63f, 84f), new Vector3(700f, 63f, 103f),
                new Vector3(744f, 63f, 103f), new Vector3(760f, 63f, 84f),
                new Vector3(690f, 63f, 124f), new Vector3(712f, 63f, 128f),
                new Vector3(732f, 63f, 128f), new Vector3(754f, 63f, 124f)
            };

            for (var i = 0; i < initial.Length; i++)
            {
                CreateSpawnPoint(pointsRoot, $"Initial_{i:00}", i, true, initial[i]);
            }

            for (var i = 0; i < respawn.Length; i++)
            {
                CreateSpawnPoint(pointsRoot, $"Respawn_{i:00}", 100 + i, false, respawn[i]);
            }
        }

        private static void CreateSpawnPoint(Transform parent, string name, int id, bool initial, Vector3 position)
        {
            var point = new GameObject(name);
            point.transform.SetParent(parent);
            point.transform.position = position;
            point.AddComponent<CargoSpawnPoint>().Configure(id, initial, 4f);
        }

        private static void AddSceneToBuildSettings()
        {
            var scenes = EditorBuildSettings.scenes.ToList();
            if (scenes.All(scene => scene.path != OnlineScene))
            {
                scenes.Add(new EditorBuildSettingsScene(OnlineScene, true));
                EditorBuildSettings.scenes = scenes.ToArray();
            }
        }

        private static GameObject FindByName(string name)
        {
            return FindAll<Transform>().FirstOrDefault(transform => transform.name == name)?.gameObject;
        }

        private static T[] FindAll<T>() where T : UnityEngine.Object
        {
            return UnityEngine.Object.FindObjectsByType<T>(FindObjectsInactive.Include, FindObjectsSortMode.None);
        }

        private static T GetOrAdd<T>(GameObject target) where T : Component
        {
            return target.TryGetComponent<T>(out var component) ? component : target.AddComponent<T>();
        }

        private static void StripLegacyBehaviours(GameObject root, params string[] typeNames)
        {
            var names = new HashSet<string>(typeNames);
            var behaviours = root.GetComponentsInChildren<MonoBehaviour>(true)
                .Where(behaviour => behaviour != null && names.Contains(behaviour.GetType().Name))
                .ToArray();
            foreach (var behaviour in behaviours)
            {
                UnityEngine.Object.DestroyImmediate(behaviour);
            }
        }

        private static void StripLegacySceneBehaviours(params string[] typeNames)
        {
            var names = new HashSet<string>(typeNames);
            var behaviours = FindAll<MonoBehaviour>()
                .Where(behaviour => behaviour != null && names.Contains(behaviour.GetType().Name))
                .ToArray();
            foreach (var behaviour in behaviours)
            {
                UnityEngine.Object.DestroyImmediate(behaviour);
            }
        }

        private static void DisableLegacySplitScreenInterface()
        {
            foreach (var canvas in FindAll<Canvas>())
            {
                if (canvas != null)
                {
                    canvas.gameObject.SetActive(false);
                    EditorUtility.SetDirty(canvas.gameObject);
                }
            }
        }

        private static void EnsureFolder(string parent, string name)
        {
            var path = parent + "/" + name;
            if (!AssetDatabase.IsValidFolder(path))
            {
                AssetDatabase.CreateFolder(parent, name);
            }
        }
    }
}
