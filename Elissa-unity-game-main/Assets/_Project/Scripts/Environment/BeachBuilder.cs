using System;
using UnityEngine;
using UnityEngine.Rendering;

namespace Tunisie.Intro
{
    /// <summary>
    /// Plage procédurale : terrain en pente douce (même pente que le fond
    /// marin du shader de la mer), dunes à l'arrière, rochers low-poly,
    /// promontoire au loin (silhouette en contre-jour).
    /// HeightAt(x, z) sert aux personnages pour marcher sur le sable.
    /// </summary>
    public static class BeachBuilder
    {
        public sealed class Result
        {
            public Transform Root;
            public Func<float, float, float> HeightAt;
            public Material SandMaterial;
        }

        public static Result Build(Transform parent, BeachSettings b, OceanSettings o, ShaderSet shaders)
        {
            b ??= new BeachSettings();
            o ??= new OceanSettings();
            var root = new GameObject("Beach").transform;
            root.SetParent(parent, false);

            var result = new Result { Root = root };
            result.HeightAt = (x, z) => Height(b, o, x, z);

            // ---- sable
            Texture2D sandTex = ProceduralTextures.Sand(256, 2048, b, o, b.seed);
            Material sandMat = MeshUtil.LitMaterial(shaders, "Sand (runtime)", Color.white, b.smoothness, sandTex);
            result.SandMaterial = sandMat;
            float zMin = b.sizeZ.x;
            float zMax = b.sizeZ.y;
            float tile = Mathf.Max(1f, b.textureTileU);
            Mesh sandMesh = MeshUtil.HeightField("BeachTerrain", b.sizeX.x, b.sizeX.y, zMin, zMax,
                b.resolutionX, b.resolutionZ,
                result.HeightAt,
                (x, z) => new Vector2(x / tile, Mathf.InverseLerp(zMin, zMax, z)));
            var sandGo = new GameObject("Sand");
            sandGo.transform.SetParent(root, false);
            sandGo.AddComponent<MeshFilter>().sharedMesh = sandMesh;
            var sandMr = sandGo.AddComponent<MeshRenderer>();
            sandMr.sharedMaterial = sandMat;
            sandMr.shadowCastingMode = ShadowCastingMode.Off;

            // ---- rochers
            Material rockMat = MeshUtil.LitMaterial(shaders, "Rock (runtime)", b.rockColor, 0.15f);
            var rng = new System.Random(b.seed);
            for (int i = 0; i < b.rockCount; i++)
            {
                // deux groupes : à gauche et à droite du cadre, certains dans l'eau
                float side = (i % 2 == 0) ? -1f : 1f;
                float x = side * (14f + (float)rng.NextDouble() * 40f);
                float z = -6f + (float)rng.NextDouble() * 22f;
                float size = 0.8f + (float)rng.NextDouble() * 2.6f;
                Mesh rock = MeshUtil.Rock(b.seed * 31 + i);
                if (rock == null) continue;
                var go = new GameObject($"Rock_{i:00}");
                go.transform.SetParent(root, false);
                float y = Height(b, o, x, z) - 0.15f * size;
                go.transform.SetPositionAndRotation(new Vector3(x, y, z), Quaternion.Euler(0f, (float)rng.NextDouble() * 360f, 0f));
                go.transform.localScale = new Vector3(size * 1.4f, size, size * 1.2f);
                go.AddComponent<MeshFilter>().sharedMesh = rock;
                go.AddComponent<MeshRenderer>().sharedMaterial = rockMat;
            }

            // ---- promontoire à droite (silhouette dans la brume)
            if (b.headland)
            {
                Material hlMat = MeshUtil.LitMaterial(shaders, "Headland (runtime)", b.headlandColor, 0.05f);
                Mesh hl = MeshUtil.HeightField("Headland", 60f, 900f, 60f, 1100f, 70, 80,
                    (x, z) => HeadlandHeight(x, z, b.seed), null);
                var hlGo = new GameObject("Headland");
                hlGo.transform.SetParent(root, false);
                hlGo.AddComponent<MeshFilter>().sharedMesh = hl;
                var hlMr = hlGo.AddComponent<MeshRenderer>();
                hlMr.sharedMaterial = hlMat;
                hlMr.shadowCastingMode = ShadowCastingMode.Off;
            }

            return result;
        }

        /// <summary>
        /// Hauteur du sable. Près de l'eau : pente linéaire identique au fond
        /// marin du shader (_ShoreParams) -> écume et couleur cohérentes.
        /// </summary>
        public static float Height(BeachSettings b, OceanSettings o, float x, float z)
        {
            float h = -(z - o.shoreZ) * o.shoreSlope + o.waterLevel;
            // relief doux, nul au bord de l'eau
            float dry = Mathf.SmoothStep(0f, 1f, Mathf.InverseLerp(o.shoreZ - 8f, o.shoreZ - 35f, z));
            float dunes = (Mathf.PerlinNoise(x * 0.018f + 13.1f, z * 0.022f + 7.7f) - 0.5f) * 2f * b.duneHeight;
            float small = (Mathf.PerlinNoise(x * 0.09f + 3.3f, z * 0.09f + 1.9f) - 0.5f) * 0.25f;
            h += dry * (dunes + small);
            // remontée en dune à l'arrière
            if (z < b.backRiseZ)
            {
                float d = b.backRiseZ - z;
                h += d * d * 0.004f;
            }
            return h;
        }

        /// <summary>Bord de la falaise : x croît avec la distance (le cap s'éloigne vers la droite).</summary>
        public static float HeadlandEdgeX(float z, int seed)
        {
            return 110f + (z - 60f) * 0.22f + (Mathf.PerlinNoise(z * 0.01f, seed * 0.37f) - 0.5f) * 60f;
        }

        /// <summary>Falaise : bord irrégulier, plateau bosselé, plonge sous l'eau côté mer.</summary>
        public static float HeadlandHeight(float x, float z, int seed)
        {
            float inland = x - HeadlandEdgeX(z, seed);
            float cliff = Mathf.SmoothStep(0f, 1f, Mathf.InverseLerp(-10f, 60f, inland));
            float plateau = 22f + Mathf.PerlinNoise(x * 0.006f + 4f, z * 0.006f + seed) * 35f;
            return Mathf.Lerp(-6f, plateau, cliff);
        }
    }
}
