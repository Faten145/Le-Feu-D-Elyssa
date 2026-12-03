using System;
using System.Collections;
using System.Collections.Generic;
using UnityEngine;

namespace Tunisie.Intro
{
    /// <summary>
    /// Machine à états de la scène : Arrivee → Transmission → Decoupe → Trace
    /// → ZoomOut → Remplissage → Fini. Chaque phase est un IntroPhaseRunner
    /// enregistré ; une phase absente (lot pas encore livré) est sautée.
    /// À la fin : pause, puis IntroEvents.SceneComplete.
    /// </summary>
    [DisallowMultipleComponent]
    public sealed class IntroFlowController : MonoBehaviour
    {
        private readonly Dictionary<IntroPhase, IntroPhaseRunner> runners = new Dictionary<IntroPhase, IntroPhaseRunner>();
        private IntroContext ctx;
        private Coroutine routine;
        private IntroPhaseRunner active;
        private float phaseStartTime;

        public IntroPhase CurrentPhase { get; private set; } = IntroPhase.Arrivee;
        public float PhaseElapsed => Time.time - phaseStartTime;
        public bool IsFinished { get; private set; }
        public bool IsRunning => routine != null;

        public void Initialize(IntroContext context, IEnumerable<IntroPhaseRunner> list)
        {
            ctx = context;
            runners.Clear();
            if (list == null) return;
            foreach (IntroPhaseRunner r in list) Register(r);
        }

        public void Register(IntroPhaseRunner runner)
        {
            if (runner == null) return;
            if (runners.ContainsKey(runner.Phase))
                Debug.LogWarning($"[Intro] Phase {runner.Phase} déjà enregistrée : remplacée par {runner.GetType().Name}.");
            runners[runner.Phase] = runner;
        }

        public bool HasRunner(IntroPhase phase) => runners.TryGetValue(phase, out IntroPhaseRunner r) && r != null;

        public void StartFlow(IntroPhase from)
        {
            if (ctx == null)
            {
                Debug.LogError("[Intro] IntroFlowController non initialisé.");
                return;
            }
            StopFlow();
            routine = StartCoroutine(RunFrom(from));
        }

        /// <summary>Saut debug : remet à zéro les phases suivantes, applique la fin des précédentes.</summary>
        public void JumpTo(IntroPhase target)
        {
            if (ctx == null) return;
            StopFlow();
            for (int i = (int)IntroPhase.Fini; i >= (int)target; i--) CallRunner((IntroPhase)i, r => r.ResetState(ctx));
            for (int i = 0; i < (int)target; i++) CallRunner((IntroPhase)i, r => r.ApplyEndState(ctx));
            Debug.Log($"[Intro] Saut vers la phase {target}.");
            StartFlow(target);
        }

        private void StopFlow()
        {
            if (routine != null)
            {
                StopCoroutine(routine);
                routine = null;
            }
            if (active != null)
            {
                IntroPhaseRunner r = active;
                active = null;
                try { r.Abort(ctx); }
                catch (Exception e) { Debug.LogException(e); }
            }
            IsFinished = false;
        }

        private void CallRunner(IntroPhase phase, Action<IntroPhaseRunner> call)
        {
            if (!runners.TryGetValue(phase, out IntroPhaseRunner r) || r == null) return;
            try { call(r); }
            catch (Exception e) { Debug.LogException(e); }
        }

        private void EnterPhase(IntroPhase phase)
        {
            CurrentPhase = phase;
            phaseStartTime = Time.time;
            Debug.Log($"[Intro] Phase : {phase}");
            IntroEvents.RaisePhaseChanged(phase);
        }

        private IEnumerator RunFrom(IntroPhase start)
        {
            for (int i = (int)start; i < (int)IntroPhase.Fini; i++)
            {
                IntroPhase phase = (IntroPhase)i;
                EnterPhase(phase);

                if (runners.TryGetValue(phase, out IntroPhaseRunner runner) && runner != null)
                {
                    active = runner;
                    IEnumerator e = null;
                    try { e = runner.Run(ctx); }
                    catch (Exception ex) { Debug.LogException(ex); }

                    // On pompe l'itérateur nous-mêmes : une exception dans une
                    // phase est journalisée et le flux continue (pas de blocage).
                    while (e != null)
                    {
                        object current = null;
                        bool hasNext;
                        try
                        {
                            hasNext = e.MoveNext();
                            if (hasNext) current = e.Current;
                        }
                        catch (Exception ex)
                        {
                            Debug.LogException(ex);
                            hasNext = false;
                        }
                        if (!hasNext) break;
                        yield return current;
                    }
                    active = null;
                }
                else
                {
                    Debug.Log($"[Intro] Phase {phase} pas encore implémentée dans ce lot : ignorée.");
                    yield return null;
                }
            }

            EnterPhase(IntroPhase.Fini);
            float pause = ctx.Settings != null && ctx.Settings.flow != null ? ctx.Settings.flow.endPause : 1f;
            yield return new WaitForSeconds(Mathf.Max(0f, pause));
            IsFinished = true;
            routine = null;
            IntroEvents.RaiseSceneComplete();
        }
    }
}
