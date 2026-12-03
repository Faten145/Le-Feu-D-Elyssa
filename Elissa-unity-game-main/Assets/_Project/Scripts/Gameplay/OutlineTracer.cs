using UnityEngine;

namespace Tunisie.Intro
{
    /// <summary>
    /// Lot 4 : Guide l'enfant le long de la spline de la Tunisie avec un déplacement
    /// aimanté (touche avant / action / auto-guidage doux après courte inactivité),
    /// tout en allumant le ruban de feu et le masque lumineux de la carte.
    /// </summary>
    public sealed class OutlineTracer : MonoBehaviour
    {
        private MapBuilder map;
        private MapReveal reveal;
        private RibbonMesh fireRibbon;
        private RibbonMesh guideRibbon;
        private ParticleSystem sparks;

        public float Progress { get; private set; }
        public bool IsComplete => Progress >= 1f;

        public static OutlineTracer Create(Transform parent, MapBuilder map, MapReveal reveal, ShaderSet shaders)
        {
            var go = new GameObject("OutlineTracer");
            go.transform.SetParent(parent, false);
            var tracer = go.AddComponent<OutlineTracer>();
            tracer.map = map;
            tracer.reveal = reveal;

            tracer.guideRibbon = RibbonMesh.Create(go.transform, "Guide_Laniere", shaders,
                new Color(0.55f, 0.36f, 0.20f, 0.55f), 1.0f);
            tracer.fireRibbon = RibbonMesh.Create(go.transform, "Feu_Contour", shaders,
                new Color(1.0f, 0.52f, 0.16f, 1.0f), 4.5f);

            if (map?.MainlandSpline != null)
            {
                tracer.guideRibbon.SetPoints(map.MainlandSpline.Samples, 0.10f, 0.02f);
                tracer.fireRibbon.SetPoints(map.MainlandSpline.Samples, 0.16f, 0.05f);
            }

            // Particules d'étincelles suivant la pointe du feu
            var pGo = new GameObject("Etincelles_Trace");
            pGo.transform.SetParent(go.transform, false);
            tracer.sparks = pGo.AddComponent<ParticleSystem>();
            var main = tracer.sparks.main;
            main.startLifetime = 0.7f;
            main.startSpeed = 1.6f;
            main.startSize = 0.18f;
            main.startColor = new Color(1f, 0.65f, 0.25f, 1f);
            main.maxParticles = 120;
            main.simulationSpace = ParticleSystemSimulationSpace.World;
            var emission = tracer.sparks.emission;
            emission.rateOverTime = 35f;
            var shape = tracer.sparks.shape;
            shape.shapeType = ParticleSystemShapeType.Sphere;
            shape.radius = 0.25f;
            var renderer = pGo.GetComponent<ParticleSystemRenderer>();
            renderer.material = ShaderSet.CreateMaterial(shaders != null ? shaders.unlit : null, ShaderSet.UnlitName, "SparkMat");
            if (renderer.material.HasProperty("_BaseColor"))
                renderer.material.SetColor("_BaseColor", new Color(1.6f, 0.9f, 0.35f, 1f));

            tracer.ResetTrace();
            tracer.SetActive(false);
            return tracer;
        }

        public void SetActive(bool active)
        {
            gameObject.SetActive(active);
            if (sparks != null)
            {
                if (active) sparks.Play();
                else sparks.Stop(true, ParticleSystemStopBehavior.StopEmittingAndClear);
            }
        }

        public void ResetTrace()
        {
            Progress = 0f;
            fireRibbon?.SetReveal(0f);
            guideRibbon?.SetReveal(1f);
            reveal?.Clear();
        }

        public void CompleteImmediate()
        {
            Progress = 1f;
            fireRibbon?.SetReveal(1f);
            reveal?.SetFullLit();
        }

        public Vector3 EvaluatePosition(float t, out Vector3 tangent)
        {
            if (map?.MainlandSpline == null)
            {
                tangent = Vector3.forward;
                return Vector3.zero;
            }
            return map.MainlandSpline.SampleAtNormalized(t, out tangent);
        }

        public void Step(float deltaProgress, StoryCast cast)
        {
            Progress = Mathf.Clamp01(Progress + Mathf.Max(0f, deltaProgress));
            fireRibbon?.SetReveal(Progress);

            Vector3 pos = EvaluatePosition(Progress, out Vector3 tan);
            if (sparks != null) sparks.transform.position = pos + Vector3.up * 0.2f;
            reveal?.PaintAtWorld(pos, 0.065f);

            if (cast?.ChildAnim != null)
            {
                float yaw = tan.sqrMagnitude > 1e-4f ? Quaternion.LookRotation(tan).eulerAngles.y : 0f;
                cast.ChildAnim.Teleport(pos, yaw);
            }
        }
    }
}
