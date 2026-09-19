using UnityEngine;

namespace DroneExpress.Online
{
    // Normal Luggage(Clone) in Scene 1-1 / TestLuggega.AttachToPlayer.
    // Keep these values aligned with the offline rope, not a fixed carry offset.
    internal static class OnlineRopePhysics
    {
        public const float CarryMass = .05f;
        public const float MaxDistance = 1.5f;
        public static SpringJoint Attach(Rigidbody cargo, Rigidbody drone)
        {
            var joint = cargo.gameObject.AddComponent<SpringJoint>();
            joint.connectedBody = drone;
            joint.autoConfigureConnectedAnchor = false;
            joint.spring = 5f;
            joint.maxDistance = MaxDistance;
            joint.enableCollision = true;
            joint.connectedAnchor = new Vector3(-2.095476e-09f, 5.99026677e-08f, -2.38418551e-07f);
            joint.anchor = new Vector3(0f, .5f, 0f);
            cargo.mass = CarryMass;
            cargo.linearDamping = 2f;
            cargo.useGravity = true;
            cargo.WakeUp();
            return joint;
        }
    }
}
