using System.Collections.Generic;
using Tunisie.Intro;
using UnityEngine;
using UnityEngine.UI;

namespace Tunisie.Game
{
    /// <summary>
    /// Chapitre 7 (Version 2) — Tozeur · Abou el Kacem Chebbi (XXe siècle).
    /// Dans une palmeraie apaisée sous un grand ciel étoilé, la flamme brille plus
    /// doucement. L'enfant écoute 3 inspirations puis compose un vers avec le poète.
    /// </summary>
    public sealed class ChapterTozeur : ChapterBase
    {
        public override ChapterId Id => ChapterId.Tozeur;
        public override string TitleFr => "Chapitre 7 · Tozeur — Abou el Kacem Chebbi (XXe s.)";
        public override string TitleAr => "توزر · أبو القاسم الشابي";

        private bool talkedToPoet;
        private bool poemComposed;
        private Transform poetAnchor;
        private Transform lampTransform;
        private readonly bool[] inspirationHeard = new bool[3];
        private readonly List<Transform> inspirationSpots = new List<Transform>();

        protected override void ApplyPalette()
        {
            ApplySkyColors(
                new Color(0.06f, 0.08f, 0.22f),
                new Color(0.76f, 0.56f, 0.28f),
                new Color(0.18f, 0.20f, 0.36f),
                new Color(0.95f, 0.78f, 0.42f),
                4f,
                0.48f);
        }

        protected override void BuildWorld()
        {
            BuildGroundPlane(new Color(0.78f, 0.66f, 0.42f), new Color(0.56f, 0.44f, 0.26f), 50f, 52, 74);

            // Palmeraie calme & source de Ras El Aïn
            var rng = new System.Random(707);
            for (int i = 0; i < 16; i++)
            {
                float ang = i * 0.41f;
                float dist = 9f + (float)rng.NextDouble() * 18f;
                GameObject palm = PropFactory.Palm(ChapterRoot, Mats, 6.5f + (i % 3), new Vector3(0.25f, 0f, 0.1f), i + 10);
                palm.transform.position = new Vector3(Mathf.Cos(ang) * dist, 0f, Mathf.Sin(ang) * dist);
            }

            // Bassin de l'oasis
            Shapes.Prim("Bassin_Oasis", ChapterRoot, PrimitiveType.Cylinder,
                Mats.Glow(new Color(0.14f, 0.36f, 0.48f), 0.7f),
                new Vector3(0f, 0.04f, 3f), Vector3.zero, new Vector3(7.5f, 0.08f, 5.5f), false);

            SpawnPlayer(new Vector3(0f, 0f, -12f));
            // "et la flamme brille plus doucement" (GDD p. 3)
            Player.SetLanternBrightness(1.05f);

            FigureRig poet = SpawnNpc("Chebbi", new Vector3(2.2f, 0f, 7f), 195f, new Color(0.32f, 0.30f, 0.38f), new Color(0.16f, 0.12f, 0.10f), false);
            poetAnchor = poet.Root;
            Player.RegisterInteractable(new InteractablePoint
            {
                Id = "chebbi",
                Transform = poetAnchor,
                Radius = 2.8f,
                PromptFr = "[E] Écouter Abou el Kacem Chebbi",
                PromptAr = "[E] التحدث مع أبو القاسم الشابي",
                IsAvailable = () => !Completed,
                OnInteract = InteractWithPoet
            });

            TotalClues = 3;
            Vector3[] spots = { new Vector3(-9f, 0f, -2f), new Vector3(9.5f, 0f, 1f), new Vector3(-7f, 0f, 10f) };
            string[] linesFr =
            {
                "Le vent murmure dans les palmes : « Quand la nuit s'épaissit, la lumière intérieure demeure. »",
                "L'eau claire de la source chante : « Chaque goutte trace patiemment sa route vers la vie. »",
                "L'horizon doré du Jérid inspire : « Celui qui garde l'espérance voit l'aube se lever. »"
            };
            string[] linesAr =
            {
                "همس الريح في النخيل: حين يشتد الليل يبقى نور القلب.",
                "غناء ماء العين: كل قطرة تشق طريقها نحو الحياة.",
                "أفق الجريد الذهبي: من يطلب النور يرى الفجر."
            };

            for (int i = 0; i < 3; i++)
            {
                int idx = i;
                var sp = new GameObject("Inspiration_" + i);
                sp.transform.SetParent(ChapterRoot, false);
                sp.transform.position = spots[i];
                GameObject star = Shapes.Prim("Lueur", sp.transform, PrimitiveType.Sphere, Mats.Glow(new Color(1f, 0.85f, 0.45f), 2.5f),
                    new Vector3(0f, 1.0f, 0f), Vector3.zero, Vector3.one * 0.28f, false);
                inspirationSpots.Add(sp.transform);

                Player.RegisterInteractable(new InteractablePoint
                {
                    Id = "insp_" + i,
                    Transform = sp.transform,
                    Radius = 2.5f,
                    PromptFr = "[E] Écouter l'oasis",
                    PromptAr = "[E] الإصغاء إلى الواحة",
                    IsAvailable = () => talkedToPoet && !inspirationHeard[idx],
                    OnInteract = () =>
                    {
                        inspirationHeard[idx] = true;
                        CluesFound++;
                        star.SetActive(false);
                        Ui.ShowDialogue("Voix de l'oasis", "صوت الواحة", linesFr[idx], linesAr[idx]);
                        RefreshObjective();
                    }
                });
            }

            SpawnSouvenirPickup("Feuillet_Tozeur", new Vector3(8.5f, 0f, -7f), new Color(1f, 0.82f, 0.36f),
                "Feuillet de poésie", "ورقة شعر");

            lampTransform = SpawnChapterLamp(new Vector3(-2.4f, 0f, 7.5f), false);
            Player.RegisterInteractable(new InteractablePoint
            {
                Id = "lamp_tozeur",
                Transform = lampTransform,
                Radius = 2.5f,
                PromptFr = "[E] Allumer la lampe de Tozeur",
                PromptAr = "[E] إشعال مصباح توزر",
                IsAvailable = () => poemComposed && !Completed,
                OnInteract = IgniteChapterLampAndComplete
            });

            RefreshObjective();
        }

        private void InteractWithPoet()
        {
            if (!talkedToPoet)
            {
                Ui.ShowDialogue(
                    "Abou el Kacem Chebbi", "أبو القاسم الشابي",
                    "Assieds-toi un instant, voyageur. Sous ce ciel immense, écoute d'abord le vent, la source et les palmes, puis nous écrirons ensemble un vers.",
                    "اجلس قليلاً أيها المسافر. أصغِ أولاً إلى الريح والماء والنخيل، ثم نكتب معاً بيتاً من الشعر.",
                    new DialogueChoice("J'écoute la palmeraie", "سأصغي إلى الواحة", () =>
                    {
                        talkedToPoet = true;
                        RefreshObjective();
                    }));
                return;
            }

            if (CluesFound < TotalClues)
            {
                Ui.ShowDialogue("Abou el Kacem Chebbi", "أبو القاسم الشابي",
                    "Prends le temps d'écouter encore les voix calmes de l'oasis.",
                    "تمهل وأصغِ إلى أصوات الواحة الهادئة.");
                return;
            }

            if (!poemComposed) OpenVerseComposer();
        }

        private void OpenVerseComposer()
        {
            int chosen = 0;
            string[] w1Fr = { "Si un jour le peuple veut...", "Quand le sable s'endort..." };
            string[] w2Fr = { "embrasser la vie et la lumière,", "oublier les étoiles," };
            string[] w3Fr = { "alors la nuit laisse place à l'aube.", "alors le silence reste fermé." };

            string[] w1Ar = { "إذا الشعب يوماً أراد...", "حين ينام الرمل..." };
            string[] w2Ar = { "الحياة والنور والأمل", "نسيان النجوم" };
            string[] w3Ar = { "فلا بدّ أن يستجيب القدر.", "فيبقى الصمت مغلقاً." };

            int s1 = -1, s2 = -1, s3 = -1;

            void Render(RectTransform body)
            {
                GameUI.ClearChildren(body);
                Text preview = Ui.MakeLabel("Preview", body, new Vector2(0.5f, 1f), new Vector2(0.5f, 1f), new Vector2(0.5f, 1f),
                    new Vector2(0f, -55f), new Vector2(1080f, 100f), 26, TextAnchor.MiddleCenter, new Color(0.95f, 0.78f, 0.36f));

                string lineFr = $"{(s1 >= 0 ? w1Fr[s1] : "___")} {(s2 >= 0 ? w2Fr[s2] : "___")} {(s3 >= 0 ? w3Fr[s3] : "___")}";
                string lineAr = $"{(s1 >= 0 ? w1Ar[s1] : "___")} {(s2 >= 0 ? w2Ar[s2] : "___")} {(s3 >= 0 ? w3Ar[s3] : "___")}";
                preview.text = GameLocalization.Tr(lineFr, lineAr);

                if (chosen >= 3)
                {
                    if (s1 == 0 && s2 == 0 && s3 == 0)
                    {
                        poemComposed = true;
                        Ui.CloseModal();
                        RefreshObjective();
                        Ui.ShowToast("Un vers lumineux vient de naître !", "ولد بيت شعري مضيء!");
                        return;
                    }
                    else
                    {
                        s1 = s2 = s3 = -1;
                        chosen = 0;
                        Ui.ShowToast("Cherche les mots qui appellent la vie et l'aube.", "اختر الكلمات التي تدعو للحياة والفجر.");
                    }
                }

                string[] curFr = chosen == 0 ? w1Fr : (chosen == 1 ? w2Fr : w3Fr);
                string[] curAr = chosen == 0 ? w1Ar : (chosen == 1 ? w2Ar : w3Ar);

                for (int i = 0; i < 2; i++)
                {
                    int idx = i;
                    Ui.MakeButton("Word_" + i, body, new Vector2(0.5f, 1f), new Vector2(0.5f, 1f), new Vector2(0.5f, 1f),
                        new Vector2(0f, -210f - i * 95f), new Vector2(820f, 68f), new Color(0.16f, 0.14f, 0.18f, 1f), out Text lbl, () =>
                        {
                            if (chosen == 0) s1 = idx;
                            else if (chosen == 1) s2 = idx;
                            else s3 = idx;
                            chosen++;
                            Render(body);
                        });
                    lbl.text = GameLocalization.Tr(curFr[i], curAr[i]);
                }
            }

            Ui.OpenModal("Composer un vers avec Abou el Kacem Chebbi", "نظم بيت شعر مع الشابي", Render);
        }

        private void RefreshObjective()
        {
            Ui.SetCluesText($"Inspirations : {CluesFound}/{TotalClues}" + (SouvenirCollected ? " · Souvenir ✓" : ""),
                $"الإلهام: {CluesFound}/{TotalClues}" + (SouvenirCollected ? " · التذكار ✓" : ""));

            if (!talkedToPoet)
            {
                Ui.SetObjective("Rejoindre le poète au bord de l'oasis", "اقترب من الشاعر عند الواحة");
                Player.ObjectiveTarget = poetAnchor.position;
            }
            else if (CluesFound < TotalClues)
            {
                Ui.SetObjective("Écouter les 3 inspirations de la palmeraie", "أصغِ إلى أصوات الواحة الثلاثة");
                for (int i = 0; i < inspirationHeard.Length; i++)
                {
                    if (!inspirationHeard[i]) { Player.ObjectiveTarget = inspirationSpots[i].position; break; }
                }
            }
            else if (!poemComposed)
            {
                Ui.SetObjective("Composer le vers avec Abou el Kacem Chebbi", "انظم البيت الشعري مع الشابي");
                Player.ObjectiveTarget = poetAnchor.position;
            }
            else if (!Completed)
            {
                Ui.SetObjective("Allumer la lampe de Tozeur", "أشعل مصباح توزر");
                Player.ObjectiveTarget = lampTransform.position;
            }
        }
    }
}
