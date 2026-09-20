using DroneExpress.Online;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem;
using UnityEngine.InputSystem.LowLevel;

public sealed class OnlineControlTests : InputTestFixture
{
    [TearDown]
    public void ResetInput() { OnlineControlInput.ClearTestInput(); OnlineTouchInput.Reset(); }

    [Test]
    public void BothDronesFreezeAllPhysicsRotationButStillAcceptYawInput()
    {
        var assets = Resources.Load<OnlineNetworkAssets>("OnlineNetworkAssets");
        foreach (var prefab in new[] { assets.PlayerOnePrefab, assets.PlayerTwoPrefab })
        {
            Assert.That(prefab.GetComponent<Rigidbody>().constraints & RigidbodyConstraints.FreezeRotation,
                Is.EqualTo(RigidbodyConstraints.FreezeRotation), "saved prefab " + prefab.name);
            var drone = Object.Instantiate(prefab);
            try
            {
                var body = drone.GetComponent<Rigidbody>();
                Assert.That(body.constraints & RigidbodyConstraints.FreezeRotation, Is.EqualTo(RigidbodyConstraints.FreezeRotation));
                var before = drone.transform.rotation;
                var motor = new SceneOneFlightMotor();
                motor.Reset(body);
                motor.Step(body, new OnlineControlState(0, 0, 1, 0, false, false, false, false), .02f, 0);
                Assert.That(Quaternion.Angle(before, drone.transform.rotation), Is.GreaterThan(.1f), "intentional yaw must still work");
            }
            finally { Object.DestroyImmediate(drone); }
        }
    }

    [Test]
    public void ResultPanelShowsLocalVictoryAndBothScores()
    {
        var drone = Object.Instantiate(Resources.Load<OnlineNetworkAssets>("OnlineNetworkAssets").PlayerTwoPrefab);
        OnlineMatchControls controls = null;
        try
        {
            controls = OnlineMatchControls.Create(drone.GetComponent<OnlinePlayerController>());
            OnlineTouchInput.Slow = true;
            controls.PresentResult(1, 1, 300, 100);
            var labels = controls.GetComponentsInChildren<TMPro.TMP_Text>();
            Assert.That(System.Array.Exists(labels, label => label.name == "ResultTitle" && label.text == "あなたの勝利！"), Is.True);
            Assert.That(System.Array.Exists(labels, label => label.name == "ResultScores" && label.text == "あなた　300 点\n相手　100 点"), Is.True);
            Assert.That(OnlineTouchInput.Slow, Is.False);
        }
        finally { if (controls != null) Object.DestroyImmediate(controls.gameObject); Object.DestroyImmediate(drone); }
    }

    [Test]
    public void GamepadUsesTwoSticksAndNamedButtons()
    {
        var pad = InputSystem.AddDevice<Gamepad>();
        try
        {
            InputSystem.QueueStateEvent(pad, new GamepadState());
            InputSystem.Update();
            _ = OnlineControlInput.CargoPressed;
            _ = OnlineControlInput.FirePressed;
            _ = OnlineControlInput.ReadyPressed;
            _ = OnlineControlInput.CameraPressed;
            InputSystem.QueueStateEvent(pad, new GamepadState { leftStick = new Vector2(0, 1), rightStick = new Vector2(0, 1) }
                .WithButton(GamepadButton.LeftShoulder).WithButton(GamepadButton.South)
                .WithButton(GamepadButton.RightShoulder).WithButton(GamepadButton.Start).WithButton(GamepadButton.East));
            InputSystem.Update();
            var input = OnlineControlInput.Read();
            Assert.That(input.Vertical, Is.GreaterThan(.9f));
            Assert.That(input.Lift, Is.GreaterThan(.9f));
            Assert.That(input.Slow, Is.True);
            Assert.That(OnlineControlInput.CargoPressed, Is.True, "south button releases cargo");
            Assert.That(OnlineControlInput.FirePressed, Is.True, "right shoulder fires");
            Assert.That(OnlineControlInput.ReadyPressed, Is.True, "start confirms ready");
            Assert.That(OnlineControlInput.CameraPressed, Is.True, "east cycles camera");
            InputSystem.QueueStateEvent(pad, new GamepadState { rightStick = new Vector2(0, -1) });
            InputSystem.Update();
            Assert.That(OnlineControlInput.Read().Descend, Is.True);
            InputSystem.QueueStateEvent(pad, new GamepadState());
            InputSystem.Update();
            Assert.That(OnlineControlInput.Read().Vertical, Is.Zero);
        }
        finally { InputSystem.RemoveDevice(pad); }
    }

    [Test]
    public void KeyboardHasSceneOneMappingWithoutLegacyAxes()
    {
        var keyboard = InputSystem.AddDevice<Keyboard>();
        try
        {
            InputSystem.QueueStateEvent(keyboard, new KeyboardState(Key.W, Key.D, Key.E, Key.Space, Key.LeftCtrl));
            InputSystem.Update();
            var input = OnlineControlInput.Read();
            Assert.That(input.Horizontal, Is.EqualTo(1));
            Assert.That(input.Vertical, Is.EqualTo(1));
            Assert.That(input.Yaw, Is.EqualTo(1));
            Assert.That(input.Lift, Is.EqualTo(1));
            Assert.That(input.Slow && input.KeyboardLift, Is.True);
            InputSystem.QueueStateEvent(keyboard, new KeyboardState(Key.LeftShift));
            InputSystem.Update();
            Assert.That(OnlineControlInput.Read().KeyboardDescent, Is.True);
        }
        finally { InputSystem.RemoveDevice(keyboard); }
    }

    [Test]
    public void TouchSticksKeepSeparatePointerOwnershipAndReleaseToZero()
    {
        var eventGo = new GameObject("TestEvents", typeof(EventSystem));
        var leftGo = new GameObject("Left", typeof(RectTransform), typeof(OnlineTouchStick));
        var rightGo = new GameObject("Right", typeof(RectTransform), typeof(OnlineTouchStick));
        try
        {
            ((RectTransform)leftGo.transform).sizeDelta = ((RectTransform)rightGo.transform).sizeDelta = new Vector2(200, 200);
            var left = leftGo.GetComponent<OnlineTouchStick>();
            var right = rightGo.GetComponent<OnlineTouchStick>(); right.IsLookStick = true;
            var p1 = new PointerEventData(eventGo.GetComponent<EventSystem>()) { pointerId = 11, position = new Vector2(0, 80) };
            var p2 = new PointerEventData(eventGo.GetComponent<EventSystem>()) { pointerId = 22, position = new Vector2(80, 0) };
            left.OnPointerDown(p1); right.OnPointerDown(p2);
            Assert.That(OnlineTouchInput.Move.y, Is.EqualTo(1).Within(.01f));
            Assert.That(OnlineTouchInput.Look.x, Is.EqualTo(1).Within(.01f));
            left.OnPointerUp(p2);
            Assert.That(left.Value.y, Is.EqualTo(1).Within(.01f), "Unrelated finger cannot release the stick");
            left.OnPointerUp(p1);
            Assert.That(OnlineTouchInput.Move, Is.EqualTo(Vector2.zero));
            Assert.That(OnlineTouchInput.Look.x, Is.EqualTo(1).Within(.01f));
            rightGo.SetActive(false);
            Assert.That(OnlineTouchInput.Look, Is.EqualTo(Vector2.zero));
        }
        finally { Object.DestroyImmediate(leftGo); Object.DestroyImmediate(rightGo); Object.DestroyImmediate(eventGo); }
    }

    [Test]
    public void MatchControlsFitSafeAreaAndUseOneInputModule()
    {
        var assets = Resources.Load<OnlineNetworkAssets>("OnlineNetworkAssets");
        var drone = Object.Instantiate(assets.PlayerOnePrefab);
        OnlineMatchControls controls = null;
        try
        {
            controls = OnlineMatchControls.Create(drone.GetComponent<OnlinePlayerController>());
            Canvas.ForceUpdateCanvases();
            controls.SendMessage("LateUpdate");
            Canvas.ForceUpdateCanvases();
            var safe = OnlineMobileSupport.SafeArea;
            var corners = new Vector3[4];
            foreach (var button in controls.GetComponentsInChildren<UnityEngine.UI.Button>(true))
            {
                ((RectTransform)button.transform).GetWorldCorners(corners);
                foreach (var corner in corners)
                {
                    var point = RectTransformUtility.WorldToScreenPoint(null, corner);
                    Assert.That(point.x, Is.InRange(safe.xMin - 1, safe.xMax + 1), button.name);
                    Assert.That(point.y, Is.InRange(safe.yMin - 1, safe.yMax + 1), button.name);
                }
            }
            Assert.That(controls.GetComponent<UnityEngine.UI.GraphicRaycaster>(), Is.Not.Null);
            Assert.That(EventSystem.current.GetComponent<UnityEngine.InputSystem.UI.InputSystemUIInputModule>().enabled, Is.True);
        }
        finally { if (controls != null) Object.DestroyImmediate(controls.gameObject); Object.DestroyImmediate(drone); }
    }

    [Test]
    public void PausingReleasesBothFingersAndAllowsNewTouches()
    {
        var events = new GameObject("PauseTestEvents", typeof(EventSystem));
        var go = new GameObject("PauseStick", typeof(RectTransform), typeof(OnlineTouchStick));
        try
        {
            var stick = go.GetComponent<OnlineTouchStick>();
            ((RectTransform)go.transform).sizeDelta = new Vector2(200, 200);
            var pointer = new PointerEventData(events.GetComponent<EventSystem>()) { pointerId = 12, position = new Vector2(80, 0) };
            stick.OnPointerDown(pointer);
            Assert.That(stick.Value.x, Is.EqualTo(1));
            go.SendMessage("OnApplicationPause", true);
            Assert.That(stick.Value, Is.EqualTo(Vector2.zero));
            Assert.That(OnlineTouchInput.Move, Is.EqualTo(Vector2.zero));
            pointer.pointerId = 13;
            stick.OnPointerDown(pointer);
            Assert.That(stick.Value.x, Is.EqualTo(1), "old pointer must not block input after resuming");
        }
        finally { Object.DestroyImmediate(go); Object.DestroyImmediate(events); }
    }

    [Test]
    public void SceneOneMotorUsesDescentMassGravityAndReleaseDelay()
    {
        var go = new GameObject("Motor", typeof(Rigidbody));
        try
        {
            var body = go.GetComponent<Rigidbody>();
            var motor = new SceneOneFlightMotor();
            motor.Reset(body);
            Assert.That(body.mass, Is.EqualTo(1));
            Assert.That(body.linearDamping, Is.EqualTo(2));
            motor.Step(body, new OnlineControlState(0, 0, 0, 0, true, false, false, true), .02f, 0);
            Assert.That(body.mass, Is.EqualTo(10));
            Assert.That(body.useGravity, Is.True);
            Assert.That(body.linearDamping, Is.EqualTo(.1f));
            motor.Step(body, default, .02f, .02f);
            Assert.That(body.useGravity, Is.True);
            motor.Step(body, default, .02f, .34f);
            Assert.That(body.mass, Is.EqualTo(1));
            Assert.That(body.useGravity, Is.False);
        }
        finally { Object.DestroyImmediate(go); }
    }
}
