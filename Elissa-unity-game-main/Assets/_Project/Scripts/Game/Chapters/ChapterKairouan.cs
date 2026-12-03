using System.Collections;
using System.Collections.Generic;
using Tunisie.Intro;
using UnityEngine;

namespace Tunisie.Game
{
    /// <summary>
    /// Chapitre 4 (Démo prioritaire V1) — Kairouan · Okba ibn Nafi (VIIe siècle).
    /// L'enfant explore une plaine aride avec Okba, suit 3 indices pour choisir
    /// l'emplacement idéal, plante le premier repère (lance), voit la ville se
    /// bâtir par animation et allume la lampe de Kairouan.
    /// </summary>
    public sealed class ChapterKairouan : ChapterBase
    {
        public override ChapterId Id => ChapterId.Kairouan;
        public override string TitleFr => "Chapitre 4 · Kairouan — Okba ibn Nafi (VIIe s.)";
        public override string TitleAr => "القيروان · عقبة بن نافع";

        private bool talkedToOkba;
        private bool sitePlanted;
        private bool cityBuilt;
        private Transform okbaAnchor;
        private Transform lanceSite;
        private Transform lampTransform;
        private GameObject lanceObject;
        private readonly List<(Transform t, Vector3 targetScale)> cityParts = new List<(Transform, Vector3)>();
        private readonly List<Transform> clueMarkers = new List<Transform>();
        private readonly bool[] clueVisited = new bool[3];

        protected override float GroundHeight(float x, float z)
        {
            float dune = Mathf.PerlinNoise(x * 0.04f + 5f, z * 0.04f + 9f) * 1.4f;
            float hill = Mathf.Exp(-(x * x + (z - 8f) * (z - 8f)) / 75f) * 1.6f;
            return dune + hill;
        }

        protected override void ApplyPalette()
        {
            ApplySkyColors(
                new Color(0.28f, 0.24f, 0.36f),
                new Color(0.95f, 0.62f, 0.30f),
                new Color(0.68f, 0.45f, 0.30f),
                new Color(1.0f, 0.68f, 0.34f),
                12f,
                0.88f);
        }

        protected override void BuildWorld()
        {
            BuildGroundPlane(new Color(0.76f, 0.58f, 0.36f), new Color(0.64f, 0.44f, 0.25f), 55f, 64, 41);

            // Rochers et figuiers de Barbarie dans le désert
            var rng = new System.Random(404);
            Material rockMat = Mats.Lit(new Color(0.55f, 0.40f, 0.26f), 0.12f);
            for (int i = 0; i < 14; i++)
            {
                float a = i * 0.45f;
                float r = 16f + (float)rng.NextDouble() * 20f;
                float x = Mathf.Cos(a) * r, z = Mathf.Sin(a) * r;
                Mesh m = MeshUtil.Rock(100 + i);
                if (m == null) continue;
                var rk = new GameObject("DesertRock_" + i);
                rk.transform.SetParent(ChapterRoot, false);
                rk.transform.SetPositionAndRotation(new Vector3(x, GroundHeight(x, z) - 0.1f, z), Quaternion.Euler(0f, i * 37f, 0f));
                rk.transform.localScale = Vector3.one * (1.2f + (float)rng.NextDouble() * 1.5f);
                rk.AddComponent<MeshFilter>().sharedMesh = m;
                rk.AddComponent<MeshRenderer>().sharedMaterial = rockMat;
            }

            SpawnPlayer(new Vector3(0f, 0f, -12f));

            // Okba ibn Nafi et deux compagnons
            FigureRig okba = SpawnNpc("Okba", new Vector3(-2.5f, 0f, -6f), 20f, new Color(0.84f, 0.78f, 0.68f), new Color(0.95f, 0.92f, 0.85f), true);
            okbaAnchor = okba.Root;
            SpawnNpc("Compagnon_1", new Vector3(-4.2f, 0f, -6.8f), 45f, new Color(0.58f, 0.45f, 0.34f), new Color(0.85f, 0.80f, 0.72f), true);

            Player.RegisterInteractable(new InteractablePoint
            {
                Id = "okba",
                Transform = okbaAnchor,
                Radius = 2.8f,
                PromptFr = "[E] Parler à Okba ibn Nafi",
                PromptAr = "[E] التحدث مع عقبة بن نافع",
                IsAvailable = () => !Completed,
                OnInteract = TalkToOkba
            });

            // 3 indices dans la plaine
            TotalClues = 3;
            Vector3[] cluePos =
            {
                new Vector3(-11f, 0f, 1f),
                new Vector3(11.5f, 0f, 3f),
                new Vector3(-3f, 0f, 16f)
            };
            string[] clueNamesFr = { "Traces de gazelles vers un sol ferme", "Humidité d'une nappe d'eau souterraine", "Colline abritée des vents et des flottes" };
            string[] clueNamesAr = { "آثار غزلان نحو أرض صلبة", "رطوبة نبع ماء جوفي", "ربوة محمية من الرياح والبحر" };

            for (int i = 0; i < 3; i++)
            {
                int idx = i;
                Vector3 p = cluePos[i];
                p.y = GroundHeight(p.x, p.z);
                var marker = new GameObject("Clue_" + i);
                marker.transform.SetParent(ChapterRoot, false);
                marker.transform.position = p;
                Shapes.Prim("Cairn", marker.transform, PrimitiveType.Cylinder, Mats.Lit(new Color(0.72f, 0.54f, 0.33f), 0.2f),
                    new Vector3(0f, 0.2f, 0f), Vector3.zero, new Vector3(0.6f, 0.22f, 0.6f));
                GameObject orb = Shapes.Prim("Lueur", marker.transform, PrimitiveType.Sphere, Mats.Glow(new Color(1f, 0.7f, 0.28f), 2.8f),
                    new Vector3(0f, 0.7f, 0f), Vector3.zero, Vector3.one * 0.25f, false);
                clueMarkers.Add(marker.transform);

                Player.RegisterInteractable(new InteractablePoint
                {
                    Id = "clue_" + i,
                    Transform = marker.transform,
                    Radius = 2.5f,
                    PromptFr = "[E] Examiner l'indice",
                    PromptAr = "[E] فحص الدليل",
                    IsAvailable = () => talkedToOkba && !clueVisited[idx],
                    OnInteract = () =>
                    {
                        clueVisited[idx] = true;
                        CluesFound++;
                        orb.SetActive(false);
                        Player.SetCheckpoint(p);
                        IntroCtx.Audio?.PlayOneShot(IntroCtx.Audio.FlameIgnite, 0.5f);
                        Ui.ShowDialogue("Indice du désert", "دليل الصحراء", clueNamesFr[idx], clueNamesAr[idx]);
                        RefreshObjective();
                    }
                });
            }

            // Souvenir
            SpawnSouvenirPickup("Pierre_Kairouan", new Vector3(9f, 0f, -8f), new Color(0.95f, 0.65f, 0.24f),
                "Boussole d'étoiles", "بوصلة النجوم");

            // Lieu de fondation (lance / premier repère) au sommet de la colline centrale (0, 8)
            Vector3 sitePos = new Vector3(0f, GroundHeight(0f, 8f), 8f);
            var siteGo = new GameObject("FoundationSite");
            siteGo.transform.SetParent(ChapterRoot, false);
            siteGo.transform.position = sitePos;
            lanceSite = siteGo.transform;
            Shapes.Prim("Cercle_Repere", lanceSite, PrimitiveType.Cylinder, Mats.Glow(new Color(1f, 0.68f, 0.24f), 2.2f),
                new Vector3(0f, 0.05f, 0f), Vector3.zero, new Vector3(2.2f, 0.03f, 2.2f), false);

            lanceObject = new GameObject("Lance_Repere");
            lanceObject.transform.SetParent(lanceSite, false);
            Shapes.Prim("Hampe", lanceObject.transform, PrimitiveType.Cylinder, Mats.Lit(new Color(0.42f, 0.26f, 0.14f), 0.3f),
                new Vector3(0f, 1.3f, 0f), Vector3.zero, new Vector3(0.06f, 1.3f, 0.06f));
            Shapes.Prim("Pointe", lanceObject.transform, PrimitiveType.Cube, Mats.Glow(new Color(1f, 0.8f, 0.35f), 2.6f),
                new Vector3(0f, 2.7f, 0f), new Vector3(0f, 0f, 45f), new Vector3(0.14f, 0.25f, 0.05f), false);
            lanceObject.SetActive(false);

            Player.RegisterInteractable(new InteractablePoint
            {
                Id = "plant_lance",
                Transform = lanceSite,
                Radius = 3.0f,
                PromptFr = "[E] Planter le premier repère de Kairouan",
                PromptAr = "[E] غرس أول معلم للقيروان",
                IsAvailable = () => talkedToOkba && CluesFound >= TotalClues && !sitePlanted,
                OnInteract = PlantLanceAndBuildCity
            });

            BuildCityArchitecture(sitePos);

            // Lampe finale de Kairouan
            lampTransform = SpawnChapterLamp(sitePos + new Vector3(0f, 0f, -4.5f), false);
            Player.RegisterInteractable(new InteractablePoint
            {
                Id = "lamp_kairouan",
                Transform = lampTransform,
                Radius = 2.6f,
                PromptFr = "[E] Allumer la lampe de Kairouan",
                PromptAr = "[E] إشعال مصباح القيروان",
                IsAvailable = () => cityBuilt && !Completed,
                OnInteract = IgniteChapterLampAndComplete
            });

            RefreshObjective();
        }

        private void BuildCityArchitecture(Vector3 center)
        {
            var city = new GameObject("Kairouan_City").transform;
            city.SetParent(ChapterRoot, false);
            city.position = center;

            Material ochre = Mats.Lit(new Color(0.84f, 0.64f, 0.38f), 0.14f);
            Material lime = Mats.Lit(new Color(0.92f, 0.86f, 0.74f), 0.22f);

            void AddPart(string name, Vector3 localPos, Vector3 scale, Material mat)
            {
                GameObject g = Shapes.Prim(name, city, PrimitiveType.Cube, mat, localPos, Vector3.zero, scale);
                cityParts.Add((g.transform, scale));
                g.transform.localScale = Vector3.zero;
            }

            // Grande Mosquée : enceinte, minaret carré à 3 niveaux, salle de prière et coupoles
            AddPart("Mur_N", new Vector3(0f, 1.4f, 7.5f), new Vector3(13f, 2.8f, 0.8f), ochre);
            AddPart("Mur_O", new Vector3(-6.1f, 1.4f, 2.5f), new Vector3(0.8f, 2.8f, 10f), ochre);
            AddPart("Mur_E", new Vector3(6.1f, 1.4f, 2.5f), new Vector3(0.8f, 2.8f, 10f), ochre);
            AddPart("Salle_Priere", new Vector3(0f, 1.7f, 5.5f), new Vector3(11.5f, 3.4f, 4.2f), ochre);
            AddPart("Minaret_Base", new Vector3(0f, 2.8f, 8.8f), new Vector3(2.4f, 5.6f, 2.4f), ochre);
            AddPart("Minaret_Mid", new Vector3(0f, 6.2f, 8.8f), new Vector3(1.7f, 2.0f, 1.7f), ochre);
            AddPart("Minaret_Top", new Vector3(0f, 7.7f, 8.8f), new Vector3(1.0f, 1.3f, 1.0f), lime);

            GameObject dome = Shapes.Prim("Coupole", city, PrimitiveType.Sphere, lime, new Vector3(0f, 3.8f, 4.2f), Vector3.zero, new Vector3(2.4f, 2.0f, 2.4f));
            cityParts.Add((dome.transform, new Vector3(2.4f, 2.0f, 2.4f)));
            dome.transform.localScale = Vector3.zero;

            // Maisons alentour
            Vector3[] houses = { new Vector3(-10f, 1.1f, 2f), new Vector3(10.5f, 1.1f, 3f), new Vector3(-9.5f, 1.1f, 8.5f), new Vector3(9.5f, 1.1f, 8.5f) };
            for (int i = 0; i < houses.Length; i++)
                AddPart("Maison_" + i, houses[i], new Vector3(3.2f, 2.2f, 3.0f), ochre);
        }

        private void TalkToOkba()
        {
            Ui.ShowDialogue(
                "Okba ibn Nafi", "عقبة بن نافع",
                "Enfant de la flamme, nous cherchons une terre sûre, loin des flottes de la côte, mais bénie par l'eau et abritée des vents. Que faut-il observer ?",
                "يا طفل الشعلة، نبحث عن أرض آمنة بعيدة عن أساطيل الساحل، غنية بالماء ومحمية من الرياح. ماذا يجب أن نراقب؟",
                new DialogueChoice(
                    "Chercher les traces d'eau, les animaux et les hauteurs", "البحث عن آثار الماء والحيوانات والربوات",
                    () =>
                    {
                        talkedToOkba = true;
                        RefreshObjective();
                        Ui.ShowToast("Suis la flamme vers les 3 indices du désert.", "اتبع الشعلة نحو الدلائل الثلاثة.");
                    }),
                new DialogueChoice(
                    "Construire au hasard dans les dunes", "البناء عشوائياً في الكثبان",
                    () =>
                    {
                        talkedToOkba = true;
                        RefreshObjective();
                        Ui.ShowDialogue("Okba ibn Nafi", "عقبة بن نافع",
                            "Une ville naît d'un choix et d'un repère. Allons d'abord lire les signes du terrain.",
                            "المدينة تولد من اختيار ومعلم. هيا نقرأ علامات الأرض أولاً.");
                    }));
        }

        private void PlantLanceAndBuildCity()
        {
            sitePlanted = true;
            lanceObject.SetActive(true);
            StartCoroutine(AnimateCityConstruction());
        }

        private IEnumerator AnimateCityConstruction()
        {
            IntroCtx.Audio?.PlayOneShot(IntroCtx.Audio.FlameIgnite, 0.8f);
            Ui.ShowToast("« Ici s'élèvera Kairouan ! »", "هنا ستُبنى القيروان!");
            float t = 0f;
            const float dur = 3.2f;
            while (t < dur)
            {
                t += Time.deltaTime;
                float k = Mathf.Clamp01(t / dur);
                for (int i = 0; i < cityParts.Count; i++)
                {
                    float delay = (i / (float)cityParts.Count) * 0.55f;
                    float p = Mathf.Clamp01((k - delay) / 0.45f);
                    float ease = p * p * (3f - 2f * p);
                    cityParts[i].t.localScale = cityParts[i].targetScale * ease;
                }
                yield return null;
            }
            cityBuilt = true;
            RefreshObjective();
        }

        private void RefreshObjective()
        {
            Ui.SetCluesText($"Indices : {CluesFound}/{TotalClues}" + (SouvenirCollected ? " · Souvenir ✓" : ""),
                $"الدلائل: {CluesFound}/{TotalClues}" + (SouvenirCollected ? " · التذكار ✓" : ""));

            if (!talkedToOkba)
            {
                Ui.SetObjective("Parler à Okba ibn Nafi", "تحدث مع عقبة بن نافع");
                Player.ObjectiveTarget = okbaAnchor.position;
            }
            else if (CluesFound < TotalClues)
            {
                Ui.SetObjective("Suivre les indices du désert (flamme-boussole)", "اتبع دلائل الصحراء بواسطة الشعلة");
                for (int i = 0; i < clueVisited.Length; i++)
                {
                    if (!clueVisited[i]) { Player.ObjectiveTarget = clueMarkers[i].position; break; }
                }
            }
            else if (!sitePlanted)
            {
                Ui.SetObjective("Planter le premier repère sur la colline", "اغرس أول معلم على الربوة");
                Player.ObjectiveTarget = lanceSite.position;
            }
            else if (!Completed)
            {
                Ui.SetObjective("Allumer la lampe de Kairouan", "أشعل مصباح القيروان");
                Player.ObjectiveTarget = lampTransform.position;
            }
        }
    }
}
