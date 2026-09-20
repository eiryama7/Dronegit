using UnityEngine;

namespace DroneExpress.Online
{
    // Local presentation only; no colliders or network objects.
    public sealed class OnlineDeliveryEffect : MonoBehaviour
    {
        private LineRenderer ring;
        private Material material;
        private float started;

        public static void Play(Vector3 position, Color color)
        {
            var effect = new GameObject("DeliveryCelebration").AddComponent<OnlineDeliveryEffect>();
            effect.transform.position = position;
            effect.started = Time.unscaledTime;
            effect.ring = effect.gameObject.AddComponent<LineRenderer>();
            effect.ring.useWorldSpace = false;
            effect.ring.loop = true;
            effect.ring.positionCount = 48;
            effect.ring.startWidth = effect.ring.endWidth = .22f;
            effect.ring.startColor = effect.ring.endColor = color;
            var shader = Resources.Load<Shader>("OnlineRope");
            if (shader != null) { effect.material = new Material(shader); effect.ring.sharedMaterial = effect.material; }
            Destroy(effect.gameObject, 1.6f);
        }

        private void Update()
        {
            float t = Mathf.Clamp01((Time.unscaledTime - started) / 1.6f);
            float radius = Mathf.Lerp(1f, 8f, t);
            for (var i = 0; i < ring.positionCount; i++)
            {
                float angle = i * Mathf.PI * 2 / ring.positionCount;
                ring.SetPosition(i, new Vector3(Mathf.Cos(angle) * radius, t * 2, Mathf.Sin(angle) * radius));
            }
            var color = ring.startColor; color.a = 1 - t;
            ring.startColor = ring.endColor = color;
        }

        private void OnDestroy() { if (material != null) Destroy(material); }
    }
}
