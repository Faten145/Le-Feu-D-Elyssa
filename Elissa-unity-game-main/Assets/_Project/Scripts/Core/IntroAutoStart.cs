using UnityEngine;

namespace Tunisie.Intro
{
    /// <summary>
    /// Test en un clic : dans l'éditeur, si la scène ouverte ne contient pas
    /// d'IntroBootstrap, il est créé automatiquement au Play.
    /// Désactivable : Tools > Tunisie > Lancer l'intro automatiquement au Play.
    /// Sans effet en build (la scène enregistrée contient déjà IntroBootstrap).
    /// </summary>
    public static class IntroAutoStart
    {
#if UNITY_EDITOR
        public const string PrefKey = "Tunisie.Intro.AutoStart";

        public static bool Enabled
        {
            get => UnityEditor.EditorPrefs.GetBool(PrefKey, true);
            set => UnityEditor.EditorPrefs.SetBool(PrefKey, value);
        }

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
        private static void AutoStart()
        {
            if (!Enabled) return;
            if (Object.FindAnyObjectByType<IntroBootstrap>() != null) return;
            Debug.Log("[Intro] Aucun IntroBootstrap dans la scène : création automatique (désactivable dans Tools > Tunisie).");
            var go = new GameObject("IntroBootstrap (auto)");
            go.AddComponent<IntroBootstrap>();
        }
#endif
    }
}
