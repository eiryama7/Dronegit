using DroneExpress.Online;
using NUnit.Framework;
using UnityEngine;

public sealed class OnlineRopeAndAimTests
{
    [Test]
    public void RopeUsesSceneOneNormalCargoSettings()
    {
        var cargo = new GameObject("Cargo", typeof(Rigidbody));
        var drone = new GameObject("Drone", typeof(Rigidbody));
        try
        {
            var joint = OnlineRopePhysics.Attach(cargo.GetComponent<Rigidbody>(), drone.GetComponent<Rigidbody>());
            Assert.That(joint.connectedBody, Is.EqualTo(drone.GetComponent<Rigidbody>()));
            Assert.That(joint.spring, Is.EqualTo(5));
            Assert.That(joint.maxDistance, Is.EqualTo(1.5f));
            Assert.That(joint.anchor, Is.EqualTo(new Vector3(0, .5f, 0)));
            Assert.That(joint.enableCollision, Is.True);
            Assert.That(cargo.GetComponent<Rigidbody>().mass, Is.EqualTo(.05f));
            Assert.That(cargo.GetComponent<Rigidbody>().linearDamping, Is.EqualTo(2));
        }
        finally { Object.DestroyImmediate(cargo); Object.DestroyImmediate(drone); }
    }

    [Test]
    public void AssistanceIsSmallAndPreservesSpeed()
    {
        var velocity = Vector3.forward * 75;
        var result = OnlineProjectileSteering.Turn(velocity, new Vector3(10, 0, 50), .02f);
        Assert.That(result.magnitude, Is.EqualTo(75).Within(.001f));
        Assert.That(Vector3.Angle(velocity, result), Is.GreaterThan(0).And.LessThan(.18f));
        Assert.That(OnlineProjectileSteering.Turn(velocity, Vector3.back * 50, 1), Is.EqualTo(velocity));
        Assert.That(OnlineProjectileSteering.Turn(velocity, new Vector3(10, 0, 150), 1), Is.EqualTo(velocity));
        Assert.That(OnlineProjectileSteering.Turn(velocity, Vector3.right * 50, 1), Is.EqualTo(velocity));
    }
}
