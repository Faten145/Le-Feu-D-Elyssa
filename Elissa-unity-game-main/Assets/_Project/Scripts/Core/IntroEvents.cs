using System;
using UnityEngine;

namespace Tunisie.Intro
{
    /// <summary>
    /// Événements statiques entre phases. Aucune référence directe entre scènes :
    /// une scène suivante s'abonne simplement à <see cref="SceneComplete"/>.
    /// Les abonnés sont remis à zéro au lancement du Play (compatible avec
    /// "Enter Play Mode Options" sans rechargement de domaine).
    /// Un abonné qui lève une exception n'empêche pas les autres d'être appelés.
    /// </summary>
    public static class IntroEvents
    {
        public static event Action<IntroPhase> PhaseChanged;
        public static event Action BoatArrived;
        public static event Action ItemsGiven;
        public static event Action StripReady;
        public static event Action TraceCompleted;
        public static event Action MapFilled;
        public static event Action SceneComplete;

        public static void RaisePhaseChanged(IntroPhase phase)
        {
            Action<IntroPhase> handlers = PhaseChanged;
            if (handlers == null) return;
            foreach (Delegate d in handlers.GetInvocationList())
            {
                try { ((Action<IntroPhase>)d)(phase); }
                catch (Exception e) { Debug.LogException(e); }
            }
        }

        public static void RaiseBoatArrived() => Invoke(BoatArrived, nameof(BoatArrived));
        public static void RaiseItemsGiven() => Invoke(ItemsGiven, nameof(ItemsGiven));
        public static void RaiseStripReady() => Invoke(StripReady, nameof(StripReady));
        public static void RaiseTraceCompleted() => Invoke(TraceCompleted, nameof(TraceCompleted));
        public static void RaiseMapFilled() => Invoke(MapFilled, nameof(MapFilled));
        public static void RaiseSceneComplete() => Invoke(SceneComplete, nameof(SceneComplete));

        private static void Invoke(Action handlers, string name)
        {
            Debug.Log($"[Intro] Événement : {name}");
            if (handlers == null) return;
            foreach (Delegate d in handlers.GetInvocationList())
            {
                try { ((Action)d)(); }
                catch (Exception e) { Debug.LogException(e); }
            }
        }

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        private static void ResetStatics()
        {
            PhaseChanged = null;
            BoatArrived = null;
            ItemsGiven = null;
            StripReady = null;
            TraceCompleted = null;
            MapFilled = null;
            SceneComplete = null;
        }
    }
}
