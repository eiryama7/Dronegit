using UnityEngine;

namespace DroneExpress.Online
{
    // Presentation only: never changes network ownership, root rotation or physics.
    public sealed class OnlinePlayerFeedback : MonoBehaviour
    {
        private OnlinePlayerController player;
        private OnlineFeedbackAssets assets;
        private AudioSource audioSource;
        private Renderer[] meshes;
        private MaterialPropertyBlock[][] originalBlocks;
        private MaterialPropertyBlock tint;
        private bool broken, tinted;
        private float flashUntil;

        public void Initialize(OnlinePlayerController owner)
        {
            player = owner;
            tint = new MaterialPropertyBlock();
            assets = Resources.Load<OnlineFeedbackAssets>("OnlineFeedbackAssets");
            audioSource = gameObject.AddComponent<AudioSource>();
            audioSource.playOnAwake = false;
            audioSource.spatialBlend = 0;
            meshes = System.Array.FindAll(GetComponentsInChildren<Renderer>(true), r => r is MeshRenderer || r is SkinnedMeshRenderer);
            originalBlocks = new MaterialPropertyBlock[meshes.Length][];
            for (var i = 0; i < meshes.Length; i++)
            {
                originalBlocks[i] = new MaterialPropertyBlock[meshes[i].sharedMaterials.Length];
                for (var m = 0; m < originalBlocks[i].Length; m++)
                {
                    originalBlocks[i][m] = new MaterialPropertyBlock();
                    meshes[i].GetPropertyBlock(originalBlocks[i][m], m);
                }
            }
        }

        public void Impact(Vector3 position)
        {
            SpawnEffect(assets != null ? assets.ImpactPrefab : null, position, .8f);
            Play(assets != null ? assets.CollisionSound : null, .45f);
        }
        public void Damage()
        {
            flashUntil = Time.unscaledTime + .22f;
            SpawnEffect(assets != null ? assets.ImpactPrefab : null, transform.position, 1.2f);
            if (player.IsOwner) Play(assets != null ? assets.CollisionSound : null, .6f);
        }
        public void SetBroken(bool value, bool animate)
        {
            broken = value;
            if (value && animate)
            {
                SpawnEffect(assets != null ? assets.ExplosionPrefab : null, transform.position, 1.2f);
                if (player.IsOwner) Play(assets != null ? assets.ExplosionSound : null, .65f);
            }
            ApplyTint();
        }
        public void PlayShot() => Play(assets != null ? assets.ShotSound : null, .35f);
        public void PlayHitConfirm() => Play(assets != null ? assets.HitSound : null, .5f);
        public void PlayDelivery() => Play(assets != null ? assets.DeliverySound : null, .55f);
        private void Play(AudioClip clip, float volume) { if (clip != null && audioSource != null) audioSource.PlayOneShot(clip, volume); }
        private void Update() => ApplyTint();
        private void ApplyTint()
        {
            if (meshes == null) return;
            bool active = broken || Time.unscaledTime < flashUntil;
            if (!active && !tinted) return;
            for (var i = 0; i < meshes.Length; i++)
            {
                if (meshes[i] == null) continue;
                for (var m = 0; m < originalBlocks[i].Length; m++)
                {
                    if (active)
                    {
                        meshes[i].GetPropertyBlock(tint, m);
                        var color = broken ? new Color(.08f, .08f, .08f) : new Color(1f, .15f, .08f);
                        tint.SetColor("_Color", color);
                        tint.SetColor("_BaseColor", color);
                        if (broken) { tint.SetColor("_EmissionColor", Color.black); tint.SetFloat("_Metallic", 0); tint.SetFloat("_Glossiness", 0); }
                        meshes[i].SetPropertyBlock(tint, m);
                    }
                    else meshes[i].SetPropertyBlock(originalBlocks[i][m], m);
                }
            }
            tinted = active;
        }
        internal static void DisableEffectPhysics(GameObject effect)
        {
            // Sample particle prefabs can contain demonstration colliders. Visual
            // feedback must never block shots, push cargo, or trigger gameplay.
            foreach (var collider in effect.GetComponentsInChildren<Collider>(true)) collider.enabled = false;
            // ParticlePack's MetalImpacts includes a silver demonstration sphere.
            // Keep ParticleSystemRenderers, not the sample's static mesh geometry.
            foreach (var mesh in effect.GetComponentsInChildren<MeshRenderer>(true)) mesh.enabled = false;
            foreach (var body in effect.GetComponentsInChildren<Rigidbody>(true))
            {
                body.isKinematic = true;
                body.detectCollisions = false;
            }
        }

        private static void SpawnEffect(GameObject prefab, Vector3 position, float scale)
        {
            if (prefab == null) return;
            var effect = Instantiate(prefab, position, Quaternion.identity);
            DisableEffectPhysics(effect);
            effect.transform.localScale *= scale;
            foreach (var particles in effect.GetComponentsInChildren<ParticleSystem>(true))
            {
                var main = particles.main;
                main.loop = false;
                particles.Play();
            }
            Destroy(effect, 4f);
        }
    }
}
