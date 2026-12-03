using System.Collections.Generic;
using UnityEngine;

namespace Tunisie.Intro
{
    /// <summary>Squelette minimal d'un personnage procédural (pivot au sol, regard +Z).</summary>
    public sealed class FigureRig
    {
        public Transform Root;
        public Transform Body;      // bouge pour le rebond de marche / la respiration
        public Transform Head;
        public Transform ArmL, ArmR;    // pivots d'épaule
        public Transform HandL, HandR;  // points d'attache des objets
        public Transform LegL, LegR;    // pivots de hanche (enfant)
        public Transform Belt;          // attache à la taille (papier roulé)
        public Transform CapeRoot;      // cape en peau de taureau + pendentif Tanit
        public readonly List<Renderer> CapePatches = new List<Renderer>();
        public float Height = 1.7f;
        public readonly List<Material> Materials = new List<Material>();
        public bool IsProcedural = true;

        public void SetCapeVisible(bool visible)
        {
            if (CapeRoot != null) CapeRoot.gameObject.SetActive(visible);
        }

        public void SetCapeMosaic(bool kairouan, bool tunis, bool andalous, bool tozeur)
        {
            bool[] active = { kairouan, tunis, andalous, tozeur };
            for (int i = 0; i < CapePatches.Count && i < active.Length; i++)
            {
                if (CapePatches[i] != null) CapePatches[i].gameObject.SetActive(active[i]);
            }
        }

        /// <summary>Disparition tramée (1 = visible, 0 = invisible).</summary>
        public void SetFade(float f)
        {
            f = Mathf.Clamp01(f);
            foreach (Material m in Materials)
                if (m != null && m.HasProperty("_Fade")) m.SetFloat("_Fade", f);
            if (Root != null) Root.gameObject.SetActive(f > 0.001f);
        }
    }

    /// <summary>
    /// Personnages sculptés procéduralement : Élissa (robe pourpre royale,
    /// sous-robe lilas plissée, manteau drapé à agrafes d'or, couronne, voile
    /// translucide, bijoux et sandales dorées), l'Enfant et les figures des
    /// chapitres historiques, tous dans un même langage visuel stylisé sans
    /// traits de visage.
    /// </summary>
    public static class FigureBuilder
    {
        private static Texture2D cachedFabricTex;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        private static void ResetTexCache() => cachedFabricTex = null;

        private static Texture2D FabricTexture()
        {
            if (cachedFabricTex == null)
                cachedFabricTex = ProceduralTextures.RoyalFabric(128, 42, true);
            return cachedFabricTex;
        }

        // ============================================================= ÉLISSA
        public static FigureRig BuildElissa(Transform parent, CastSettings c, MaterialCache mats)
        {
            c ??= new CastSettings();
            var rig = NewRig(parent, "Elissa", 1.72f);
            if (c.elissaModel != null) return FromModel(rig, c.elissaModel, 1.42f);

            Texture2D tex = FabricTexture();
            Color purple = c.elissaDress;
            Color capePurple = Color.Lerp(purple, new Color(0.20f, 0.06f, 0.30f), 0.32f);
            Color underLilac = Color.Lerp(purple, new Color(0.76f, 0.56f, 0.72f), 0.55f);
            Color veilLilac = Color.Lerp(purple, new Color(0.86f, 0.74f, 0.92f), 0.72f);

            Material dress = Own(rig, mats.Figure(purple, 1.65f, true, 0.25f, false, tex));
            Material capeMat = Own(rig, mats.Figure(capePurple, 1.75f, true, 0.30f, false, tex));
            Material underMat = Own(rig, mats.Figure(underLilac, 1.45f, false, 0.22f, false));
            Material veilMat = Own(rig, mats.Figure(veilLilac, 2.0f, true, 1.35f, false));
            Material skin = Own(rig, mats.Figure(c.skin, 1.2f, false, 0f, false));
            Material hair = Own(rig, mats.Figure(c.elissaHair, 1.0f, false, 0f, false));
            Material gold = MakeGold(rig, mats, c.gold, 0.08f);

            Transform b = rig.Body;

            // --- 1) Sous-robe lilas plissée (visible dans l'ouverture avant)
            var underProfile = new List<Vector2>
            {
                new Vector2(0.285f, 0.02f),
                new Vector2(0.255f, 0.28f),
                new Vector2(0.215f, 0.56f),
                new Vector2(0.175f, 0.82f),
                new Vector2(0.142f, 1.02f)
            };
            Shapes.Part("SousRobe", b, Shapes.Lathe(underProfile, 24, "UnderDress", true, false, 0.008f, 10),
                underMat, Vector3.zero, Vector3.zero, Vector3.one);

            // --- 2) Jupe pourpre royale ouverte devant (66°..114° ouverts autour de +Z=90°)
            var skirtProfile = new List<Vector2>
            {
                new Vector2(0.325f, 0.012f),
                new Vector2(0.292f, 0.28f),
                new Vector2(0.244f, 0.58f),
                new Vector2(0.196f, 0.84f),
                new Vector2(0.156f, 1.02f)
            };
            Shapes.Part("Robe", b, Shapes.LatheArc(skirtProfile, 20, 114f, 426f, "ElissaSkirt", 0.011f, 5),
                dress, Vector3.zero, Vector3.zero, Vector3.one);

            // Galon doré au bas de la jupe + bordures verticales de l'ouverture
            Shapes.Part("Galon_Bas", b, Shapes.LatheArc(new List<Vector2>
            {
                new Vector2(0.329f, 0.012f), new Vector2(0.321f, 0.050f)
            }, 20, 114f, 426f, "SkirtHemGold"), gold, Vector3.zero, Vector3.zero, Vector3.one);
            AddTrimAlongAngle(b, skirtProfile, 114f, 0.007f, gold, "Galon_Fente_G");
            AddTrimAlongAngle(b, skirtProfile, 66f, 0.007f, gold, "Galon_Fente_D");

            // --- 3) Panneau central pourpre brodé d'or (étole frontale de la robe)
            var stoleProfile = new List<Vector2>
            {
                new Vector2(0.312f, 0.015f),
                new Vector2(0.282f, 0.28f),
                new Vector2(0.232f, 0.58f),
                new Vector2(0.185f, 0.84f),
                new Vector2(0.158f, 1.01f),
                new Vector2(0.175f, 1.18f),
                new Vector2(0.188f, 1.32f),
                new Vector2(0.145f, 1.44f)
            };
            Shapes.Part("Panneau_Central", b, Shapes.LatheArc(stoleProfile, 4, 82f, 98f, "CenterPanel"),
                dress, Vector3.zero, Vector3.zero, Vector3.one);
            AddTrimAlongAngle(b, stoleProfile, 82f, 0.006f, gold, "Galon_Panneau_D");
            AddTrimAlongAngle(b, stoleProfile, 98f, 0.006f, gold, "Galon_Panneau_G");
            Shapes.Part("Motif_Bas_Central", b, Shapes.LatheArc(new List<Vector2>
            {
                new Vector2(0.316f, 0.015f), new Vector2(0.304f, 0.095f)
            }, 4, 82f, 98f, "CenterHemGold"), gold, Vector3.zero, Vector3.zero, Vector3.one);

            // --- 4) Corsage structuré & encolure dorée
            var bodiceProfile = new List<Vector2>
            {
                new Vector2(0.152f, 1.00f),
                new Vector2(0.165f, 1.15f),
                new Vector2(0.182f, 1.28f),
                new Vector2(0.188f, 1.38f),
                new Vector2(0.165f, 1.44f),
                new Vector2(0.115f, 1.47f),
                new Vector2(0.064f, 1.49f)
            };
            Shapes.Part("Corsage", b, Shapes.Lathe(bodiceProfile, 16, "Bodice"), dress, Vector3.zero, Vector3.zero, Vector3.one);
            Shapes.Part("Encolure_Or", b, Shapes.Lathe(new List<Vector2>
            {
                new Vector2(0.119f, 1.462f), new Vector2(0.096f, 1.482f), new Vector2(0.068f, 1.492f)
            }, 16, "NeckTrim", false, false), gold, Vector3.zero, Vector3.zero, Vector3.one);

            // --- 5) Ceinture dorée sculptée, médaillon & cordelières à pampilles
            Shapes.Part("Ceinture", b, Shapes.Lathe(new List<Vector2>
            {
                new Vector2(0.157f, 0.985f), new Vector2(0.165f, 1.015f),
                new Vector2(0.164f, 1.045f), new Vector2(0.156f, 1.055f)
            }, 16, "Belt", false, false), gold, Vector3.zero, Vector3.zero, Vector3.one);
            Shapes.Prim("Boucle_Ceinture", b, PrimitiveType.Cylinder, gold,
                new Vector3(0f, 1.02f, 0.165f), new Vector3(90f, 0f, 0f), new Vector3(0.075f, 0.012f, 0.075f));
            Shapes.Prim("Cabochon_Ceinture", b, PrimitiveType.Sphere, gold,
                new Vector3(0f, 1.02f, 0.175f), Vector3.zero, new Vector3(0.032f, 0.038f, 0.018f));

            // Cordelières dorées tombant sur la hanche
            var tassel1 = Shapes.Bezier(new Vector3(0.095f, 0.99f, 0.14f), new Vector3(0.12f, 0.85f, 0.17f), new Vector3(0.14f, 0.71f, 0.18f), 5);
            var tassel2 = Shapes.Bezier(new Vector3(0.078f, 0.99f, 0.148f), new Vector3(0.095f, 0.87f, 0.17f), new Vector3(0.11f, 0.76f, 0.175f), 5);
            Shapes.Part("Cordon_1", b, Shapes.Tube(tassel1, UniformRadii(tassel1.Count, 0.005f), 5, "Tassel1"), gold, Vector3.zero, Vector3.zero, Vector3.one);
            Shapes.Part("Cordon_2", b, Shapes.Tube(tassel2, UniformRadii(tassel2.Count, 0.0045f), 5, "Tassel2"), gold, Vector3.zero, Vector3.zero, Vector3.one);
            Shapes.Prim("Pampille_1", b, PrimitiveType.Sphere, gold, tassel1[tassel1.Count - 1], Vector3.zero, new Vector3(0.018f, 0.032f, 0.018f));
            Shapes.Prim("Pampille_2", b, PrimitiveType.Sphere, gold, tassel2[tassel2.Count - 1], Vector3.zero, new Vector3(0.016f, 0.028f, 0.016f));

            // --- 6) Longue cape pourpre royale & agrafes d'épaules en or
            Shapes.Prim("Agrafe_G", b, PrimitiveType.Cylinder, gold,
                new Vector3(-0.125f, 1.425f, 0.092f), new Vector3(72f, -20f, 0f), new Vector3(0.042f, 0.010f, 0.042f));
            Shapes.Prim("Agrafe_D", b, PrimitiveType.Cylinder, gold,
                new Vector3(0.125f, 1.425f, 0.092f), new Vector3(72f, 20f, 0f), new Vector3(0.042f, 0.010f, 0.042f));

            var capeProfile = new List<Vector2>
            {
                new Vector2(0.45f, 0.010f),
                new Vector2(0.40f, 0.34f),
                new Vector2(0.34f, 0.72f),
                new Vector2(0.28f, 1.08f),
                new Vector2(0.24f, 1.34f),
                new Vector2(0.175f, 1.445f)
            };
            Shapes.Part("Cape_Royale", b, Shapes.LatheArc(capeProfile, 18, 180f, 360f, "RoyalCape", 0.016f, 6),
                capeMat, Vector3.zero, Vector3.zero, Vector3.one);
            Shapes.Part("Galon_Cape_Bas", b, Shapes.LatheArc(new List<Vector2>
            {
                new Vector2(0.453f, 0.010f), new Vector2(0.443f, 0.055f)
            }, 18, 180f, 360f, "CapeHemGold"), gold, Vector3.zero, Vector3.zero, Vector3.one);
            AddTrimAlongAngle(b, capeProfile, 180f, 0.006f, gold, "Galon_Cape_G");
            AddTrimAlongAngle(b, capeProfile, 360f, 0.006f, gold, "Galon_Cape_D");

            // --- 7) Cou, collier en or, tête lisse sans traits, cheveux, boucles, couronne & voile
            Shapes.Part("Cou", b, Shapes.Lathe(new List<Vector2>
            {
                new Vector2(0.064f, 1.47f), new Vector2(0.050f, 1.53f), new Vector2(0.052f, 1.59f)
            }, 12, "Neck"), skin, Vector3.zero, Vector3.zero, Vector3.one);

            // Collier pectoral doré
            Shapes.Part("Collier", b, Shapes.Lathe(new List<Vector2>
            {
                new Vector2(0.095f, 1.475f), new Vector2(0.078f, 1.495f), new Vector2(0.066f, 1.508f)
            }, 14, "Collar", false, false), gold, Vector3.zero, Vector3.zero, Vector3.one);
            for (int i = -2; i <= 2; i++)
            {
                float ang = (90f + i * 16f) * Mathf.Deg2Rad;
                Shapes.Prim($"Pendentif_Collier_{i}", b, PrimitiveType.Sphere, gold,
                    new Vector3(Mathf.Cos(ang) * 0.098f, 1.468f - Mathf.Abs(i) * 0.002f, Mathf.Sin(ang) * 0.098f),
                    Vector3.zero, new Vector3(0.014f, 0.022f, 0.014f));
            }

            rig.Head = new GameObject("Tete").transform;
            rig.Head.SetParent(b, false);
            rig.Head.localPosition = new Vector3(0f, 1.65f, 0.005f);

            // Visage lisse sans traits (style mannequin royal de la référence)
            Shapes.Prim("Visage", rig.Head, PrimitiveType.Sphere, skin,
                Vector3.zero, Vector3.zero, new Vector3(0.150f, 0.196f, 0.168f));

            // Chevelure sombre ondulée encadrant le visage + tombant dans le dos
            Shapes.Prim("Cheveux_Haut", rig.Head, PrimitiveType.Sphere, hair,
                new Vector3(0f, 0.024f, -0.016f), Vector3.zero, new Vector3(0.164f, 0.174f, 0.172f));
            Shapes.Prim("Cheveux_Tempe_G", rig.Head, PrimitiveType.Sphere, hair,
                new Vector3(-0.068f, -0.015f, 0.008f), new Vector3(0f, 0f, -10f), new Vector3(0.048f, 0.125f, 0.075f));
            Shapes.Prim("Cheveux_Tempe_D", rig.Head, PrimitiveType.Sphere, hair,
                new Vector3(0.068f, -0.015f, 0.008f), new Vector3(0f, 0f, 10f), new Vector3(0.048f, 0.125f, 0.075f));
            var hairPath = Shapes.Bezier(new Vector3(0f, -0.01f, -0.075f), new Vector3(0f, -0.18f, -0.125f), new Vector3(0f, -0.38f, -0.115f), 6);
            Shapes.Part("Longue_chevelure", rig.Head,
                Shapes.Tube(hairPath, new List<float> { 0.075f, 0.080f, 0.075f, 0.065f, 0.055f, 0.045f, 0.032f }, 7, "Hair"),
                hair, Vector3.zero, Vector3.zero, Vector3.one);

            // Boucles d'oreilles pendantes en or
            Shapes.Prim("Boucle_Oreille_G", rig.Head, PrimitiveType.Sphere, gold,
                new Vector3(-0.084f, -0.040f, 0.008f), Vector3.zero, new Vector3(0.017f, 0.038f, 0.016f));
            Shapes.Prim("Boucle_Oreille_D", rig.Head, PrimitiveType.Sphere, gold,
                new Vector3(0.084f, -0.040f, 0.008f), Vector3.zero, new Vector3(0.017f, 0.038f, 0.016f));

            // Couronne royale ciselée à pointe centrale
            GameObject crown = Shapes.Part("Couronne", rig.Head,
                Shapes.Crown(0.086f, 0.022f, 0.036f, 0.072f, 9, 90f, "ElissaCrown"),
                gold, new Vector3(0f, 0.058f, -0.004f), new Vector3(-7f, 0f, 0f), Vector3.one);
            Shapes.Prim("Joyau_Couronne", crown.transform, PrimitiveType.Sphere, gold,
                new Vector3(0f, 0.056f, 0.085f), Vector3.zero, new Vector3(0.020f, 0.028f, 0.016f));

            // Voile lilas translucide tombant de la couronne sur les épaules
            var veilProfile = new List<Vector2>
            {
                new Vector2(0.245f, -0.34f),
                new Vector2(0.215f, -0.18f),
                new Vector2(0.145f, -0.03f),
                new Vector2(0.094f, 0.065f),
                new Vector2(0.076f, 0.095f)
            };
            Shapes.Part("Voile_Lilas", rig.Head,
                Shapes.LatheArc(veilProfile, 14, 166f, 374f, "LilacVeil", 0.007f, 5),
                veilMat, new Vector3(0f, 0f, -0.006f), new Vector3(-4f, 0f, 0f), Vector3.one);

            // --- 8) Bras, larges manches évasées à poignets d'or & bracelets
            rig.ArmL = RoyalArm(b, "Bras_G", new Vector3(-0.195f, 1.40f, 0f), 0.62f, skin, dress, gold, out rig.HandL);
            rig.ArmR = RoyalArm(b, "Bras_D", new Vector3(0.195f, 1.40f, 0f), 0.62f, skin, dress, gold, out rig.HandR);

            // --- 9) Sandales dorées sous le bord de la robe
            BuildSandals(b, 0.068f, 0.105f, skin, gold);

            rig.Belt = new GameObject("Attache_ceinture").transform;
            rig.Belt.SetParent(b, false);
            rig.Belt.localPosition = new Vector3(0.13f, 1.01f, 0.11f);
            rig.Belt.localRotation = Quaternion.Euler(0f, 0f, 70f);
            return rig;
        }

        // ============================================================= ENFANT
        public static FigureRig BuildChild(Transform parent, CastSettings c, MaterialCache mats)
        {
            c ??= new CastSettings();
            var rig = NewRig(parent, "Enfant", 1.18f);
            if (c.childModel != null) return FromModel(rig, c.childModel, 0.93f);

            Texture2D tex = FabricTexture();
            Color tunicBase = c.childTunic;
            Color underColor = Color.Lerp(tunicBase, new Color(0.92f, 0.88f, 0.80f), 0.45f);
            Color sashColor = Color.Lerp(c.elissaDress, new Color(0.46f, 0.18f, 0.48f), 0.5f);

            Material tunic = Own(rig, mats.Figure(tunicBase, 1.55f, true, 0.2f, false, tex));
            Material underMat = Own(rig, mats.Figure(underColor, 1.35f, false, 0.15f, false));
            Material sashMat = Own(rig, mats.Figure(sashColor, 1.45f, false, 0.15f, false));
            Material skin = Own(rig, mats.Figure(c.skin, 1.2f, false, 0f, false));
            Material hair = Own(rig, mats.Figure(c.elissaHair, 1.0f, false, 0f, false));
            Material gold = MakeGold(rig, mats, c.gold, 0.06f);
            Transform b = rig.Body;

            // Sous-tunique plissée + tunique carthaginoise structurée
            var underProf = new List<Vector2>
            {
                new Vector2(0.205f, 0.41f), new Vector2(0.185f, 0.56f), new Vector2(0.145f, 0.72f)
            };
            Shapes.Part("SousTunique", b, Shapes.Lathe(underProf, 16, "ChildUnderTunic", true, false, 0.005f, 8),
                underMat, Vector3.zero, Vector3.zero, Vector3.one);

            var tunicProfile = new List<Vector2>
            {
                new Vector2(0.220f, 0.45f), new Vector2(0.195f, 0.60f), new Vector2(0.152f, 0.73f),
                new Vector2(0.146f, 0.85f), new Vector2(0.154f, 0.93f), new Vector2(0.112f, 0.98f),
                new Vector2(0.052f, 1.005f)
            };
            Shapes.Part("Tunique", b, Shapes.Lathe(tunicProfile, 16, "Tunic", true, true, 0.005f, 6),
                tunic, Vector3.zero, Vector3.zero, Vector3.one);
            Shapes.Part("Galon_Tunique_Bas", b, Shapes.Lathe(new List<Vector2>
            {
                new Vector2(0.223f, 0.45f), new Vector2(0.217f, 0.485f)
            }, 16, "ChildHemGold", false, false), gold, Vector3.zero, Vector3.zero, Vector3.one);
            Shapes.Part("Encolure_Enfant", b, Shapes.Lathe(new List<Vector2>
            {
                new Vector2(0.114f, 0.976f), new Vector2(0.088f, 0.996f), new Vector2(0.056f, 1.008f)
            }, 14, "ChildCollar", false, false), gold, Vector3.zero, Vector3.zero, Vector3.one);

            // Ceinture-écharpe pourpre & boucle dorée
            Shapes.Part("Ceinture_Enfant", b, Shapes.Lathe(new List<Vector2>
            {
                new Vector2(0.153f, 0.715f), new Vector2(0.157f, 0.745f), new Vector2(0.151f, 0.775f)
            }, 14, "ChildSash", false, false), sashMat, Vector3.zero, Vector3.zero, Vector3.one);
            Shapes.Prim("Boucle_Enfant", b, PrimitiveType.Cylinder, gold,
                new Vector3(0f, 0.745f, 0.158f), new Vector3(90f, 0f, 0f), new Vector3(0.048f, 0.010f, 0.048f));
            var sashDrop = Shapes.Bezier(new Vector3(-0.045f, 0.72f, 0.145f), new Vector3(-0.06f, 0.61f, 0.165f), new Vector3(-0.07f, 0.52f, 0.17f), 4);
            Shapes.Part("Pan_Echarpe", b, Shapes.Tube(sashDrop, UniformRadii(sashDrop.Count, 0.016f), 4, "SashDrop"), sashMat, Vector3.zero, Vector3.zero, Vector3.one);

            // Jambes et sandales
            rig.LegL = SculptedLeg(rig.Root, "Jambe_G", new Vector3(-0.072f, 0.50f, 0f), skin, gold);
            rig.LegR = SculptedLeg(rig.Root, "Jambe_D", new Vector3(0.072f, 0.50f, 0f), skin, gold);

            // Cou & Tête lisse sans traits + bandeau royal léger
            Shapes.Part("Cou", b, Shapes.Lathe(new List<Vector2>
            {
                new Vector2(0.052f, 0.99f), new Vector2(0.044f, 1.05f)
            }, 10, "ChildNeck"), skin, Vector3.zero, Vector3.zero, Vector3.one);

            rig.Head = new GameObject("Tete").transform;
            rig.Head.SetParent(b, false);
            rig.Head.localPosition = new Vector3(0f, 1.11f, 0f);
            Shapes.Prim("Visage", rig.Head, PrimitiveType.Sphere, skin, Vector3.zero, Vector3.zero, new Vector3(0.148f, 0.178f, 0.160f));
            Shapes.Prim("Cheveux", rig.Head, PrimitiveType.Sphere, hair, new Vector3(0f, 0.036f, -0.014f), Vector3.zero, new Vector3(0.162f, 0.135f, 0.168f));
            Shapes.Prim("Cheveux_Nuque", rig.Head, PrimitiveType.Sphere, hair, new Vector3(0f, -0.01f, -0.048f), Vector3.zero, new Vector3(0.140f, 0.105f, 0.105f));
            Shapes.Part("Bandeau", rig.Head, Shapes.Lathe(new List<Vector2>
            {
                new Vector2(0.082f, 0.034f), new Vector2(0.082f, 0.050f)
            }, 14, "ChildCirclet", false, false), gold, Vector3.zero, new Vector3(-10f, 0f, 0f), Vector3.one);

            // Bras avec manches évasées et poignets dorés
            rig.ArmL = TunicArm(b, "Bras_G", new Vector3(-0.158f, 0.935f, 0f), 0.42f, skin, tunic, gold, out rig.HandL);
            rig.ArmR = TunicArm(b, "Bras_D", new Vector3(0.158f, 0.935f, 0f), 0.42f, skin, tunic, gold, out rig.HandR);
            rig.Belt = rig.HandL;

            BuildChildCape(rig, b, c, mats, tex);
            return rig;
        }

        private static void BuildChildCape(FigureRig rig, Transform body, CastSettings c, MaterialCache mats, Texture2D tex)
        {
            var cape = new GameObject("Cape").transform;
            cape.SetParent(body, false);
            cape.localPosition = Vector3.zero;
            rig.CapeRoot = cape;

            Material hide = Own(rig, mats.Figure(new Color(0.42f, 0.26f, 0.18f), 1.45f, true, 0.18f, false, tex));
            Material gold = MakeGold(rig, mats, c.gold, 0.08f);

            // Agrafes d'épaules dorées
            Shapes.Prim("Agrafe_Cape_G", cape, PrimitiveType.Cylinder, gold,
                new Vector3(-0.095f, 0.955f, 0.072f), new Vector3(72f, -18f, 0f), new Vector3(0.032f, 0.008f, 0.032f));
            Shapes.Prim("Agrafe_Cape_D", cape, PrimitiveType.Cylinder, gold,
                new Vector3(0.095f, 0.955f, 0.072f), new Vector3(72f, 18f, 0f), new Vector3(0.032f, 0.008f, 0.032f));

            // Manteau courbé enveloppant les épaules et le dos
            var capeProf = new List<Vector2>
            {
                new Vector2(0.28f, 0.34f),
                new Vector2(0.24f, 0.56f),
                new Vector2(0.20f, 0.78f),
                new Vector2(0.175f, 0.93f),
                new Vector2(0.130f, 0.98f)
            };
            Shapes.Part("Manteau", cape, Shapes.LatheArc(capeProf, 14, 185f, 355f, "ChildCape", 0.009f, 4),
                hide, Vector3.zero, Vector3.zero, Vector3.one);
            Shapes.Part("Galon_Cape_Bas", cape, Shapes.LatheArc(new List<Vector2>
            {
                new Vector2(0.283f, 0.34f), new Vector2(0.275f, 0.372f)
            }, 14, 185f, 355f, "ChildCapeHemGold"), gold, Vector3.zero, Vector3.zero, Vector3.one);

            // Pendentif au signe de Tanit sur la poitrine (triangle + barre + disque)
            var tanit = new GameObject("Pendentif_Tanit").transform;
            tanit.SetParent(cape, false);
            tanit.localPosition = new Vector3(0f, 0.89f, 0.135f);
            Shapes.Prim("Tanit_Disque", tanit, PrimitiveType.Cylinder, gold, new Vector3(0f, 0.024f, 0f), new Vector3(90f, 0f, 0f), new Vector3(0.028f, 0.006f, 0.028f), false);
            Shapes.Prim("Tanit_Barre", tanit, PrimitiveType.Cube, gold, new Vector3(0f, 0.008f, 0f), Vector3.zero, new Vector3(0.056f, 0.008f, 0.008f), false);
            Shapes.Prim("Tanit_Corps", tanit, PrimitiveType.Cube, gold, new Vector3(0f, -0.014f, 0f), Vector3.zero, new Vector3(0.032f, 0.034f, 0.008f), false);

            // 4 broderies régionales sur la cape (s'allument chapitre par chapitre)
            Color[] regionColors =
            {
                new Color(0.86f, 0.56f, 0.22f), // Kairouan (Ocre)
                new Color(0.85f, 0.78f, 0.52f), // Tunis (Pierre dorée)
                new Color(0.22f, 0.62f, 0.36f), // Les Andalous (Vert jardin)
                new Color(0.95f, 0.78f, 0.32f), // Tozeur (Sable et or)
            };
            float[] patchAngles = { 250f, 290f, 248f, 292f };
            float[] patchHeights = { 0.74f, 0.74f, 0.52f, 0.52f };
            float[] patchRadii = { 0.208f, 0.208f, 0.246f, 0.246f };
            for (int i = 0; i < 4; i++)
            {
                Material pm = Own(rig, mats.Figure(regionColors[i], 1.6f, false, 0.1f, false));
                pm.SetColor("_Emission", regionColors[i] * 0.25f);
                float ang = patchAngles[i] * Mathf.Deg2Rad;
                Vector3 pos = new Vector3(Mathf.Cos(ang) * patchRadii[i], patchHeights[i], Mathf.Sin(ang) * patchRadii[i]);
                float yaw = Mathf.Atan2(pos.x, pos.z) * Mathf.Rad2Deg;
                GameObject patch = Shapes.Prim($"Broderie_{i}", cape, PrimitiveType.Cube, pm,
                    pos, new Vector3(-13f, yaw, 0f), new Vector3(0.085f, 0.11f, 0.014f), false);
                patch.SetActive(false);
                rig.CapePatches.Add(patch.GetComponent<Renderer>());
            }

            cape.gameObject.SetActive(false);
        }

        // ============================================================= PNJ DES CHAPITRES
        public static FigureRig BuildNpc(Transform parent, string name, Vector3 pos, float yaw,
            Color robeColor, Color turbanOrHair, bool hasTurban, MaterialCache mats, CastSettings c = null)
        {
            c ??= new CastSettings();
            var rig = NewRig(parent, name, 1.72f);
            rig.Root.SetPositionAndRotation(pos, Quaternion.Euler(0f, yaw, 0f));

            Texture2D tex = FabricTexture();
            Color cloakColor = Color.Lerp(robeColor, new Color(0.18f, 0.12f, 0.22f), 0.28f);
            Color underColor = Color.Lerp(robeColor, Color.white, 0.35f);

            Material robe = Own(rig, mats.Figure(robeColor, 1.5f, true, 0.2f, false, tex));
            Material cloak = Own(rig, mats.Figure(cloakColor, 1.6f, true, 0.25f, false, tex));
            Material under = Own(rig, mats.Figure(underColor, 1.3f, false, 0.15f, false));
            Material skin = Own(rig, mats.Figure(c.skin, 1.2f, false, 0f, false));
            Material headCol = Own(rig, mats.Figure(turbanOrHair, 1.15f, false, 0f, false));
            Material gold = MakeGold(rig, mats, c.gold, 0.06f);

            Transform b = rig.Body;

            // Sous-tunique & Robe ouverte devant
            Shapes.Part("SousRobe", b, Shapes.Lathe(new List<Vector2>
            {
                new Vector2(0.265f, 0.02f), new Vector2(0.225f, 0.45f), new Vector2(0.175f, 0.98f)
            }, 18, "NpcUnder", true, false, 0.006f, 8), under, Vector3.zero, Vector3.zero, Vector3.one);

            var robeProf = new List<Vector2>
            {
                new Vector2(0.305f, 0.015f), new Vector2(0.275f, 0.35f), new Vector2(0.215f, 0.78f),
                new Vector2(0.175f, 1.02f), new Vector2(0.195f, 1.34f), new Vector2(0.120f, 1.47f),
                new Vector2(0.064f, 1.50f)
            };
            Shapes.Part("Robe", b, Shapes.LatheArc(robeProf, 16, 108f, 432f, "NpcRobe", 0.009f, 5),
                robe, Vector3.zero, Vector3.zero, Vector3.one);
            Shapes.Part("Torse", b, Shapes.Lathe(new List<Vector2>
            {
                new Vector2(0.172f, 1.00f), new Vector2(0.194f, 1.34f), new Vector2(0.120f, 1.47f), new Vector2(0.064f, 1.50f)
            }, 14, "NpcTorso"), robe, Vector3.zero, Vector3.zero, Vector3.one);
            Shapes.Part("Galon_Bas", b, Shapes.LatheArc(new List<Vector2>
            {
                new Vector2(0.308f, 0.015f), new Vector2(0.300f, 0.052f)
            }, 16, 108f, 432f, "NpcHemGold"), gold, Vector3.zero, Vector3.zero, Vector3.one);
            Shapes.Part("Encolure", b, Shapes.Lathe(new List<Vector2>
            {
                new Vector2(0.122f, 1.464f), new Vector2(0.092f, 1.488f), new Vector2(0.068f, 1.502f)
            }, 14, "NpcCollar", false, false), gold, Vector3.zero, Vector3.zero, Vector3.one);

            // Ceinture brodée & boucle
            Shapes.Part("Ceinture", b, Shapes.Lathe(new List<Vector2>
            {
                new Vector2(0.176f, 0.99f), new Vector2(0.182f, 1.03f), new Vector2(0.175f, 1.055f)
            }, 14, "NpcBelt", false, false), gold, Vector3.zero, Vector3.zero, Vector3.one);
            Shapes.Prim("Boucle", b, PrimitiveType.Cylinder, gold,
                new Vector3(0f, 1.022f, 0.183f), new Vector3(90f, 0f, 0f), new Vector3(0.062f, 0.010f, 0.062f));

            // Manteau / burnous drapé sur les épaules avec agrafes dorées
            Shapes.Prim("Agrafe_G", b, PrimitiveType.Cylinder, gold,
                new Vector3(-0.125f, 1.42f, 0.092f), new Vector3(72f, -18f, 0f), new Vector3(0.036f, 0.009f, 0.036f));
            Shapes.Prim("Agrafe_D", b, PrimitiveType.Cylinder, gold,
                new Vector3(0.125f, 1.42f, 0.092f), new Vector3(72f, 18f, 0f), new Vector3(0.036f, 0.009f, 0.036f));
            var cloakProf = new List<Vector2>
            {
                new Vector2(0.39f, 0.05f), new Vector2(0.35f, 0.42f), new Vector2(0.29f, 0.85f),
                new Vector2(0.24f, 1.24f), new Vector2(0.180f, 1.44f)
            };
            Shapes.Part("Burnous", b, Shapes.LatheArc(cloakProf, 14, 182f, 358f, "NpcCloak", 0.014f, 5),
                cloak, Vector3.zero, Vector3.zero, Vector3.one);

            // Cou & Tête lisse sans traits
            Shapes.Part("Cou", b, Shapes.Lathe(new List<Vector2>
            {
                new Vector2(0.062f, 1.48f), new Vector2(0.052f, 1.58f)
            }, 10, "NpcNeck"), skin, Vector3.zero, Vector3.zero, Vector3.one);

            rig.Head = new GameObject("Head").transform;
            rig.Head.SetParent(b, false);
            rig.Head.localPosition = new Vector3(0f, 1.64f, 0f);
            Shapes.Prim("Face", rig.Head, PrimitiveType.Sphere, skin, Vector3.zero, Vector3.zero, new Vector3(0.154f, 0.196f, 0.170f));
            if (hasTurban)
            {
                Shapes.Part("Turban_Corps", rig.Head, Shapes.Lathe(new List<Vector2>
                {
                    new Vector2(0.088f, 0.03f), new Vector2(0.125f, 0.07f), new Vector2(0.120f, 0.125f),
                    new Vector2(0.075f, 0.155f), new Vector2(0.015f, 0.165f)
                }, 14, "Turban"), headCol, new Vector3(0f, 0.01f, -0.005f), new Vector3(-6f, 0f, 0f), Vector3.one);
                Shapes.Part("Turban_Galon", rig.Head, Shapes.Lathe(new List<Vector2>
                {
                    new Vector2(0.106f, 0.042f), new Vector2(0.118f, 0.056f)
                }, 14, "TurbanBand", false, false), gold, new Vector3(0f, 0.01f, -0.005f), new Vector3(-6f, 0f, 0f), Vector3.one);
            }
            else
            {
                Shapes.Prim("Hair", rig.Head, PrimitiveType.Sphere, headCol, new Vector3(0f, 0.032f, -0.015f), Vector3.zero, new Vector3(0.168f, 0.158f, 0.175f));
                Shapes.Prim("Hair_Back", rig.Head, PrimitiveType.Sphere, headCol, new Vector3(0f, -0.02f, -0.045f), Vector3.zero, new Vector3(0.145f, 0.12f, 0.115f));
            }

            // Bras avec manches évasées et mains
            rig.ArmL = TunicArm(b, "Bras_G", new Vector3(-0.205f, 1.40f, 0f), 0.60f, skin, robe, gold, out rig.HandL);
            rig.ArmR = TunicArm(b, "Bras_D", new Vector3(0.205f, 1.40f, 0f), 0.60f, skin, robe, gold, out rig.HandR);
            rig.ArmL.localRotation = Quaternion.Euler(0f, 0f, -12f);
            rig.ArmR.localRotation = Quaternion.Euler(0f, 0f, 12f);

            BuildSandals(b, 0.068f, 0.095f, skin, gold);
            return rig;
        }

        // ============================================================= HELPERS
        private static FigureRig NewRig(Transform parent, string name, float height)
        {
            var rig = new FigureRig { Height = height };
            rig.Root = new GameObject(name).transform;
            rig.Root.SetParent(parent, false);
            rig.Body = new GameObject("Corps").transform;
            rig.Body.SetParent(rig.Root, false);
            return rig;
        }

        private static Material Own(FigureRig rig, Material m)
        {
            rig.Materials.Add(m);
            return m;
        }

        private static Material MakeGold(FigureRig rig, MaterialCache mats, Color goldColor, float emission)
        {
            Material g = Own(rig, mats.Figure(goldColor, 2.0f, false, 0f, false));
            g.SetColor("_Emission", goldColor * emission);
            return g;
        }

        private static List<float> UniformRadii(int count, float r)
        {
            var list = new List<float>(count);
            for (int i = 0; i < count; i++) list.Add(r);
            return list;
        }

        private static void AddTrimAlongAngle(Transform parent, IList<Vector2> profile, float angleDeg, float radius, Material mat, string name)
        {
            float rad = angleDeg * Mathf.Deg2Rad;
            var pts = new List<Vector3>(profile.Count);
            for (int i = 0; i < profile.Count; i++)
            {
                float r = profile[i].x + radius * 0.4f;
                pts.Add(new Vector3(Mathf.Cos(rad) * r, profile[i].y, Mathf.Sin(rad) * r));
            }
            Shapes.Part(name, parent, Shapes.Tube(pts, UniformRadii(pts.Count, radius), 5, name),
                mat, Vector3.zero, Vector3.zero, Vector3.one);
        }

        /// <summary>Bras royal d'Élissa : manche ajustée + large manche cloche + poignet doré + bracelet.</summary>
        private static Transform RoyalArm(Transform body, string name, Vector3 shoulder, float length,
            Material skin, Material dress, Material gold, out Transform hand)
        {
            var pivot = new GameObject(name).transform;
            pivot.SetParent(body, false);
            pivot.localPosition = shoulder;

            // Manche haute + large manche cloche évasée
            var sleeveProf = new List<Vector2>
            {
                new Vector2(0.118f, -length * 0.76f),
                new Vector2(0.088f, -length * 0.56f),
                new Vector2(0.062f, -length * 0.34f),
                new Vector2(0.064f, -length * 0.14f),
                new Vector2(0.056f, 0.02f)
            };
            Shapes.Part("Manche_Cloche", pivot, Shapes.Lathe(sleeveProf, 12, "RoyalSleeve", false, true),
                dress, Vector3.zero, Vector3.zero, Vector3.one);
            Shapes.Part("Galon_Manche", pivot, Shapes.Lathe(new List<Vector2>
            {
                new Vector2(0.121f, -length * 0.77f), new Vector2(0.106f, -length * 0.68f)
            }, 12, "SleeveCuffGold", false, false), gold, Vector3.zero, Vector3.zero, Vector3.one);

            // Avant-bras + bracelet doré + main stylisée
            Shapes.Part("Bras", pivot, Shapes.Lathe(new List<Vector2>
            {
                new Vector2(0.024f, -length * 0.90f),
                new Vector2(0.032f, -length * 0.68f),
                new Vector2(0.040f, -length * 0.35f),
                new Vector2(0.044f, 0f)
            }, 10, "Forearm"), skin, Vector3.zero, Vector3.zero, Vector3.one);
            Shapes.Part("Bracelet", pivot, Shapes.Lathe(new List<Vector2>
            {
                new Vector2(0.034f, -length * 0.86f), new Vector2(0.036f, -length * 0.80f)
            }, 10, "WristBracelet", false, false), gold, Vector3.zero, Vector3.zero, Vector3.one);
            Shapes.Prim("Main_Visuel", pivot, PrimitiveType.Sphere, skin,
                new Vector3(0f, -length * 0.95f, 0.01f), Vector3.zero, new Vector3(0.046f, 0.082f, 0.028f));

            hand = new GameObject("Main").transform;
            hand.SetParent(pivot, false);
            hand.localPosition = new Vector3(0f, -length, 0f);
            return pivot;
        }

        /// <summary>Bras stylisé pour l'Enfant et les PNJ : manche évasée + galon + avant-bras + main.</summary>
        private static Transform TunicArm(Transform body, string name, Vector3 shoulder, float length,
            Material skin, Material sleeve, Material gold, out Transform hand)
        {
            var pivot = new GameObject(name).transform;
            pivot.SetParent(body, false);
            pivot.localPosition = shoulder;

            Shapes.Part("Manche", pivot, Shapes.Lathe(new List<Vector2>
            {
                new Vector2(0.072f, -length * 0.45f),
                new Vector2(0.056f, -length * 0.22f),
                new Vector2(0.052f, 0.02f)
            }, 10, "TunicSleeve", false, true), sleeve, Vector3.zero, Vector3.zero, Vector3.one);
            Shapes.Part("Galon_Manche", pivot, Shapes.Lathe(new List<Vector2>
            {
                new Vector2(0.074f, -length * 0.46f), new Vector2(0.068f, -length * 0.40f)
            }, 10, "TunicCuff", false, false), gold, Vector3.zero, Vector3.zero, Vector3.one);
            Shapes.Part("Bras", pivot, Shapes.Lathe(new List<Vector2>
            {
                new Vector2(0.024f, -length * 0.90f),
                new Vector2(0.033f, -length * 0.55f),
                new Vector2(0.040f, 0f)
            }, 8, "Arm"), skin, Vector3.zero, Vector3.zero, Vector3.one);
            Shapes.Prim("Main_Visuel", pivot, PrimitiveType.Sphere, skin,
                new Vector3(0f, -length * 0.94f, 0.008f), Vector3.zero, new Vector3(0.042f, 0.068f, 0.026f));

            hand = new GameObject("Main").transform;
            hand.SetParent(pivot, false);
            hand.localPosition = new Vector3(0f, -length, 0f);
            return pivot;
        }

        private static Transform SculptedLeg(Transform root, string name, Vector3 hip, Material skin, Material gold)
        {
            var pivot = new GameObject(name).transform;
            pivot.SetParent(root, false);
            pivot.localPosition = hip;
            Shapes.Part("Jambe", pivot, Shapes.Lathe(new List<Vector2>
            {
                new Vector2(0.026f, -0.46f), new Vector2(0.036f, -0.26f), new Vector2(0.044f, 0f)
            }, 8, "Leg"), skin, Vector3.zero, Vector3.zero, Vector3.one);
            Shapes.Prim("Pied", pivot, PrimitiveType.Sphere, skin, new Vector3(0f, -0.475f, 0.038f), Vector3.zero, new Vector3(0.066f, 0.036f, 0.135f));
            Shapes.Prim("Semelle", pivot, PrimitiveType.Cube, gold, new Vector3(0f, -0.492f, 0.038f), Vector3.zero, new Vector3(0.068f, 0.012f, 0.140f));
            Shapes.Prim("Laniere_Sandale", pivot, PrimitiveType.Cube, gold, new Vector3(0f, -0.465f, 0.055f), new Vector3(18f, 0f, 0f), new Vector3(0.072f, 0.010f, 0.028f));
            return pivot;
        }

        private static void BuildSandals(Transform parent, float xOffset, float zOffset, Material skin, Material gold)
        {
            for (int side = -1; side <= 1; side += 2)
            {
                string tag = side < 0 ? "G" : "D";
                Vector3 basePos = new Vector3(side * xOffset, 0.018f, zOffset);
                Shapes.Prim("Pied_" + tag, parent, PrimitiveType.Sphere, skin, basePos, Vector3.zero, new Vector3(0.064f, 0.034f, 0.125f));
                Shapes.Prim("Semelle_" + tag, parent, PrimitiveType.Cube, gold, basePos + new Vector3(0f, -0.012f, 0f), Vector3.zero, new Vector3(0.068f, 0.010f, 0.130f));
                Shapes.Prim("Laniere1_" + tag, parent, PrimitiveType.Cube, gold, basePos + new Vector3(0f, 0.012f, 0.020f), new Vector3(12f, 18f, 0f), new Vector3(0.068f, 0.008f, 0.016f));
                Shapes.Prim("Laniere2_" + tag, parent, PrimitiveType.Cube, gold, basePos + new Vector3(0f, 0.014f, -0.008f), new Vector3(12f, -18f, 0f), new Vector3(0.068f, 0.008f, 0.016f));
            }
        }

        /// <summary>Modèle importé : attaches cherchées par nom, sinon créées à une hauteur plausible.</summary>
        private static FigureRig FromModel(FigureRig rig, GameObject prefab, float handHeight)
        {
            GameObject m = Object.Instantiate(prefab, rig.Body, false);
            rig.IsProcedural = false;
            rig.HandL = FindOrMake(m.transform, rig.Body, "HandL", new Vector3(-0.25f, handHeight - 0.5f, 0.1f));
            rig.HandR = FindOrMake(m.transform, rig.Body, "HandR", new Vector3(0.25f, handHeight - 0.5f, 0.1f));
            rig.Belt = FindOrMake(m.transform, rig.Body, "Belt", new Vector3(0.12f, handHeight - 0.4f, 0.1f));
            rig.ArmL = rig.HandL;
            rig.ArmR = rig.HandR;
            foreach (Renderer r in m.GetComponentsInChildren<Renderer>(true))
                foreach (Material mat in r.materials) rig.Materials.Add(mat);
            return rig;
        }

        private static Transform FindOrMake(Transform model, Transform parent, string name, Vector3 local)
        {
            foreach (Transform t in model.GetComponentsInChildren<Transform>(true))
                if (t.name == name) return t;
            var a = new GameObject(name).transform;
            a.SetParent(parent, false);
            a.localPosition = local;
            return a;
        }
    }
}
