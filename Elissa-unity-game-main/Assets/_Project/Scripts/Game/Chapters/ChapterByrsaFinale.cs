using Tunisie.Intro;
using UnityEngine;
using UnityEngine.UI;

namespace Tunisie.Game
{
    /// <summary>
    /// Le Dernier Voyage — Colline de Byrsa, Carthage · Élyssa.
    /// Quand toutes les lampes régionales sont allumées, l'enfant revient avec sa
    /// cape en mosaïque sur la colline de Byrsa, répond à Élyssa avec les 4 objets-souvenirs
    /// et dépose sa flamme dans la Grande Lampe de Byrsa.
    /// </summary>
    public sealed class ChapterByrsaFinale : ChapterBase
    {
        public override ChapterId Id => ChapterId.ByrsaFinale;
        public override string TitleFr => "Le Dernier Voyage · Colline de Byrsa — Élyssa";
        public override string TitleAr => "الرحلة الأخيرة · هضبة بيرصة — عليسة";

        private Transform elissaAnchor;
        private Transform greatLampTransform;
        private GameObject beaconBeam;
        private bool souvenirsOffered;

        protected override float GroundHeight(float x, float z)
        {
            // Colline douce montant vers z = +14 (Byrsa)
            return Mathf.SmoothStep(0f, 3.2f, Mathf.InverseLerp(-12f, 14f, z));
        }

        protected override void ApplyPalette()
        {
            ApplySkyColors(
                new Color(0.18f, 0.16f, 0.34f),
                new Color(1.0f, 0.56f, 0.28f),
                new Color(0.45f, 0.30f, 0.42f),
                new Color(1.0f, 0.65f, 0.35f),
                6f,
                0.85f);
        }

        protected override void BuildWorld()
        {
            BuildGroundPlane(new Color(0.68f, 0.58f, 0.45f), new Color(0.46f, 0.38f, 0.28f), 50f, 52, 99);

            // Colonnes de Carthage bordant l'ascension de Byrsa
            for (int i = -1; i <= 1; i += 2)
            {
                for (int z = -4; z <= 10; z += 7)
                {
                    GameObject col = PropFactory.Column(ChapterRoot, Mats, z + i, z < 8);
                    col.transform.position = new Vector3(i * 4.5f, GroundHeight(i * 4.5f, z), z);
                }
            }

            SpawnPlayer(new Vector3(0f, 0f, -12f));

            FigureRig elissa = FigureBuilder.BuildElissa(ChapterRoot, IntroCtx?.Settings?.cast, Mats);
            elissa.Root.SetPositionAndRotation(
                new Vector3(-2.4f, GroundHeight(-2.4f, 12f), 12f),
                Quaternion.Euler(0f, 165f, 0f));
            if (elissa.ArmL != null) elissa.ArmL.localRotation = Quaternion.Euler(0f, 0f, -14f);
            if (elissa.ArmR != null) elissa.ArmR.localRotation = Quaternion.Euler(0f, 0f, 14f);
            elissaAnchor = elissa.Root;

            Player.RegisterInteractable(new InteractablePoint
            {
                Id = "elissa_byrsa",
                Transform = elissaAnchor,
                Radius = 2.8f,
                PromptFr = "[E] Parler à Élyssa",
                PromptAr = "[E] التحدث مع عليسة",
                IsAvailable = () => !souvenirsOffered,
                OnInteract = TalkToElissa
            });

            greatLampTransform = SpawnChapterLamp(new Vector3(0f, 0f, 14f), false);
            greatLampTransform.localScale = Vector3.one * 1.65f;

            beaconBeam = Shapes.Prim("Faisceau_Byrsa", greatLampTransform, PrimitiveType.Cylinder,
                Mats.Glow(new Color(1.0f, 0.76f, 0.32f), 3.0f),
                new Vector3(0f, 12f, 0f), Vector3.zero, new Vector3(0.7f, 12f, 0.7f), false);
            beaconBeam.SetActive(false);

            Player.RegisterInteractable(new InteractablePoint
            {
                Id = "great_lamp_byrsa",
                Transform = greatLampTransform,
                Radius = 3.0f,
                PromptFr = "[E] Déposer la flamme dans la Grande Lampe de Byrsa",
                PromptAr = "[E] وضع الشعلة في مصباح بيرصة الكبير",
                IsAvailable = () => souvenirsOffered && !Completed,
                OnInteract = CompleteFinalVoyage
            });

            RefreshObjective();
        }

        private void TalkToElissa()
        {
            Ui.ShowDialogue(
                "Élyssa", "عليسة",
                "Te revoilà sur la colline de Byrsa, ta cape brodée aux couleurs de toute la terre. Je ne te demande pas ce que tu as vu, mais ce que tu retiens de ceux qui l'ont bâtie.",
                "ها قد عدت إلى هضبة بيرصة بردائك المطرز بألوان البلاد كلها. لا أسألك عمّا رأيت، بل عمّا حفظته من صانعي هذا الوطن.",
                new DialogueChoice("Présenter mes 4 objets-souvenirs", "تقديم التذكارات الأربعة", OpenMemoryOffering));
        }

        private void OpenMemoryOffering()
        {
            int idx = 0;
            var items = new (string souvFr, string souvAr, string ansFr, string ansAr)[]
            {
                ("Kairouan · Boussole des étoiles", "القيروان · بوصلة النجوم",
                    "Une ville naît d'un choix attentif et d'un premier repère.", "تولد المدينة من اختيار حكيم ومعلم أول."),
                ("Tunis · Calame d'ivoire", "تونس · قلم العاج",
                    "L'Histoire se comprend en reliant les causes aux événements.", "يُفهم التاريخ بربط الأسباب بالنتائج."),
                ("Les Andalous · Carreau de zellige", "الأندلسيون · بلاطة الزليج",
                    "L'exil et le partage peuvent faire fleurir de nouveaux jardins.", "الهجرة والتشارك يصنعان بساتين جديدة."),
                ("Tozeur · Feuillet de poésie", "توزر · ورقة الشعر",
                    "Sous un grand ciel, savoir écouter rend la lumière plus douce.", "الإصغاء والوفاء للحياة يزيدان النور صفاءً.")
            };

            void Render(RectTransform body)
            {
                GameUI.ClearChildren(body);
                if (idx >= items.Length)
                {
                    souvenirsOffered = true;
                    Ui.CloseModal();
                    RefreshObjective();
                    Ui.ShowDialogue("Élyssa", "عليسة",
                        "Pose maintenant ta flamme dans la Grande Lampe de Byrsa, pour que d'autres enfants la trouvent.",
                        "ضع الآن شعلتك في مصباح بيرصة الكبير، ليجدها أطفال آخرون.");
                    return;
                }

                var cur = items[idx];
                Text head = Ui.MakeLabel("SouvenirHead", body, new Vector2(0.5f, 1f), new Vector2(0.5f, 1f), new Vector2(0.5f, 1f),
                    new Vector2(0f, -70f), new Vector2(1060f, 68f), 28, TextAnchor.MiddleCenter, new Color(0.95f, 0.72f, 0.32f));
                head.text = GameLocalization.Tr(cur.souvFr, cur.souvAr);

                Ui.MakeButton("OfferBtn", body, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f),
                    new Vector2(0f, -10f), new Vector2(920f, 92f), new Color(0.20f, 0.16f, 0.10f, 1f), out Text lbl, () =>
                    {
                        IntroCtx.Audio?.PlayOneShot(IntroCtx.Audio.FlameIgnite, 0.6f);
                        idx++;
                        Render(body);
                    });
                lbl.text = GameLocalization.Tr(cur.ansFr, cur.ansAr);
            }

            Ui.OpenModal("Ce que je retiens — Objets-souvenirs", "ما حفظته من الرحلة", Render);
        }

        private void CompleteFinalVoyage()
        {
            beaconBeam?.SetActive(true);
            ApplySkyColors(
                new Color(0.24f, 0.28f, 0.52f),
                new Color(1.0f, 0.76f, 0.36f),
                new Color(0.52f, 0.45f, 0.65f),
                new Color(1.0f, 0.85f, 0.45f),
                18f,
                1.0f);
            IgniteChapterLampAndComplete();
        }

        private void RefreshObjective()
        {
            Ui.SetCluesText("Cape mosaïque complète ✓", "رداء الفسيفساء مكتمل ✓");
            if (!souvenirsOffered)
            {
                Ui.SetObjective("Rejoindre Élyssa en haut de la colline de Byrsa", "اصعد إلى عليسة في أعلى هضبة بيرصة");
                Player.ObjectiveTarget = elissaAnchor.position;
            }
            else if (!Completed)
            {
                Ui.SetObjective("Déposer la flamme dans la Grande Lampe de Byrsa", "ضع الشعلة في مصباح بيرصة الكبير");
                Player.ObjectiveTarget = greatLampTransform.position;
            }
        }
    }
}
