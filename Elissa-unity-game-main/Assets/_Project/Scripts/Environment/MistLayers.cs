using UnityEngine;
using UnityEngine.Rendering;

namespace Tunisie.Intro
{
    /// <summary>
    /// Couches de brume en particules (texture générée par code) :
    /// - brume basse sur l'eau (devant le soleil : silhouettes en contre-jour)
    /// - brume lointaine, plus épaisse, d'où sortira le bateau (Lot 2).
    /// Désactivable (dernier point de l'ordre de coupe) : le brouillard URP reste.
    /// </summary>
    [DisallowMultipleComponent]
    public sealed class MistLayers : MonoBehaviour
    {
        private Material material;
        private Texture2D texture;
        private ParticleSystem low;
        private ParticleSystem far;

        public Material Material => material;

        public static MistLayers Create(Transform parent, MistSettings s, OceanSettings o, ShaderSet shaders)
        {
            s ??= new MistSettings();
            var go = new GameObject("Mist");
            go.transform.SetParent(parent, false);
            var mist = go.AddComponent<MistLayers>();

            mist.texture = ProceduralTextures.MistBlob(s.textureSize, 4242);
            mist.material = ShaderSet.CreateMaterial(shaders != null ? shaders.mist : null, ShaderSet.MistName, "Mist (runtime)");
            mist.material.mainTexture = mist.texture;
            mist.material.SetColor("_Tint", s.tint);
            mist.material.SetFloat("_SunScatter", s.sunScatter);
            mist.material.SetFloat("_WaterLevel", o != null ? o.waterLevel : 0f);
            mist.material.renderQueue = 3000;

            mist.low = CreateLayer(go.transform, "Brume basse", mist.material,
                new Vector3(0f, 2f, 170f), new Vector3(520f, 2f, 300f),
                new Vector2(30f, 70f), s.lowLayerAlpha, s.lowLayerParticles, 50f, s.drift);

            mist.far = CreateLayer(go.transform, "Brume lointaine", mist.material,
                new Vector3(0f, 10f, 430f), new Vector3(900f, 12f, 140f),
                new Vector2(120f, 200f), s.farLayerAlpha, s.farLayerParticles, 70f, s.drift * 0.6f);
            return mist;
        }

        /// <summary>0 = invisible, 1 = normal (fondus de transition, Lot 4).</summary>
        public void SetOpacity(float k)
        {
            if (material != null) material.SetColor("_Tint", ColorUtil.WithAlpha(material.GetColor("_Tint"), Mathf.Clamp01(k)));
        }

        private static ParticleSystem CreateLayer(Transform parent, string name, Material mat, Vector3 center, Vector3 box,
                                                  Vector2 sizeRange, float alpha, int maxParticles, float lifetime, float drift)
        {
            var go = new GameObject(name);
            go.transform.SetParent(parent, false);
            go.transform.position = center;

            var ps = go.AddComponent<ParticleSystem>();
            // un système ajouté joue déjà : on l'arrête avant de changer la durée
            ps.Stop(true, ParticleSystemStopBehavior.StopEmittingAndClear);

            ParticleSystem.MainModule main = ps.main;
            main.loop = true;
            main.duration = lifetime;
            main.prewarm = true;
            main.playOnAwake = true;
            main.startLifetime = new ParticleSystem.MinMaxCurve(lifetime * 0.8f, lifetime * 1.2f);
            main.startSpeed = 0f;
            main.startSize = new ParticleSystem.MinMaxCurve(sizeRange.x, sizeRange.y);
            main.startRotation = new ParticleSystem.MinMaxCurve(0f, Mathf.PI * 2f);
            main.startColor = new ParticleSystem.MinMaxGradient(new Color(1f, 1f, 1f, alpha * 0.5f), new Color(1f, 1f, 1f, alpha));
            main.maxParticles = Mathf.Max(1, maxParticles);
            main.simulationSpace = ParticleSystemSimulationSpace.World;

            ParticleSystem.EmissionModule emission = ps.emission;
            emission.enabled = true;
            emission.rateOverTime = maxParticles / Mathf.Max(1f, lifetime);

            ParticleSystem.ShapeModule shape = ps.shape;
            shape.enabled = true;
            shape.shapeType = ParticleSystemShapeType.Box;
            shape.scale = box;

            // les 3 axes dans le même mode (TwoConstants), sinon Unity se plaint
            ParticleSystem.VelocityOverLifetimeModule vel = ps.velocityOverLifetime;
            vel.enabled = true;
            vel.space = ParticleSystemSimulationSpace.World;
            vel.x = new ParticleSystem.MinMaxCurve(drift * 0.5f, drift);
            vel.y = new ParticleSystem.MinMaxCurve(0f, 0.05f);
            vel.z = new ParticleSystem.MinMaxCurve(-0.2f, 0.2f);

            ParticleSystem.ColorOverLifetimeModule col = ps.colorOverLifetime;
            col.enabled = true;
            var g = new Gradient();
            g.SetKeys(
                new[] { new GradientColorKey(Color.white, 0f), new GradientColorKey(Color.white, 1f) },
                new[] { new GradientAlphaKey(0f, 0f), new GradientAlphaKey(1f, 0.25f), new GradientAlphaKey(1f, 0.75f), new GradientAlphaKey(0f, 1f) });
            col.color = new ParticleSystem.MinMaxGradient(g);

            var r = go.GetComponent<ParticleSystemRenderer>();
            r.renderMode = ParticleSystemRenderMode.Billboard;
            r.sharedMaterial = mat;
            r.sortMode = ParticleSystemSortMode.Distance;
            r.minParticleSize = 0f;
            r.maxParticleSize = 10f; // sinon les grandes particules proches sont rognées
            r.shadowCastingMode = ShadowCastingMode.Off;
            r.receiveShadows = false;

            ps.Play(true);
            return ps;
        }

        private void OnDestroy()
        {
            if (material != null) Destroy(material);
            if (texture != null) Destroy(texture);
        }
    }
}
