using DroneExpress.Online;
using NUnit.Framework;
using UnityEngine;

public sealed class OnlineDeliveryPresentationTests
{
    [Test]
    public void DeliveryNoticeAndRematchButtonUseExistingCanvas()
    {
        Assert.That(Resources.Load<OnlineFeedbackAssets>("OnlineFeedbackAssets").DeliverySound, Is.Not.Null);
        var drone = Object.Instantiate(Resources.Load<OnlineNetworkAssets>("OnlineNetworkAssets").PlayerOnePrefab);
        var controls = OnlineMatchControls.Create(drone.GetComponent<OnlinePlayerController>());
        try
        {
            controls.ShowDelivery(180, true);
            var labels = controls.GetComponentsInChildren<TMPro.TMP_Text>(true);
            Assert.That(System.Array.Exists(labels, t => t.text == "配達成功！  ＋180 点"), Is.True);
            var button = System.Array.Find(controls.GetComponentsInChildren<UnityEngine.UI.Button>(true), b => b.name == "Rematch");
            Assert.That(button, Is.Not.Null);
            Assert.That(button.GetComponent<RectTransform>().rect.height, Is.GreaterThan(0));
            controls.PresentResult(0, 0, 350, 180);
            Assert.That(UnityEngine.EventSystems.EventSystem.current.currentSelectedGameObject, Is.EqualTo(button.gameObject));
            Assert.That(button.navigation.selectOnDown.name, Is.EqualTo("ResultExit"));
            Assert.That(button.navigation.selectOnDown.navigation.selectOnUp, Is.EqualTo(button));
            var move = new UnityEngine.EventSystems.AxisEventData(UnityEngine.EventSystems.EventSystem.current)
                { moveDir = UnityEngine.EventSystems.MoveDirection.Down, moveVector = Vector2.down };
            UnityEngine.EventSystems.ExecuteEvents.Execute(button.gameObject, move, UnityEngine.EventSystems.ExecuteEvents.moveHandler);
            Assert.That(UnityEngine.EventSystems.EventSystem.current.currentSelectedGameObject.name, Is.EqualTo("ResultExit"));
            controls.ResetRoundPresentation();
            Assert.That(System.Array.Find(labels, t => t.name == "ResultTitle").gameObject.activeInHierarchy, Is.False);
        }
        finally { Object.DestroyImmediate(controls.gameObject); Object.DestroyImmediate(drone); }
    }

    [Test]
    public void CelebrationHasNoGameplayPhysics()
    {
        OnlineDeliveryEffect.Play(Vector3.zero, Color.yellow);
        var effect = Object.FindFirstObjectByType<OnlineDeliveryEffect>();
        try
        {
            Assert.That(effect.GetComponentsInChildren<Collider>(), Is.Empty);
            Assert.That(effect.GetComponent<LineRenderer>().loop, Is.True);
        }
        finally { Object.DestroyImmediate(effect.gameObject); }
    }
}
