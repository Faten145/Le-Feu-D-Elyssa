using UnityEngine;
using UnityEngine.Rendering;

namespace Tunisie.Intro
{
    /// <summary>
    /// Soleil (Directional Light), skybox procédural, ambiance, brouillard URP
    /// et variables globales des shaders (_TunisieSun*, _TunisieSky*...).
    /// Un multiplicateur "Darkness" (0..1) servira aux phases nocturnes (Lot 4).
    /// </summary>
    [DefaultExecutionOrder(-600)]
    [DisallowMultipleComponent]
    public sealed class SkyAndLighting : MonoBehaviour
    {
        private static readonly int IdSunDir = Shader.PropertyToID("_TunisieSunDir");
        private static readonly int IdSunColor = Shader.PropertyToID("_TunisieSunColor");
        private static readonly int IdAmbient = Shader.PropertyToID("_TunisieAmbient");
        private static readonly int IdZenith = Shader.PropertyToID("_TunisieSkyZenith");
        private static readonly int IdHorizon = Shader.PropertyToID("_TunisieSkyHorizon");
        private static readonly int IdHorizonAway = Shader.PropertyToID("_TunisieSkyHorizonAway");
        private static readonly int IdGlow =Shader.PropertyToID("_TunisieSkyGlow");
        private static readonly int IdGround = Shader.PropertyToID("_TunisieSkyGround");
        private static readonly int IdCloudColor = Shader.PropertyToID("_TunisieCloudColor");
        private static readonly int IdCloudParams = Shader.PropertyToID("_TunisieCloudParams");

        private SkySettings s;
        private Light sun;
        private Material skyMaterial;
        private float lastGiBrightness = -1f;

        public Light Sun => sun;
        public Material SkyMaterial => skyMaterial;
        /// <summary>Direction monde VERS le soleil.</summary>
        public Vector3 SunDirection => sun != null ? -sun.transform.forward : Vector3.up;
        /// <summary>1 = éclairage normal, 0 = nuit noire (sauf la flamme).</summary>
        public float Brightness { get; set; } = 1f;

        public static SkyAndLighting Create(Transform parent, SkySettings settings, ShaderSet shaders)
        {
            var go = new GameObject("Sky & Lighting");
            go.transform.SetParent(parent, false);
            var rig = go.AddComponent<SkyAndLighting>();
            rig.s = settings ?? new SkySettings();

            DisableOtherDirectionalLights();

            var sunGo = new GameObject("Soleil");
            sunGo.transform.SetParent(go.transform, false);
            rig.sun = sunGo.AddComponent<Light>();
            rig.sun.type = LightType.Directional;
            rig.sun.shadows = LightShadows.Soft;

            rig.skyMaterial = ShaderSet.CreateMaterial(shaders != null ? shaders.sky : null, ShaderSet.SkyName, "Sky (runtime)");
            rig.Apply();
            return rig;
        }

        private void Update()
        {
            if (s != null && s.liveUpdate) Apply();
        }

        public void Apply()
        {
            if (s == null || sun == null) return;
            float b = Mathf.Clamp01(Brightness);

            // Soleil : rotation telle que la lumière vienne de +Z (au-dessus de la mer)
            sun.transform.rotation = Quaternion.Euler(s.sunElevation, 180f + s.sunAzimuth, 0f);
            sun.color = s.sunColor;
            sun.intensity = s.sunLightIntensity * b;
            sun.shadowStrength = s.shadowStrength;

            // Ambiance tri-couleur : pas besoin de baker l'environnement
            RenderSettings.ambientMode = AmbientMode.Trilight;
            RenderSettings.ambientSkyColor = s.ambientSky * b;
            RenderSettings.ambientEquatorColor = s.ambientEquator * b;
            RenderSettings.ambientGroundColor = s.ambientGround * b;

            RenderSettings.skybox = skyMaterial;
            RenderSettings.sun = sun;
            RenderSettings.reflectionIntensity = 0.35f;

            // Brouillard URP (exponentiel) : couleur proche de l'horizon
            RenderSettings.fog = s.fog;
            RenderSettings.fogMode = FogMode.Exponential;
            RenderSettings.fogDensity = s.fogDensity;
            Color fogColor = s.horizon * s.fogTint * b;
            fogColor.a = 1f;
            RenderSettings.fogColor = fogColor;

            // Globales shaders (linéaire * intensité)
            Vector3 dir = SunDirection;
            Shader.SetGlobalVector(IdSunDir, new Vector4(dir.x, dir.y, dir.z, 0f));
            Shader.SetGlobalVector(IdSunColor, ColorUtil.ToShader(s.sunColor, s.sunShaderIntensity * b));
            Shader.SetGlobalVector(IdAmbient, ColorUtil.ToShader(s.ambientEquator, s.ambientShaderIntensity * b));
            float sky = s.skyIntensity * b;
            Shader.SetGlobalVector(IdZenith, ColorUtil.ToShader(s.zenith, sky));
            Shader.SetGlobalVector(IdHorizon, ColorUtil.ToShader(s.horizon, sky));
            Shader.SetGlobalVector(IdHorizonAway, ColorUtil.ToShader(s.horizonAway, sky));
            Shader.SetGlobalVector(IdGlow,ColorUtil.ToShader(s.glow, sky));
            Shader.SetGlobalVector(IdGround, ColorUtil.ToShader(s.ground, sky));
            Shader.SetGlobalVector(IdCloudColor, ColorUtil.ToShader(s.cloudColor, sky));
            Shader.SetGlobalVector(IdCloudParams, new Vector4(s.cloudCoverage, s.cloudScale, s.cloudSpeed, s.cloudOpacity));

            // Met à jour la sonde d'environnement URP sans recalculer à chaque image
            if (Mathf.Abs(b - lastGiBrightness) > 0.08f)
            {
                lastGiBrightness = b;
                DynamicGI.UpdateEnvironment();
            }
        }

        /// <summary>La lumière directionnelle d'une scène "Basic" ferait un 2e soleil.</summary>
        private static void DisableOtherDirectionalLights()
        {
            Light[] lights = Resources.FindObjectsOfTypeAll<Light>();
            foreach (Light l in lights)
            {
                if (l == null || !l.gameObject.scene.IsValid()) continue; // ignore les assets
                if (l.type == LightType.Directional && l.enabled)
                {
                    l.enabled = false;
                    Debug.Log($"[Intro] Lumière directionnelle existante désactivée : {l.name}");
                }
            }
        }

        private void OnDestroy()
        {
            if (skyMaterial != null) Destroy(skyMaterial);
        }
    }
}
