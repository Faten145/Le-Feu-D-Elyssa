using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Rendering;

namespace Tunisie.Intro
{
    /// <summary>
    /// Lot 4 : Construit la carte 3D de la Tunisie (continent + Djerba + Kerkennah)
    /// posée sur le sable à partir du CSV réel, avec Carthage (point 0) devant l'enfant.
    /// </summary>
    public sealed class MapBuilder
    {
        public readonly struct PartMesh
        {
            public readonly int PartId;
            public readonly GameObject Go;
            public readonly Material Material;

            public PartMesh(int partId, GameObject go, Material material)
            {
                PartId = partId;
                Go = go;
                Material = material;
            }
        }

        public Transform Root { get; private set; }
        public ContourData Contour { get; private set; }
        public Spline MainlandSpline { get; private set; }
        public Material MapMaterial { get; private set; }
        public Texture2D DistanceTexture { get; private set; }
        public readonly List<PartMesh> Parts = new List<PartMesh>();
        public Vector3 CarthageWorld { get; private set; }
        public Vector3 MapCenterWorld { get; private set; }
        public float WorldPerNorm { get; private set; }
        public Vector2 AnchorCarthageXZ { get; private set; }
        public Vector2 CarthageNorm { get; private set; }

        public static MapBuilder Build(Transform parent, ContourData contour, ShaderSet shaders, System.Func<float, float, float> groundHeight)
        {
            var builder = new MapBuilder { Contour = contour };
            var root = new GameObject("TunisiaMap").transform;
            root.SetParent(parent, false);
            builder.Root = root;

            if (contour == null || contour.Mainland == null || contour.Mainland.Normalized == null)
            {
                Debug.LogWarning("[Intro] MapBuilder : contour introuvable.");
                return builder;
            }

            // Échelle : hauteur totale ~36 m sur la plage, Carthage (point 0) devant l'enfant
            Vector2 normSize = contour.NormalizedSize;
            float targetHeight = 36f;
            float scale = normSize.y > 1e-4f ? targetHeight / normSize.y : 36f;
            builder.WorldPerNorm = scale;
            builder.CarthageNorm = contour.Mainland.Normalized[0];
            builder.AnchorCarthageXZ = new Vector2(1.2f, -6.5f);

            float Ground(float x, float z) => groundHeight != null ? groundHeight(x, z) : 0f;

            Vector3 NormToWorld(Vector2 n, float yOffset = 0.08f)
            {
                Vector2 xz = builder.AnchorCarthageXZ + (n - builder.CarthageNorm) * scale;
                return new Vector3(xz.x, Ground(xz.x, xz.y) + yOffset, xz.y);
            }

            builder.CarthageWorld = NormToWorld(builder.CarthageNorm, 0.08f);
            builder.MapCenterWorld = NormToWorld(normSize * 0.5f, 0.08f);

            // Distance field & Material
            builder.DistanceTexture = DistanceField.BuildContourDistance(contour, 256, 384);
            Material mat = ShaderSet.CreateMaterial(
                shaders != null ? shaders.map : null,
                ShaderSet.MapName,
                "Tunisie_Map_Mat");
            if (mat.HasProperty("_DistTex")) mat.SetTexture("_DistTex", builder.DistanceTexture);
            if (mat.HasProperty("_FillAmount")) mat.SetFloat("_FillAmount", 0f);
            builder.MapMaterial = mat;

            float invW = normSize.x > 1e-5f ? 1f / normSize.x : 1f;
            float invH = normSize.y > 1e-5f ? 1f / normSize.y : 1f;

            foreach (ContourPart part in contour.Parts)
            {
                Vector2[] pts = part.Normalized;
                if (pts == null || pts.Length < 3) continue;

                int[] tris = PolygonUtil.Triangulate(pts);
                if (tris.Length < 3) continue;

                var verts = new Vector3[pts.Length];
                var uvs = new Vector2[pts.Length];
                for (int i = 0; i < pts.Length; i++)
                {
                    verts[i] = NormToWorld(pts[i], 0.06f);
                    uvs[i] = new Vector2(pts[i].x * invW, pts[i].y * invH);
                }

                var mesh = new Mesh { name = $"Tunisie_Part_{part.Id}" };
                mesh.indexFormat = verts.Length > 65000 ? IndexFormat.UInt32 : IndexFormat.UInt16;
                mesh.SetVertices(verts);
                mesh.SetUVs(0, uvs);
                mesh.SetTriangles(tris, 0, true);
                mesh.RecalculateNormals();
                mesh.RecalculateBounds();

                var go = new GameObject($"RegionPoly_{part.Id}");
                go.transform.SetParent(root, false);
                go.AddComponent<MeshFilter>().sharedMesh = mesh;
                var mr = go.AddComponent<MeshRenderer>();
                mr.sharedMaterial = mat;
                mr.shadowCastingMode = ShadowCastingMode.Off;
                builder.Parts.Add(new PartMesh(part.Id, go, mat));
            }

            // Spline Catmull-Rom sur la partie continentale (part 0)
            Vector2[] mainPts = contour.Mainland.Normalized;
            var worldPts = new List<Vector3>(mainPts.Length);
            for (int i = 0; i < mainPts.Length; i++)
                worldPts.Add(NormToWorld(mainPts[i], 0.09f));
            builder.MainlandSpline = new Spline(worldPts, closed: true, subdivisionsPerSegment: 3);

            root.gameObject.SetActive(false);
            return builder;
        }

        public Vector3 LonLatToWorld(double lon, double lat, System.Func<float, float, float> groundHeight, float yOffset = 0.08f)
        {
            if (Contour == null) return Vector3.zero;
            Vector2d utm = Contour.LonLatToUtmApprox(lon, lat);
            Vector2 n = Contour.Normalize(utm);
            Vector2 xz = AnchorCarthageXZ + (n - CarthageNorm) * WorldPerNorm;
            float y = groundHeight != null ? groundHeight(xz.x, xz.y) : 0f;
            return new Vector3(xz.x, y + yOffset, xz.y);
        }

        public Vector2 WorldToMapUv(Vector3 worldPos)
        {
            if (Contour == null || WorldPerNorm <= 1e-5f) return Vector2.zero;
            Vector2 n = CarthageNorm + (new Vector2(worldPos.x, worldPos.z) - AnchorCarthageXZ) / WorldPerNorm;
            Vector2 size = Contour.NormalizedSize;
            return new Vector2(size.x > 1e-5f ? n.x / size.x : 0f, size.y > 1e-5f ? n.y / size.y : 0f);
        }
    }
}
