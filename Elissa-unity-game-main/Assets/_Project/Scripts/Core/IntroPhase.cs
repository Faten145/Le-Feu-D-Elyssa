using System.Collections;
using UnityEngine;

namespace Tunisie.Intro
{
    /// <summary>Phases de la scène d'ouverture, dans l'ordre de jeu.</summary>
    public enum IntroPhase
    {
        Arrivee = 0,
        Transmission = 1,
        Decoupe = 2,
        Trace = 3,
        ZoomOut = 4,
        Remplissage = 5,
        Fini = 6
    }

    /// <summary>
    /// Base d'une phase. Chaque phase est un composant indépendant enregistré
    /// auprès de <see cref="IntroFlowController"/> : ajouter une phase ou une
    /// scène future ne demande pas de modifier les autres.
    /// Run() peut renvoyer null, WaitForSeconds ou un petit IEnumerator
    /// imbriqué (exécuté par Unity) ; le contrôleur pompe l'itérateur principal
    /// lui-même : une exception est journalisée sans bloquer le flux.
    /// </summary>
    public abstract class IntroPhaseRunner : MonoBehaviour
    {
        public abstract IntroPhase Phase { get; }

        /// <summary>Déroulement de la phase (coroutine).</summary>
        public abstract IEnumerator Run(IntroContext ctx);

        /// <summary>Appelé si la phase est interrompue (saut debug).</summary>
        public virtual void Abort(IntroContext ctx) { }

        /// <summary>Remet le monde dans l'état d'avant la phase (saut en arrière).</summary>
        public virtual void ResetState(IntroContext ctx) { }

        /// <summary>Place instantanément le monde dans l'état de fin de phase (saut en avant).</summary>
        public virtual void ApplyEndState(IntroContext ctx) { }
    }
}
