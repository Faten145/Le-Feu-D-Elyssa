using UnityEngine;

namespace Tunisie.Intro
{
    /// <summary>
    /// Lot 4-5 : Gère le masque d'éclairage peint de la carte (_LightTex)
    /// ainsi que la propagation intérieure (_FillAmount) vers le sable et les îles.
    /// </summary>
    public sealed class MapReveal : MonoBehaviour
    {
        private const int MaskW = 192;
        private const int MaskH = 288;

        private MapBuilder map;
        private Texture2D lightTex;
        private Color32[] pixels;
        private bool dirty;
        private static readonly int IdLightTex = Shader.PropertyToID("_LightTex");
        private static readonly int IdFillAmount = Shader.PropertyToID("_FillAmount");

        public float FillAmount { get; private set; }

        public static MapReveal Create(Transform parent, MapBuilder mapBuilder)
        {
            var go = new GameObject("MapReveal");
            go.transform.SetParent(parent, false);
            var mr = go.AddComponent<MapReveal>();
            mr.map = mapBuilder;

            mr.lightTex = new Texture2D(MaskW, MaskH, TextureFormat.R8, false, true)
            {
                name = "Tunisie_LightMask",
                wrapMode = TextureWrapMode.Clamp,
                filterMode = FilterMode.Bilinear
            };
            mr.pixels = new Color32[MaskW * MaskH];
            mr.Clear();
            if (mapBuilder?.MapMaterial != null && mapBuilder.MapMaterial.HasProperty(IdLightTex))
                mapBuilder.MapMaterial.SetTexture(IdLightTex, mr.lightTex);
            return mr;
        }

        public void Clear()
        {
            if (pixels == null) return;
            for (int i = 0; i < pixels.Length; i++) pixels[i] = new Color32(0, 0, 0, 255);
            dirty = true;
            SetFillAmount(0f);
            Upload();
        }

        public void SetFullLit()
        {
            if (pixels == null) return;
            for (int i = 0; i < pixels.Length; i++) pixels[i] = new Color32(255, 255, 255, 255);
            dirty = true;
            SetFillAmount(1f);
            Upload();
        }

        public void PaintAtWorld(Vector3 worldPos, float radiusUv = 0.07f)
        {
            if (map == null || pixels == null) return;
            Vector2 uv = map.WorldToMapUv(worldPos);
            int cx = Mathf.RoundToInt(uv.x * (MaskW - 1));
            int cy = Mathf.RoundToInt(uv.y * (MaskH - 1));
            int rx = Mathf.Max(2, Mathf.CeilToInt(radiusUv * MaskW));
            int ry = Mathf.Max(2, Mathf.CeilToInt(radiusUv * MaskH));

            int minX = Mathf.Max(0, cx - rx);
            int maxX = Mathf.Min(MaskW - 1, cx + rx);
            int minY = Mathf.Max(0, cy - ry);
            int maxY = Mathf.Min(MaskH - 1, cy + ry);

            for (int y = minY; y <= maxY; y++)
            {
                float dy = (y - cy) / (float)ry;
                for (int x = minX; x <= maxX; x++)
                {
                    float dx = (x - cx) / (float)rx;
                    float d2 = dx * dx + dy * dy;
                    if (d2 > 1f) continue;
                    byte val = (byte)Mathf.RoundToInt((1f - d2) * 255f);
                    int idx = y * MaskW + x;
                    if (val > pixels[idx].r)
                    {
                        pixels[idx] = new Color32(val, val, val, 255);
                        dirty = true;
                    }
                }
            }
        }

        public void SetFillAmount(float amount)
        {
            FillAmount = Mathf.Clamp01(amount);
            if (map?.MapMaterial != null && map.MapMaterial.HasProperty(IdFillAmount))
                map.MapMaterial.SetFloat(IdFillAmount, FillAmount);
        }

        private void LateUpdate()
        {
            if (dirty) Upload();
        }

        private void Upload()
        {
            if (!dirty || lightTex == null) return;
            lightTex.SetPixels32(pixels);
            lightTex.Apply(false, false);
            dirty = false;
        }

        private void OnDestroy()
        {
            if (lightTex != null) Destroy(lightTex);
        }
    }
}
