using System.Collections.Generic;
using Tunisie.Intro;
using UnityEngine;
using UnityEngine.UI;

namespace Tunisie.Game
{
    /// <summary>
    /// Chapitre 5 (Version 2) — Tunis · Ibn Khaldoun (XIVe siècle).
    /// L'enfant explore la cour de la médersa / Zitouna, interroge 3 témoins,
    /// puis résout l'énigme de la Muqaddima en reliant causes et événements.
    /// </summary>
    public sealed class ChapterTunis : ChapterBase
    {
        public override ChapterId Id => ChapterId.Tunis;
        public override string TitleFr => "Chapitre 5 · Tunis — Ibn Khaldoun (XIVe s.)";
        public override string TitleAr => "تونس · ابن خلدون";

        private bool talkedToIbnKhaldoun;
        private bool puzzleSolved;
        private Transform ibnAnchor;
        private Transform lampTransform;
        private readonly bool[] witnessSpoken = new bool[3];
        private readonly List<Transform> witnessTransforms = new List<Transform>();

        protected override void ApplyPalette()
        {
            ApplySkyColors(
                new Color(0.20f, 0.22f, 0.36f),
                new Color(0.92f, 0.72f, 0.42f),
                new Color(0.45f, 0.42f, 0.56f),
                new Color(1.0f, 0.78f, 0.45f),
                18f,
                0.86f);
        }

        protected override void BuildWorld()
        {
            BuildGroundPlane(new Color(0.74f, 0.68f, 0.56f), new Color(0.56f, 0.50f, 0.40f), 45f, 48, 52);
            BuildMedinaCourtyard();

            SpawnPlayer(new Vector3(0f, 0f, -12f));

            FigureRig ibn = SpawnNpc("IbnKhaldoun", new Vector3(0f, 0f, 8f), 180f, new Color(0.24f, 0.20f, 0.30f), new Color(0.92f, 0.88f, 0.78f), true);
            ibnAnchor = ibn.Root;

            // Lutrin de manuscrits devant Ibn Khaldoun
            Shapes.Prim("Lutrin", ChapterRoot, PrimitiveType.Cube, Mats.Lit(new Color(0.40f, 0.25f, 0.14f), 0.3f),
                new Vector3(0f, 0.65f, 6.9f), new Vector3(-22f, 0f, 0f), new Vector3(0.9f, 0.9f, 0.5f));

            Player.RegisterInteractable(new InteractablePoint
            {
                Id = "ibn_khaldoun",
                Transform = ibnAnchor,
                Radius = 2.8f,
                PromptFr = "[E] Parler à Ibn Khaldoun",
                PromptAr = "[E] التحدث مع ابن خلدون",
                IsAvailable = () => !Completed,
                OnInteract = InteractWithIbnKhaldoun
            });

            TotalClues = 3;
            Vector3[] wPos = { new Vector3(-11f, 0f, -1f), new Vector3(11f, 0f, 0f), new Vector3(-9f, 0f, 9f) };
            string[] wNamesFr = { "Le Bâtisseur", "Le Marchand", "Le Lettré de la Zitouna" };
            string[] wNamesAr = { "البنّاء", "التاجر", "عالم الزيتونة" };
            string[] wLinesFr =
            {
                "« Quand les familles restent unies et solidaires (l'Asabiyya), la cité s'élève vite et résiste aux tempêtes. »",
                "« Lorsque les impôts étouffent le travail et que le luxe remplace la justice, les marchés se vident. »",
                "« Là où les écoles, les routes et le savoir prospèrent, les civilisations laissent une trace durable. »"
            };
            string[] wLinesAr =
            {
                "حين يتماسك الناس بالعصبية والتعاون، ترتفع المدينة وتصمد.",
                "حين تثقل الضرائب كاهل الناس ويغلب الترف والظلم، تضعف الأسواق.",
                "حيث يزدهر العلم والعدل والتجارة، يبقى أثر الحضارة."
            };

            for (int i = 0; i < 3; i++)
            {
                int idx = i;
                FigureRig w = SpawnNpc("Witness_" + i, wPos[i], i == 1 ? -90f : 90f,
                    new Color(0.45f + i * 0.1f, 0.38f, 0.32f), new Color(0.85f, 0.82f, 0.75f), i != 2);
                witnessTransforms.Add(w.Root);

                Player.RegisterInteractable(new InteractablePoint
                {
                    Id = "witness_" + i,
                    Transform = w.Root,
                    Radius = 2.6f,
                    PromptFr = $"[E] Écouter {wNamesFr[idx]}",
                    PromptAr = $"[E] الاستماع إلى {wNamesAr[idx]}",
                    IsAvailable = () => talkedToIbnKhaldoun && !witnessSpoken[idx],
                    OnInteract = () =>
                    {
                        witnessSpoken[idx] = true;
                        CluesFound++;
                        Ui.ShowDialogue(wNamesFr[idx], wNamesAr[idx], wLinesFr[idx], wLinesAr[idx]);
                        RefreshObjective();
                    }
                });
            }

            SpawnSouvenirPickup("Calame_Tunis", new Vector3(10.5f, 0f, 9f), new Color(0.95f, 0.84f, 0.45f),
                "Calame d'ivoire", "قلم العاج");

            lampTransform = SpawnChapterLamp(new Vector3(0f, 0f, 12.5f), false);
            Player.RegisterInteractable(new InteractablePoint
            {
                Id = "lamp_tunis",
                Transform = lampTransform,
                Radius = 2.5f,
                PromptFr = "[E] Allumer la lampe de Tunis",
                PromptAr = "[E] إشعال مصباح تونس",
                IsAvailable = () => puzzleSolved && !Completed,
                OnInteract = IgniteChapterLampAndComplete
            });

            RefreshObjective();
        }

        private void BuildMedinaCourtyard()
        {
            Material stone = Mats.Lit(new Color(0.82f, 0.74f, 0.58f), 0.18f);
            Material arch = Mats.Lit(new Color(0.70f, 0.58f, 0.42f), 0.2f);
            Material zellige = Mats.Lit(new Color(0.18f, 0.44f, 0.52f), 0.35f);

            // Colonnes de la galerie de la cour
            for (int x = -14; x <= 14; x += 7)
            {
                Shapes.Prim($"Col_N_{x}", ChapterRoot, PrimitiveType.Cylinder, stone, new Vector3(x, 2.2f, 14f), Vector3.zero, new Vector3(0.55f, 2.2f, 0.55f));
                Shapes.Prim($"Col_O_{x}", ChapterRoot, PrimitiveType.Cylinder, stone, new Vector3(-14f, 2.2f, x), Vector3.zero, new Vector3(0.55f, 2.2f, 0.55f));
                Shapes.Prim($"Col_E_{x}", ChapterRoot, PrimitiveType.Cylinder, stone, new Vector3(14f, 2.2f, x), Vector3.zero, new Vector3(0.55f, 2.2f, 0.55f));
            }
            Shapes.Prim("Bande_N", ChapterRoot, PrimitiveType.Cube, arch, new Vector3(0f, 4.6f, 14f), Vector3.zero, new Vector3(29f, 0.8f, 1.0f));
            Shapes.Prim("Bassin_Centre", ChapterRoot, PrimitiveType.Cylinder, zellige, new Vector3(0f, 0.25f, 0f), Vector3.zero, new Vector3(3.4f, 0.25f, 3.4f));
            Shapes.Prim("Eau_Centre", ChapterRoot, PrimitiveType.Cylinder, Mats.Glow(new Color(0.24f, 0.58f, 0.72f), 0.8f), new Vector3(0f, 0.42f, 0f), Vector3.zero, new Vector3(2.9f, 0.05f, 2.9f), false);
        }

        private void InteractWithIbnKhaldoun()
        {
            if (!talkedToIbnKhaldoun)
            {
                Ui.ShowDialogue(
                    "Ibn Khaldoun", "ابن خلدون",
                    "Bienvenue à Tunis ! Je cherche les lois cachées de l'Histoire : pourquoi les cités grandissent-elles puis déclinent-elles ? Parle aux trois témoins dans la cour pour rassembler les causes.",
                    "مرحباً بك في تونس! أبحث في قوانين التاريخ: لماذا تزدهر المدن ثم تضعف؟ تحدث مع الشهود الثلاثة في الساحة.",
                    new DialogueChoice("J'y vais dès maintenant", "سأستمع إليهم الآن", () =>
                    {
                        talkedToIbnKhaldoun = true;
                        RefreshObjective();
                    }));
                return;
            }

            if (CluesFound < TotalClues)
            {
                Ui.ShowDialogue("Ibn Khaldoun", "ابن خلدون",
                    $"Il te reste {TotalClues - CluesFound} témoin(s) à écouter dans la cour.",
                    "ما زال هناك شهود في الساحة للاستماع إليهم.");
                return;
            }

            if (!puzzleSolved) OpenMuqaddimaPuzzle();
        }

        private void OpenMuqaddimaPuzzle()
        {
            int step = 0;
            var questions = new (string causeFr, string causeAr, string[] optsFr, string[] optsAr, int correct)[]
            {
                (
                    "Cause 1 : Solidarité et entraide d'un peuple (Asabiyya)",
                    "السبب ١: التضامن والعصبية بين الناس",
                    new[] { "Naissance et force d'une civilisation", "Abandon des cités", "Sécheresse immédiate" },
                    new[] { "نشأة الحضارة وقوتها", "هجر المدن", "جفاف فوري" },
                    0
                ),
                (
                    "Cause 2 : Impôts lourds, injustice et luxe excessif",
                    "السبب ٢: الضرائب الثقيلة والظلم والترف المفرط",
                    new[] { "Prospérité éternelle", "Déclin économique et affaiblissement", "Invention de la boussole" },
                    new[] { "ازدهار دائم", "تراجع وضعف العمران", "اختراع البوصلة" },
                    1
                ),
                (
                    "Cause 3 : Savoir, justice et échanges commerciaux",
                    "السبب ٣: العلم والعدل والتجارة",
                    new[] { "Ruine des marchés", "Oubli de l'écriture", "Rayonnement culturel et prospérité" },
                    new[] { "خراب الأسواق", "نسيان الكتابة", "إشعاع ثقافي وازدهار" },
                    2
                )
            };

            void RenderStep(RectTransform body)
            {
                GameUI.ClearChildren(body);
                if (step >= questions.Length)
                {
                    puzzleSolved = true;
                    Ui.CloseModal();
                    RefreshObjective();
                    Ui.ShowToast("La page de la Muqaddima est reconstruite !", "اكتملت صفحة المقدمة!");
                    return;
                }

                var q = questions[step];
                Text cause = Ui.MakeLabel("Cause", body, new Vector2(0.5f, 1f), new Vector2(0.5f, 1f), new Vector2(0.5f, 1f),
                    new Vector2(0f, -60f), new Vector2(1060f, 80f), 26, TextAnchor.MiddleCenter, new Color(0.95f, 0.72f, 0.32f));
                cause.text = GameLocalization.Tr(q.causeFr, q.causeAr);

                Text prompt = Ui.MakeLabel("Prompt", body, new Vector2(0.5f, 1f), new Vector2(0.5f, 1f), new Vector2(0.5f, 1f),
                    new Vector2(0f, -145f), new Vector2(1060f, 48f), 21, TextAnchor.MiddleCenter, Color.white);
                prompt.text = GameLocalization.Tr("Choisis la conséquence historique correspondante :", "اختر النتيجة التاريخية المناسبة:");

                for (int i = 0; i < 3; i++)
                {
                    int choiceIdx = i;
                    Ui.MakeButton("Opt_" + i, body, new Vector2(0.5f, 1f), new Vector2(0.5f, 1f), new Vector2(0.5f, 1f),
                        new Vector2(0f, -240f - i * 95f), new Vector2(820f, 68f), new Color(0.16f, 0.13f, 0.14f, 1f), out Text lbl, () =>
                        {
                            if (choiceIdx == q.correct)
                            {
                                IntroCtx.Audio?.PlayOneShot(IntroCtx.Audio.FlameIgnite, 0.55f);
                                step++;
                                RenderStep(body);
                            }
                            else
                            {
                                Ui.ShowToast("Relie bien la cause à son effet !", "فكر في العلاقة بين السبب والنتيجة!");
                            }
                        });
                    lbl.text = GameLocalization.Tr(q.optsFr[i], q.optsAr[i]);
                }
            }

            Ui.OpenModal("Reconstruire une page de la Muqaddima", "إعادة بناء صفحة من المقدمة", RenderStep);
        }

        private void RefreshObjective()
        {
            Ui.SetCluesText($"Témoins : {CluesFound}/{TotalClues}" + (SouvenirCollected ? " · Souvenir ✓" : ""),
                $"الشهود: {CluesFound}/{TotalClues}" + (SouvenirCollected ? " · التذكار ✓" : ""));

            if (!talkedToIbnKhaldoun)
            {
                Ui.SetObjective("Parler à Ibn Khaldoun", "تحدث مع ابن خلدون");
                Player.ObjectiveTarget = ibnAnchor.position;
            }
            else if (CluesFound < TotalClues)
            {
                Ui.SetObjective("Écouter les 3 témoins de la cour", "استمع إلى الشهود الثلاثة");
                for (int i = 0; i < witnessSpoken.Length; i++)
                {
                    if (!witnessSpoken[i]) { Player.ObjectiveTarget = witnessTransforms[i].position; break; }
                }
            }
            else if (!puzzleSolved)
            {
                Ui.SetObjective("Retourner voir Ibn Khaldoun pour reconstruire sa page", "ارجع إلى ابن خلدون لحل اللغز");
                Player.ObjectiveTarget = ibnAnchor.position;
            }
            else if (!Completed)
            {
                Ui.SetObjective("Allumer la lampe de Tunis", "أشعل مصباح تونس");
                Player.ObjectiveTarget = lampTransform.position;
            }
        }
    }
}
