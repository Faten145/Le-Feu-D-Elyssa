using System.Collections.Generic;
using UnityEngine;

namespace Tunisie.Intro
{
    /// <summary>
    /// Calcule en C# la texture de distance au contour (algorithme de transformée de
    /// distance euclidienne 1D en deux passes de Felzenszwalb &amp; Huttenlocher, O(W*H)).
    /// </summary>
    public static class DistanceField
    {
        public static Texture2D BuildContourDistance(ContourData contour, int width = 256, int height = 384)
        {
            width = Mathf.Clamp(width, 64, 512);
            height = Mathf.Clamp(height, 64, 512);
            var tex = new Texture2D(width, height, TextureFormat.R8, false, true)
            {
                name = "Tunisie_DistanceField",
                wrapMode = TextureWrapMode.Clamp,
                filterMode = FilterMode.Bilinear
            };

            if (contour == null || contour.Parts.Count == 0 || contour.Scale <= 0.0)
            {
                var empty = new Color32[width * height];
                tex.SetPixels32(empty);
                tex.Apply(false, true);
                return tex;
            }

            Vector2 size = contour.NormalizedSize;
            float invSizeX = size.x > 1e-5f ? 1f / size.x : 1f;
            float invSizeY = size.y > 1e-5f ? 1f / size.y : 1f;

            const float Inf = 1e12f;
            float[] grid = new float[width * height];
            for (int i = 0; i < grid.Length; i++) grid[i] = Inf;

            // Rasterize each contour polyline onto grid cells (d^2 = 0)
            foreach (ContourPart part in contour.Parts)
            {
                Vector2[] pts = part.Normalized;
                if (pts == null || pts.Length < 2) continue;
                for (int i = 0; i < pts.Length; i++)
                {
                    Vector2 a = pts[i];
                    Vector2 b = pts[(i + 1) % pts.Length];
                    Vector2 pa = new Vector2(a.x * invSizeX * (width - 1), a.y * invSizeY * (height - 1));
                    Vector2 pb = new Vector2(b.x * invSizeX * (width - 1), b.y * invSizeY * (height - 1));
                    int steps = Mathf.Max(1, Mathf.CeilToInt(Vector2.Distance(pa, pb) * 1.5f));
                    for (int s = 0; s <= steps; s++)
                    {
                        Vector2 p = Vector2.Lerp(pa, pb, s / (float)steps);
                        int ix = Mathf.Clamp(Mathf.RoundToInt(p.x), 0, width - 1);
                        int iy = Mathf.Clamp(Mathf.RoundToInt(p.y), 0, height - 1);
                        grid[iy * width + ix] = 0f;
                    }
                }
            }

            // 2D Squared Euclidean Distance Transform (Felzenszwalb)
            float[] temp = new float[width * height];
            float[] f = new float[Mathf.Max(width, height)];
            float[] d = new float[Mathf.Max(width, height)];
            int[] v = new int[Mathf.Max(width, height)];
            float[] z = new float[Mathf.Max(width, height) + 1];

            // Pass 1: columns
            for (int x = 0; x < width; x++)
            {
                for (int y = 0; y < height; y++) f[y] = grid[y * width + x];
                Edt1D(f, height, d, v, z);
                for (int y = 0; y < height; y++) temp[y * width + x] = d[y];
            }

            // Pass 2: rows
            for (int y = 0; y < height; y++)
            {
                int row = y * width;
                for (int x = 0; x < width; x++) f[x] = temp[row + x];
                Edt1D(f, width, d, v, z);
                for (int x = 0; x < width; x++) grid[row + x] = d[x];
            }

            float maxDist = Mathf.Max(width, height) * 0.22f;
            var pixels = new Color32[width * height];
            for (int i = 0; i < grid.Length; i++)
            {
                float dist = Mathf.Sqrt(Mathf.Max(0f, grid[i]));
                byte val = (byte)Mathf.RoundToInt(Mathf.Clamp01(dist / maxDist) * 255f);
                pixels[i] = new Color32(val, val, val, 255);
            }
            tex.SetPixels32(pixels);
            tex.Apply(false, true);
            return tex;
        }

        private static void Edt1D(float[] f, int n, float[] d, int[] v, float[] z)
        {
            int k = 0;
            v[0] = 0;
            z[0] = float.NegativeInfinity;
            z[1] = float.PositiveInfinity;

            for (int q = 1; q < n; q++)
            {
                float s;
                while (true)
                {
                    int vk = v[k];
                    s = ((f[q] + q * (float)q) - (f[vk] + vk * (float)vk)) / (2f * (q - vk));
                    if (s <= z[k])
                    {
                        k--;
                        if (k < 0) { k = 0; break; }
                    }
                    else break;
                }
                k++;
                v[k] = q;
                z[k] = s;
                z[k + 1] = float.PositiveInfinity;
            }

            k = 0;
            for (int q = 0; q < n; q++)
            {
                while (z[k + 1] < q) k++;
                float diff = q - v[k];
                d[q] = diff * diff + f[v[k]];
            }
        }
    }
}
