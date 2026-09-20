using System;
using System.Linq;
using Unity.Netcode;
using UnityEditor;
using UnityEditor.Build;
using UnityEditor.Build.Reporting;
using UnityEngine;

namespace DroneExpress.Online.Editor
{
    public sealed class OnlineBuildValidation : IPreprocessBuildWithReport
    {
        public int callbackOrder => 0;

        public void OnPreprocessBuild(BuildReport report)
        {
            Validate();
            OnlineMobileBuildSettings.Validate(report.summary.platform);
            if (report.summary.platform == BuildTarget.WebGL)
                PlayerSettings.WebGL.exceptionSupport = WebGLExceptionSupport.FullWithStacktrace;
        }

        [MenuItem("Drone Express/Online/Validate Online Assets")]
        public static void Validate()
        {
            var assets = Resources.Load<OnlineNetworkAssets>("OnlineNetworkAssets");
            Require(assets != null && assets.UiFont != null, "Online assets or Japanese font are missing.");
            var feedback = Resources.Load<OnlineFeedbackAssets>("OnlineFeedbackAssets");
            Require(feedback != null && feedback.ImpactPrefab != null && feedback.ExplosionPrefab != null &&
                feedback.CollisionSound != null && feedback.ExplosionSound != null && feedback.DeliverySound != null, "Online feedback assets are missing.");
            var prefabs = new[] { assets.PlayerOnePrefab, assets.PlayerTwoPrefab, assets.MatchManagerPrefab, assets.CargoPrefab, assets.ProjectilePrefab };
            foreach (var prefab in prefabs)
            {
                Require(prefab != null, "A registered network prefab is missing.");
                Require(prefab.GetComponentsInChildren<NetworkObject>(true).Length == 1, prefab.name + ": expected one root NetworkObject.");
                foreach (var transform in prefab.GetComponentsInChildren<Transform>(true))
                    Require(GameObjectUtility.GetMonoBehavioursWithMissingScriptCount(transform.gameObject) == 0, prefab.name + ": missing script.");
                foreach (var behaviour in prefab.GetComponentsInChildren<MonoBehaviour>(true))
                    Require(behaviour.GetType().Assembly.GetName().Name != "Assembly-CSharp", prefab.name + ": legacy gameplay script " + behaviour.GetType().Name);
            }
            foreach (var player in new[] { assets.PlayerOnePrefab, assets.PlayerTwoPrefab })
            {
                var controller = player.GetComponent<OnlinePlayerController>();
                Require(controller != null && controller.LocalCamera != null, player.name + ": camera reference missing.");
                var body = player.GetComponent<Rigidbody>();
                Require(body != null && (body.constraints & RigidbodyConstraints.FreezeRotation) == RigidbodyConstraints.FreezeRotation,
                    player.name + ": all three rotation axes must be frozen.");
                Require(player.transform.position.x > 600f && player.transform.position.x < 850f,
                    player.name + ": spawn is outside the arena. Regenerate prefabs with world coordinates.");
                Require(player.GetComponentsInChildren<Camera>(true).All(c => c.rect == new Rect(0, 0, 1, 1)), player.name + ": split-screen camera found.");
            }
            Require(EditorBuildSettings.scenes.Any(s => s.enabled && s.path == "Assets/Scenes/1-1Online.unity"), "Online scene is not in the build.");
            Require(EditorBuildSettings.scenes.Any(s => s.enabled && s.path == "Assets/Scenes/menue.unity"), "Online return menu scene is not in the build.");
            Debug.Log("Online asset validation passed (5 prefabs, world spawn positions, scripts, cameras, font).");
        }

        private static void Require(bool value, string message)
        {
            if (!value) throw new BuildFailedException(message + " Run Drone Express > Online > Setup Online Mode.");
        }
    }
}
