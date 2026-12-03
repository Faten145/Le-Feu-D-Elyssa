using System.Collections.Generic;
using UnityEngine;

namespace Tunisie.Intro
{
    /// <summary>
    /// Petit moteur de dessin sur texture (CPU) : disques doux, traits épais,
    /// pointillés le long d'une polyligne, rectangles arrondis.
    /// Coordonnées en pixels, origine en bas à gauche (comme Texture2D).
    /// </summary>
    public sealed class TexturePainter
    {
        public readonly int Width;
        public readonly int Height;
        public readonly Color[] Pixels;

        public TexturePainter(int width, int height, Color clear)
        {
            Width = Mathf.Max(1, width);
            Height = Mathf.Max(1, height);
            Pixels = new Color[Width * Height];
            for (int i = 0; i < Pixels.Length; i++) Pixels[i] = clear;
        }

        /// <summary>Mélange "over" (alpha prémultiplié non requis).</summary>
        public void Blend(int x, int y, Color c, float coverage)
        {
            if (x < 0 || y < 0 || x >= Width || y >= Height) return;
            float a = Mathf.Clamp01(c.a * coverage);
            if (a <= 0f) return;
            int i = y * Width + x;
            Color d = Pixels[i];
            float outA = a + d.a * (1f - a);
            if (outA <= 1e-5f) { Pixels[i] = new Color(0, 0, 0, 0); return; }
            Pixels[i] = new Color(
                (c.r * a + d.r * d.a * (1f - a)) / outA,
                (c.g * a + d.g * d.a * (1f - a)) / outA,
                (c.b * a + d.b * d.a * (1f - a)) / outA,
                outA);
        }

        /// <summary>Disque à bord doux (antialiasé sur 1 pixel), ou halo si softness > 1.</summary>
        public void Disc(float cx, float cy, float radius, Color c, float softness = 1f)
        {
            int x0 = Mathf.FloorToInt(cx - radius - softness), x1 = Mathf.CeilToInt(cx + radius + softness);
            int y0 = Mathf.FloorToInt(cy - radius - softness), y1 = Mathf.CeilToInt(cy + radius + softness);
            for (int y = y0; y <= y1; y++)
            {
                for (int x = x0; x <= x1; x++)
                {
                    float d = Mathf.Sqrt((x + 0.5f - cx) * (x + 0.5f - cx) + (y + 0.5f - cy) * (y + 0.5f - cy));
                    float cov = Mathf.Clamp01((radius + softness * 0.5f - d) / Mathf.Max(0.5f, softness));
                    if (cov > 0f) Blend(x, y, c, cov);
                }
            }
        }

        /// <summary>Segment épais (distance au segment, bords antialiasés).</summary>
        public void Line(Vector2 a, Vector2 b, float thickness, Color c)
        {
            float r = thickness * 0.5f;
            int x0 = Mathf.FloorToInt(Mathf.Min(a.x, b.x) - r - 1), x1 = Mathf.CeilToInt(Mathf.Max(a.x, b.x) + r + 1);
            int y0 = Mathf.FloorToInt(Mathf.Min(a.y, b.y) - r - 1), y1 = Mathf.CeilToInt(Mathf.Max(a.y, b.y) + r + 1);
            Vector2 ab = b - a;
            float len2 = Mathf.Max(ab.sqrMagnitude, 1e-6f);
            for (int y = y0; y <= y1; y++)
            {
                for (int x = x0; x <= x1; x++)
                {
                    Vector2 p = new Vector2(x + 0.5f, y + 0.5f);
                    float t = Mathf.Clamp01(Vector2.Dot(p - a, ab) / len2);
                    float d = Vector2.Distance(p, a + ab * t);
                    float cov = Mathf.Clamp01(r + 0.5f - d);
                    if (cov > 0f) Blend(x, y, c, cov);
                }
            }
        }

        /// <summary>Pointillés le long d'une polyligne (fermée si closed).</summary>
        public void DashedPolyline(IList<Vector2> pts, bool closed, float dash, float gap, float thickness, Color c, float phase = 0f)
        {
            int n = pts.Count;
            if (n < 2) return;
            float period = dash + gap;
            float s = phase;
            int segs = closed ? n : n - 1;
            for (int i = 0; i < segs; i++)
            {
                Vector2 a = pts[i], b = pts[(i + 1) % n];
                float len = Vector2.Distance(a, b);
                float u = 0f;
                while (u < len)
                {
                    float m = s % period;
                    if (m < dash)
                    {
                        float take = Mathf.Min(dash - m, len - u);
                        Line(Vector2.Lerp(a, b, u / len), Vector2.Lerp(a, b, (u + take) / len), thickness, c);
                        u += take;
                        s += take;
                    }
                    else
                    {
                        float skip = Mathf.Min(period - m, len - u);
                        u += skip;
                        s += skip;
                    }
                }
            }
        }

        public void Polyline(IList<Vector2> pts, bool closed, float thickness, Color c)
        {
            int n = pts.Count;
            int segs = closed ? n : n - 1;
            for (int i = 0; i < segs; i++) Line(pts[i], pts[(i + 1) % n], thickness, c);
        }

        /// <summary>Rectangle arrondi plein (+ bordure optionnelle).</summary>
        public void RoundedRect(float x0, float y0, float x1, float y1, float radius, Color fill, Color border, float borderWidth)
        {
            for (int y = Mathf.FloorToInt(y0); y < Mathf.CeilToInt(y1); y++)
            {
                for (int x = Mathf.FloorToInt(x0); x < Mathf.CeilToInt(x1); x++)
                {
                    float px = x + 0.5f, py = y + 0.5f;
                    float qx = Mathf.Max(Mathf.Abs(px - (x0 + x1) * 0.5f) - ((x1 - x0) * 0.5f - radius), 0f);
                    float qy = Mathf.Max(Mathf.Abs(py - (y0 + y1) * 0.5f) - ((y1 - y0) * 0.5f - radius), 0f);
                    float d = Mathf.Sqrt(qx * qx + qy * qy) - radius; // < 0 dedans
                    float cov = Mathf.Clamp01(0.5f - d);
                    if (cov <= 0f) continue;
                    Blend(x, y, fill, cov);
                    if (borderWidth > 0f)
                    {
                        float bc = Mathf.Clamp01(borderWidth + 0.5f - Mathf.Abs(d + borderWidth * 0.5f));
                        if (bc > 0f) Blend(x, y, border, bc * cov);
                    }
                }
            }
        }

        /// <summary>Petite flamme (goutte) : contour orangé, cœur doré, halo.</summary>
        public void Flame(float cx, float cy, float size)
        {
            Disc(cx, cy + size * 0.6f, size * 1.6f, new Color(1f, 0.55f, 0.2f, 0.22f), size * 1.4f);
            DrawDrop(cx, cy, size, new Color(0.92f, 0.32f, 0.10f, 1f));
            DrawDrop(cx, cy - size * 0.05f, size * 0.62f, new Color(1f, 0.72f, 0.25f, 1f));
            DrawDrop(cx, cy - size * 0.12f, size * 0.32f, new Color(1f, 0.93f, 0.7f, 1f));
        }

        private void DrawDrop(float cx, float cy, float r, Color c)
        {
            int x0 = Mathf.FloorToInt(cx - r - 2), x1 = Mathf.CeilToInt(cx + r + 2);
            int y0 = Mathf.FloorToInt(cy - r - 2), y1 = Mathf.CeilToInt(cy + r * 2.4f + 2);
            for (int y = y0; y <= y1; y++)
            {
                for (int x = x0; x <= x1; x++)
                {
                    float px = (x + 0.5f - cx) / r, py = (y + 0.5f - cy) / r;
                    float d;
                    if (py <= 0f) d = Mathf.Sqrt(px * px + py * py) - 1f;          // base ronde
                    else
                    {
                        float half = Mathf.Pow(Mathf.Max(0f, 1f - py / 2.3f), 1.2f); // pointe effilée
                        d = Mathf.Abs(px) - half;
                    }
                    float cov = Mathf.Clamp01(0.5f - d * r);
                    if (cov > 0f) Blend(x, y, c, cov);
                }
            }
        }

        public Texture2D ToTexture(string name, bool mipmaps = true)
        {
            var tex = new Texture2D(Width, Height, TextureFormat.RGBA32, mipmaps, false)
            {
                name = name,
                wrapMode = TextureWrapMode.Clamp,
                filterMode = FilterMode.Trilinear
            };
            tex.SetPixels(Pixels);
            tex.Apply(mipmaps, true);
            return tex;
        }
    }
}
