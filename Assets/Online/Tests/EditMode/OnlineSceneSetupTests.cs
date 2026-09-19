using System.Linq;
using DroneExpress.Online;
using NUnit.Framework;
using Unity.Netcode;
using Unity.Netcode.Components;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;

public sealed class OnlineSceneSetupTests
{
    private const string ScenePath = "Assets/Scenes/1-1Online.unity";

    [Test]
    public void OnlineSceneContainsBootstrapWithoutScenePlacedNetworkObjects()
    {
        EditorSceneManager.OpenScene(ScenePath);

        Assert.That(Object.FindFirstObjectByType<OnlineSceneBootstrap>(), Is.Not.Null);
        Assert.That(Object.FindObjectsByType<NetworkObject>(
            FindObjectsInactive.Include, FindObjectsSortMode.None), Is.Empty,
            "Online actors must be spawned from prefabs so scene hashes cannot differ between builds.");

        var legacyCanvases = Object.FindObjectsByType<Canvas>(
            FindObjectsInactive.Include, FindObjectsSortMode.None);
        Assert.That(legacyCanvases.All(canvas => !canvas.gameObject.activeSelf), Is.True);

        var points = Object.FindObjectsByType<CargoSpawnPoint>(FindObjectsSortMode.None);
        Assert.That(points.Count(point => point.IsInitial), Is.EqualTo(OnlineMatchRules.InitialCargoCount));
        Assert.That(points.Count(point => !point.IsInitial), Is.EqualTo(12));
        Assert.That(points.Select(point => point.Id).Distinct().Count(), Is.EqualTo(points.Length));

        var forbiddenLegacyTypes = new[]
        {
            "TestLuggega", "GoalConller", "SystemController", "Luggagecreate",
            "PlayerContllerKeyboard", "PlayerControllerstick", "fps", "sousaku", "fall", "Player2HPup"
        };
        var legacyBehaviours = Object.FindObjectsByType<MonoBehaviour>(
                FindObjectsInactive.Include, FindObjectsSortMode.None)
            .Where(behaviour => behaviour != null && forbiddenLegacyTypes.Contains(behaviour.GetType().Name));
        Assert.That(legacyBehaviours, Is.Empty);
    }

    [Test]
    public void GeneratedNetworkAssetsAndBuildSceneAreRegistered()
    {
        var assets = AssetDatabase.LoadAssetAtPath<OnlineNetworkAssets>(
            "Assets/Online/Resources/OnlineNetworkAssets.asset");
        Assert.That(assets, Is.Not.Null);
        Assert.That(assets.CargoPrefab, Is.Not.Null);
        Assert.That(assets.ProjectilePrefab, Is.Not.Null);
        Assert.That(assets.PlayerOnePrefab, Is.Not.Null);
        Assert.That(assets.PlayerTwoPrefab, Is.Not.Null);
        Assert.That(assets.MatchManagerPrefab, Is.Not.Null);
        Assert.That(assets.UiFont, Is.Not.Null);
        Assert.That(assets.UiFont.name, Does.Contain("LINESeedJP"));
        Assert.That(assets.CargoPrefab.TryGetComponent<NetworkObject>(out _), Is.True);
        Assert.That(assets.CargoPrefab.GetComponentsInChildren<MonoBehaviour>(true)
            .Any(behaviour => behaviour != null && behaviour.GetType().Name == "TestLuggega"), Is.False);
        Assert.That(assets.ProjectilePrefab.TryGetComponent<NetworkObject>(out _), Is.True);
        Assert.That(assets.MatchManagerPrefab.TryGetComponent<NetworkObject>(out _), Is.True);
        Assert.That(assets.MatchManagerPrefab.TryGetComponent<OnlineMatchManager>(out _), Is.True);

        var players = new[] { assets.PlayerOnePrefab, assets.PlayerTwoPrefab }
            .Select(prefab => prefab.GetComponent<OnlinePlayerController>()).ToArray();
        Assert.That(players.All(player => player != null), Is.True);
        Assert.That(players.Select(player => player.Slot), Is.EquivalentTo(new[] { 0, 1 }));
        Assert.That(players.All(player => player.TryGetComponent<NetworkObject>(out _)), Is.True);
        Assert.That(players.All(player => player.GetComponent<NetworkTransform>().AuthorityMode == NetworkTransform.AuthorityModes.Owner), Is.True,
            "Players must be owner authoritative so the remote client can drive its Rigidbody.");
        Assert.That(players.All(player => player.GetComponent<NetworkRigidbody>().AutoUpdateKinematicState), Is.True);
        Assert.That(players.All(player => player.LocalCamera != null), Is.True);
        Assert.That(players.SelectMany(player => player.GetComponentsInChildren<Camera>(true))
            .All(camera => camera.rect == new Rect(0f, 0f, 1f, 1f)), Is.True);

        Assert.That(EditorBuildSettings.scenes.Any(scene => scene.enabled && scene.path == ScenePath), Is.True);
    }

    [Test]
    public void PlayerPrefabsPreserveSourceWorldPositionsAndHaveNoLegacyScripts()
    {
        var assets = Resources.Load<OnlineNetworkAssets>("OnlineNetworkAssets");
        var source = EditorSceneManager.OpenPreviewScene("Assets/Scenes/1-1Player2.unity");
        try
        {
            var transforms = source.GetRootGameObjects().SelectMany(root => root.GetComponentsInChildren<Transform>(true)).ToArray();
            var prefabs = new[] { assets.PlayerOnePrefab, assets.PlayerTwoPrefab };
            for (var i = 0; i < prefabs.Length; i++)
            {
                var expected = transforms.Single(t => t.name == "Player" + (i + 1));
                Assert.That(Vector3.Distance(prefabs[i].transform.position, expected.position), Is.LessThan(0.01f));
                Assert.That(prefabs[i].GetComponentsInChildren<MonoBehaviour>(true)
                    .All(b => b != null && b.GetType().Assembly.GetName().Name != "Assembly-CSharp"), Is.True);
                Assert.That(prefabs[i].GetComponent<NetworkObject>().DontDestroyWithOwner, Is.True);
            }
        }
        finally { EditorSceneManager.ClosePreviewScene(source); }
    }
}
