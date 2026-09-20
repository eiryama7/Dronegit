using DroneExpress.Online;
using NUnit.Framework;
using UnityEngine;

public sealed class OnlineCombatTests
{
    [Test]
    public void AllCargoUseContinuousContactsAndAnUnoccludedRope()
    {
        var cargo = Object.Instantiate(Resources.Load<OnlineNetworkAssets>("OnlineNetworkAssets").CargoPrefab);
        try
        {
            Assert.That(cargo.GetComponent<Rigidbody>().collisionDetectionMode, Is.EqualTo(CollisionDetectionMode.ContinuousSpeculative));
            var line = cargo.GetComponent<LineRenderer>();
            Assert.That(line.useWorldSpace, Is.True);
            Assert.That(line.allowOcclusionWhenDynamic, Is.False);
            Assert.That(line.sharedMaterial, Is.Not.Null);
            Assert.That(line.sharedMaterial.shader.isSupported, Is.True);
        }
        finally { Object.DestroyImmediate(cargo); }
    }

    [Test]
    public void DeliveryRequiresLandingRatherThanHoveringAbovePad()
    {
        var pad = GameObject.CreatePrimitive(PrimitiveType.Cube);
        var cargo = GameObject.CreatePrimitive(PrimitiveType.Cube);
        try
        {
            pad.transform.position = new Vector3(0, 5000, 0);
            pad.transform.localScale = new Vector3(10, 1, 10);
            cargo.transform.position = pad.transform.position + Vector3.up;
            Physics.SyncTransforms(); // Test teleports only; never needed per frame in gameplay.
            Assert.That(OnlineGoal.IsOnLandingPad(cargo.GetComponent<Collider>(), pad.GetComponent<Collider>()), Is.True);
            cargo.transform.position += Vector3.up * 2;
            Physics.SyncTransforms();
            Assert.That(OnlineGoal.IsOnLandingPad(cargo.GetComponent<Collider>(), pad.GetComponent<Collider>()), Is.False);
            cargo.transform.position = pad.transform.position + new Vector3(10, 1, 0);
            Physics.SyncTransforms();
            Assert.That(OnlineGoal.IsOnLandingPad(cargo.GetComponent<Collider>(), pad.GetComponent<Collider>()), Is.False);
        }
        finally { Object.DestroyImmediate(pad); Object.DestroyImmediate(cargo); }
    }

    [Test]
    public void SweptBulletStopsAtThinWallAndDetectsInitialOverlap()
    {
        var wall = GameObject.CreatePrimitive(PrimitiveType.Cube);
        var behind = GameObject.CreatePrimitive(PrimitiveType.Cube);
        try
        {
            var origin = new Vector3(0, 5000, 0);
            wall.transform.position = origin + Vector3.forward * 2;
            wall.transform.localScale = new Vector3(10, 10, .05f);
            behind.transform.position = origin + Vector3.forward * 4;
            Physics.SyncTransforms();
            Assert.That(OnlineProjectile.FindFirstHit(origin, Vector3.forward * 6, 0, out var hit), Is.True);
            Assert.That(hit, Is.EqualTo(wall.GetComponent<Collider>()), "cannot shoot through a wall");
            Assert.That(OnlineProjectile.FindFirstHit(behind.transform.position, Vector3.forward, 0, out hit), Is.True);
            Assert.That(hit, Is.EqualTo(behind.GetComponent<Collider>()));
        }
        finally { Object.DestroyImmediate(wall); Object.DestroyImmediate(behind); }
    }

    [Test]
    public void FeedbackEffectsNeverBlockFollowingShots()
    {
        var assets = Resources.Load<OnlineFeedbackAssets>("OnlineFeedbackAssets");
        foreach (var prefab in new[] { assets.ImpactPrefab, assets.ExplosionPrefab })
        {
            var origin = new Vector3(0, 5000, 0);
            var effect = Object.Instantiate(prefab, origin + Vector3.forward * 2, Quaternion.identity);
            try
            {
                OnlinePlayerFeedback.DisableEffectPhysics(effect);
                Physics.SyncTransforms();
                foreach (var collider in effect.GetComponentsInChildren<Collider>(true))
                    Assert.That(collider.enabled, Is.False);
                foreach (var mesh in effect.GetComponentsInChildren<MeshRenderer>(true))
                    Assert.That(mesh.enabled, Is.False, "sample sphere must not be visible");
                Assert.That(System.Array.Exists(effect.GetComponentsInChildren<ParticleSystemRenderer>(true), r => r.enabled), Is.True);
                Assert.That(OnlineProjectile.FindFirstHit(origin, Vector3.forward * 6, 0, out _), Is.False);
            }
            finally { Object.DestroyImmediate(effect); }
        }
    }

    [Test]
    public void RespawnPanelShowsRemainingSecondsAndFeedbackAssetsExist()
    {
        var drone = Object.Instantiate(Resources.Load<OnlineNetworkAssets>("OnlineNetworkAssets").PlayerOnePrefab);
        OnlineMatchControls controls = null;
        try
        {
            var assets = Resources.Load<OnlineFeedbackAssets>("OnlineFeedbackAssets");
            Assert.That(assets, Is.Not.Null);
            Assert.That(assets.ImpactPrefab, Is.Not.Null);
            Assert.That(assets.ExplosionPrefab, Is.Not.Null);
            Assert.That(assets.CollisionSound, Is.Not.Null);
            Assert.That(assets.ExplosionSound, Is.Not.Null);
            controls = OnlineMatchControls.Create(drone.GetComponent<OnlinePlayerController>());
            controls.PresentRespawn(2.3f);
            var labels = controls.GetComponentsInChildren<TMPro.TMP_Text>();
            Assert.That(System.Array.Exists(labels, l => l.name == "RespawnCountdown" && l.text == "復活まで 3 秒"), Is.True);
            Assert.That(System.Array.Exists(labels, l => l.text == "機体大破"), Is.True);
            drone.GetComponent<OnlinePlayerFeedback>().SetBroken(true, false);
            drone.GetComponent<OnlinePlayerFeedback>().SetBroken(false, false);
        }
        finally { if (controls != null) Object.DestroyImmediate(controls.gameObject); Object.DestroyImmediate(drone); }
    }
}
