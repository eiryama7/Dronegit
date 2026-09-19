using UnityEngine;
using UnityEngine.EventSystems;

namespace DroneExpress.Online
{
    // Each stick owns one pointer, so two fingers never overwrite one another.
    public sealed class OnlineTouchStick : MonoBehaviour, IPointerDownHandler, IDragHandler, IPointerUpHandler
    {
        public bool IsLookStick;
        public RectTransform Handle;
        private int? pointer;
        public Vector2 Value { get; private set; }
        public void OnPointerDown(PointerEventData e)
        {
            if (pointer.HasValue) return;
            pointer = e.pointerId;
            OnDrag(e);
        }
        public void OnDrag(PointerEventData e)
        {
            if (pointer != e.pointerId) return;
            var rect = (RectTransform)transform;
            if (!RectTransformUtility.ScreenPointToLocalPointInRectangle(rect, e.position, e.pressEventCamera, out var point)) return;
            var radius = Mathf.Min(rect.rect.width, rect.rect.height) * 0.4f;
            Value = Vector2.ClampMagnitude(point / Mathf.Max(1f, radius), 1f);
            if (Value.magnitude < 0.08f) Value = Vector2.zero;
            if (Handle != null) Handle.anchoredPosition = Value * radius;
            if (IsLookStick) OnlineTouchInput.Look = Value;
            else OnlineTouchInput.Move = Value;
        }
        public void OnPointerUp(PointerEventData e) { if (pointer == e.pointerId) ResetStick(); }
        public void ResetStick()
        {
            pointer = null;
            Value = Vector2.zero;
            if (Handle != null) Handle.anchoredPosition = Vector2.zero;
            if (IsLookStick) OnlineTouchInput.Look = Vector2.zero;
            else OnlineTouchInput.Move = Vector2.zero;
        }
        private void OnDisable() => ResetStick();
        private void OnApplicationFocus(bool focus) { if (!focus) ResetStick(); }
        private void OnApplicationPause(bool paused) { if (paused) ResetStick(); }
    }
}
