using TMPro;
using UnityEngine;

namespace DroneExpress.Online
{
    public sealed class OnlineCargoPresentation : MonoBehaviour
    {
        private static TMP_FontAsset sharedFont;
        private static int fontUsers;
        private OnlineCargo cargo;
        private TextMeshPro label;
        private Renderer[] meshes;
        private MaterialPropertyBlock tint;
        private Color lastColor;
        private bool tinted;
        private Material labelMaterial;

        public void Initialize(OnlineCargo owner)
        {
            cargo = owner;
            meshes = GetComponentsInChildren<MeshRenderer>();
            tint = new MaterialPropertyBlock();
            if (sharedFont == null)
            {
                var source = Resources.Load<OnlineNetworkAssets>("OnlineNetworkAssets")?.UiFont;
                if (source != null) sharedFont = TMP_FontAsset.CreateFontAsset(source);
            }
            fontUsers++;
            label = new GameObject("CargoLabel", typeof(TextMeshPro)).GetComponent<TextMeshPro>();
            label.transform.SetParent(transform, false);
            label.transform.localPosition = Vector3.up * 2;
            label.rectTransform.sizeDelta = new Vector2(12, 3);
            label.font = sharedFont;
            label.fontSize = 5;
            label.alignment = TextAlignmentOptions.Center;
            label.raycastTarget = false;
            label.outlineWidth = .18f;
            label.outlineColor = Color.black;
            labelMaterial = label.fontMaterial;
        }

        private void LateUpdate()
        {
            if (cargo == null || !cargo.IsSpawned) return;
            var color = OnlineCargoRules.Color(cargo.Kind.Value, cargo.IsSpecial.Value);
            if (!tinted || color != lastColor)
            {
                foreach (var mesh in meshes)
                    for (int m = 0; m < mesh.sharedMaterials.Length; m++)
                    {
                        mesh.GetPropertyBlock(tint, m);
                        tint.SetColor("_Color", color);
                        tint.SetColor("_BaseColor", color);
                        mesh.SetPropertyBlock(tint, m);
                    }
                lastColor = color; tinted = true;
            }
            Camera camera = null;
            var match = OnlineMatchManager.Instance;
            for (int slot = 0; slot < 2; slot++)
            {
                var player = match?.GetPlayer(slot);
                if (player != null && player.IsOwner && player.LocalCamera != null && player.LocalCamera.enabled) camera = player.LocalCamera;
            }
            bool visible = camera != null && Vector3.Distance(camera.transform.position, transform.position) < 90;
            label.gameObject.SetActive(visible);
            if (!visible) return;
            var scale = transform.lossyScale;
            label.transform.localScale = new Vector3(1 / Mathf.Max(.001f, Mathf.Abs(scale.x)),
                1 / Mathf.Max(.001f, Mathf.Abs(scale.y)), 1 / Mathf.Max(.001f, Mathf.Abs(scale.z)));
            label.transform.position = transform.position + Vector3.up * 2;
            label.transform.rotation = camera.transform.rotation;
            label.color = color;
            label.text = $"{OnlineCargoRules.Name(cargo.Kind.Value, cargo.IsSpecial.Value)}\n{cargo.DeliveryScore} 点" +
                (cargo.DamageLevel.Value > 0 ? $"\n損傷 {cargo.DamageLevel.Value}/3" : "");
        }

        private void OnDestroy()
        {
            if (labelMaterial != null && (sharedFont == null || labelMaterial != sharedFont.material)) Destroy(labelMaterial);
            if (--fontUsers > 0 || sharedFont == null) return;
            foreach (var texture in sharedFont.atlasTextures) if (texture != null) Destroy(texture);
            if (sharedFont.material != null) Destroy(sharedFont.material);
            Destroy(sharedFont);
            sharedFont = null;
            fontUsers = 0;
        }
    }
}
