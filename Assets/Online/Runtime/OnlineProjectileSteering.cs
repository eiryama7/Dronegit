using UnityEngine;

namespace DroneExpress.Online
{
    internal static class OnlineProjectileSteering
    {
        public static Vector3 Turn(Vector3 velocity, Vector3 toTarget, float seconds)
        {
            // Assistance only near the original aim, never a lock-on or a U-turn.
            if (velocity.sqrMagnitude < .001f || toTarget.sqrMagnitude < .001f ||
                toTarget.sqrMagnitude > 100f * 100f || Vector3.Angle(velocity, toTarget) > 20f)
                return velocity;
            return Vector3.RotateTowards(velocity, toTarget.normalized * velocity.magnitude,
                8f * Mathf.Deg2Rad * Mathf.Max(0f, seconds), 0f);
        }
    }
}
