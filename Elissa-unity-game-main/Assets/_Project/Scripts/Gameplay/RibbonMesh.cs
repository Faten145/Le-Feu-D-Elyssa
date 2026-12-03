using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Rendering;

namespace Tunisie.Intro
{
    /// <summary>
    /// Ruban 3D procédural le long d'une suite de points (utilisé pour la lanière
    /// découpée au Lot 3 et pour le sillage de feu sur le contour au Lot 4).
    /// </summary>
    [RequireComponent(typeof(MeshFilter), typeof(MeshRenderer))]
    public sealed class RibbonMesh : MonoBehaviour
    {
        private Mesh mesh;
        private Material material;
        private static readonly int IdReveal = Shader.PropertyToID("_Reveal");
        private static readonly int IdBaseColor = Shader.PropertyToID("_BaseColor");
        private static readonly int IdIntensity = Shader.PropertyToID("_Intensity");

        public Material Material => material;

        public static RibbonMesh Create(Transform parent, string name, ShaderSet shaders, Color color, float intensity = 3.5f)
        {
            var go = new GameObject(name);
            go.transform.SetParent(parent, false);
            var mf = go.AddComponent<MeshFilter>();
            var mr = go.AddComponent<MeshRenderer>();
            mr.shadowCastingMode = ShadowCastingMode.Off;
            mr.receiveShadows = false;

            var ribbon = go.AddComponent<RibbonMesh>();
            ribbon.mesh = new Mesh { name = name + "_Mesh" };
            mf.sharedMesh = ribbon.mesh;

            ribbon.material = ShaderSet.CreateMaterial(
                shaders != null ? shaders.glowUnlit : null,
                ShaderSet.GlowUnlitName,
                name + "_Mat");
            if (ribbon.material.HasProperty(IdBaseColor)) ribbon.material.SetColor(IdBaseColor, color);
            if (ribbon.material.HasProperty(IdIntensity)) ribbon.material.SetFloat(IdIntensity, intensity);
            if (ribbon.material.HasProperty(IdReveal)) ribbon.material.SetFloat(IdReveal, 1f);
            mr.sharedMaterial = ribbon.material;
            return ribbon;
        }

        public void SetReveal(float t)
        {
            if (material != null && material.HasProperty(IdReveal))
                material.SetFloat(IdReveal, Mathf.Clamp01(t));
        }

        public void SetPoints(IReadOnlyList<Vector3> pts, float halfWidth, float yOffset = 0.04f)
        {
            if (mesh == null) return;
            int n = pts != null ? pts.Count : 0;
            if (n < 2)
            {
                mesh.Clear();
                return;
            }

            var cumLen = new float[n];
            float total = 0f;
            for (int i = 1; i < n; i++)
            {
                total += Vector3.Distance(pts[i - 1], pts[i]);
                cumLen[i] = total;
            }
            float invTotal = total > 1e-5f ? 1f / total : 1f;

            var verts = new Vector3[n * 2];
            var uvs = new Vector2[n * 2];
            var tris = new int[(n - 1) * 6];

            for (int i = 0; i < n; i++)
            {
                Vector3 fwd;
                if (i == 0) fwd = pts[1] - pts[0];
                else if (i == n - 1) fwd = pts[n - 1] - pts[n - 2];
                else fwd = pts[i + 1] - pts[i - 1];
                fwd.y = 0f;
                if (fwd.sqrMagnitude < 1e-6f) fwd = Vector3.forward;
                fwd.Normalize();
                Vector3 side = new Vector3(-fwd.z, 0f, fwd.x) * halfWidth;

                Vector3 c = pts[i] + Vector3.up * yOffset;
                verts[i * 2] = c - side;
                verts[i * 2 + 1] = c + side;

                float u = cumLen[i] * invTotal;
                uvs[i * 2] = new Vector2(u, 0f);
                uvs[i * 2 + 1] = new Vector2(u, 1f);
            }

            int t = 0;
            for (int i = 0; i < n - 1; i++)
            {
                int a = i * 2;
                int b = a + 1;
                int c = a + 2;
                int d = a + 3;
                tris[t++] = a; tris[t++] = c; tris[t++] = b;
                tris[t++] = b; tris[t++] = c; tris[t++] = d;
            }

            mesh.Clear();
            mesh.indexFormat = verts.Length > 65000 ? IndexFormat.UInt32 : IndexFormat.UInt16;
            mesh.SetVertices(verts);
            mesh.SetUVs(0, uvs);
            mesh.SetTriangles(tris, 0, true);
            mesh.RecalculateNormals();
            mesh.RecalculateBounds();
        }

        private void OnDestroy()
        {
            if (mesh != null) Destroy(mesh);
            if (material != null) Destroy(material);
        }
    }
}
