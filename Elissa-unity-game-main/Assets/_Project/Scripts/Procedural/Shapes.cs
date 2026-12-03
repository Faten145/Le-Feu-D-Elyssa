using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Rendering;

namespace Tunisie.Intro
{
    /// <summary>
    /// Formes procédurales low-poly : pièces à partir des primitives Unity
    /// (sans collider), tour (lathe), tube le long d'une courbe, bande, grille.
    /// Toutes les normales sont plates (style low-poly soigné).
    /// </summary>
    public static class Shapes
    {
        private static readonly Dictionary<PrimitiveType, Mesh> primitiveCache = new Dictionary<PrimitiveType, Mesh>();

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        private static void ResetCache() => primitiveCache.Clear();

        /// <summary>Mesh d'une primitive Unity (mis en cache, disponible en build).</summary>
        public static Mesh PrimitiveMesh(PrimitiveType type)
        {
            if (primitiveCache.TryGetValue(type, out Mesh m) && m != null) return m;
            GameObject tmp = GameObject.CreatePrimitive(type);
            MeshFilter mf = tmp.GetComponent<MeshFilter>();
            m = mf != null ? mf.sharedMesh : null;
            tmp.SetActive(false);
            Object.Destroy(tmp);
            primitiveCache[type] = m;
            return m;
        }

        /// <summary>Crée un GameObject rendu (MeshFilter + MeshRenderer) sans collider.</summary>
        public static GameObject Part(string name, Transform parent, Mesh mesh, Material mat,
                                      Vector3 localPos, Vector3 localEuler, Vector3 localScale, bool castShadows = true)
        {
            var go = new GameObject(name);
            go.transform.SetParent(parent, false);
            go.transform.localPosition = localPos;
            go.transform.localRotation = Quaternion.Euler(localEuler);
            go.transform.localScale = localScale;
            go.AddComponent<MeshFilter>().sharedMesh = mesh;
            var mr = go.AddComponent<MeshRenderer>();
            mr.sharedMaterial = mat;
            mr.shadowCastingMode = castShadows ? ShadowCastingMode.On : ShadowCastingMode.Off;
            return go;
        }

        public static GameObject Prim(string name, Transform parent, PrimitiveType type, Material mat,
                                      Vector3 localPos, Vector3 localEuler, Vector3 localScale, bool castShadows = true)
        {
            return Part(name, parent, PrimitiveMesh(type), mat, localPos, localEuler, localScale, castShadows);
        }

        /// <summary>
        /// Solide de révolution autour de Y. profile : (rayon, hauteur), de bas en haut.
        /// </summary>
        public static Mesh Lathe(IList<Vector2> profile, int segments, string name, bool capBottom = true, bool capTop = true,
                                 float pleatAmplitude = 0f, int pleatFrequency = 0)
        {
            segments = Mathf.Max(3, segments);
            var verts = new List<Vector3>();
            var uvs = new List<Vector2>();
            var tris = new List<int>();
            int rings = profile.Count;
            float invRings = rings > 1 ? 1f / (rings - 1) : 1f;
            for (int r = 0; r < rings; r++)
            {
                float v = r * invRings;
                float pleatWeight = pleatFrequency > 0 ? (1f - v * 0.7f) : 0f;
                for (int s = 0; s < segments; s++)
                {
                    float u = s / (float)segments;
                    float a = u * Mathf.PI * 2f;
                    float rad = profile[r].x;
                    if (pleatAmplitude != 0f && pleatFrequency > 0 && rad > 1e-4f)
                        rad += pleatAmplitude * pleatWeight * Mathf.Sin(u * pleatFrequency * Mathf.PI * 2f);
                    verts.Add(new Vector3(Mathf.Cos(a) * rad, profile[r].y, Mathf.Sin(a) * rad));
                    uvs.Add(new Vector2(u, v));
                }
            }
            for (int r = 0; r < rings - 1; r++)
            {
                for (int s = 0; s < segments; s++)
                {
                    int a = r * segments + s;
                    int b = r * segments + (s + 1) % segments;
                    int c = a + segments;
                    int d = b + segments;
                    tris.Add(a); tris.Add(c); tris.Add(b);
                    tris.Add(b); tris.Add(c); tris.Add(d);
                }
            }
            if (capBottom && profile[0].x > 1e-4f)
            {
                int center = verts.Count;
                verts.Add(new Vector3(0f, profile[0].y, 0f));
                uvs.Add(new Vector2(0.5f, 0f));
                for (int s = 0; s < segments; s++) { tris.Add(center); tris.Add(s); tris.Add((s + 1) % segments); }
            }
            if (capTop && profile[rings - 1].x > 1e-4f)
            {
                int center = verts.Count;
                int off = (rings - 1) * segments;
                verts.Add(new Vector3(0f, profile[rings - 1].y, 0f));
                uvs.Add(new Vector2(0.5f, 1f));
                for (int s = 0; s < segments; s++) { tris.Add(center); tris.Add(off + (s + 1) % segments); tris.Add(off + s); }
            }
            return MeshUtil.FlatShaded(verts.ToArray(), tris.ToArray(), uvs.ToArray(), name);
        }

        /// <summary>
        /// Arc de révolution autour de Y (cape, voile, robe ouverte devant).
        /// startAngleDeg &lt; endAngleDeg (90° = +Z devant, 270° = -Z dos).
        /// </summary>
        public static Mesh LatheArc(IList<Vector2> profile, int segments, float startAngleDeg, float endAngleDeg,
                                    string name, float pleatAmplitude = 0f, int pleatFrequency = 0)
        {
            segments = Mathf.Max(2, segments);
            int cols = segments + 1;
            int rings = profile.Count;
            var verts = new List<Vector3>(rings * cols);
            var uvs = new List<Vector2>(rings * cols);
            var tris = new List<int>((rings - 1) * segments * 6);
            float invRings = rings > 1 ? 1f / (rings - 1) : 1f;

            for (int r = 0; r < rings; r++)
            {
                float v = r * invRings;
                float pleatFade = Mathf.Sin(Mathf.Clamp01(1f - v) * Mathf.PI * 0.5f);
                for (int s = 0; s < cols; s++)
                {
                    float u = s / (float)segments;
                    float a = Mathf.Lerp(startAngleDeg, endAngleDeg, u) * Mathf.Deg2Rad;
                    float rad = profile[r].x;
                    if (pleatAmplitude != 0f && pleatFrequency > 0 && rad > 1e-4f)
                    {
                        // Plis doux s'annulant aux bords (u = 0 et u = 1)
                        float edgeFade = Mathf.Sin(u * Mathf.PI);
                        rad += pleatAmplitude * pleatFade * edgeFade * Mathf.Sin(u * pleatFrequency * Mathf.PI * 2f);
                    }
                    verts.Add(new Vector3(Mathf.Cos(a) * rad, profile[r].y, Mathf.Sin(a) * rad));
                    uvs.Add(new Vector2(u, v));
                }
            }
            for (int r = 0; r < rings - 1; r++)
            {
                for (int s = 0; s < segments; s++)
                {
                    int a = r * cols + s;
                    int b = a + 1;
                    int c = a + cols;
                    int d = b + cols;
                    tris.Add(a); tris.Add(c); tris.Add(b);
                    tris.Add(b); tris.Add(c); tris.Add(d);
                }
            }
            return MeshUtil.FlatShaded(verts.ToArray(), tris.ToArray(), uvs.ToArray(), name);
        }

        /// <summary>Couronne royale à pointes ciselées, avec pointe centrale plus haute côté +Z.</summary>
        public static Mesh Crown(float radius, float bandHeight, float peakHeight, float centerPeakHeight, int points, float frontAngleDeg, string name)
        {
            points = Mathf.Max(5, points);
            int segs = points * 2;
            var verts = new List<Vector3>();
            var uvs = new List<Vector2>();
            var tris = new List<int>();
            float frontRad = frontAngleDeg * Mathf.Deg2Rad;
            float thickness = 0.009f;

            // Anneaux : 0 = bas ext, 1 = haut ext, 2 = bas int, 3 = haut int
            for (int ring = 0; ring < 4; ring++)
            {
                bool inner = ring >= 2;
                bool top = (ring % 2) == 1;
                float rad = inner ? radius - thickness : radius;
                for (int s = 0; s < segs; s++)
                {
                    float a = s / (float)segs * Mathf.PI * 2f;
                    float y = 0f;
                    if (top)
                    {
                        bool isPeak = (s % 2) == 0;
                        float frontAlign = Mathf.Clamp01(Mathf.Cos(a - frontRad));
                        float h = bandHeight;
                        if (isPeak)
                            h += Mathf.Lerp(peakHeight * 0.55f, centerPeakHeight, Mathf.Pow(frontAlign, 3f));
                        y = h;
                    }
                    verts.Add(new Vector3(Mathf.Cos(a) * rad, y, Mathf.Sin(a) * rad));
                    uvs.Add(new Vector2(s / (float)segs, top ? 1f : 0f));
                }
            }

            // Face extérieure (0 -> 1)
            for (int s = 0; s < segs; s++)
            {
                int next = (s + 1) % segs;
                int a = s, b = next, c = segs + s, d = segs + next;
                tris.Add(a); tris.Add(c); tris.Add(b);
                tris.Add(b); tris.Add(c); tris.Add(d);
            }
            // Face intérieure (2 -> 3, inversée)
            int offIn = segs * 2;
            for (int s = 0; s < segs; s++)
            {
                int next = (s + 1) % segs;
                int a = offIn + s, b = offIn + next, c = offIn + segs + s, d = offIn + segs + next;
                tris.Add(a); tris.Add(b); tris.Add(c);
                tris.Add(b); tris.Add(d); tris.Add(c);
            }
            // Tranche supérieure (1 -> 3)
            for (int s = 0; s < segs; s++)
            {
                int next = (s + 1) % segs;
                int a = segs + s, b = segs + next, c = offIn + segs + s, d = offIn + segs + next;
                tris.Add(a); tris.Add(c); tris.Add(b);
                tris.Add(b); tris.Add(c); tris.Add(d);
            }
            return MeshUtil.FlatShaded(verts.ToArray(), tris.ToArray(), uvs.ToArray(), name);
        }

        /// <summary>Tube à section polygonale le long d'une suite de points (rayons par point).</summary>
        public static Mesh Tube(IList<Vector3> path, IList<float> radii, int sides, string name)
        {
            sides = Mathf.Max(3, sides);
            int n = path.Count;
            var verts = new List<Vector3>();
            var tris = new List<int>();
            Vector3 prevUp = Vector3.up;
            for (int i = 0; i < n; i++)
            {
                Vector3 t = i < n - 1 ? path[i + 1] - path[i] : path[i] - path[i - 1];
                if (t.sqrMagnitude < 1e-8f) t = Vector3.up;
                t.Normalize();
                Vector3 side = Vector3.Cross(t, Mathf.Abs(Vector3.Dot(t, prevUp)) > 0.95f ? Vector3.right : prevUp).normalized;
                Vector3 up = Vector3.Cross(side, t).normalized;
                prevUp = up;
                float r = radii != null && i < radii.Count ? radii[i] : 0.05f;
                for (int s = 0; s < sides; s++)
                {
                    float a = s / (float)sides * Mathf.PI * 2f;
                    verts.Add(path[i] + (side * Mathf.Cos(a) + up * Mathf.Sin(a)) * r);
                }
            }
            for (int i = 0; i < n - 1; i++)
            {
                for (int s = 0; s < sides; s++)
                {
                    int a = i * sides + s;
                    int b = i * sides + (s + 1) % sides;
                    int c = a + sides;
                    int d = b + sides;
                    // ordre choisi pour des normales vers l'extérieur
                    tris.Add(a); tris.Add(c); tris.Add(b);
                    tris.Add(b); tris.Add(c); tris.Add(d);
                }
            }
            return MeshUtil.FlatShaded(verts.ToArray(), tris.ToArray(), name);
        }

        /// <summary>Courbe de Bézier quadratique échantillonnée.</summary>
        public static List<Vector3> Bezier(Vector3 a, Vector3 b, Vector3 c, int steps)
        {
            var pts = new List<Vector3>(steps + 1);
            for (int i = 0; i <= steps; i++)
            {
                float t = i / (float)steps;
                float u = 1f - t;
                pts.Add(u * u * a + 2f * u * t * b + t * t * c);
            }
            return pts;
        }

        /// <summary>Feuille / palme : bande effilée le long d'une courbe, largeur max au tiers.</summary>
        public static Mesh Leaf(IList<Vector3> spine, float width, Vector3 widthAxis, string name, float droopTips = 0f)
        {
            int n = spine.Count;
            var verts = new List<Vector3>();
            var tris = new List<int>();
            for (int i = 0; i < n; i++)
            {
                float t = i / (float)(n - 1);
                float w = width * Mathf.Sin(Mathf.PI * Mathf.Pow(t, 0.7f));
                Vector3 droop = Vector3.down * droopTips * w;
                verts.Add(spine[i] - widthAxis * w + droop);
                verts.Add(spine[i] + widthAxis * w + droop);
            }
            for (int i = 0; i < n - 1; i++)
            {
                int a = i * 2, b = a + 1, c = a + 2, d = a + 3;
                tris.Add(a); tris.Add(c); tris.Add(b);
                tris.Add(b); tris.Add(c); tris.Add(d);
            }
            return MeshUtil.FlatShaded(verts.ToArray(), tris.ToArray(), name);
        }

        /// <summary>Combine plusieurs (mesh, matrice) en un seul mesh (même matériau).</summary>
        public static Mesh Combine(List<CombineInstance> parts, string name)
        {
            var m = new Mesh { name = name, indexFormat = IndexFormat.UInt32 };
            m.CombineMeshes(parts.ToArray(), true, true);
            m.RecalculateBounds();
            return m;
        }
    }

    /// <summary>
    /// Cache de matériaux runtime (un matériau par couleur/type) :
    /// limite le nombre de matériaux et facilite le SRP Batcher.
    /// </summary>
    public sealed class MaterialCache
    {
        private readonly ShaderSet shaders;
        private readonly Dictionary<string, Material> cache = new Dictionary<string, Material>();

        public MaterialCache(ShaderSet shaders)
        {
            this.shaders = shaders;
        }

        private static string Key(string kind, Color c, float f) =>
            $"{kind}_{c.r:0.000}_{c.g:0.000}_{c.b:0.000}_{c.a:0.000}_{f:0.000}";

        /// <summary>URP/Lit : reçoit la vraie lumière de la lanterne (Point Light).</summary>
        public Material Lit(Color color, float smoothness = 0.2f, bool doubleSided = false)
        {
            string k = Key(doubleSided ? "lit2" : "lit", color, smoothness);
            if (cache.TryGetValue(k, out Material m) && m != null) return m;
            m = MeshUtil.LitMaterial(shaders, "Lit " + k, color, smoothness);
            if (doubleSided && m.HasProperty("_Cull")) m.SetFloat("_Cull", 0f);
            cache[k] = m;
            return m;
        }

        /// <summary>URP/Unlit HDR : flamme, verre lumineux (alimente le Bloom).</summary>
        public Material Glow(Color color, float intensity)
        {
            string k = Key("glow", color, intensity);
            if (cache.TryGetValue(k, out Material m) && m != null) return m;
            m = ShaderSet.CreateMaterial(shaders != null ? shaders.unlit : null, ShaderSet.UnlitName, "Glow " + k);
            // SetVector : valeur HDR déjà linéaire (SetColor la convertirait encore)
            Vector4 lin = ColorUtil.ToShader(color, intensity);
            lin.w = 1f;
            if (m.HasProperty("_BaseColor")) m.SetVector("_BaseColor", lin);
            cache[k] = m;
            return m;
        }

        /// <summary>
        /// Tunisie/Figure : silhouettes en contre-jour, éclairées par la lanterne.
        /// shared = false : instance propre (fondu individuel d'un personnage).
        /// </summary>
        public Material Figure(Color color, float rim = 1.2f, bool doubleSided = false, float translucency = 0f, bool shared = true, Texture2D baseMap = null)
        {
            string texTag = baseMap != null ? baseMap.GetInstanceID().ToString() : "0";
            string k = Key(doubleSided ? $"fig2_{texTag}" : $"fig_{texTag}", color, rim + translucency * 10f);
            if (shared && cache.TryGetValue(k, out Material m) && m != null) return m;
            m = ShaderSet.CreateMaterial(shaders != null ? shaders.figure : null, ShaderSet.FigureName, "Figure " + k);
            m.SetColor("_BaseColor", color);
            m.SetFloat("_RimStrength", rim);
            m.SetFloat("_Translucency", translucency);
            m.SetFloat("_Cull", doubleSided ? 0f : 2f);
            if (baseMap != null && m.HasProperty("_BaseMap")) m.SetTexture("_BaseMap", baseMap);
            if (shared) cache[k] = m;
            return m;
        }
    }
}
