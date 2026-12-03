using UnityEngine;

namespace Tunisie.Intro
{
    /// <summary>
    /// Textures générées par code (aucun fichier image requis).
    /// Bruit de valeur périodique déterministe (graine) : résultat identique
    /// à chaque lancement.
    /// </summary>
    public static class ProceduralTextures
    {
        // ------------------------------------------------------------ bruit
        private static float Hash(int x, int y, int seed)
        {
            unchecked
            {
                uint h = (uint)(x * 374761393 + y * 668265263 + seed * 1442695041);
                h = (h ^ (h >> 13)) * 1274126177u;
                h ^= h >> 16;
                return (h & 0xFFFFFF) / 16777215f;
            }
        }

        /// <summary>Bruit de valeur 2D ; périodique en x si periodX > 0.</summary>
        public static float ValueNoise(float x, float y, int seed, int periodX = 0)
        {
            int x0 = Mathf.FloorToInt(x);
            int y0 = Mathf.FloorToInt(y);
            float fx = x - x0;
            float fy = y - y0;
            int x1 = x0 + 1;
            if (periodX > 0)
            {
                x0 = ((x0 % periodX) + periodX) % periodX;
                x1 = ((x1 % periodX) + periodX) % periodX;
            }
            float u = fx * fx * (3f - 2f * fx);
            float v = fy * fy * (3f - 2f * fy);
            float a = Hash(x0, y0, seed);
            float b = Hash(x1, y0, seed);
            float c = Hash(x0, y0 + 1, seed);
            float d = Hash(x1, y0 + 1, seed);
            return Mathf.Lerp(Mathf.Lerp(a, b, u), Mathf.Lerp(c, d, u), v);
        }

        public static float Fbm(float x, float y, int seed, int octaves, int periodX = 0)
        {
            float sum = 0f;
            float amp = 0.5f;
            float norm = 0f;
            for (int o = 0; o < octaves; o++)
            {
                sum += amp * ValueNoise(x, y, seed + o * 17, periodX);
                norm += amp;
                x *= 2f;
                y *= 2f;
                if (periodX > 0) periodX *= 2;
                amp *= 0.5f;
            }
            return norm > 0f ? sum / norm : 0f;
        }

        // ------------------------------------------------------------ sable
        /// <summary>
        /// Texture de sable : u se répète (grain), v couvre toute la profondeur
        /// de la plage (zMin..zMax) pour peindre la bande de sable mouillé.
        /// </summary>
        public static Texture2D Sand(int width, int height, BeachSettings b, OceanSettings o, int seed)
        {
            width = Mathf.Clamp(width, 32, 1024);
            height = Mathf.Clamp(height, 32, 4096);
            var tex = new Texture2D(width, height, TextureFormat.RGBA32, true, false)
            {
                name = "Sand (procédural)",
                wrapModeU = TextureWrapMode.Repeat,
                wrapModeV = TextureWrapMode.Clamp,
                filterMode = FilterMode.Trilinear,
                anisoLevel = 4
            };

            const int grainPeriod = 64;   // cellules de bruit sur la largeur (périodique)
            var pixels = new Color32[width * height];
            float zMin = b.sizeZ.x;
            float zMax = b.sizeZ.y;
            for (int y = 0; y < height; y++)
            {
                float v = y / (float)(height - 1);
                float z = Mathf.Lerp(zMin, zMax, v);
                // 1 près de l'eau (et dessous), 0 sur le sable sec
                float wet = Mathf.SmoothStep(0f, 1f, Mathf.InverseLerp(o.shoreZ - 7f, o.shoreZ - 0.5f, z));
                // cellules carrées dans le monde : même taille en x (tuile) et en z
                float yCells = (z - zMin) / Mathf.Max(1f, b.textureTileU) * grainPeriod;
                for (int x = 0; x < width; x++)
                {
                    float xCells = x / (float)width * grainPeriod;
                    float grain = Fbm(xCells, yCells, seed, 3, grainPeriod);
                    float fine = Hash(x, y, seed + 99);
                    float large = Fbm(xCells * 0.125f, yCells * 0.125f, seed + 5, 2, grainPeriod / 8);
                    Color c = Color.Lerp(b.drySand, b.wetSand, wet);
                    float shade = 0.82f + 0.18f * grain + 0.06f * (fine - 0.5f) + 0.10f * (large - 0.5f);
                    c *= shade;
                    c.a = 1f;
                    pixels[y * width + x] = c;
                }
            }
            tex.SetPixels32(pixels);
            tex.Apply(true, true);
            return tex;
        }

        // ------------------------------------------------------------ brume
        /// <summary>Tache de brume douce (alpha), bords fondus, intérieur bruité.</summary>
        public static Texture2D MistBlob(int size, int seed)
        {
            size = Mathf.Clamp(size, 16, 512);
            var tex = new Texture2D(size, size, TextureFormat.RGBA32, true, true)
            {
                name = "Mist (procédural)",
                wrapMode = TextureWrapMode.Clamp,
                filterMode = FilterMode.Bilinear
            };
            var pixels = new Color32[size * size];
            float inv = 1f / (size - 1);
            for (int y = 0; y < size; y++)
            {
                for (int x = 0; x < size; x++)
                {
                    float u = x * inv * 2f - 1f;
                    float v = y * inv * 2f - 1f;
                    float r = Mathf.Sqrt(u * u + v * v);
                    float falloff = Mathf.Clamp01(1f - r);
                    falloff = falloff * falloff * (3f - 2f * falloff);
                    float n = Fbm(x * inv * 4f, y * inv * 4f, seed, 4);
                    float a = falloff * Mathf.Clamp01(0.35f + 0.9f * n) * Mathf.Clamp01(1.2f - r);
                    byte ab = (byte)Mathf.RoundToInt(Mathf.Clamp01(a) * 255f);
                    pixels[y * size + x] = new Color32(255, 255, 255, ab);
                }
            }
            tex.SetPixels32(pixels);
            tex.Apply(true, true);
            return tex;
        }

        // ------------------------------------------------------------ étoffes & broderies
        /// <summary>
        /// Texture d'étoffe royale (tissage fin + galon brodé en bas et sur les bords).
        /// Teintée par _BaseColor dans Tunisie/Figure.
        /// </summary>
        public static Texture2D RoyalFabric(int size, int seed, bool goldHemAccent = true)
        {
            size = Mathf.Clamp(size, 64, 512);
            var tex = new Texture2D(size, size, TextureFormat.RGBA32, true, false)
            {
                name = "RoyalFabric (procédural)",
                wrapMode = TextureWrapMode.Repeat,
                filterMode = FilterMode.Bilinear
            };
            var pixels = new Color32[size * size];
            float inv = 1f / (size - 1);
            for (int y = 0; y < size; y++)
            {
                float v = y * inv;
                for (int x = 0; x < size; x++)
                {
                    float u = x * inv;
                    float weave = ((x + y) % 2 == 0 ? 0.03f : -0.02f) + (Fbm(u * 16f, v * 16f, seed, 2, 16) - 0.5f) * 0.12f;
                    // Motif losange discret dans le tissu
                    float gx = Mathf.Abs(Mathf.Sin(u * Mathf.PI * 10f));
                    float gy = Mathf.Abs(Mathf.Sin(v * Mathf.PI * 10f));
                    float diamond = Mathf.SmoothStep(0.88f, 0.99f, gx * gy) * 0.14f;

                    float lum = Mathf.Clamp01(0.88f + weave + diamond);
                    Color c = new Color(lum, lum * 0.98f, lum, 1f);

                    // Galon géométrique en bas de l'étoffe (v < 0.12) et bordures latérales (u < 0.05 || u > 0.95)
                    if (goldHemAccent)
                    {
                        bool hemBand = v > 0.025f && v < 0.095f;
                        bool edgeBand = u < 0.045f || u > 0.955f;
                        if (hemBand || edgeBand)
                        {
                            float pat = Mathf.Abs(Mathf.Sin((u * 24f + v * 24f) * Mathf.PI));
                            float border = Mathf.SmoothStep(0.35f, 0.75f, pat);
                            Color warm = Color.Lerp(new Color(0.75f, 0.70f, 0.62f, 1f), new Color(1f, 0.96f, 0.84f, 1f), border);
                            c = Color.Lerp(c, warm, 0.75f);
                        }
                    }
                    pixels[y * size + x] = c;
                }
            }
            tex.SetPixels32(pixels);
            tex.Apply(true, true);
            return tex;
        }
    }
}
