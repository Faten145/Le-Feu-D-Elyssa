using System;
using System.Collections.Generic;
using Tunisie.Intro;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;
#if ENABLE_INPUT_SYSTEM
using UnityEngine.InputSystem.UI;
#endif

namespace Tunisie.Game
{
    public readonly struct DialogueChoice
    {
        public readonly string LabelFr;
        public readonly string LabelAr;
        public readonly Action OnSelected;

        public DialogueChoice(string fr, string ar, Action onSelected)
        {
            LabelFr = fr;
            LabelAr = ar;
            OnSelected = onSelected;
        }
    }

    /// <summary>
    /// Interface complète du jeu "Le Feu d'Élyssa" (uGUI, bilingue FR / العربية) :
    /// - Pilule rapide pendant le prologue (Carte / Langue)
    /// - Hub Carte de Tunisie (progression, cape mosaïque, chapitres, carnet, réglages)
    /// - HUD de chapitre (objectif, indices, flamme d'aide, prompt d'interaction)
    /// - Dialogues à choix
    /// - Carnet de mémoire illustré & Succès légers
    /// - Panneau d'énigme / composition poétique / offrande de Byrsa
    /// </summary>
    [DisallowMultipleComponent]
    public sealed class GameUI : MonoBehaviour
    {
        private Canvas canvas;
        private Font font;
        private Texture2D whiteTex;
        private GameDirector director;

        // Corner quick bar (always accessible)
        private RectTransform cornerBar;
        private Text cornerMenuTxt;
        private Text cornerLangTxt;

        // Hub panel
        private RectTransform hubPanel;
        private Text hubTitleTxt;
        private Text hubLightTxt;
        private RectTransform hubLightBarFill;
        private Text hubCapeTxt;
        private readonly List<Image> capePatchImages = new List<Image>();
        private RectTransform regionListParent;

        // Chapter HUD
        private RectTransform hudPanel;
        private Text hudChapterTxt;
        private Text hudObjectiveTxt;
        private Text hudCluesTxt;
        private Text hudHintBtnTxt;
        private Text hudNotebookBtnTxt;
        private Text hudBackBtnTxt;
        private RectTransform promptPanel;
        private Text promptTxt;
        private Text toastTxt;
        private float toastHideAt;

        // Dialogue panel
        private RectTransform dialoguePanel;
        private Text dlgSpeakerTxt;
        private Text dlgBodyTxt;
        private RectTransform dlgChoicesParent;
        private bool dialogueOpen;

        // Modal container (Carnet / Settings / Puzzle)
        private RectTransform modalPanel;
        private Text modalTitleTxt;
        private RectTransform modalBodyParent;
        private Text modalCloseTxt;
        private Action onModalClose;

        private static readonly Color BgDark = new Color(0.06f, 0.05f, 0.07f, 0.88f);
        private static readonly Color BgCard = new Color(0.11f, 0.09f, 0.11f, 0.92f);
        private static readonly Color Gold = new Color(0.95f, 0.72f, 0.32f, 1f);
        private static readonly Color Cream = new Color(0.97f, 0.93f, 0.85f, 1f);
        private static readonly Color Muted = new Color(0.75f, 0.70f, 0.63f, 1f);

        public bool IsModalOpen => modalPanel != null && modalPanel.gameObject.activeSelf;
        public bool IsDialogueOpen => dialogueOpen;
        public bool BlocksGameplay => IsModalOpen || IsDialogueOpen;

        public static GameUI Create(GameDirector owner)
        {
            EnsureEventSystem();

            var go = new GameObject("GameUI");
            DontDestroyOnLoad(go);
            var ui = go.AddComponent<GameUI>();
            ui.director = owner;
            ui.font = UiRoot.LoadBuiltinFont();
            ui.whiteTex = PaperArt.White();

            ui.canvas = go.AddComponent<Canvas>();
            ui.canvas.renderMode = RenderMode.ScreenSpaceOverlay;
            ui.canvas.sortingOrder = 100;
            var scaler = go.AddComponent<CanvasScaler>();
            scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
            scaler.referenceResolution = new Vector2(1920f, 1080f);
            scaler.matchWidthOrHeight = 0.5f;
            go.AddComponent<GraphicRaycaster>();

            ui.BuildCornerBar();
            ui.BuildHubPanel();
            ui.BuildChapterHud();
            ui.BuildDialoguePanel();
            ui.BuildModalPanel();

            ui.HideAllScreens();
            ui.RefreshLanguageLabels();
            return ui;
        }

        private static void EnsureEventSystem()
        {
            if (FindAnyObjectByType<EventSystem>() != null) return;
            var es = new GameObject("EventSystem");
            DontDestroyOnLoad(es);
            es.AddComponent<EventSystem>();
#if ENABLE_INPUT_SYSTEM
            es.AddComponent<InputSystemUIInputModule>();
#else
            es.AddComponent<StandaloneInputModule>();
#endif
        }

        // ----------------------------------------------------------- builders
        private void BuildCornerBar()
        {
            cornerBar = MakePanel("CornerBar", transform, new Vector2(1f, 1f), new Vector2(1f, 1f), new Vector2(1f, 1f), new Vector2(-24f, -20f), new Vector2(400f, 52f), Color.clear);
            MakeButton("LangBtn", cornerBar, new Vector2(0f, 0.5f), new Vector2(0f, 0.5f), new Vector2(0f, 0.5f), new Vector2(0f, 0f), new Vector2(145f, 44f),
                new Color(0.14f, 0.11f, 0.13f, 0.85f), out cornerLangTxt, () => director.ToggleLanguage());
            MakeButton("MenuBtn", cornerBar, new Vector2(1f, 0.5f), new Vector2(1f, 0.5f), new Vector2(1f, 0.5f), new Vector2(0f, 0f), new Vector2(240f, 44f),
                new Color(0.24f, 0.16f, 0.08f, 0.90f), out cornerMenuTxt, () => director.OpenHub());
        }

        private void BuildHubPanel()
        {
            hubPanel = MakePanel("HubPanel", transform, Vector2.zero, Vector2.one, new Vector2(0.5f, 0.5f), Vector2.zero, Vector2.zero, Color.clear);

            // Left column: Title, Light %, Cape mosaic, Action buttons
            RectTransform left = MakePanel("HubLeft", hubPanel, new Vector2(0f, 0.5f), new Vector2(0f, 0.5f), new Vector2(0f, 0.5f), new Vector2(36f, 0f), new Vector2(460f, 880f), BgDark);
            hubTitleTxt = MakeLabel("Title", left, new Vector2(0.5f, 1f), new Vector2(0.5f, 1f), new Vector2(0.5f, 1f), new Vector2(0f, -28f), new Vector2(410f, 70f), 34, TextAnchor.MiddleCenter, Gold);
            hubLightTxt = MakeLabel("LightLbl", left, new Vector2(0.5f, 1f), new Vector2(0.5f, 1f), new Vector2(0.5f, 1f), new Vector2(0f, -108f), new Vector2(410f, 36f), 22, TextAnchor.MiddleLeft, Cream);

            RectTransform barBg = MakePanel("LightBarBg", left, new Vector2(0.5f, 1f), new Vector2(0.5f, 1f), new Vector2(0.5f, 1f), new Vector2(0f, -152f), new Vector2(410f, 18f), new Color(0.2f, 0.17f, 0.15f, 1f));
            hubLightBarFill = MakePanel("Fill", barBg, Vector2.zero, new Vector2(0f, 1f), new Vector2(0f, 0.5f), Vector2.zero, Vector2.zero, Gold);

            hubCapeTxt = MakeLabel("CapeLbl", left, new Vector2(0.5f, 1f), new Vector2(0.5f, 1f), new Vector2(0.5f, 1f), new Vector2(0f, -192f), new Vector2(410f, 34f), 20, TextAnchor.MiddleLeft, Muted);
            RectTransform capeRow = MakePanel("CapePatches", left, new Vector2(0.5f, 1f), new Vector2(0.5f, 1f), new Vector2(0.5f, 1f), new Vector2(0f, -234f), new Vector2(410f, 44f), Color.clear);
            for (int i = 0; i < 4; i++)
            {
                RectTransform pr = MakePanel($"Patch_{i}", capeRow, new Vector2(0f, 0.5f), new Vector2(0f, 0.5f), new Vector2(0f, 0.5f), new Vector2(i * 105f, 0f), new Vector2(92f, 34f), new Color(0.22f, 0.2f, 0.2f, 1f));
                capePatchImages.Add(pr.GetComponent<Image>());
            }

            // Navigation buttons at bottom of left panel
            MakeButton("BtnCarnet", left, new Vector2(0.5f, 0f), new Vector2(0.5f, 0f), new Vector2(0.5f, 0f), new Vector2(0f, 238f), new Vector2(400f, 54f), BgCard, out Text tCarnet, () => OpenNotebookModal());
            tCarnet.name = "Label_Carnet";
            MakeButton("BtnTrophies", left, new Vector2(0.5f, 0f), new Vector2(0.5f, 0f), new Vector2(0.5f, 0f), new Vector2(0f, 172f), new Vector2(400f, 54f), BgCard, out Text tTrophy, () => OpenAchievementsModal());
            tTrophy.name = "Label_Trophies";
            MakeButton("BtnSettings", left, new Vector2(0.5f, 0f), new Vector2(0.5f, 0f), new Vector2(0.5f, 0f), new Vector2(0f, 106f), new Vector2(400f, 54f), BgCard, out Text tSet, () => OpenSettingsModal());
            tSet.name = "Label_Settings";
            MakeButton("BtnPrologue", left, new Vector2(0.5f, 0f), new Vector2(0.5f, 0f), new Vector2(0.5f, 0f), new Vector2(0f, 40f), new Vector2(400f, 54f), new Color(0.24f, 0.15f, 0.08f, 0.95f), out Text tProl, () => director.StartPrologue());
            tProl.name = "Label_Prologue";

            // Right column: Chapters / Regions list over the 3D map
            RectTransform right = MakePanel("HubRight", hubPanel, new Vector2(1f, 0.5f), new Vector2(1f, 0.5f), new Vector2(1f, 0.5f), new Vector2(-36f, -18f), new Vector2(540f, 840f), BgDark);
            regionListParent = MakePanel("RegionsList", right, Vector2.zero, Vector2.one, new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(-28f, -28f), Color.clear);
        }

        private void BuildChapterHud()
        {
            hudPanel = MakePanel("ChapterHud", transform, Vector2.zero, Vector2.one, new Vector2(0.5f, 0.5f), Vector2.zero, Vector2.zero, Color.clear);

            RectTransform topLeft = MakePanel("HudTopLeft", hudPanel, new Vector2(0f, 1f), new Vector2(0f, 1f), new Vector2(0f, 1f), new Vector2(24f, -20f), new Vector2(760f, 128f), BgDark);
            hudChapterTxt = MakeLabel("ChapTitle", topLeft, new Vector2(0f, 1f), new Vector2(0f, 1f), new Vector2(0f, 1f), new Vector2(18f, -12f), new Vector2(720f, 34f), 22, TextAnchor.MiddleLeft, Gold);
            hudObjectiveTxt = MakeLabel("Objective", topLeft, new Vector2(0f, 1f), new Vector2(0f, 1f), new Vector2(0f, 1f), new Vector2(18f, -50f), new Vector2(720f, 38f), 24, TextAnchor.MiddleLeft, Cream);
            hudCluesTxt = MakeLabel("Clues", topLeft, new Vector2(0f, 1f), new Vector2(0f, 1f), new Vector2(0f, 1f), new Vector2(18f, -90f), new Vector2(720f, 28f), 19, TextAnchor.MiddleLeft, Muted);

            // Top-right chapter buttons
            MakeButton("HudHint", hudPanel, new Vector2(1f, 1f), new Vector2(1f, 1f), new Vector2(1f, 1f), new Vector2(-24f, -84f), new Vector2(210f, 44f), BgDark, out hudHintBtnTxt, () => director.TriggerFlameHint());
            MakeButton("HudCarnet", hudPanel, new Vector2(1f, 1f), new Vector2(1f, 1f), new Vector2(1f, 1f), new Vector2(-244f, -84f), new Vector2(200f, 44f), BgDark, out hudNotebookBtnTxt, () => OpenNotebookModal());
            MakeButton("HudBack", hudPanel, new Vector2(1f, 1f), new Vector2(1f, 1f), new Vector2(1f, 1f), new Vector2(-454f, -84f), new Vector2(200f, 44f), new Color(0.24f, 0.14f, 0.08f, 0.92f), out hudBackBtnTxt, () => director.OpenHub());

            promptPanel = MakePanel("PromptPanel", hudPanel, new Vector2(0.5f, 0f), new Vector2(0.5f, 0f), new Vector2(0.5f, 0f), new Vector2(0f, 120f), new Vector2(560f, 54f), BgDark);
            promptTxt = MakeLabel("PromptTxt", promptPanel, Vector2.zero, Vector2.one, new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(-20f, 0f), 22, TextAnchor.MiddleCenter, Gold);
            promptPanel.gameObject.SetActive(false);

            toastTxt = MakeLabel("Toast", hudPanel, new Vector2(0.5f, 1f), new Vector2(0.5f, 1f), new Vector2(0.5f, 1f), new Vector2(0f, -165f), new Vector2(960f, 48f), 25, TextAnchor.MiddleCenter, Gold);
            toastTxt.gameObject.SetActive(false);
        }

        private void BuildDialoguePanel()
        {
            dialoguePanel = MakePanel("DialoguePanel", transform, new Vector2(0.5f, 0f), new Vector2(0.5f, 0f), new Vector2(0.5f, 0f), new Vector2(0f, 36f), new Vector2(1180f, 320f), BgDark);
            dlgSpeakerTxt = MakeLabel("Speaker", dialoguePanel, new Vector2(0f, 1f), new Vector2(0f, 1f), new Vector2(0f, 1f), new Vector2(28f, -18f), new Vector2(1100f, 38f), 26, TextAnchor.MiddleLeft, Gold);
            dlgBodyTxt = MakeLabel("Body", dialoguePanel, new Vector2(0f, 1f), new Vector2(1f, 1f), new Vector2(0.5f, 1f), new Vector2(0f, -64f), new Vector2(-56f, 108f), 24, TextAnchor.UpperLeft, Cream);
            dlgChoicesParent = MakePanel("Choices", dialoguePanel, new Vector2(0f, 0f), new Vector2(1f, 0f), new Vector2(0.5f, 0f), new Vector2(0f, 18f), new Vector2(-56f, 136f), Color.clear);
            dialoguePanel.gameObject.SetActive(false);
        }

        private void BuildModalPanel()
        {
            modalPanel = MakePanel("ModalOverlay", transform, Vector2.zero, Vector2.one, new Vector2(0.5f, 0.5f), Vector2.zero, Vector2.zero, new Color(0f, 0f, 0f, 0.72f));
            RectTransform box = MakePanel("ModalBox", modalPanel, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(1260f, 840f), BgDark);
            modalTitleTxt = MakeLabel("ModalTitle", box, new Vector2(0.5f, 1f), new Vector2(0.5f, 1f), new Vector2(0.5f, 1f), new Vector2(0f, -24f), new Vector2(1180f, 52f), 32, TextAnchor.MiddleCenter, Gold);
            modalBodyParent = MakePanel("ModalBody", box, Vector2.zero, Vector2.one, new Vector2(0.5f, 0.5f), new Vector2(0f, -12f), new Vector2(-60f, -160f), Color.clear);
            MakeButton("CloseBtn", box, new Vector2(1f, 1f), new Vector2(1f, 1f), new Vector2(1f, 1f), new Vector2(-24f, -22f), new Vector2(150f, 44f), new Color(0.28f, 0.14f, 0.12f, 1f), out modalCloseTxt, CloseModal);
            modalPanel.gameObject.SetActive(false);
        }

        // --------------------------------------------------------- state API
        public void HideAllScreens()
        {
            if (hubPanel != null) hubPanel.gameObject.SetActive(false);
            if (hudPanel != null) hudPanel.gameObject.SetActive(false);
            if (dialoguePanel != null) dialoguePanel.gameObject.SetActive(false);
            if (modalPanel != null) modalPanel.gameObject.SetActive(false);
            dialogueOpen = false;
        }

        public void ShowPrologueMode()
        {
            HideAllScreens();
            cornerBar.gameObject.SetActive(true);
            RefreshLanguageLabels();
        }

        public void ShowHubMode()
        {
            HideAllScreens();
            cornerBar.gameObject.SetActive(true);
            hubPanel.gameObject.SetActive(true);
            RefreshHub();
        }

        public void ShowChapterMode(string titleFr, string titleAr)
        {
            HideAllScreens();
            cornerBar.gameObject.SetActive(true);
            hudPanel.gameObject.SetActive(true);
            hudChapterTxt.text = GameLocalization.Tr(titleFr, titleAr);
            SetObjective("", "");
            SetCluesText("", "");
            ShowPrompt(null, null);
            RefreshLanguageLabels();
        }

        public void SetObjective(string fr, string ar)
        {
            if (hudObjectiveTxt != null)
                hudObjectiveTxt.text = GameLocalization.Tr(fr, ar);
        }

        public void SetCluesText(string fr, string ar)
        {
            if (hudCluesTxt != null)
                hudCluesTxt.text = GameLocalization.Tr(fr, ar);
        }

        public void ShowPrompt(string fr, string ar)
        {
            if (promptPanel == null) return;
            bool on = !string.IsNullOrEmpty(fr);
            promptPanel.gameObject.SetActive(on);
            if (on) promptTxt.text = GameLocalization.Tr(fr, ar);
        }

        public void ShowToast(string fr, string ar, float duration = 3.2f)
        {
            if (toastTxt == null) return;
            toastTxt.text = GameLocalization.Tr(fr, ar);
            toastTxt.gameObject.SetActive(true);
            toastHideAt = Time.time + duration;
        }

        public void ShowDialogue(string speakerFr, string speakerAr, string bodyFr, string bodyAr, params DialogueChoice[] choices)
        {
            if (dialoguePanel == null) return;
            dialogueOpen = true;
            dialoguePanel.gameObject.SetActive(true);
            dlgSpeakerTxt.text = GameLocalization.Tr(speakerFr, speakerAr);
            dlgBodyTxt.text = GameLocalization.Tr(bodyFr, bodyAr);

            ClearChildren(dlgChoicesParent);
            if (choices != null && choices.Length > 0)
            {
                for (int i = 0; i < choices.Length; i++)
                {
                    DialogueChoice ch = choices[i];
                    float y = 90f - i * 44f;
                    MakeButton("Choice_" + i, dlgChoicesParent, new Vector2(0.5f, 0f), new Vector2(0.5f, 0f), new Vector2(0.5f, 0f),
                        new Vector2(0f, y), new Vector2(1080f, 38f), BgCard, out Text lbl, () =>
                        {
                            HideDialogue();
                            ch.OnSelected?.Invoke();
                        });
                    lbl.text = GameLocalization.Tr(ch.LabelFr, ch.LabelAr);
                }
            }
            else
            {
                MakeButton("Choice_Ok", dlgChoicesParent, new Vector2(0.5f, 0f), new Vector2(0.5f, 0f), new Vector2(0.5f, 0f),
                    new Vector2(0f, 16f), new Vector2(320f, 42f), new Color(0.24f, 0.16f, 0.08f, 1f), out Text lbl, HideDialogue);
                lbl.text = GameLocalization.Tr("Continuer", "متابعة");
            }
        }

        public void HideDialogue()
        {
            dialogueOpen = false;
            if (dialoguePanel != null) dialoguePanel.gameObject.SetActive(false);
        }

        public void RefreshLanguageLabels()
        {
            if (cornerLangTxt != null)
                cornerLangTxt.text = GameLocalization.IsArabic ? "Français" : ArabicShaper.Shape("العربية");
            if (cornerMenuTxt != null)
                cornerMenuTxt.text = GameLocalization.Tr("Carte de Tunisie [M]", "خريطة تونس [M]");
            if (hudHintBtnTxt != null)
                hudHintBtnTxt.text = GameLocalization.Tr("Aide Flamme [H]", "مساعدة الشعلة [H]");
            if (hudNotebookBtnTxt != null)
                hudNotebookBtnTxt.text = GameLocalization.Tr("Carnet [C]", "دفتر الذاكرة [C]");
            if (hudBackBtnTxt != null)
                hudBackBtnTxt.text = GameLocalization.Tr("Carte [M]", "الخريطة [M]");
            if (modalCloseTxt != null)
                modalCloseTxt.text = GameLocalization.Tr("Fermer", "إغلاق");

            if (hubPanel != null && hubPanel.gameObject.activeSelf) RefreshHub();
        }

        // ------------------------------------------------------------- Hub UI
        public void RefreshHub()
        {
            hubTitleTxt.text = GameLocalization.Tr("Le Feu d'Élyssa", "شعلة عليسة");

            int pct = SaveManager.GetLightPercentage();
            hubLightTxt.text = GameLocalization.Tr($"Lumière de la Tunisie : {pct}%", $"نور تونس: {pct}%");
            hubLightBarFill.anchorMax = new Vector2(pct / 100f, 1f);

            hubCapeTxt.text = GameLocalization.Tr("Cape mosaïque de l'enfant :", "رداء الفسيفساء:");
            Color[] colors =
            {
                new Color(0.86f, 0.56f, 0.22f, 1f),
                new Color(0.85f, 0.78f, 0.52f, 1f),
                new Color(0.22f, 0.62f, 0.36f, 1f),
                new Color(0.95f, 0.78f, 0.32f, 1f)
            };
            bool[] done =
            {
                SaveManager.Data.kairouanCompleted,
                SaveManager.Data.tunisCompleted,
                SaveManager.Data.andalousCompleted,
                SaveManager.Data.tozeurCompleted
            };
            for (int i = 0; i < capePatchImages.Count && i < 4; i++)
                capePatchImages[i].color = done[i] ? colors[i] : new Color(0.18f, 0.16f, 0.18f, 0.7f);

            SetLabelByName(hubPanel, "Label_Carnet", GameLocalization.Tr("Carnet de mémoire [C]", "دفتر الذاكرة [C]"));
            SetLabelByName(hubPanel, "Label_Trophies", GameLocalization.Tr("Succès & Souvenirs", "الإنجازات والتذكارات"));
            SetLabelByName(hubPanel, "Label_Settings", GameLocalization.Tr("Réglages (FR / العربية)", "الإعدادات"));
            SetLabelByName(hubPanel, "Label_Prologue", GameLocalization.Tr("Rejouer le Prologue (Carthage)", "إعادة المقدمة (قرطاج)"));

            // Populate chapters
            ClearChildren(regionListParent);
            AddRegionCard(0, ChapterId.Kairouan,
                "Ch. 4 — Kairouan · Okba ibn Nafi (VIIe s.)", "القيروان · عقبة بن نافع",
                "Trouver le repère et bâtir la cité dans le désert", "البحث عن المعلم وتأسيس المدينة");
            AddRegionCard(1, ChapterId.Tunis,
                "Ch. 5 — Tunis · Ibn Khaldoun (XIVe s.)", "تونس · ابن خلدون",
                "Énigmes : relier causes et événements (La Muqaddima)", "ألغاز: ربط الأسباب بالنتائج");
            AddRegionCard(2, ChapterId.Andalous,
                "Ch. 6 — Cap Bon & Testour · Les Andalous (XVIIe s.)", "الوطن القبلي وتستور · الأندلسيون",
                "Faire circuler l'eau pour irriguer les jardins", "توجيه المياه لري البساتين");
            AddRegionCard(3, ChapterId.Tozeur,
                "Ch. 7 — Tozeur · Abou el Kacem Chebbi (XXe s.)", "توزر · أبو القاسم الشابي",
                "Composer un vers poétique sous le ciel de l'oasis", "نظم بيت شعري تحت سماء الواحة");
            AddRegionCard(4, ChapterId.ByrsaFinale,
                "Le Dernier Voyage — Colline de Byrsa · Élyssa", "الرحلة الأخيرة — هضبة بيرصة",
                "Offrir les 4 souvenirs et déposer la flamme éternelle", "تقديم التذكارات ووضع الشعلة في المصباح الكبير");

            // Future roadmap banner (GDD §7)
            Text future = MakeLabel("FutureNote", regionListParent, new Vector2(0.5f, 0f), new Vector2(0.5f, 0f), new Vector2(0.5f, 0f),
                new Vector2(0f, 12f), new Vector2(490f, 62f), 17, TextAnchor.MiddleCenter, Muted);
            future.text = GameLocalization.Tr(
                "Extensions prévues (GDD) : Hannibal (Ch.1), Dougga (Ch.2), El Jem/Sousse/Mahdia (Ch.3), Jerba & Sud (Ch.8)",
                "مراحل مستقبلية: حنبعل، دقة، الجم وسوسة، جربة والجنوب");
        }

        private void AddRegionCard(int index, ChapterId id, string titleFr, string titleAr, string subFr, string subAr)
        {
            RegionState st = SaveManager.GetRegionState(id);
            float y = -20f - index * 142f;
            Color bg = st == RegionState.Completed
                ? new Color(0.16f, 0.22f, 0.14f, 0.94f)
                : (st == RegionState.Lit ? new Color(0.22f, 0.16f, 0.09f, 0.94f) : new Color(0.12f, 0.11f, 0.13f, 0.72f));

            RectTransform card = MakePanel("Card_" + id, regionListParent, new Vector2(0.5f, 1f), new Vector2(0.5f, 1f), new Vector2(0.5f, 1f),
                new Vector2(0f, y), new Vector2(500f, 124f), bg);

            string badgeFr = st == RegionState.Completed ? "[Lampe allumée ✓]" : (st == RegionState.Lit ? "[Éclairée — Jouer ▶]" : "[Verrouillée 🔒]");
            string badgeAr = st == RegionState.Completed ? "[مضاءة ✓]" : (st == RegionState.Lit ? "[متاحة ▶]" : "[مقفلة 🔒]");

            Text t1 = MakeLabel("T", card, new Vector2(0f, 1f), new Vector2(1f, 1f), new Vector2(0.5f, 1f), new Vector2(0f, -12f), new Vector2(-28f, 34f), 21, TextAnchor.MiddleLeft, Gold);
            t1.text = GameLocalization.Tr(titleFr, titleAr);

            Text t2 = MakeLabel("S", card, new Vector2(0f, 1f), new Vector2(1f, 1f), new Vector2(0.5f, 1f), new Vector2(0f, -50f), new Vector2(-28f, 32f), 18, TextAnchor.MiddleLeft, Cream);
            t2.text = GameLocalization.Tr(subFr, subAr);

            Text t3 = MakeLabel("B", card, new Vector2(0f, 0f), new Vector2(1f, 0f), new Vector2(0.5f, 0f), new Vector2(0f, 10f), new Vector2(-28f, 28f), 18, TextAnchor.MiddleRight, st == RegionState.Completed ? new Color(0.6f, 0.95f, 0.6f) : Gold);
            t3.text = GameLocalization.Tr(badgeFr, badgeAr);

            var btn = card.gameObject.AddComponent<Button>();
            btn.interactable = st != RegionState.Locked;
            btn.onClick.AddListener(() => director.StartChapter(id));
        }

        // ------------------------------------------------------------- Modals
        public void OpenModal(string titleFr, string titleAr, Action<RectTransform> buildContent, Action onClose = null)
        {
            if (modalPanel == null) return;
            onModalClose = onClose;
            modalTitleTxt.text = GameLocalization.Tr(titleFr, titleAr);
            ClearChildren(modalBodyParent);
            buildContent?.Invoke(modalBodyParent);
            modalPanel.gameObject.SetActive(true);
            RefreshLanguageLabels();
        }

        public void CloseModal()
        {
            if (modalPanel != null) modalPanel.gameObject.SetActive(false);
            onModalClose?.Invoke();
            onModalClose = null;
        }

        public void OpenNotebookModal()
        {
            OpenModal("Carnet de mémoire", "دفتر الذاكرة", body =>
            {
                RectTransform nav = MakePanel("Nav", body, new Vector2(0f, 0.5f), new Vector2(0f, 0.5f), new Vector2(0f, 0.5f), new Vector2(0f, 0f), new Vector2(320f, 640f), BgCard);
                RectTransform detail = MakePanel("Detail", body, new Vector2(1f, 0.5f), new Vector2(1f, 0.5f), new Vector2(1f, 0.5f), new Vector2(0f, 0f), new Vector2(840f, 640f), BgCard);

                void ShowEntry(NotebookEntry entry)
                {
                    ClearChildren(detail);
                    bool unlocked = SaveManager.GetRegionState(entry.Chapter) != RegionState.Locked;
                    if (unlocked) SaveManager.MarkNotebookRead(entry.Id);

                    MakePanel("PortraitAccent", detail, new Vector2(0f, 1f), new Vector2(0f, 1f), new Vector2(0f, 1f), new Vector2(28f, -28f), new Vector2(86f, 86f), entry.AccentColor);
                    Text h = MakeLabel("Head", detail, new Vector2(0f, 1f), new Vector2(1f, 1f), new Vector2(0.5f, 1f), new Vector2(56f, -26f), new Vector2(-150f, 42f), 26, TextAnchor.MiddleLeft, Gold);
                    h.text = GameLocalization.Tr(entry.TitleFr, entry.TitleAr);

                    Text per = MakeLabel("Period", detail, new Vector2(0f, 1f), new Vector2(1f, 1f), new Vector2(0.5f, 1f), new Vector2(56f, -72f), new Vector2(-150f, 34f), 20, TextAnchor.MiddleLeft, Muted);
                    per.text = GameLocalization.Tr($"{entry.PeriodFr} · {entry.RegionFr}", $"{entry.PeriodAr} · {entry.RegionAr}");

                    Text sum = MakeLabel("Summary", detail, new Vector2(0.5f, 1f), new Vector2(0.5f, 1f), new Vector2(0.5f, 1f), new Vector2(0f, -140f), new Vector2(780f, 240f), 22, TextAnchor.UpperLeft, Cream);
                    sum.horizontalOverflow = HorizontalWrapMode.Wrap;
                    sum.text = unlocked
                        ? GameLocalization.Tr(entry.SummaryFr, entry.SummaryAr)
                        : GameLocalization.Tr("Explorez d'abord cette région depuis la carte pour révéler sa fiche complète.", "اكتشف هذه الجهة أولاً لفتح صفحتها.");

                    Text place = MakeLabel("Place", detail, new Vector2(0.5f, 0f), new Vector2(0.5f, 0f), new Vector2(0.5f, 0f), new Vector2(0f, 118f), new Vector2(780f, 110f), 20, TextAnchor.UpperLeft, Gold);
                    place.horizontalOverflow = HorizontalWrapMode.Wrap;
                    place.text = unlocked ? GameLocalization.Tr(entry.RealPlaceFr, entry.RealPlaceAr) : "";

                    bool hasSouv = SaveManager.HasSouvenir(entry.Chapter);
                    Text souv = MakeLabel("Souvenir", detail, new Vector2(0.5f, 0f), new Vector2(0.5f, 0f), new Vector2(0.5f, 0f), new Vector2(0f, 36f), new Vector2(780f, 54f), 21, TextAnchor.MiddleLeft, hasSouv ? new Color(0.65f, 0.95f, 0.65f) : Muted);
                    souv.text = GameLocalization.Tr(
                        $"Objet-souvenir : {entry.SouvenirFr} " + (hasSouv ? "(Collecté ✓)" : "(À découvrir)"),
                        $"التذكار: {entry.SouvenirAr}");
                }

                for (int i = 0; i < GameLocalization.NotebookEntries.Count; i++)
                {
                    NotebookEntry e = GameLocalization.NotebookEntries[i];
                    MakeButton("Tab_" + i, nav, new Vector2(0.5f, 1f), new Vector2(0.5f, 1f), new Vector2(0.5f, 1f),
                        new Vector2(0f, -24f - i * 84f), new Vector2(290f, 68f), new Color(0.18f, 0.14f, 0.13f, 1f), out Text lbl, () => ShowEntry(e));
                    lbl.fontSize = 18;
                    lbl.text = GameLocalization.Tr(e.RegionFr, e.RegionAr);
                }

                ShowEntry(GameLocalization.NotebookEntries[0]);
            });
        }

        public void OpenAchievementsModal()
        {
            OpenModal("Succès légers & Objets-souvenirs", "الإنجازات والتذكارات", body =>
            {
                GameSaveData d = SaveManager.Data;
                bool readAll = d.notebookReadIds.Count >= GameLocalization.NotebookEntries.Count;
                bool anyAllClues = d.allCluesChapters.Count > 0;
                bool anyNoHint = d.noHintChapters.Count > 0;
                bool mapDone = SaveManager.AreAllMainRegionsCompleted() && d.byrsaCompleted;

                var lines = new (string fr, string ar, bool ok)[]
                {
                    ("Lecteur curieux : Lire toutes les fiches du Carnet de mémoire", "قراءة جميع صفحات دفتر الذاكرة", readAll),
                    ("Œil attentif : Trouver tous les indices d'une région", "العثور على جميع الدلائل في جهة", anyAllClues),
                    ("Cœur serein : Terminer un chapitre sans aide de la flamme", "إنهاء فصل دون مساعدة الشعلة", anyNoHint),
                    ("Gardien du feu : Allumer toutes les lampes et la Grande Lampe de Byrsa", "إضاءة كل المصابيح ومصباح بيرصة الكبير", mapDone)
                };

                for (int i = 0; i < lines.Length; i++)
                {
                    var item = lines[i];
                    RectTransform row = MakePanel("Ach_" + i, body, new Vector2(0.5f, 1f), new Vector2(0.5f, 1f), new Vector2(0.5f, 1f),
                        new Vector2(0f, -40f - i * 110f), new Vector2(1060f, 84f), item.ok ? new Color(0.15f, 0.25f, 0.16f, 0.95f) : BgCard);
                    Text t = MakeLabel("T", row, Vector2.zero, Vector2.one, new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(-40f, 0f), 22, TextAnchor.MiddleLeft, item.ok ? new Color(0.7f, 1f, 0.7f) : Cream);
                    t.text = (item.ok ? "★ " : "○ ") + GameLocalization.Tr(item.fr, item.ar);
                }
            });
        }

        public void OpenSettingsModal()
        {
            OpenModal("Réglages", "الإعدادات", body =>
            {
                MakeButton("LangToggle", body, new Vector2(0.5f, 1f), new Vector2(0.5f, 1f), new Vector2(0.5f, 1f),
                    new Vector2(0f, -60f), new Vector2(540f, 64f), BgCard, out Text langTxt, () =>
                    {
                        director.ToggleLanguage();
                        CloseModal();
                        OpenSettingsModal();
                    });
                langTxt.text = GameLocalization.Tr("Langue : Français (passer en العربية)", "اللغة: العربية (التبديل إلى الفرنسية)");

                MakeButton("UnlockAllDebug", body, new Vector2(0.5f, 1f), new Vector2(0.5f, 1f), new Vector2(0.5f, 1f),
                    new Vector2(0f, -155f), new Vector2(540f, 64f), new Color(0.20f, 0.16f, 0.10f, 1f), out Text unlockTxt, () =>
                    {
                        SaveManager.MarkPrologueCompleted();
                        RefreshHub();
                        CloseModal();
                    });
                unlockTxt.text = GameLocalization.Tr("Débloquer la carte immédiatement (Test)", "فتح الخريطة فوراً");

                MakeButton("ResetSave", body, new Vector2(0.5f, 1f), new Vector2(0.5f, 1f), new Vector2(0.5f, 1f),
                    new Vector2(0f, -250f), new Vector2(540f, 64f), new Color(0.32f, 0.12f, 0.12f, 1f), out Text resetTxt, () =>
                    {
                        SaveManager.ResetAll();
                        RefreshHub();
                        CloseModal();
                    });
                resetTxt.text = GameLocalization.Tr("Réinitialiser la progression", "إعادة ضبط التقدم");

                Text info = MakeLabel("SavePath", body, new Vector2(0.5f, 0f), new Vector2(0.5f, 0f), new Vector2(0.5f, 0f),
                    new Vector2(0f, 40f), new Vector2(1060f, 60f), 18, TextAnchor.MiddleCenter, Muted);
                info.text = "JSON : " + SaveManager.SavePath;
            });
        }

        // ------------------------------------------------------------- helpers
        public RectTransform MakePanel(string name, Transform parent, Vector2 aMin, Vector2 aMax, Vector2 pivot, Vector2 pos, Vector2 size, Color color)
        {
            RectTransform rt = UiRoot.MakeRect(name, parent, aMin, aMax, pivot, pos, size);
            var img = rt.gameObject.AddComponent<Image>();
            img.color = color;
            img.raycastTarget = color.a > 0.01f;
            return rt;
        }

        public Text MakeLabel(string name, Transform parent, Vector2 aMin, Vector2 aMax, Vector2 pivot, Vector2 pos, Vector2 size, int fontSize, TextAnchor align, Color color)
        {
            RectTransform rt = UiRoot.MakeRect(name, parent, aMin, aMax, pivot, pos, size);
            var t = rt.gameObject.AddComponent<Text>();
            t.font = font;
            t.fontSize = fontSize;
            t.alignment = align;
            t.color = color;
            t.horizontalOverflow = HorizontalWrapMode.Wrap;
            t.verticalOverflow = VerticalWrapMode.Overflow;
            t.raycastTarget = false;
            return t;
        }

        public Button MakeButton(string name, Transform parent, Vector2 aMin, Vector2 aMax, Vector2 pivot, Vector2 pos, Vector2 size, Color bgColor, out Text label, Action onClick)
        {
            RectTransform rt = MakePanel(name, parent, aMin, aMax, pivot, pos, size, bgColor);
            var btn = rt.gameObject.AddComponent<Button>();
            ColorBlock cb = btn.colors;
            cb.normalColor = Color.white;
            cb.highlightedColor = new Color(1.18f, 1.12f, 1.0f, 1f);
            cb.pressedColor = new Color(0.85f, 0.78f, 0.7f, 1f);
            btn.colors = cb;
            btn.onClick.AddListener(() => onClick?.Invoke());

            label = MakeLabel("Text", rt, Vector2.zero, Vector2.one, new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(-16f, 0f), 21, TextAnchor.MiddleCenter, Cream);
            return btn;
        }

        public static void ClearChildren(Transform parent)
        {
            if (parent == null) return;
            for (int i = parent.childCount - 1; i >= 0; i--)
                Destroy(parent.GetChild(i).gameObject);
        }

        private static void SetLabelByName(Transform root, string labelName, string text)
        {
            foreach (Text t in root.GetComponentsInChildren<Text>(true))
            {
                if (t.name == labelName) { t.text = text; return; }
            }
        }

        private void Update()
        {
            if (toastTxt != null && toastTxt.gameObject.activeSelf && Time.time > toastHideAt)
                toastTxt.gameObject.SetActive(false);
        }
    }
}
