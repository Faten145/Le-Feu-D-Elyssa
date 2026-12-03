using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;

namespace Tunisie.Intro
{
    /// <summary>
    /// Volume global de post-traitement créé par script : Tonemapping (ACES),
    /// Bloom, Color Adjustments, Vignette, Split Toning (étalonnage chaud/froid).
    /// Pulse() servira au "battement lumineux" de la phase D.
    /// </summary>
    [DisallowMultipleComponent]
    public sealed class PostFxController : MonoBehaviour
    {
        private PostSettings s;
        private Volume volume;
        private VolumeProfile profile;
        private Bloom bloom;
        private ColorAdjustments colorAdjust;
        private Vignette vignette;
        private SplitToning split;
        private float pulse;     // 0..1, décroît
        private float pulseDecay = 1.5f;

        public Volume Volume => volume;

        public static PostFxController Create(Transform parent, PostSettings settings)
        {
            var go = new GameObject("PostFX Volume");
            go.transform.SetParent(parent, false);
            var ctrl = go.AddComponent<PostFxController>();
            ctrl.s = settings ?? new PostSettings();

            ctrl.volume = go.AddComponent<Volume>();
            ctrl.volume.isGlobal = true;
            ctrl.volume.priority = 100f; // passe devant un éventuel "Global Volume" de la scène
            ctrl.volume.weight = 1f;

            ctrl.profile = ScriptableObject.CreateInstance<VolumeProfile>();
            ctrl.profile.name = "Intro PostFX (runtime)";

            Tonemapping tonemapping = ctrl.profile.Add<Tonemapping>(true);
            tonemapping.mode.Override(TonemappingMode.ACES);

            ctrl.bloom = ctrl.profile.Add<Bloom>(true);
            ctrl.colorAdjust = ctrl.profile.Add<ColorAdjustments>(true);
            ctrl.vignette = ctrl.profile.Add<Vignette>(true);
            ctrl.split = ctrl.profile.Add<SplitToning>(true);

            ctrl.volume.sharedProfile = ctrl.profile;
            ctrl.Apply();
            return ctrl;
        }

        /// <summary>Flash lumineux bref (0..1), décroissance en secondes.</summary>
        public void Pulse(float strength = 1f, float decaySeconds = 0.7f)
        {
            pulse = Mathf.Max(pulse, Mathf.Clamp01(strength));
            pulseDecay = 1f / Mathf.Max(0.05f, decaySeconds);
        }

        private void Update()
        {
            if (pulse > 0f)
            {
                pulse = Mathf.Max(0f, pulse - Time.deltaTime * pulseDecay);
                Apply();
            }
            else if (s != null && s.liveUpdate)
            {
                Apply();
            }
        }

        public void Apply()
        {
            if (s == null || profile == null) return;
            float p = pulse * pulse;
            bloom.intensity.Override(s.bloomIntensity + p * 4f);
            bloom.threshold.Override(s.bloomThreshold);
            bloom.scatter.Override(s.bloomScatter);
            bloom.tint.Override(s.bloomTint);
            colorAdjust.postExposure.Override(s.postExposure + p * 1.2f);
            colorAdjust.contrast.Override(s.contrast);
            colorAdjust.saturation.Override(s.saturation);
            colorAdjust.colorFilter.Override(s.colorFilter);
            vignette.intensity.Override(s.vignetteIntensity);
            vignette.smoothness.Override(s.vignetteSmoothness);
            vignette.color.Override(Color.black);
            split.shadows.Override(s.splitShadows);
            split.highlights.Override(s.splitHighlights);
            split.balance.Override(s.splitBalance);
        }

        private void OnDestroy()
        {
            if (profile != null) Destroy(profile);
        }
    }
}
