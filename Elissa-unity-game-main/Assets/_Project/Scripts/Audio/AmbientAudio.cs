using UnityEngine;

namespace Tunisie.Intro
{
    /// <summary>
    /// Sons d'ambiance + effets. Chaque son a un slot AudioClip dans
    /// IntroSettings.audio ; s'il est vide, le son synthétisé fourni
    /// (Resources/Audio/*.wav) est utilisé.
    /// </summary>
    [DisallowMultipleComponent]
    public sealed class AmbientAudio : MonoBehaviour
    {
        private AudioSlots s;
        private AudioSource sea;
        private AudioSource wind;
        private AudioSource sfx;

        public AudioClip WoodCreak { get; private set; }
        public AudioClip Heartbeat { get; private set; }
        public AudioClip FlameIgnite { get; private set; }
        public AudioClip FlameLoop { get; private set; }

        public static AmbientAudio Create(Transform parent, AudioSlots slots)
        {
            var go = new GameObject("Audio");
            go.transform.SetParent(parent, false);
            var a = go.AddComponent<AmbientAudio>();
            a.s = slots ?? new AudioSlots();

            AudioClip seaClip = Pick(a.s.seaLoop, "Audio/sea_loop");
            AudioClip windClip = Pick(a.s.windLoop, "Audio/wind_loop");
            a.WoodCreak = Pick(a.s.woodCreak, "Audio/wood_creak");
            a.Heartbeat = Pick(a.s.heartbeat, "Audio/heartbeat");
            a.FlameIgnite = Pick(a.s.flameIgnite, "Audio/flame_ignite");
            a.FlameLoop = Pick(a.s.flameLoop, "Audio/flame_loop");

            a.sea = a.MakeSource("Mer", seaClip, a.s.seaVolume, true);
            a.wind = a.MakeSource("Vent", windClip, a.s.windVolume, true);
            a.sfx = a.MakeSource("Effets", null, a.s.sfxVolume, false);
            return a;
        }

        private static AudioClip Pick(AudioClip slot, string resourcePath)
        {
            if (slot != null) return slot;
            AudioClip c = Resources.Load<AudioClip>(resourcePath);
            if (c == null) Debug.LogWarning($"[Intro] Son introuvable : Resources/{resourcePath}.wav (le jeu continue sans).");
            return c;
        }

        private AudioSource MakeSource(string name, AudioClip clip, float volume, bool loop)
        {
            var go = new GameObject(name);
            go.transform.SetParent(transform, false);
            var src = go.AddComponent<AudioSource>();
            src.clip = clip;
            src.volume = volume;
            src.loop = loop;
            src.playOnAwake = false;
            src.spatialBlend = 0f; // 2D : ambiance
            if (loop && clip != null) src.Play();
            return src;
        }

        public void PlayOneShot(AudioClip clip, float volumeScale = 1f)
        {
            if (clip == null || sfx == null) return;
            sfx.PlayOneShot(clip, volumeScale);
        }

        /// <summary>Fondu du volume d'ambiance (0..1), ex. passage à la carte.</summary>
        public void SetAmbienceLevel(float k)
        {
            k = Mathf.Clamp01(k);
            if (sea != null) sea.volume = s.seaVolume * k;
            if (wind != null) wind.volume = s.windVolume * k;
        }
    }
}
