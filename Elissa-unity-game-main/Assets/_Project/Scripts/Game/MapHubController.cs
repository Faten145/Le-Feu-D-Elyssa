using System.Collections.Generic;
using Tunisie.Intro;
using UnityEngine;

namespace Tunisie.Game
{
    /// <summary>
    /// Carte-Menu principale (Hub 3D) : affiche la carte de la Tunisie illuminée
    /// issue du CSV avec des balises-lampes sur Carthage/Byrsa, Kairouan, Tunis,
    /// Cap Bon/Zaghouan et Tozeur reflétant l'état (Verrouillée / Éclairée / Terminée).
    /// </summary>
    public sealed class MapHubController : MonoBehaviour
    {
        private IntroContext ctx;
        private MaterialCache mats;
        private Transform root;
        private readonly List<(ChapterId id, GameObject flame, GameObject ring)> beacons = new List<(ChapterId, GameObject, GameObject)>();

        private static readonly (ChapterId id, double lon, double lat, Color color)[] RegionPins =
        {
            (ChapterId.ByrsaFinale, 10.323, 36.853, new Color(1.00f, 0.78f, 0.34f)),
            (ChapterId.Kairouan,    10.096, 35.678, new Color(0.92f, 0.56f, 0.22f)),
            (ChapterId.Tunis,       10.175, 36.800, new Color(0.90f, 0.80f, 0.45f)),
            (ChapterId.Andalous,    10.550, 36.580, new Color(0.28f, 0.78f, 0.45f)),
            (ChapterId.Tozeur,       8.133, 33.920, new Color(0.98f, 0.76f, 0.28f)),
        };

        public void Enter(IntroContext introCtx)
        {
            ctx = introCtx;
            mats = new MaterialCache(introCtx.Shaders);
            if (root == null) BuildBeacons();

            if (ctx.Map?.Root != null) ctx.Map.Root.gameObject.SetActive(true);
            ctx.MapReveal?.SetFullLit();
            ctx.Details?.SetEmergeProgress(1f);
            ctx.HideCutter?.SetVisible(false);
            ctx.Tracer?.SetActive(false);

            if (ctx.Lighting != null)
            {
                if (ctx.Settings?.sky != null)
                {
                    SkySettings sky = ctx.Settings.sky;
                    sky.zenith = new Color(0.20f, 0.19f, 0.38f);
                    sky.horizon = new Color(1.0f, 0.55f, 0.30f);
                    sky.horizonAway = new Color(0.48f, 0.33f, 0.42f);
                    sky.glow = new Color(1.0f, 0.50f, 0.22f);
                    sky.sunColor = new Color(1f, 0.62f, 0.36f);
                    sky.sunElevation = 5f;
                    sky.ambientSky = new Color(0.34f, 0.31f, 0.44f);
                    sky.ambientEquator = new Color(0.44f, 0.32f, 0.30f);
                }
                ctx.Lighting.Brightness = 0.72f;
                ctx.Lighting.Apply();
            }
            ctx.Audio?.SetAmbienceLevel(0.45f);

            RefreshBeacons();

            if (ctx.Map != null && ctx.CameraDirector != null)
            {
                Vector3 center = ctx.Map.MapCenterWorld;
                ctx.CameraDirector.HandheldScale = 0.15f;
                ctx.CameraDirector.BlendTo(
                    new StaticShot(center + new Vector3(4.5f, 32f, -20f), center + new Vector3(2.2f, 0f, 1.5f), 44f),
                    1.0f);
            }
        }

        public void Exit()
        {
            if (root != null) root.gameObject.SetActive(false);
        }

        private void BuildBeacons()
        {
            root = new GameObject("HubBeacons").transform;
            root.SetParent(ctx.Root, false);

            System.Func<float, float, float> ground = ctx.Beach != null ? ctx.Beach.HeightAt : (x, z) => 0f;
            foreach (var pin in RegionPins)
            {
                Vector3 pos = ctx.Map != null
                    ? ctx.Map.LonLatToWorld(pin.lon, pin.lat, ground, 0.2f)
                    : Vector3.zero;

                var node = new GameObject("Beacon_" + pin.id);
                node.transform.SetParent(root, false);
                node.transform.position = pos;

                Shapes.Prim("Socle", node.transform, PrimitiveType.Cylinder,
                    mats.Lit(new Color(0.22f, 0.18f, 0.16f), 0.3f),
                    new Vector3(0f, 0.15f, 0f), Vector3.zero, new Vector3(0.85f, 0.15f, 0.85f));

                GameObject ring = Shapes.Prim("Anneau", node.transform, PrimitiveType.Cylinder,
                    mats.Glow(pin.color, 2.0f),
                    new Vector3(0f, 0.35f, 0f), Vector3.zero, new Vector3(1.1f, 0.03f, 1.1f), false);

                GameObject flame = Shapes.Prim("Flamme", node.transform, PrimitiveType.Sphere,
                    mats.Glow(pin.color, 5.5f),
                    new Vector3(0f, 0.9f, 0f), Vector3.zero, new Vector3(0.45f, 0.95f, 0.45f), false);

                beacons.Add((pin.id, flame, ring));
            }
        }

        public void RefreshBeacons()
        {
            if (root == null) return;
            root.gameObject.SetActive(true);
            foreach (var b in beacons)
            {
                RegionState st = SaveManager.GetRegionState(b.id);
                if (b.flame != null) b.flame.SetActive(st == RegionState.Completed);
                if (b.ring != null) b.ring.SetActive(st != RegionState.Locked);
            }
        }

        private void Update()
        {
            if (root == null || !root.gameObject.activeSelf) return;
            float s = 1f + 0.12f * Mathf.Sin(Time.time * 3.2f);
            foreach (var b in beacons)
            {
                if (b.ring != null && b.ring.activeSelf)
                    b.ring.transform.localScale = new Vector3(1.1f * s, 0.03f, 1.1f * s);
            }
        }
    }
}
