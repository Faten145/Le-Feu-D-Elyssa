using System;
using Tunisie.Intro;
using UnityEngine;

namespace Tunisie.Game
{
    /// <summary>
    /// Chef d'orchestre global du jeu "Le Feu d'Élyssa" :
    /// Relie le Prologue (IntroBootstrap), le Hub Carte de Tunisie,
    /// les chapitres 3D jouables, la sauvegarde JSON, les raccourcis et la langue.
    /// </summary>
    [DisallowMultipleComponent]
    public sealed class GameDirector : MonoBehaviour
    {
        private enum GameMode { Prologue, Hub, Chapter }

        private IntroBootstrap introBootstrap;
        private MapHubController hub;
        private ChapterBase activeChapter;
        private GameObject chapterHost;
        private GameMode mode = GameMode.Prologue;

        public GameUI Ui { get; private set; }

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
        private static void AutoAttach()
        {
            if (FindAnyObjectByType<GameDirector>() != null) return;
            var go = new GameObject("[GameDirector]");
            DontDestroyOnLoad(go);
            go.AddComponent<GameDirector>();
        }

        private void Awake()
        {
            SaveManager.Load();
            Ui = GameUI.Create(this);
            IntroEvents.SceneComplete += OnPrologueComplete;
        }

        private void Start()
        {
            introBootstrap = FindAnyObjectByType<IntroBootstrap>();
            ApplyLanguageToIntro();

            if (SaveManager.Data.prologueCompleted)
            {
                // Si le joueur a déjà complété le prologue, ouvrir directement la carte Hub
                OpenHub();
            }
            else
            {
                Ui.ShowPrologueMode();
            }
        }

        private void OnDestroy()
        {
            IntroEvents.SceneComplete -= OnPrologueComplete;
        }

        private void OnPrologueComplete()
        {
            SaveManager.MarkPrologueCompleted();
            OpenHub();
            Ui.ShowToast(
                "La Tunisie est éclairée ! Choisis une région sur la carte.",
                "أُضيئت تونس! اختر جهة من الخريطة.");
        }

        public void ToggleLanguage()
        {
            GameLocalization.CurrentLanguage = GameLocalization.IsArabic
                ? GameLanguage.Francais
                : GameLanguage.Arabic;
            ApplyLanguageToIntro();
            Ui.RefreshLanguageLabels();
        }

        private void ApplyLanguageToIntro()
        {
            if (introBootstrap == null || introBootstrap.settings?.ui == null) return;
            introBootstrap.settings.ui.language = GameLocalization.IsArabic
                ? SubtitleLanguage.Arabic
                : SubtitleLanguage.Francais;
        }

        private void EnsureIntroContext()
        {
            if (introBootstrap == null) introBootstrap = FindAnyObjectByType<IntroBootstrap>();
            if (hub == null && introBootstrap?.Context != null)
            {
                var hGo = new GameObject("MapHubController");
                hGo.transform.SetParent(transform, false);
                hub = hGo.AddComponent<MapHubController>();
            }
        }

        public void StartPrologue()
        {
            EnsureIntroContext();
            CleanupActiveChapter();
            hub?.Exit();

            mode = GameMode.Prologue;
            SetPrologueWorldActive(true);
            Ui.ShowPrologueMode();

            if (introBootstrap?.Context?.Flow != null)
                introBootstrap.Context.Flow.JumpTo(IntroPhase.Arrivee);
        }

        public void OpenHub()
        {
            EnsureIntroContext();
            if (introBootstrap?.Context == null) return;

            CleanupActiveChapter();

            // Si le joueur passe le prologue manuellement, on garde la carte accessible
            if (!SaveManager.Data.prologueCompleted)
                SaveManager.MarkPrologueCompleted();

            if (introBootstrap.Context.Flow != null && introBootstrap.Context.Flow.IsRunning)
                introBootstrap.Context.Flow.JumpTo(IntroPhase.Fini);

            mode = GameMode.Hub;
            SetPrologueWorldActive(true);
            introBootstrap.Context.Cast?.ElissaAnim?.SetFadeImmediate(0f);
            if (introBootstrap.Context.Cast?.Child != null)
            {
                introBootstrap.Context.Cast.Child.SetCapeVisible(true);
                introBootstrap.Context.Cast.Child.SetCapeMosaic(
                    SaveManager.Data.kairouanCompleted,
                    SaveManager.Data.tunisCompleted,
                    SaveManager.Data.andalousCompleted,
                    SaveManager.Data.tozeurCompleted);
            }

            hub.Enter(introBootstrap.Context);
            Ui.ShowHubMode();
        }

        public void StartChapter(ChapterId id)
        {
            EnsureIntroContext();
            if (introBootstrap?.Context == null) return;

            if (id == ChapterId.PrologueCarthage)
            {
                StartPrologue();
                return;
            }

            if (SaveManager.GetRegionState(id) == RegionState.Locked)
            {
                Ui.ShowToast("Cette région est encore verrouillée.", "هذه الجهة ما زالت مقفلة.");
                return;
            }

            CleanupActiveChapter();
            hub?.Exit();
            SetPrologueWorldActive(false);

            mode = GameMode.Chapter;
            chapterHost = new GameObject("ActiveChapterHost");
            chapterHost.transform.SetParent(transform, false);

            switch (id)
            {
                case ChapterId.Kairouan:
                    activeChapter = chapterHost.AddComponent<ChapterKairouan>();
                    break;
                case ChapterId.Tunis:
                    activeChapter = chapterHost.AddComponent<ChapterTunis>();
                    break;
                case ChapterId.Andalous:
                    activeChapter = chapterHost.AddComponent<ChapterAndalous>();
                    break;
                case ChapterId.Tozeur:
                    activeChapter = chapterHost.AddComponent<ChapterTozeur>();
                    break;
                case ChapterId.ByrsaFinale:
                    activeChapter = chapterHost.AddComponent<ChapterByrsaFinale>();
                    break;
                default:
                    OpenHub();
                    return;
            }

            activeChapter.Begin(this, introBootstrap.Context);
        }

        public void TriggerFlameHint()
        {
            if (mode == GameMode.Chapter && activeChapter != null)
                activeChapter.OnFlameHintRequested();
        }

        private void CleanupActiveChapter()
        {
            if (activeChapter != null)
            {
                activeChapter.Cleanup();
                activeChapter = null;
            }
            if (chapterHost != null)
            {
                Destroy(chapterHost);
                chapterHost = null;
            }
        }

        private void SetPrologueWorldActive(bool active)
        {
            IntroContext ctx = introBootstrap?.Context;
            if (ctx == null) return;

            if (ctx.Ocean?.transform != null) ctx.Ocean.gameObject.SetActive(active);
            if (ctx.Beach?.Root != null) ctx.Beach.Root.gameObject.SetActive(active);
            if (ctx.BeachProps != null) ctx.BeachProps.gameObject.SetActive(active);
            if (ctx.Mist != null) ctx.Mist.gameObject.SetActive(active);
            if (ctx.Cast?.Boat?.Root != null) ctx.Cast.Boat.Root.gameObject.SetActive(active);
            if (ctx.Cast?.Elissa?.Root != null && !active) ctx.Cast.Elissa.Root.gameObject.SetActive(false);
            if (ctx.Cast?.Child?.Root != null) ctx.Cast.Child.Root.gameObject.SetActive(active);
            if (ctx.Cast?.Lantern != null) ctx.Cast.Lantern.gameObject.SetActive(active);
            if (ctx.Map?.Root != null) ctx.Map.Root.gameObject.SetActive(active && mode == GameMode.Hub);
            if (ctx.Details != null) ctx.Details.gameObject.SetActive(active && mode == GameMode.Hub);
            if (ctx.HideCutter != null && !active) ctx.HideCutter.SetVisible(false);
            if (ctx.Tracer != null && !active) ctx.Tracer.SetActive(false);
            if (ctx.Ui != null) ctx.Ui.gameObject.SetActive(active);
        }

        private void Update()
        {
            if (InputBridge.MenuDown)
            {
                if (Ui.IsModalOpen) Ui.CloseModal();
                else if (mode != GameMode.Hub) OpenHub();
            }
            if (InputBridge.NotebookDown && !Ui.IsDialogueOpen)
            {
                if (Ui.IsModalOpen) Ui.CloseModal();
                else Ui.OpenNotebookModal();
            }
            if (InputBridge.HintDown && mode == GameMode.Chapter && !Ui.BlocksGameplay)
            {
                TriggerFlameHint();
            }
        }
    }
}
