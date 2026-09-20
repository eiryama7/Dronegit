using UnityEngine;

namespace DroneExpress.Online
{
    public sealed class OnlineFeedbackAssets : ScriptableObject
    {
        public GameObject ImpactPrefab, ExplosionPrefab;
        public AudioClip CollisionSound, ExplosionSound, ShotSound, HitSound, DeliverySound;
    }
}
