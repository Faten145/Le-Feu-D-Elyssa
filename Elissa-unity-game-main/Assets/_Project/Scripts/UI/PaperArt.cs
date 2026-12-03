using System.Collections.Generic;
using UnityEngine;

namespace Tunisie.Intro
{
    /// <summary>
    /// Textures dessinées par code : le papier-indice (contour de la Tunisie
    /// en pointillés issu du CSV + petite flamme à Carthage, SANS texte) et
    /// les icônes d'inventaire.
    /// </summary>
    public static class PaperArt
    {
        private static readonly Color Parchment = new Color(0.86f, 0.78f, 0.61f, 1f);
        private static readonly Color Ink = new Color(0.27f, 0.17f, 0.10f, 0.92f);

        /// <summary>Papier-indice. Le point 0 de la partie 0 (Carthage) porte la flamme.</summary>
        public static Texture2D HintPaper(ContourData data, int width = 600, int height = 750)
        {
            var p = new TexturePainter(width, height, new Color(0, 0, 0, 0));

            // --- parchemin : taches, bords assombris, bord déchiré (alpha)
            for (int y = 0; y < height; y++)
            {
                for (int x = 0; x < width; x++)
                {
                    float u = x / (float)width, v = y / (float)height;
                    float edge = Mathf.Min(Mathf.Min(u, 1f - u) * width, Mathf.Min(v, 1f - v) * height); // px au bord
                    float tear = 10f + 14f * ProceduralTextures.Fbm(x * 0.03f, y * 0.03f, 51, 3);
                    float alpha = Mathf.Clamp01((edge - tear) / 3f);
                    if (alpha <= 0f) continue;
                    float stain = ProceduralTextures.Fbm(u * 5f, v * 5f, 17, 4);
                    float fiber = ProceduralTextures.ValueNoise(x * 0.6f, y * 0.08f, 9);
                    float burn = Mathf.Clamp01(1f - (edge - tear) / 70f);
                    Color c = Parchment * (0.88f + 0.16f * stain + 0.04f * fiber);
                    c = Color.Lerp(c, new Color(0.45f, 0.30f, 0.17f), burn * 0.55f);
                    c.a = alpha;
                    p.Pixels[y * width + x] = c;
                }
            }

            if (data == null || data.Parts.Count == 0 || data.Scale <= 0.0)
            {
                Debug.LogWarning("[Intro] Papier-indice : contour indisponible, papier vierge.");
                return p.ToTexture("Papier indice (vierge)");
            }

            // --- projection : cadre normalisé ajusté avec marges, nord en haut
            Vector2 size = data.NormalizedSize;
            float margin = 0.14f;
            float availW = width * (1f - 2f * margin), availH = height * (1f - 2f * margin);
            float k = Mathf.Min(availW / size.x, availH / size.y);
            Vector2 offset = new Vector2((width - size.x * k) * 0.5f, (height - size.y * k) * 0.5f);
            Vector2 ToPx(Vector2 n) => offset + n * k;

            // ligne fine et pâle du tracé + pointillés d'encre par-dessus
            foreach (ContourPart part in data.Parts)
            {
                var pts = new List<Vector2>(part.Normalized.Length);
                foreach (Vector2 n in part.Normalized) pts.Add(ToPx(n));
                p.Polyline(pts, true, 1.4f, new Color(Ink.r, Ink.g, Ink.b, 0.18f));
                p.DashedPolyline(pts, true, 13f, 9f, 3.6f, Ink);
            }

            // --- flamme à Carthage (premier point du contour continental), légèrement à l'intérieur
            ContourPart main = data.Mainland;
            if (main != null && main.Normalized.Length > 2)
            {
                Vector2 c0 = ToPx(main.Normalized[0]);
                Vector2 inward = (ToPx(main.Normalized[main.Normalized.Length / 3]) - c0).normalized; // vers le centre du pays
                Vector2 f = c0 + inward * 16f;
                p.Disc(c0.x, c0.y, 4.5f, Ink);
                p.Flame(f.x, f.y + 4f, 13f);
            }
            return p.ToTexture("Papier indice");
        }

        /// <summary>Icône lanterne (fond transparent).</summary>
        public static Texture2D LanternIcon(int size = 128)
        {
            var p = new TexturePainter(size, size, new Color(0, 0, 0, 0));
            float s = size / 128f;
            Color metal = new Color(0.78f, 0.62f, 0.38f, 1f);
            p.Disc(64 * s, 112 * s, 8 * s, new Color(0, 0, 0, 0));
            p.Line(new Vector2(56 * s, 110 * s), new Vector2(72 * s, 110 * s), 4 * s, metal);
            p.Line(new Vector2(40 * s, 92 * s), new Vector2(64 * s, 106 * s), 5 * s, metal);
            p.Line(new Vector2(88 * s, 92 * s), new Vector2(64 * s, 106 * s), 5 * s, metal);
            p.Line(new Vector2(40 * s, 92 * s), new Vector2(88 * s, 92 * s), 5 * s, metal);
            p.RoundedRect(42 * s, 30 * s, 86 * s, 90 * s, 4 * s, new Color(1f, 0.6f, 0.25f, 0.25f), metal, 4.5f * s);
            p.Line(new Vector2(64 * s, 30 * s), new Vector2(64 * s, 90 * s), 3 * s, new Color(metal.r, metal.g, metal.b, 0.5f));
            p.RoundedRect(36 * s, 20 * s, 92 * s, 30 * s, 3 * s, metal, metal, 0f);
            p.Flame(64 * s, 46 * s, 10 * s);
            return p.ToTexture("Icone lanterne");
        }

        /// <summary>Icône peau roulée : spirale brune.</summary>
        public static Texture2D HideIcon(int size = 128)
        {
            var p = new TexturePainter(size, size, new Color(0, 0, 0, 0));
            float s = size / 128f;
            p.Disc(64 * s, 64 * s, 44 * s, new Color(0.45f, 0.32f, 0.21f, 1f));
            var spiral = new List<Vector2>();
            for (int i = 0; i <= 220; i++)
            {
                float t = i / 220f;
                float a = t * Mathf.PI * 2f * 4.2f;
                float r = (4f + 38f * t) * s;
                spiral.Add(new Vector2(64 * s + Mathf.Cos(a) * r, 64 * s + Mathf.Sin(a) * r));
            }
            p.Polyline(spiral, false, 3.2f * s, new Color(0.22f, 0.14f, 0.08f, 1f));
            return p.ToTexture("Icone peau");
        }

        /// <summary>Fond de case d'inventaire.</summary>
        public static Texture2D SlotBackground(int size = 128)
        {
            var p = new TexturePainter(size, size, new Color(0, 0, 0, 0));
            p.RoundedRect(2, 2, size - 2, size - 2, size * 0.16f, new Color(0.05f, 0.04f, 0.05f, 0.55f), new Color(0.85f, 0.62f, 0.35f, 0.55f), 2.5f);
            return p.ToTexture("Case inventaire");
        }

        /// <summary>Anneau lumineux d'invite "appuyer" (sans texte).</summary>
        public static Texture2D PromptRing(int size = 128)
        {
            var p = new TexturePainter(size, size, new Color(0, 0, 0, 0));
            float c = size * 0.5f;
            p.Disc(c, c, size * 0.42f, new Color(1f, 0.65f, 0.3f, 0.15f), size * 0.1f);
            for (int i = 0; i < 64; i++)
            {
                float a0 = i / 64f * Mathf.PI * 2f, a1 = (i + 1) / 64f * Mathf.PI * 2f;
                float r = size * 0.36f;
                p.Line(new Vector2(c + Mathf.Cos(a0) * r, c + Mathf.Sin(a0) * r), new Vector2(c + Mathf.Cos(a1) * r, c + Mathf.Sin(a1) * r), size * 0.04f, new Color(1f, 0.8f, 0.5f, 0.95f));
            }
            p.Disc(c, c, size * 0.12f, new Color(1f, 0.85f, 0.6f, 0.95f));
            return p.ToTexture("Invite");
        }

        /// <summary>Carré blanc 4x4 (fond d'écran assombri).</summary>
        public static Texture2D White()
        {
            var p = new TexturePainter(4, 4, Color.white);
            return p.ToTexture("Blanc", false);
        }
    }
}
