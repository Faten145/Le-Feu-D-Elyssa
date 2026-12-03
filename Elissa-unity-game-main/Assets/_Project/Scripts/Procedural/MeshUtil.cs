using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Rendering;

namespace Tunisie.Intro
{
    /// <summary>Outils de maillage procédural (réutilisés par la PropFactory au Lot 2).</summary>
    public static class MeshUtil
    {
        private static Mesh cachedSphere;

        /// <summary>
        /// Mesh de la sphère primitive Unity (mis en cache). Disponible en build.
        /// </summary>
        public static Mesh PrimitiveSphere()
        {
            if (cachedSphere != null) return cachedSphere;
            GameObject tmp = GameObject.CreatePrimitive(PrimitiveType.Sphere);
            MeshFilter mf = tmp.GetComponent<MeshFilter>();
            cachedSphere = mf != null ? mf.sharedMesh : null;
            Object.Destroy(tmp);
            return cachedSphere;
        }

        /// <summary>
        /// "Dé-soude" les triangles : chaque face a ses propres sommets
        /// -> normales plates (style low-poly).
        /// </summary>
        public static Mesh FlatShaded(Vector3[] verts, int[] tris, string name)
        {
            return FlatShaded(verts, tris, null, name);
        }

        /// <summary>Variante avec coordonnées UV conservées par sommet.</summary>
        public static Mesh FlatShaded(Vector3[] verts, int[] tris, Vector2[] uvs, string name)
        {
            bool hasUvs = uvs != null && uvs.Length == verts.Length;
            var outV = new Vector3[tris.Length];
            var outU = hasUvs ? new Vector2[tris.Length] : null;
            var outT = new int[tris.Length];
            for (int i = 0; i < tris.Length; i++)
            {
                int idx = tris[i];
                outV[i] = verts[idx];
                if (hasUvs) outU[i] = uvs[idx];
                outT[i] = i;
            }
            var m = new Mesh { name = name };
            m.indexFormat = outV.Length > 65000 ? IndexFormat.UInt32 : IndexFormat.UInt16;
            m.SetVertices(outV);
            if (hasUvs) m.SetUVs(0, outU);
            m.SetTriangles(outT, 0, true);
            m.RecalculateNormals();
            m.RecalculateBounds();
            return m;
        }

        /// <summary>Rocher low-poly : sphère déformée par du bruit, base aplatie.</summary>
        public static Mesh Rock(int seed, float roughness = 0.35f)
        {
            Mesh src = PrimitiveSphere();
            if (src == null) return null;
            Vector3[] v = src.vertices;
            int[] t = src.triangles;
            var rng = new System.Random(seed);
            float ox = (float)rng.NextDouble() * 100f;
            float oz = (float)rng.NextDouble() * 100f;
            Vector3 stretch = new Vector3(0.8f + (float)rng.NextDouble() * 0.6f, 0.5f + (float)rng.NextDouble() * 0.4f, 0.8f + (float)rng.NextDouble() * 0.6f);
            var dict = new Dictionary<Vector3, Vector3>(); // même position -> même déformation (coutures UV)
            for (int i = 0; i < v.Length; i++)
            {
                if (!dict.TryGetValue(v[i], out Vector3 p))
                {
                    Vector3 d = v[i].normalized;
                    float n = ProceduralTextures.Fbm(d.x * 2.1f + ox, d.z * 2.1f + d.y * 1.7f + oz, seed, 3);
                    float r = 0.5f * (1f + (n - 0.5f) * 2f * roughness);
                    p = Vector3.Scale(d * r, stretch);
                    if (p.y < -0.05f) p.y = -0.05f; // base posée au sol
                    dict[v[i]] = p;
                }
                v[i] = p;
            }
            return FlatShaded(v, t, "Rock");
        }

        /// <summary>Heightfield en grille régulière (x : [x0,x1], z : [z0,z1]).</summary>
        public static Mesh HeightField(string name, float x0, float x1, float z0, float z1, int resX, int resZ,
                                       System.Func<float, float, float> height, System.Func<float, float, Vector2> uv)
        {
            resX = Mathf.Max(1, resX);
            resZ = Mathf.Max(1, resZ);
            int nx = resX + 1;
            int nz = resZ + 1;
            var verts = new Vector3[nx * nz];
            var uvs = new Vector2[nx * nz];
            for (int j = 0; j < nz; j++)
            {
                float z = Mathf.Lerp(z0, z1, j / (float)resZ);
                for (int i = 0; i < nx; i++)
                {
                    float x = Mathf.Lerp(x0, x1, i / (float)resX);
                    int k = j * nx + i;
                    verts[k] = new Vector3(x, height != null ? height(x, z) : 0f, z);
                    uvs[k] = uv != null ? uv(x, z) : new Vector2(i / (float)resX, j / (float)resZ);
                }
            }
            var tris = new int[resX * resZ * 6];
            int t = 0;
            for (int j = 0; j < resZ; j++)
            {
                for (int i = 0; i < resX; i++)
                {
                    int a = j * nx + i;
                    int b = a + 1;
                    int c = a + nx;
                    int d = c + 1;
                    tris[t++] = a; tris[t++] = c; tris[t++] = b;
                    tris[t++] = b; tris[t++] = c; tris[t++] = d;
                }
            }
            var m = new Mesh { name = name };
            m.indexFormat = verts.Length > 65000 ? IndexFormat.UInt32 : IndexFormat.UInt16;
            m.SetVertices(verts);
            m.SetUVs(0, uvs);
            m.SetTriangles(tris, 0, true);
            m.RecalculateNormals();
            m.RecalculateTangents();
            return m;
        }

        /// <summary>Matériau URP/Lit simple (aucun mot-clé activé : sûr en build).</summary>
        public static Material LitMaterial(ShaderSet shaders, string name, Color color, float smoothness, Texture2D baseMap = null)
        {
            Material m = ShaderSet.CreateMaterial(shaders != null ? shaders.lit : null, ShaderSet.LitName, name);
            if (m.HasProperty("_BaseColor")) m.SetColor("_BaseColor", color);
            if (m.HasProperty("_Color")) m.SetColor("_Color", color);
            if (m.HasProperty("_Smoothness")) m.SetFloat("_Smoothness", smoothness);
            if (m.HasProperty("_Metallic")) m.SetFloat("_Metallic", 0f);
            if (baseMap != null)
            {
                if (m.HasProperty("_BaseMap")) m.SetTexture("_BaseMap", baseMap);
                if (m.HasProperty("_MainTex")) m.SetTexture("_MainTex", baseMap);
            }
            return m;
        }
    }
}
