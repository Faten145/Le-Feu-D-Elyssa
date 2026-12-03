using UnityEngine;

namespace Tunisie.Intro
{
    /// <summary>
    /// Somme de vagues de Gerstner côté CPU. MIROIR EXACT de
    /// Shaders/Include/TunisieWaves.hlsl : le bateau (Lot 2) l'utilise pour
    /// flotter sur la surface réellement affichée.
    /// </summary>
    public static class WaveFunction
    {
        public const float Gravity = 9.81f;
        private const float TwoPi = 6.28318530718f;

        /// <summary>Profondeur d'eau au repos (fond = plage en pente).</summary>
        public static float ShoreDepth(OceanSettings s, float z)
        {
            return (z - s.shoreZ) * s.shoreSlope;
        }

        public static float Damp(OceanSettings s, float z)
        {
            if (!s.useShore) return 1f;
            float d = ShoreDepth(s, z);
            return Mathf.Lerp(s.shoreMinAmplitude, 1f, Mathf.Clamp01(d / Mathf.Max(s.shoreDampDepth, 0.01f)));
        }

        /// <summary>
        /// Déplacement (offset) d'un point au repos (x, z) au temps t.
        /// La position finale est (x, niveau, z) + offset.
        /// </summary>
        public static Vector3 Displacement(OceanSettings s, float x, float z, float t, out Vector3 normal)
        {
            Vector3 offset = Vector3.zero;
            Vector3 tangent = new Vector3(1f, 0f, 0f);
            Vector3 binormal = new Vector3(0f, 0f, 1f);
            normal = Vector3.up;
            if (s == null || s.waves == null) return offset;

            float damp = Damp(s, z);
            int count = Mathf.Min(4, s.waves.Length); // le shader en gère 4
            for (int i = 0; i < count; i++)
            {
                WaveDef w = s.waves[i];
                if (w == null) continue;
                float steep = w.steepness * damp;
                float k = TwoPi / Mathf.Max(w.wavelength, 0.01f);
                float c = Mathf.Sqrt(Gravity / k);
                Vector2 d = w.direction;
                float len = d.magnitude;
                d = len > 1e-5f ? d / len : new Vector2(0f, -1f);
                float f = k * (d.x * x + d.y * z - c * t);
                float a = steep / k;
                float sn = Mathf.Sin(f);
                float cs = Mathf.Cos(f);
                tangent += new Vector3(-d.x * d.x * steep * sn, d.x * steep * cs, -d.x * d.y * steep * sn);
                binormal += new Vector3(-d.x * d.y * steep * sn, d.y * steep * cs, -d.y * d.y * steep * sn);
                offset += new Vector3(d.x * a * cs, a * sn, d.y * a * cs);
            }
            normal = Vector3.Cross(binormal, tangent).normalized;
            return offset;
        }

        /// <summary>
        /// Hauteur et normale de la surface À LA VERTICALE de (x, z) monde.
        /// Inverse le déplacement horizontal de Gerstner (itération de point fixe).
        /// </summary>
        public static void Sample(OceanSettings s, float x, float z, float t, out float height, out Vector3 normal)
        {
            float level = s != null ? s.waterLevel : 0f;
            float px = x;
            float pz = z;
            Vector3 off = Vector3.zero;
            normal = Vector3.up;
            for (int i = 0; i < 4; i++)
            {
                off = Displacement(s, px, pz, t, out normal);
                px = x - off.x;
                pz = z - off.z;
            }
            height = level + off.y;
        }

        public static float SampleHeight(OceanSettings s, float x, float z, float t)
        {
            Sample(s, x, z, t, out float h, out _);
            return h;
        }
    }
}
