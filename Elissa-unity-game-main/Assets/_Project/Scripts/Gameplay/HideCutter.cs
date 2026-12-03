using System.Collections.Generic;
using UnityEngine;

namespace Tunisie.Intro
{
    /// <summary>
    /// Lot 3 : Découpe la peau de taureau posée sur le sable en une spirale fine et continue.
    /// Mode simple (maintenir le bouton) + mode interactif (cliquer/glisser le pointeur).
    /// Un filet de progression automatique évite tout blocage.
    /// </summary>
    public sealed class HideCutter : MonoBehaviour
    {
        private Transform root;
        private GameObject hideDisc;
        private RibbonMesh spiralRibbon;
        private float progress;

        public float Progress => progress;
        public bool IsDone => progress >= 1f;
        public Vector3 Center { get; private set; }

        public static HideCutter Create(Transform parent, Vector3 center, ShaderSet shaders, MaterialCache mats)
        {
            var go = new GameObject("HideCutter");
            go.transform.SetParent(parent, false);
            var cutter = go.AddComponent<HideCutter>();
            cutter.root = go.transform;
            cutter.Center = center;

            Material hideMat = mats.Lit(new Color(0.36f, 0.24f, 0.15f), 0.18f);
            cutter.hideDisc = Shapes.Prim("Peau_Etalee", go.transform, PrimitiveType.Cylinder, hideMat,
                center + Vector3.up * 0.02f, Vector3.zero, new Vector3(2.2f, 0.025f, 1.75f), false);

            var spiralPts = new List<Vector3>(260);
            const int count = 260;
            for (int i = 0; i <= count; i++)
            {
                float t = i / (float)count;
                float angle = t * Mathf.PI * 2f * 5.2f;
                float rx = Mathf.Lerp(0.95f, 0.12f, t);
                float rz = Mathf.Lerp(0.75f, 0.10f, t);
                spiralPts.Add(center + new Vector3(Mathf.Cos(angle) * rx, 0.055f, Mathf.Sin(angle) * rz));
            }

            cutter.spiralRibbon = RibbonMesh.Create(go.transform, "Laniere_Spirale", shaders,
                new Color(1f, 0.62f, 0.22f, 1f), 3.6f);
            cutter.spiralRibbon.SetPoints(spiralPts, 0.028f, 0f);
            cutter.spiralRibbon.SetReveal(0f);
            cutter.SetVisible(false);
            return cutter;
        }

        public void SetVisible(bool visible)
        {
            if (root != null) root.gameObject.SetActive(visible);
        }

        public void SetProgress(float value)
        {
            progress = Mathf.Clamp01(value);
            if (spiralRibbon != null) spiralRibbon.SetReveal(progress);
            if (hideDisc != null)
            {
                float s = Mathf.Lerp(1f, 0.25f, progress * progress);
                hideDisc.transform.localScale = new Vector3(2.2f * s, 0.025f, 1.75f * s);
            }
        }

        public void Advance(float amount)
        {
            SetProgress(progress + Mathf.Max(0f, amount));
        }
    }
}
