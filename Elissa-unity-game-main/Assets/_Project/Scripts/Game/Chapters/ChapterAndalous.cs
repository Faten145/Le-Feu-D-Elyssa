using System.Collections.Generic;
using Tunisie.Intro;
using UnityEngine;

namespace Tunisie.Game
{
    /// <summary>
    /// Chapitre 6 (Version 2) — Cap Bon, Testour, Zaghouan · Les Andalous (XVIIe siècle).
    /// L'enfant ouvre et oriente un réseau de canaux en 3D pour amener l'eau de
    /// Zaghouan jusqu'aux 3 vergers desséchés et les faire fleurir en vert.
    /// </summary>
    public sealed class ChapterAndalous : ChapterBase
    {
        public override ChapterId Id => ChapterId.Andalous;
        public override string TitleFr => "Chapitre 6 · Cap Bon & Testour — Les Andalous (XVIIe s.)";
        public override string TitleAr => "الوطن القبلي وتستور · الأندلسيون";

        private bool talkedToGuide;
        private bool gardensIrrigated;
        private Transform guideAnchor;
        private Transform lampTransform;

        private readonly bool[] valveOpened = new bool[3];
        private readonly List<GameObject> waterSegments = new List<GameObject>();
        private readonly List<GameObject> bloomingTrees = new List<GameObject>();
        private readonly List<Transform> valveTransforms = new List<Transform>();

        protected override void ApplyPalette()
        {
            ApplySkyColors(
                new Color(0.18f, 0.34f, 0.56f),
                new Color(0.88f, 0.78f, 0.58f),
                new Color(0.32f, 0.54f, 0.74f),
                new Color(1.0f, 0.85f, 0.55f),
                24f,
                0.92f);
        }

        protected override void BuildWorld()
        {
            BuildGroundPlane(new Color(0.46f, 0.54f, 0.34f), new Color(0.68f, 0.62f, 0.46f), 50f, 52, 63);
            BuildAqueductAndTown();

            SpawnPlayer(new Vector3(0f, 0f, -14f));

            FigureRig guide = SpawnNpc("MaitreAndalou", new Vector3(-2.8f, 0f, -8f), 30f, new Color(0.92f, 0.92f, 0.90f), new Color(0.22f, 0.38f, 0.68f), false);
            guideAnchor = guide.Root;
            Player.RegisterInteractable(new InteractablePoint
            {
                Id = "guide_andalou",
                Transform = guideAnchor,
                Radius = 2.6f,
                PromptFr = "[E] Parler au jardinier andalou",
                PromptAr = "[E] التحدث مع البستاني الأندلسي",
                IsAvailable = () => !Completed,
                OnInteract = () =>
                {
                    talkedToGuide = true;
                    Ui.ShowDialogue(
                        "Jardinier de Testour", "بستاني تستور",
                        "Nous avons traversé la mer en apportant nos greffons d'orangers et l'art des seguias. Ouvre les 3 vannes des canaux pour irriguer nos vergers !",
                        "عبرنا البحر ومعنا أشجار البرتقال وفن السواقي. افتح القنوات الثلاث لري البساتين!");
                    RefreshObjective();
                }
            });

            // Réseau de canaux 3D + 3 vannes + 3 vergers qui fleurissent
            TotalClues = 3;
            Vector3[] vPos = { new Vector3(-8f, 0f, -1f), new Vector3(0f, 0f, 3f), new Vector3(8.5f, 0f, -1f) };
            Vector3[] gardenPos = { new Vector3(-11f, 0f, 9f), new Vector3(0f, 0f, 13f), new Vector3(11f, 0f, 9f) };

            Material stone = Mats.Lit(new Color(0.76f, 0.72f, 0.65f), 0.2f);
            Material waterMat = Mats.Glow(new Color(0.18f, 0.62f, 0.92f), 1.4f);
            Material wheelMat = Mats.Lit(new Color(0.12f, 0.35f, 0.68f), 0.4f);

            for (int i = 0; i < 3; i++)
            {
                int idx = i;
                Vector3 vp = vPos[i];
                Vector3 gp = gardenPos[i];

                // Canal en pierre entre la vanne et le verger
                Vector3 mid = (vp + gp) * 0.5f;
                Vector3 dir = gp - vp;
                float len = dir.magnitude;
                float ang = Mathf.Atan2(dir.x, dir.z) * Mathf.Rad2Deg;
                Shapes.Prim("Canal_" + i, ChapterRoot, PrimitiveType.Cube, stone, mid + Vector3.up * 0.14f, new Vector3(0f, ang, 0f), new Vector3(0.95f, 0.28f, len));
                GameObject water = Shapes.Prim("Eau_" + i, ChapterRoot, PrimitiveType.Cube, waterMat, mid + Vector3.up * 0.26f, new Vector3(0f, ang, 0f), new Vector3(0.65f, 0.10f, len), false);
                water.SetActive(false);
                waterSegments.Add(water);

                // Vanne interactive
                var vGo = new GameObject("Vanne_" + i);
                vGo.transform.SetParent(ChapterRoot, false);
                vGo.transform.position = vp;
                Shapes.Prim("Socle", vGo.transform, PrimitiveType.Cube, stone, new Vector3(0f, 0.4f, 0f), Vector3.zero, new Vector3(0.9f, 0.8f, 0.9f));
                GameObject wheel = Shapes.Prim("Roue", vGo.transform, PrimitiveType.Cylinder, wheelMat, new Vector3(0f, 0.95f, 0f), Vector3.zero, new Vector3(0.65f, 0.08f, 0.65f));
                valveTransforms.Add(vGo.transform);

                // Verger (pousse quand l'eau arrive !)
                var garden = new GameObject("Verger_" + i);
                garden.transform.SetParent(ChapterRoot, false);
                garden.transform.position = gp;
                Shapes.Prim("Bassin", garden.transform, PrimitiveType.Cylinder, stone, new Vector3(0f, 0.18f, 0f), Vector3.zero, new Vector3(2.8f, 0.36f, 2.8f));
                GameObject foliage = new GameObject("Fleurs");
                foliage.transform.SetParent(garden.transform, false);
                Material leaf = Mats.Lit(new Color(0.18f, 0.56f, 0.24f), 0.25f);
                Material orange = Mats.Lit(new Color(0.96f, 0.52f, 0.12f), 0.35f);
                Material trunk = Mats.Lit(new Color(0.36f, 0.24f, 0.15f), 0.1f);
                for (int t = 0; t < 3; t++)
                {
                    Vector3 off = new Vector3((t - 1) * 2.2f, 0f, (t % 2 == 0 ? 1.8f : -1.8f));
                    Shapes.Prim("Tronc", foliage.transform, PrimitiveType.Cylinder, trunk, off + Vector3.up * 0.7f, Vector3.zero, new Vector3(0.22f, 0.7f, 0.22f));
                    Shapes.Prim("Couronne", foliage.transform, PrimitiveType.Sphere, leaf, off + Vector3.up * 1.8f, Vector3.zero, new Vector3(1.5f, 1.3f, 1.5f));
                    Shapes.Prim("Fruit", foliage.transform, PrimitiveType.Sphere, orange, off + new Vector3(0.4f, 1.7f, 0.3f), Vector3.zero, Vector3.one * 0.24f);
                }
                foliage.SetActive(false);
                bloomingTrees.Add(foliage);

                Player.RegisterInteractable(new InteractablePoint
                {
                    Id = "valve_" + i,
                    Transform = vGo.transform,
                    Radius = 2.5f,
                    PromptFr = "[E] Ouvrir la vanne d'irrigation",
                    PromptAr = "[E] فتح صمام الساقية",
                    IsAvailable = () => talkedToGuide && !valveOpened[idx],
                    OnInteract = () =>
                    {
                        valveOpened[idx] = true;
                        CluesFound++;
                        wheel.transform.localRotation = Quaternion.Euler(0f, 90f, 0f);
                        water.SetActive(true);
                        foliage.SetActive(true);
                        IntroCtx.Audio?.PlayOneShot(IntroCtx.Audio.FlameIgnite, 0.5f);
                        Ui.ShowToast("L'eau coule et le jardin fleurit !", "جرى الماء وأزهر البستان!");
                        if (CluesFound >= TotalClues) gardensIrrigated = true;
                        RefreshObjective();
                    }
                });
            }

            SpawnSouvenirPickup("Zellige_Andalous", new Vector3(0f, 0f, -2f), new Color(0.24f, 0.76f, 0.48f),
                "Carreau de zellige andalou", "بلاطة زليج أندلسي");

            lampTransform = SpawnChapterLamp(new Vector3(0f, 0f, 17f), false);
            Player.RegisterInteractable(new InteractablePoint
            {
                Id = "lamp_andalous",
                Transform = lampTransform,
                Radius = 2.6f,
                PromptFr = "[E] Allumer la lampe du Cap Bon",
                PromptAr = "[E] إشعال مصباح الوطن القبلي",
                IsAvailable = () => gardensIrrigated && !Completed,
                OnInteract = IgniteChapterLampAndComplete
            });

            RefreshObjective();
        }

        private void BuildAqueductAndTown()
        {
            Material white = Mats.Lit(PropFactory.Whitewash, 0.15f);
            Material blue = Mats.Lit(PropFactory.DoorBlue, 0.3f);
            Material tile = Mats.Lit(new Color(0.72f, 0.32f, 0.18f), 0.2f);

            // Maisons blanches à portes bleues et toits de tuiles andalouses
            for (int i = -1; i <= 1; i += 2)
            {
                float x = i * 16f;
                GameObject h = PropFactory.WhiteHouse(ChapterRoot, Mats, i > 0 ? 1 : 0);
                h.transform.position = new Vector3(x, 0f, -8f);
                Shapes.Prim("ToitTuiles", h.transform, PrimitiveType.Cube, tile, new Vector3(0f, 3.6f, 0f), new Vector3(0f, 0f, 8f), new Vector3(5.0f, 0.4f, 4.4f));
            }
            // Source / Aqueduc de Zaghouan au fond
            for (int x = -12; x <= 12; x += 4)
                Shapes.Prim($"AqueducPilier_{x}", ChapterRoot, PrimitiveType.Cube, white, new Vector3(x, 2.2f, 20f), Vector3.zero, new Vector3(1.1f, 4.4f, 1.2f));
            Shapes.Prim("AqueducHaut", ChapterRoot, PrimitiveType.Cube, blue, new Vector3(0f, 4.6f, 20f), Vector3.zero, new Vector3(26f, 0.7f, 1.3f));
        }

        private void RefreshObjective()
        {
            Ui.SetCluesText($"Canaux ouverts : {CluesFound}/{TotalClues}" + (SouvenirCollected ? " · Souvenir ✓" : ""),
                $"القنوات المفتوحة: {CluesFound}/{TotalClues}" + (SouvenirCollected ? " · التذكار ✓" : ""));

            if (!talkedToGuide)
            {
                Ui.SetObjective("Parler au jardinier andalou", "تحدث مع البستاني الأندلسي");
                Player.ObjectiveTarget = guideAnchor.position;
            }
            else if (!gardensIrrigated)
            {
                Ui.SetObjective("Ouvrir les 3 vannes pour irriguer les jardins", "افتح الصمامات الثلاثة لري البساتين");
                for (int i = 0; i < valveOpened.Length; i++)
                {
                    if (!valveOpened[i]) { Player.ObjectiveTarget = valveTransforms[i].position; break; }
                }
            }
            else if (!Completed)
            {
                Ui.SetObjective("Allumer la lampe des jardins andalous", "أشعل مصباح البساتين");
                Player.ObjectiveTarget = lampTransform.position;
            }
        }
    }
}
