using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Rendering;

namespace Tunisie.Intro
{
    /// <summary>Paramètres d'une coque (longueur selon +Z, proue vers +Z).</summary>
    public struct HullShape
    {
        public float length;
        public float beam;
        public float depth;   // de la quille au plat-bord, au milieu
        public float keel;    // remontée de la quille aux extrémités (fraction de depth)
        public float sheer;   // remontée du plat-bord aux extrémités (m)

        public float T(float z) => Mathf.Clamp01(z / Mathf.Max(0.01f, length) + 0.5f);
        public float HalfWidth(float t) => beam * 0.5f * Mathf.Pow(Mathf.Max(0f, Mathf.Sin(Mathf.PI * t)), 0.55f);
        public float KeelY(float t) => depth * keel * Mathf.Pow(Mathf.Abs(2f * t - 1f), 2.5f) * 2f;
        public float GunwaleY(float t) => depth + sheer * Mathf.Pow(Mathf.Abs(2f * t - 1f), 2f);
    }

    /// <summary>Références utiles d'un bateau construit.</summary>
    public sealed class BoatRig
    {
        public Transform Root;        // pivot = ligne de flottaison, proue vers +Z local
        public Transform ProwAnchor;  // où se tient Élissa
        public Transform BowTip;
        public float Length = 12f;
        public float Beam = 3.4f;
    }

    /// <summary>
    /// Bateau phénicien low-poly : coque paramétrique, poteaux de proue et de
    /// poupe recourbés (tête de cheval stylisée), mât, vergue, voile rayée
    /// pourpre (animée), avirons, gréement. Matériau Tunisie/Figure : silhouette
    /// en contre-jour + voile translucide.
    /// </summary>
    public static class BoatBuilder
    {
        /// <summary>Coque (peau seule, double face) ; origine = quille au milieu.</summary>
        public static Mesh HullMesh(HullShape h, int lengthSteps, int halfSectionSteps)
        {
            lengthSteps = Mathf.Max(4, lengthSteps);
            halfSectionSteps = Mathf.Max(2, halfSectionSteps);
            int ringSize = halfSectionSteps * 2 + 1;
            var verts = new List<Vector3>();
            var tris = new List<int>();
            for (int i = 0; i <= lengthSteps; i++)
            {
                float t = i / (float)lengthSteps;
                float z = (t - 0.5f) * h.length;
                float hw = h.HalfWidth(t);
                float ky = h.KeelY(t);
                float gy = h.GunwaleY(t);
                for (int k = -halfSectionSteps; k <= halfSectionSteps; k++)
                {
                    float a = Mathf.Abs(k) / (float)halfSectionSteps * Mathf.PI * 0.5f;
                    float x = Mathf.Sign(k) * hw * Mathf.Sin(a);
                    float y = ky + (gy - ky) * (1f - Mathf.Cos(a));
                    verts.Add(new Vector3(x, y, z));
                }
            }
            for (int i = 0; i < lengthSteps; i++)
            {
                for (int k = 0; k < ringSize - 1; k++)
                {
                    int a = i * ringSize + k;
                    int b = a + 1;
                    int c = a + ringSize;
                    int d = c + 1;
                    tris.Add(a); tris.Add(b); tris.Add(c);
                    tris.Add(b); tris.Add(d); tris.Add(c);
                }
            }
            return MeshUtil.FlatShaded(verts.ToArray(), tris.ToArray(), "Hull");
        }

        /// <summary>Ligne du plat-bord (côté side = ±1), décalée verticalement de yOffset.</summary>
        public static List<Vector3> GunwaleLine(HullShape h, int side, int steps, float yOffset)
        {
            var pts = new List<Vector3>();
            for (int i = 1; i < steps; i++)
            {
                float t = i / (float)steps;
                float ky = h.KeelY(t);
                float gy = h.GunwaleY(t);
                float y = gy + yOffset;
                float r = Mathf.Clamp01((y - ky) / Mathf.Max(0.01f, gy - ky));
                float a = Mathf.Acos(Mathf.Clamp(1f - r, -1f, 1f));
                float x = side * h.HalfWidth(t) * Mathf.Sin(a) * 1.01f;
                pts.Add(new Vector3(x, y, (t - 0.5f) * h.length));
            }
            return pts;
        }

        public static BoatRig BuildPhoenicianShip(Transform parent, BoatSettings s, MaterialCache mats)
        {
            s ??= new BoatSettings();
            var rig = new BoatRig();
            var root = new GameObject("Bateau phenicien").transform;
            root.SetParent(parent, false);
            rig.Root = root;

            if (s.modelOverride != null)
            {
                GameObject m = Object.Instantiate(s.modelOverride, root, false);
                Transform prow = m.transform.Find("ProwAnchor");
                rig.ProwAnchor = prow != null ? prow : MakeAnchor(root, "ProwAnchor", new Vector3(0f, 1.0f, 4.2f));
                rig.BowTip = MakeAnchor(root, "BowTip", new Vector3(0f, 0f, 6f));
                return rig;
            }

            var hull = new HullShape { length = 12f, beam = 3.4f, depth = 1.9f, keel = 0.35f, sheer = 0.9f };
            rig.Length = hull.length;
            rig.Beam = hull.beam;
            const float waterline = 0.8f; // la quille est 0,8 m sous l'eau
            var body = new GameObject("Coque").transform;
            body.SetParent(root, false);
            body.localPosition = new Vector3(0f, -waterline, 0f);

            Material wood = mats.Figure(s.hullColor, 1.3f, true);
            Material darkWood = mats.Figure(s.hullColor * 0.7f, 1.0f, false);
            Shapes.Part("Peau", body, HullMesh(hull, 18, 6), wood, Vector3.zero, Vector3.zero, Vector3.one);

            // pont et bancs
            Shapes.Prim("Pont", body, PrimitiveType.Cube, darkWood, new Vector3(0f, 1.25f, 0f), Vector3.zero, new Vector3(hull.beam * 0.78f, 0.08f, hull.length * 0.72f));
            for (int i = -2; i <= 2; i++)
                Shapes.Prim("Banc", body, PrimitiveType.Cube, darkWood, new Vector3(0f, 1.55f, i * 1.3f), Vector3.zero, new Vector3(hull.beam * 0.85f, 0.07f, 0.25f));

            // plat-bord renforcé
            for (int side = -1; side <= 1; side += 2)
            {
                List<Vector3> rail = GunwaleLine(hull, side, 18, 0f);
                var r = new List<float>();
                for (int i = 0; i < rail.Count; i++) r.Add(0.07f);
                Shapes.Part("Plat-bord", body, Shapes.Tube(rail, r, 5, "Rail"), darkWood, Vector3.zero, Vector3.zero, Vector3.one);
            }

            // poteau de poupe : grande volute recourbée vers l'avant
            float sternY = hull.GunwaleY(0f), bowY = hull.GunwaleY(1f);
            float zs = -hull.length * 0.5f, zb = hull.length * 0.5f;
            var stern = Shapes.Bezier(new Vector3(0f, sternY - 0.3f, zs + 0.2f), new Vector3(0f, sternY + 1.6f, zs - 1.1f), new Vector3(0f, sternY + 2.3f, zs + 0.1f), 10);
            stern.AddRange(Shapes.Bezier(stern[stern.Count - 1], new Vector3(0f, sternY + 2.6f, zs + 0.8f), new Vector3(0f, sternY + 1.9f, zs + 0.9f), 6));
            Shapes.Part("Poupe", body, Shapes.Tube(stern, Taper(stern.Count, 0.2f, 0.06f), 6, "SternPost"), wood, Vector3.zero, Vector3.zero, Vector3.one);

            // poteau de proue + tête de cheval stylisée (hippos phénicien)
            var bow = Shapes.Bezier(new Vector3(0f, bowY - 0.4f, zb - 0.2f), new Vector3(0f, bowY + 0.9f, zb + 0.7f), new Vector3(0f, bowY + 1.5f, zb + 0.45f), 8);
            Shapes.Part("Proue", body, Shapes.Tube(bow, Taper(bow.Count, 0.2f, 0.11f), 6, "BowPost"), wood, Vector3.zero, Vector3.zero, Vector3.one);
            Vector3 headPos = bow[bow.Count - 1];
            Shapes.Prim("Tete", body, PrimitiveType.Cube, wood, headPos + new Vector3(0f, 0.12f, 0.18f), new Vector3(35f, 0f, 0f), new Vector3(0.18f, 0.22f, 0.5f));
            Shapes.Prim("Oreille", body, PrimitiveType.Cube, wood, headPos + new Vector3(0f, 0.35f, -0.02f), new Vector3(-20f, 0f, 0f), new Vector3(0.08f, 0.22f, 0.1f));
            rig.BowTip = MakeAnchor(body, "BowTip", headPos + new Vector3(0f, 0f, 0.4f));

            // mât, vergue, bôme
            float mastZ = 0.6f, mastH = 7.4f;
            Shapes.Prim("Mat", body, PrimitiveType.Cylinder, darkWood, new Vector3(0f, 1.2f + mastH * 0.5f, mastZ), Vector3.zero, new Vector3(0.18f, mastH * 0.5f, 0.18f));
            float yardY = 1.2f + mastH - 0.4f;
            Shapes.Prim("Vergue", body, PrimitiveType.Cylinder, darkWood, new Vector3(0f, yardY, mastZ + 0.15f), new Vector3(0f, 0f, 90f), new Vector3(0.11f, 3.3f, 0.11f));
            float boomY = 3.0f;
            Shapes.Prim("Bome", body, PrimitiveType.Cylinder, darkWood, new Vector3(0f, boomY, mastZ + 0.15f), new Vector3(0f, 0f, 90f), new Vector3(0.08f, 3.0f, 0.08f));

            // voile rayée (toile animée), translucide en contre-jour
            Texture2D stripes = SailTexture(s.sailColor, s.sailStripeColor);
            Material sailMat = mats.Figure(Color.white, 0.6f, true, 1.1f, false);
            sailMat.SetTexture("_BaseMap", stripes);
            var sailGo = new GameObject("Voile");
            sailGo.transform.SetParent(body, false);
            sailGo.transform.localPosition = new Vector3(0f, 0f, mastZ + 0.25f);
            var cloth = sailGo.AddComponent<SailCloth>();
            cloth.Build(5.8f, yardY - 0.1f, boomY + 0.05f, 12, 9, 0.9f, sailMat);

            // gréement (étais avant / arrière)
            Material rope = mats.Figure(new Color(0.12f, 0.10f, 0.08f), 0.5f);
            Vector3 mastTop = new Vector3(0f, 1.2f + mastH, mastZ);
            Line(body, rope, mastTop, headPos + new Vector3(0f, -0.3f, 0f));
            Line(body, rope, mastTop, new Vector3(0f, sternY + 0.4f, zs + 0.6f));
            for (int side = -1; side <= 1; side += 2)
                Line(body, rope, mastTop - new Vector3(0f, 0.3f, 0f), new Vector3(side * hull.beam * 0.48f, hull.depth, mastZ - 0.4f));

            // avirons
            for (int side = -1; side <= 1; side += 2)
            {
                for (int i = 0; i < 6; i++)
                {
                    float z = -3.6f + i * 1.35f;
                    float t = hull.T(z);
                    Vector3 rowlock = new Vector3(side * hull.HalfWidth(t), hull.GunwaleY(t) - 0.05f, z);
                    Vector3 blade = rowlock + new Vector3(side * 2.6f, -1.9f, -0.5f);
                    Line(body, darkWood, rowlock + (rowlock - blade).normalized * 0.8f, blade, 0.045f);
                    Shapes.Prim("Pale", body, PrimitiveType.Cube, darkWood, blade, Quaternion.LookRotation(blade - rowlock).eulerAngles, new Vector3(0.05f, 0.22f, 0.6f));
                }
            }

            // Élissa se tient à l'avant, sur une plateforme surélevée (visible au-dessus du plat-bord)
            // (décalée du poteau de proue, assez haut pour dépasser la proue relevée vue depuis la plage)
            const float standX = 0.45f, standZ = 4.6f, standY = 2.45f;
            Shapes.Prim("Plateforme_avant", body, PrimitiveType.Cube, darkWood, new Vector3(0f, standY - 0.06f, standZ), Vector3.zero, new Vector3(1.5f, 0.12f, 1.3f));
            Shapes.Prim("Pilier_plateforme", body, PrimitiveType.Cube, darkWood, new Vector3(0f, (standY + 1.2f) * 0.5f, standZ), Vector3.zero, new Vector3(0.25f, standY - 1.2f, 0.25f));
            rig.ProwAnchor = MakeAnchor(body, "ProwAnchor", new Vector3(standX, standY, standZ));
            return rig;
        }

        private static List<float> Taper(int n, float r0, float r1)
        {
            var r = new List<float>(n);
            for (int i = 0; i < n; i++) r.Add(Mathf.Lerp(r0, r1, i / (float)Mathf.Max(1, n - 1)));
            return r;
        }

        private static void Line(Transform parent, Material mat, Vector3 a, Vector3 b, float radius = 0.02f)
        {
            Vector3 mid = (a + b) * 0.5f;
            Vector3 dir = b - a;
            float len = dir.magnitude;
            if (len < 1e-4f) return;
            Quaternion rot = Quaternion.FromToRotation(Vector3.up, dir / len);
            GameObject go = Shapes.Prim("Cordage", parent, PrimitiveType.Cylinder, mat, mid, rot.eulerAngles, new Vector3(radius * 2f, len * 0.5f, radius * 2f));
            go.GetComponent<MeshRenderer>().shadowCastingMode = ShadowCastingMode.Off;
        }

        private static Transform MakeAnchor(Transform parent, string name, Vector3 localPos)
        {
            var t = new GameObject(name).transform;
            t.SetParent(parent, false);
            t.localPosition = localPos;
            return t;
        }

        /// <summary>Bandes verticales crème / pourpre (pourpre de Tyr).</summary>
        public static Texture2D SailTexture(Color cloth, Color stripe)
        {
            const int w = 64, h = 16;
            var tex = new Texture2D(w, h, TextureFormat.RGBA32, true, false)
            {
                name = "Sail stripes",
                wrapMode = TextureWrapMode.Clamp,
                filterMode = FilterMode.Bilinear
            };
            var px = new Color32[w * h];
            for (int y = 0; y < h; y++)
            {
                for (int x = 0; x < w; x++)
                {
                    float u = x / (float)(w - 1);
                    int band = Mathf.FloorToInt(u * 7f);
                    Color c = band % 2 == 1 ? stripe : cloth;
                    c *= 0.92f + 0.08f * ProceduralTextures.ValueNoise(x * 0.5f, y * 0.5f, 3);
                    c.a = 1f;
                    px[y * w + x] = c;
                }
            }
            tex.SetPixels32(px);
            tex.Apply(true, true);
            return tex;
        }
    }

    /// <summary>Voile : grille gonflée par le vent, légère ondulation animée (99 sommets).</summary>
    [DisallowMultipleComponent]
    public sealed class SailCloth : MonoBehaviour
    {
        private Mesh mesh;
        private Vector3[] baseVerts;
        private Vector3[] verts;
        private float billow;
        private int nx, ny;

        public void Build(float width, float topY, float bottomY, int segX, int segY, float billowDepth, Material mat)
        {
            nx = Mathf.Max(2, segX);
            ny = Mathf.Max(2, segY);
            billow = billowDepth;
            baseVerts = new Vector3[(nx + 1) * (ny + 1)];
            var uvs = new Vector2[baseVerts.Length];
            for (int j = 0; j <= ny; j++)
            {
                for (int i = 0; i <= nx; i++)
                {
                    float u = i / (float)nx, v = j / (float)ny;
                    baseVerts[j * (nx + 1) + i] = new Vector3((u - 0.5f) * width, Mathf.Lerp(bottomY, topY, v), 0f);
                    uvs[j * (nx + 1) + i] = new Vector2(u, v);
                }
            }
            var tris = new List<int>();
            for (int j = 0; j < ny; j++)
            {
                for (int i = 0; i < nx; i++)
                {
                    int a = j * (nx + 1) + i, b = a + 1, c = a + nx + 1, d = c + 1;
                    tris.Add(a); tris.Add(c); tris.Add(b);
                    tris.Add(b); tris.Add(c); tris.Add(d);
                }
            }
            verts = (Vector3[])baseVerts.Clone();
            mesh = new Mesh { name = "SailCloth" };
            mesh.MarkDynamic();
            mesh.SetVertices(verts);
            mesh.SetUVs(0, uvs);
            mesh.SetTriangles(tris, 0);
            Animate(0f);
            gameObject.AddComponent<MeshFilter>().sharedMesh = mesh;
            var mr = gameObject.AddComponent<MeshRenderer>();
            mr.sharedMaterial = mat;
        }

        private void Update()
        {
            if (mesh != null) Animate(Time.time);
        }

        private void Animate(float t)
        {
            for (int j = 0; j <= ny; j++)
            {
                for (int i = 0; i <= nx; i++)
                {
                    int k = j * (nx + 1) + i;
                    float u = i / (float)nx, v = j / (float)ny;
                    float shape = Mathf.Sin(Mathf.PI * u) * Mathf.Sin(Mathf.PI * (0.15f + 0.85f * v));
                    float flutter = 1f + 0.07f * Mathf.Sin(t * 1.7f + u * 4f + v * 2f);
                    Vector3 p = baseVerts[k];
                    p.z += billow * shape * flutter;
                    verts[k] = p;
                }
            }
            mesh.SetVertices(verts);
            mesh.RecalculateNormals();
            mesh.RecalculateBounds();
        }

        private void OnDestroy()
        {
            if (mesh != null) Destroy(mesh);
        }
    }
}
