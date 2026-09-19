using UnityEngine;
using UnityEngine.InputSystem;

namespace DroneExpress.Online
{
    internal readonly struct OnlineControlState
    {
        public readonly float Horizontal, Vertical, Yaw, Lift;
        public readonly bool Descend, Slow, KeyboardLift, KeyboardDescent;
        public bool Ascend => Lift > 0f;
        public OnlineControlState(float horizontal, float vertical, float yaw, bool ascend, bool descend)
            : this(horizontal, vertical, yaw, ascend ? 1f : 0f, descend, false, false, false) { }
        public OnlineControlState(float horizontal, float vertical, float yaw, float lift, bool descend,
            bool slow, bool keyboardLift, bool keyboardDescent)
        {
            Horizontal = Mathf.Clamp(horizontal, -1f, 1f);
            Vertical = Mathf.Clamp(vertical, -1f, 1f);
            Yaw = Mathf.Clamp(yaw, -1f, 1f);
            Lift = Mathf.Clamp01(lift);
            Descend = descend;
            Slow = slow;
            KeyboardLift = keyboardLift;
            KeyboardDescent = keyboardDescent;
        }
    }

    internal static class OnlineControlInput
    {
#if UNITY_EDITOR || (DEVELOPMENT_BUILD && UNITY_STANDALONE)
        private static bool useTestInput;
        private static OnlineControlState testInput;
        public static void SetTestInput(OnlineControlState input) { testInput = input; useTestInput = true; }
        public static void ClearTestInput() { useTestInput = false; testInput = default; }
#endif
        public static bool FirePressed => (Keyboard.current?.kKey.wasPressedThisFrame ?? false) ||
            (Keyboard.current?.enterKey.wasPressedThisFrame ?? false) || (Gamepad.current?.rightShoulder.wasPressedThisFrame ?? false);
        public static bool CargoPressed => (Keyboard.current?.rKey.wasPressedThisFrame ?? false) ||
            (Keyboard.current?.cKey.wasPressedThisFrame ?? false) || (Gamepad.current?.buttonSouth.wasPressedThisFrame ?? false);
        public static bool CameraPressed => (Keyboard.current?.fKey.wasPressedThisFrame ?? false) ||
            (Gamepad.current?.buttonEast.wasPressedThisFrame ?? false);
        public static bool ReadyPressed => (Keyboard.current?.enterKey.wasPressedThisFrame ?? false) ||
            (Gamepad.current?.startButton.wasPressedThisFrame ?? false);

        public static OnlineControlState Read()
        {
#if UNITY_EDITOR || (DEVELOPMENT_BUILD && UNITY_STANDALONE)
            if (useTestInput) return testInput;
#endif
            var keyboard = Keyboard.current;
            var pad = Gamepad.current;
            var left = pad?.leftStick.ReadValue() ?? Vector2.zero;
            var right = pad?.rightStick.ReadValue() ?? Vector2.zero;
            if (OnlineTouchInput.Move != Vector2.zero) left = OnlineTouchInput.Move;
            if (OnlineTouchInput.Look != Vector2.zero) right = OnlineTouchInput.Look;
            bool up = keyboard?.spaceKey.isPressed ?? false;
            bool down = keyboard?.leftShiftKey.isPressed ?? false;
            if (keyboard != null)
            {
                left.x += (keyboard.dKey.isPressed || keyboard.rightArrowKey.isPressed ? 1f : 0f) -
                          (keyboard.aKey.isPressed || keyboard.leftArrowKey.isPressed ? 1f : 0f);
                left.y += (keyboard.wKey.isPressed || keyboard.upArrowKey.isPressed ? 1f : 0f) -
                          (keyboard.sKey.isPressed || keyboard.downArrowKey.isPressed ? 1f : 0f);
                right.x += (keyboard.eKey.isPressed ? 1f : 0f) - (keyboard.qKey.isPressed ? 1f : 0f);
            }
            return new OnlineControlState(left.x, left.y, right.x, up ? 1f : Mathf.Max(0f, right.y),
                down || right.y <= -0.5f, (keyboard?.leftCtrlKey.isPressed ?? false) ||
                (pad?.leftShoulder.isPressed ?? false) || OnlineTouchInput.Slow, up, down);
        }
    }

    internal static class OnlineTouchInput
    {
        public static Vector2 Move, Look;
        public static bool Slow;
        public static void Reset() { Move = Look = Vector2.zero; Slow = false; }
    }
}
