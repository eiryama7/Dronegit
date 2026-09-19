using UnityEngine;

namespace DroneExpress.Online
{
    // Movement portion of 1-1's PlayerConllermix, without its offline UI/singletons.
    // Scene 1-1: Speed=25, Uppower=8.5, KaitenSpeed=50, AngleMax=10,
    // mass=1, drag=2, speed cap=20 (10 while braking), yaw=1.5 per physics tick.
    internal sealed class SceneOneFlightMotor
    {
        private float pitch, roll, stopAt = -1f;
        private float previousLift;
        private bool wasDescending, previousKeyboardLift;

        public void Reset(Rigidbody body)
        {
            pitch = roll = previousLift = 0f;
            stopAt = -1f;
            wasDescending = previousKeyboardLift = false;
            body.mass = 1f;
            body.linearDamping = 2f;
            body.useGravity = false;
        }

        public void Step(Rigidbody body, OnlineControlState input, float dt, float now)
        {
            var t = body.transform;
            if (wasDescending && !input.Descend) stopAt = now + 0.3f;
            else if (previousLift > 0f && input.Lift <= 0f)
                stopAt = now + (previousKeyboardLift ? 0.5f : 0.2f);
            if (input.Lift > 0f || input.Descend) stopAt = -1f;
            body.mass = input.Descend ? 10f : 1f;
            // The original controller restores drag=2 for analog descent; Shift uses .1.
            body.linearDamping = input.KeyboardDescent ? 0.1f : 2f;
            body.useGravity = input.Descend || stopAt >= 0f;
            if (stopAt >= 0f && now >= stopAt)
            {
                body.useGravity = false;
                body.linearVelocity = new Vector3(body.linearVelocity.x, 0f, body.linearVelocity.z);
                stopAt = -1f;
            }
            if (!input.Descend) body.linearVelocity = Vector3.ClampMagnitude(body.linearVelocity, input.Slow ? 10f : 20f);
            if (input.Lift > 0f)
            {
                body.useGravity = false;
                body.AddForce(Vector3.up * (8.5f * input.Lift));
            }
            pitch = Mathf.Clamp(pitch, -10f, 10f);
            roll = Mathf.Clamp(roll, -10f, 10f);
            if (Mathf.Abs(input.Vertical) >= 0.01f)
            {
                body.AddForce(t.forward * (25f * input.Vertical));
                body.AddForce(body.linearVelocity.x, -0.1f, body.linearVelocity.z);
                pitch += dt * 50f * input.Vertical;
            }
            else pitch = 0f;
            if (Mathf.Abs(input.Horizontal) >= 0.01f)
            {
                body.AddForce(t.right * (25f * input.Horizontal));
                body.AddForce(body.linearVelocity.x, -0.1f, body.linearVelocity.z);
                roll -= dt * 50f * input.Horizontal;
            }
            else roll = 0f;
            t.rotation *= Quaternion.Euler(0f, 1.5f * input.Yaw, 0f);
            t.localRotation = Quaternion.Slerp(t.localRotation,
                Quaternion.Euler(pitch, t.localEulerAngles.y, roll), dt * 10f);
            previousLift = input.Lift;
            previousKeyboardLift = input.KeyboardLift;
            wasDescending = input.Descend;
        }
    }
}
