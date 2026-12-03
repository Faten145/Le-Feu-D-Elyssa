using System.Collections.Generic;
using UnityEngine;

namespace Tunisie.Intro
{
    /// <summary>
    /// PropFactory : détails reconnaissables de la Tunisie, en low-poly
    /// procédural. Chaque objet est posé dans un ModelSlot remplaçable.
    /// Les constructeurs sont publics : la phase E (Lot 5) les réutilise.
    /// Matériaux URP/Lit : les objets reçoivent la vraie lumière de la lanterne.
    /// </summary>
    public static class PropFactory
    {
        // Palette désaturée (seule la flamme est vive)
        public static readonly Color PalmTrunk = new Color(0.33f, 0.25f, 0.18f);
        public static readonly Color PalmLeaf = new Color(0.17f, 0.24f, 0.13f);
        public static readonly Color CactusGreen = new Color(0.30f, 0.38f, 0.26f);
        public static readonly Color CactusFruit = new Color(0.62f, 0.30f, 0.20f);
        public static readonly Color Terracotta = new Color(0.50f, 0.28f, 0.17f);
        public static readonly Color NetColor = new Color(0.30f, 0.27f, 0.22f);
        public static readonly Color FloatColor = new Color(0.55f, 0.42f, 0.26f);
        public static readonly Color BoatBlue = new Color(0.13f, 0.30f, 0.55f);
        public static readonly Color BoatYellow = new Color(0.80f, 0.62f, 0.18f);
        public static readonly Color BoatRed = new Color(0.60f, 0.18f, 0.14f);
        public static readonly Color Marble = new Color(0.64f, 0.59f, 0.52f);
        public static readonly Color Whitewash = new Color(0.88f, 0.86f, 0.82f);
        public static readonly Color DoorBlue = new Color(0.10f, 0.30f, 0.62f);
        public static readonly Color LeafGreen = new Color(0.20f, 0.30f, 0.16f);
        public static readonly Color JasmineWhite = new Color(0.96f, 0.94f, 0.90f);

        /// <summary>Construit tous les détails de la plage de la phase A.</summary>
        public static Transform BuildBeach(Transform parent, PropSettings p, BeachSettings beach, BeachBuilder.Result ground, MaterialCache mats)
        {
            var root = new GameObject("Beach Props").transform;
            root.SetParent(parent, false);
            if (p == null || !p.enabled || mats == null) return root;

            System.Func<float, float, float> h = ground != null && ground.HeightAt != null ? ground.HeightAt : (x, z) => 0f;
            int seed = beach != null ? beach.seed : 7;

            void Place(string name, GameObject prefab, System.Func<Transform, GameObject> build, float x, float z, float yaw, float sink = 0f, float scale = 1f)
            {
                ModelSlot slot = ModelSlot.Create(name, root, prefab, build);
                slot.transform.SetPositionAndRotation(new Vector3(x, h(x, z) - sink, z), Quaternion.Euler(0f, yaw, 0f));
                slot.transform.localScale = Vector3.one * scale;
            }

            // --- version réduite (ordre de coupe n°2) : 5 objets
            Place("Barque", p.smallBoatPrefab, t => SmallBoat(t, mats), -3.9f, 0.6f, 35f, 0.08f);
            Place("Amphore", p.amphoraPrefab, t => Amphorae(t, mats), 2.7f, -2.0f, 20f, 0.05f);
            Place("Palmier_G", p.palmPrefab, t => Palm(t, mats, 7.5f, new Vector3(0.45f, 0f, 0.1f), seed), -6.6f, -1.2f, 0f);
            Place("Palmier_D", p.palmPrefab, t => Palm(t, mats, 8.5f, new Vector3(-0.5f, 0f, 0.15f), seed + 1), 7.2f, -0.6f, 0f);
            Place("Colonne", p.columnPrefab, t => Column(t, mats, seed), -4.6f, -1.6f, 10f, 0.15f, 0.85f);
            if (p.reduced) return root;

            // --- version complète
            Place("Filet", p.fishingNetPrefab, t => FishingNet(t, mats, seed), -2.6f, -0.9f, 25f);
            Place("Figuier_Barbarie", p.pricklyPearPrefab, t => PricklyPear(t, mats, seed), 3.9f, -3.4f, 0f);
            Place("Palmier_Loin_G", p.palmPrefab, t => Palm(t, mats, 9f, new Vector3(0.3f, 0f, 0f), seed + 2), -13f, -4f, 0f);
            Place("Palmier_Loin_D", p.palmPrefab, t => Palm(t, mats, 7f, new Vector3(-0.2f, 0f, 0.3f), seed + 3), 13.5f, -3.5f, 0f);
            Place("Jasmin", p.jasminePrefab, t => Jasmine(t, mats, seed), -4.0f, -1.9f, 60f, -0.02f);

            // maisons blanches à porte bleue, au loin sur le promontoire
            for (int i = 0; i < 3; i++)
            {
                float z = 470f + i * 22f;
                float x = BeachBuilder.HeadlandEdgeX(z, seed) + 70f + i * 9f;
                float y = BeachBuilder.HeadlandHeight(x, z, seed);
                ModelSlot slot = ModelSlot.Create("MaisonBlanche_" + i, root, p.whiteHousePrefab, t => WhiteHouse(t, mats, i));
                // façade (et porte) tournée vers la plage
                Vector3 pos = new Vector3(x, y - 0.3f, z);
                Vector3 toBeach = new Vector3(-pos.x, 0f, -8f - pos.z);
                slot.transform.SetPositionAndRotation(pos, Quaternion.LookRotation(-toBeach.normalized, Vector3.up));
                slot.transform.localScale = Vector3.one * 1.6f;
            }
            return root;
        }

        // ------------------------------------------------------------ palmier
        public static GameObject Palm(Transform parent, MaterialCache mats, float height, Vector3 lean, int seed)
        {
            var root = new GameObject("Palmier");
            root.transform.SetParent(parent, false);
            var rng = new System.Random(seed * 13 + 5);

            Vector3 top = lean * height * 0.55f + Vector3.up * height;
            List<Vector3> path = Shapes.Bezier(Vector3.zero, lean * height * 0.08f + Vector3.up * height * 0.55f, top, 10);
            var radii = new List<float>();
            for (int i = 0; i < path.Count; i++) radii.Add(Mathf.Lerp(0.2f, 0.11f, i / (float)(path.Count - 1)) * (i % 2 == 0 ? 1f : 0.93f));
            Shapes.Part("Tronc", root.transform, Shapes.Tube(path, radii, 7, "PalmTrunk"), mats.Lit(PalmTrunk, 0.1f), Vector3.zero, Vector3.zero, Vector3.one);

            int fronds = 10;
            var combine = new List<CombineInstance>();
            for (int k = 0; k < fronds; k++)
            {
                float a = (k / (float)fronds) * Mathf.PI * 2f + (float)rng.NextDouble() * 0.4f;
                Vector3 d = new Vector3(Mathf.Cos(a), 0f, Mathf.Sin(a));
                float len = 2.6f + (float)rng.NextDouble() * 0.9f;
                float lift = (k % 3 == 0) ? 0.9f : 0.5f;
                List<Vector3> spine = Shapes.Bezier(top, top + d * len * 0.5f + Vector3.up * lift, top + d * len - Vector3.up * (0.9f + (float)rng.NextDouble() * 0.6f), 8);
                Vector3 widthAxis = Vector3.Cross(d, Vector3.up).normalized;
                Mesh leaf = Shapes.Leaf(spine, 0.42f, widthAxis, "Palme", 0.5f);
                combine.Add(new CombineInstance { mesh = leaf, transform = Matrix4x4.identity });
            }
            Shapes.Part("Palmes", root.transform, Shapes.Combine(combine, "PalmCrown"), mats.Lit(PalmLeaf, 0.15f, true), Vector3.zero, Vector3.zero, Vector3.one);
            foreach (CombineInstance c in combine) Object.Destroy(c.mesh);

            // dattes / noix sous la couronne
            Material nut = mats.Lit(new Color(0.35f, 0.22f, 0.10f), 0.2f);
            for (int i = 0; i < 4; i++)
            {
                float a = i * 1.7f;
                Shapes.Prim("Datte", root.transform, PrimitiveType.Sphere, nut,
                    top + new Vector3(Mathf.Cos(a) * 0.22f, -0.25f, Mathf.Sin(a) * 0.22f), Vector3.zero, Vector3.one * 0.18f);
            }
            return root;
        }

        // ------------------------------------------------ figuier de Barbarie
        public static GameObject PricklyPear(Transform parent, MaterialCache mats, int seed)
        {
            var root = new GameObject("FiguierBarbarie");
            root.transform.SetParent(parent, false);
            var rng = new System.Random(seed * 7 + 3);
            Material pad = mats.Lit(CactusGreen, 0.25f);
            Material fruit = mats.Lit(CactusFruit, 0.3f);

            void Grow(Vector3 basePos, Vector3 dir, float size, int depth)
            {
                Vector3 center = basePos + dir * size * 0.45f;
                Quaternion rot = Quaternion.FromToRotation(Vector3.up, dir) * Quaternion.Euler(0f, (float)rng.NextDouble() * 360f, 0f);
                Shapes.Prim("Raquette", root.transform, PrimitiveType.Sphere, pad, center, rot.eulerAngles, new Vector3(size * 0.7f, size, size * 0.16f));
                Vector3 tip = basePos + dir * size * 0.9f;
                if (depth <= 0)
                {
                    for (int f = 0; f < 3; f++)
                    {
                        Vector3 off = Quaternion.AngleAxis(-30f + f * 30f, rot * Vector3.forward) * dir * size * 0.1f;
                        Shapes.Prim("Figue", root.transform, PrimitiveType.Sphere, fruit, tip + off, Vector3.zero, new Vector3(0.07f, 0.09f, 0.07f));
                    }
                    return;
                }
                int children = 2 + (rng.NextDouble() > 0.6 ? 1 : 0);
                for (int c = 0; c < children; c++)
                {
                    float ang = -40f + c * (80f / Mathf.Max(1, children - 1)) + (float)rng.NextDouble() * 15f;
                    Vector3 nd = Quaternion.AngleAxis(ang, rot * Vector3.forward) * dir;
                    nd = (nd + Vector3.up * 0.3f).normalized;
                    Grow(tip - dir * size * 0.08f, nd, size * 0.85f, depth - 1);
                }
            }

            Grow(Vector3.zero, Vector3.up, 0.62f, 2);
            Grow(new Vector3(0.45f, 0f, 0.2f), Quaternion.Euler(0f, 0f, -25f) * Vector3.up, 0.5f, 1);
            return root;
        }

        // ------------------------------------------------------------ amphores
        public static Mesh AmphoraMesh()
        {
            var profile = new List<Vector2>
            {
                new Vector2(0.02f, 0f), new Vector2(0.09f, 0.07f), new Vector2(0.19f, 0.24f), new Vector2(0.22f, 0.40f),
                new Vector2(0.20f, 0.56f), new Vector2(0.12f, 0.69f), new Vector2(0.07f, 0.77f), new Vector2(0.075f, 0.86f),
                new Vector2(0.095f, 0.88f)
            };
            return Shapes.Lathe(profile, 12, "Amphora");
        }

        public static GameObject Amphora(Transform parent, MaterialCache mats, string name = "Amphore")
        {
            var root = new GameObject(name);
            root.transform.SetParent(parent, false);
            Material m = mats.Lit(Terracotta, 0.3f);
            Shapes.Part("Corps", root.transform, AmphoraMesh(), m, Vector3.zero, Vector3.zero, Vector3.one);
            for (int s = -1; s <= 1; s += 2)
            {
                List<Vector3> path = Shapes.Bezier(new Vector3(0.07f * s, 0.82f, 0f), new Vector3(0.24f * s, 0.86f, 0f), new Vector3(0.17f * s, 0.6f, 0f), 6);
                var radii = new List<float>();
                for (int i = 0; i < path.Count; i++) radii.Add(0.022f);
                Shapes.Part("Anse", root.transform, Shapes.Tube(path, radii, 5, "Handle"), m, Vector3.zero, Vector3.zero, Vector3.one);
            }
            return root;
        }

        public static GameObject Amphorae(Transform parent, MaterialCache mats)
        {
            var root = new GameObject("Amphores");
            root.transform.SetParent(parent, false);
            GameObject a = Amphora(root.transform, mats, "Amphore_debout");
            a.transform.localScale = Vector3.one * 1.1f;
            GameObject b = Amphora(root.transform, mats, "Amphore_couchee");
            b.transform.localPosition = new Vector3(0.55f, 0.18f, 0.25f);
            b.transform.localRotation = Quaternion.Euler(0f, 60f, 84f);
            b.transform.localScale = Vector3.one * 0.85f;
            return root;
        }

        // ------------------------------------------------------ filet de pêche
        public static GameObject FishingNet(Transform parent, MaterialCache mats, int seed)
        {
            var root = new GameObject("Filet");
            root.transform.SetParent(parent, false);
            const float w = 2.2f, d = 1.6f, cell = 0.11f, strand = 0.008f;
            float H(float x, float z) =>
                0.02f + 0.12f * Mathf.PerlinNoise(x * 1.6f + seed, z * 1.6f) + 0.18f * Mathf.Exp(-((x - 0.4f) * (x - 0.4f) + z * z) * 3f);

            var verts = new List<Vector3>();
            var tris = new List<int>();
            void Strand(Vector3 a, Vector3 b, Vector3 side)
            {
                int i0 = verts.Count;
                verts.Add(a - side); verts.Add(a + side); verts.Add(b - side); verts.Add(b + side);
                tris.Add(i0); tris.Add(i0 + 2); tris.Add(i0 + 1);
                tris.Add(i0 + 1); tris.Add(i0 + 2); tris.Add(i0 + 3);
            }
            int nx = Mathf.RoundToInt(w / cell), nz = Mathf.RoundToInt(d / cell);
            for (int j = 0; j <= nz; j++)
            {
                for (int i = 0; i < nx; i++)
                {
                    float x0 = -w / 2 + i * cell, x1 = x0 + cell, z = -d / 2 + j * cell;
                    Strand(new Vector3(x0, H(x0, z), z), new Vector3(x1, H(x1, z), z), new Vector3(0f, 0f, strand));
                }
            }
            for (int i = 0; i <= nx; i++)
            {
                for (int j = 0; j < nz; j++)
                {
                    float x = -w / 2 + i * cell, z0 = -d / 2 + j * cell, z1 = z0 + cell;
                    Strand(new Vector3(x, H(x, z0), z0), new Vector3(x, H(x, z1), z1), new Vector3(strand, 0f, 0f));
                }
            }
            Mesh net = MeshUtil.FlatShaded(verts.ToArray(), tris.ToArray(), "FishingNet");
            Shapes.Part("Mailles", root.transform, net, mats.Lit(NetColor, 0.1f, true), Vector3.zero, Vector3.zero, Vector3.one, false);

            Material fm = mats.Lit(FloatColor, 0.3f);
            for (int i = 0; i < 6; i++)
            {
                float x = -w / 2 + 0.2f + i * (w - 0.4f) / 5f;
                float z = -d / 2;
                Shapes.Prim("Flotteur", root.transform, PrimitiveType.Sphere, fm, new Vector3(x, H(x, z) + 0.03f, z), Vector3.zero, new Vector3(0.1f, 0.07f, 0.1f));
            }
            return root;
        }

        // ------------------------------------------------- petite barque colorée
        public static GameObject SmallBoat(Transform parent, MaterialCache mats)
        {
            var root = new GameObject("Barque");
            root.transform.SetParent(parent, false);
            var hull = new HullShape { length = 4.2f, beam = 1.5f, depth = 0.62f, keel = 0.1f, sheer = 0.28f };
            Shapes.Part("Coque", root.transform, BoatBuilder.HullMesh(hull, 14, 6), mats.Lit(BoatBlue, 0.35f, true),
                new Vector3(0f, 0.12f, 0f), Vector3.zero, Vector3.one);
            // listes peintes le long du plat-bord (jaune) et bande rouge
            for (int s = -1; s <= 1; s += 2)
            {
                List<Vector3> rail = BoatBuilder.GunwaleLine(hull, s, 14, 0f);
                List<Vector3> stripe = BoatBuilder.GunwaleLine(hull, s, 14, -0.14f);
                var r1 = new List<float>();
                for (int i = 0; i < rail.Count; i++) r1.Add(0.035f);
                Shapes.Part("Liston", root.transform, Shapes.Tube(rail, r1, 5, "Rail"), mats.Lit(BoatYellow, 0.4f), new Vector3(0f, 0.12f, 0f), Vector3.zero, Vector3.one);
                Shapes.Part("Bande", root.transform, Shapes.Tube(stripe, r1, 4, "Stripe"), mats.Lit(BoatRed, 0.4f), new Vector3(0f, 0.12f, 0f), Vector3.zero, Vector3.one);
            }
            Material white = mats.Lit(Whitewash, 0.3f);
            Shapes.Prim("Banc", root.transform, PrimitiveType.Cube, white, new Vector3(0f, 0.55f, 0.2f), Vector3.zero, new Vector3(1.1f, 0.05f, 0.25f));
            Shapes.Prim("Rame", root.transform, PrimitiveType.Cylinder, mats.Lit(PalmTrunk, 0.2f), new Vector3(0.3f, 0.62f, -0.3f), new Vector3(0f, 15f, 88f), new Vector3(0.05f, 1.3f, 0.05f));
            root.transform.localRotation = Quaternion.Euler(0f, 0f, 7f); // échouée, légèrement penchée
            return root;
        }

        // ------------------------------------------------------ colonne antique
        public static GameObject Column(Transform parent, MaterialCache mats, int seed, bool broken = true)
        {
            var root = new GameObject("Colonne");
            root.transform.SetParent(parent, false);
            Material m = mats.Lit(Marble, 0.2f);
            float topY = broken ? 1.9f : 3.2f;
            var profile = new List<Vector2>
            {
                new Vector2(0.40f, 0f), new Vector2(0.40f, 0.12f), new Vector2(0.31f, 0.15f), new Vector2(0.27f, 0.22f),
                new Vector2(0.25f, topY * 0.6f), new Vector2(0.235f, topY)
            };
            if (!broken)
            {
                profile.Add(new Vector2(0.30f, topY + 0.1f));
                profile.Add(new Vector2(0.42f, topY + 0.2f));
                profile.Add(new Vector2(0.42f, topY + 0.32f));
            }
            // 12 facettes plates = cannelures stylisées
            Shapes.Part("Fut", root.transform, Shapes.Lathe(profile, 12, "Column"), m, Vector3.zero, Vector3.zero, Vector3.one);
            if (broken)
            {
                var drum = new List<Vector2> { new Vector2(0.23f, 0f), new Vector2(0.22f, 0.7f) };
                GameObject piece = Shapes.Part("Tambour", root.transform, Shapes.Lathe(drum, 12, "Drum"), m,
                    new Vector3(0.75f, 0.2f, 0.45f), new Vector3(0f, 30f + seed % 20, 88f), Vector3.one);
                piece.name = "Tambour_tombe";
            }
            return root;
        }

        // ------------------------------------------ maison blanche, porte bleue
        public static GameObject WhiteHouse(Transform parent, MaterialCache mats, int variant)
        {
            var root = new GameObject("MaisonBlanche");
            root.transform.SetParent(parent, false);
            Material white = mats.Lit(Whitewash, 0.15f);
            Material blue = mats.Lit(DoorBlue, 0.3f);
            float w = 4.5f + variant * 0.8f, hgt = 3.2f + (variant % 2) * 1.0f, dpt = 4f;
            Shapes.Prim("Murs", root.transform, PrimitiveType.Cube, white, new Vector3(0f, hgt / 2f, 0f), Vector3.zero, new Vector3(w, hgt, dpt));
            Shapes.Prim("Acrotere", root.transform, PrimitiveType.Cube, white, new Vector3(0f, hgt + 0.15f, 0f), Vector3.zero, new Vector3(w + 0.2f, 0.3f, dpt + 0.2f));
            // façade vers -Z local (tournée vers la plage par le slot)
            Shapes.Prim("Porte", root.transform, PrimitiveType.Cube, blue, new Vector3(-w * 0.15f, 1.05f, -dpt / 2f - 0.04f), Vector3.zero, new Vector3(1.0f, 2.1f, 0.1f));
            Shapes.Prim("Volet", root.transform, PrimitiveType.Cube, blue, new Vector3(w * 0.25f, hgt * 0.6f, -dpt / 2f - 0.04f), Vector3.zero, new Vector3(0.8f, 0.9f, 0.1f));
            if (variant == 1)
                Shapes.Prim("Dome", root.transform, PrimitiveType.Sphere, white, new Vector3(w * 0.2f, hgt + 0.3f, 0.3f), Vector3.zero, new Vector3(1.8f, 1.4f, 1.8f));
            return root;
        }

        // ---------------------------------------------------- branche de jasmin
        public static GameObject Jasmine(Transform parent, MaterialCache mats, int seed)
        {
            var root = new GameObject("Jasmin");
            root.transform.SetParent(parent, false);
            var rng = new System.Random(seed * 3 + 11);
            List<Vector3> stem = Shapes.Bezier(Vector3.zero, new Vector3(0.25f, 0.1f, 0.05f), new Vector3(0.6f, 0.04f, -0.05f), 8);
            var radii = new List<float>();
            for (int i = 0; i < stem.Count; i++) radii.Add(Mathf.Lerp(0.012f, 0.005f, i / (float)(stem.Count - 1)));
            Shapes.Part("Tige", root.transform, Shapes.Tube(stem, radii, 4, "JasmineStem"), mats.Lit(new Color(0.25f, 0.28f, 0.16f), 0.2f), Vector3.zero, Vector3.zero, Vector3.one, false);

            Material leaf = mats.Lit(LeafGreen, 0.3f, true);
            Material flower = mats.Lit(JasmineWhite, 0.2f);
            for (int i = 1; i < stem.Count; i++)
            {
                Vector3 p = stem[i];
                Vector3 side = new Vector3(0f, 0f, (i % 2 == 0) ? 1f : -1f);
                List<Vector3> spine = Shapes.Bezier(p, p + side * 0.04f + Vector3.up * 0.02f, p + side * 0.08f, 3);
                Shapes.Part("Feuille", root.transform, Shapes.Leaf(spine, 0.022f, Vector3.right, "JasmineLeaf"), leaf, Vector3.zero, Vector3.zero, Vector3.one, false);
                if (i % 2 == 0 || i == stem.Count - 1)
                {
                    // fleur étoilée : 5 pétales autour d'un cœur
                    Vector3 c = p + Vector3.up * 0.03f;
                    for (int k = 0; k < 5; k++)
                    {
                        float a = k / 5f * Mathf.PI * 2f + (float)rng.NextDouble() * 0.2f;
                        Vector3 off = new Vector3(Mathf.Cos(a), 0f, Mathf.Sin(a)) * 0.014f;
                        Shapes.Prim("Petale", root.transform, PrimitiveType.Sphere, flower, c + off, new Vector3(0f, -a * Mathf.Rad2Deg, 0f), new Vector3(0.022f, 0.006f, 0.012f), false);
                    }
                }
            }
            return root;
        }
    }
}
