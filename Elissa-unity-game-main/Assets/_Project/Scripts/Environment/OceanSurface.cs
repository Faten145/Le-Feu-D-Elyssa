using UnityEngine;
using UnityEngine.Rendering;

namespace Tunisie.Intro
{
    /// <summary>
    /// Crée et pilote la mer : maillage en grille à densité variable (fine
    /// près du centre, large au loin), matériau Tunisie/Ocean, temps commun.
    /// Fournit SampleHeight/SampleNormal pour les objets flottants.
    /// </summary>
    [DefaultExecutionOrder(-500)] // le temps des vagues est fixé avant les autres Update
    [DisallowMultipleComponent]
    public sealed class OceanSurface : MonoBehaviour
    {
        private static readonly int IdWaveTime = Shader.PropertyToID("_TunisieWaveTime");
        private static readonly int IdDeep = Shader.PropertyToID("_DeepColor");
        private static readonly int IdShallow = Shader.PropertyToID("_ShallowColor");
        private static readonly int IdScatter = Shader.PropertyToID("_ScatterColor");
        private static readonly int IdFoam = Shader.PropertyToID("_FoamColor");
        private static readonly int IdDepthRange = Shader.PropertyToID("_DepthRange");
        private static readonly int IdFresnel = Shader.PropertyToID("_FresnelPower");
        private static readonly int IdRefl = Shader.PropertyToID("_ReflectionStrength");
        private static readonly int IdSpecPow = Shader.PropertyToID("_SunSpecPower");
        private static readonly int IdSpecInt = Shader.PropertyToID("_SunSpecIntensity");
        private static readonly int IdPath = Shader.PropertyToID("_SunPathIntensity");
        private static readonly int IdScatterStr = Shader.PropertyToID("_ScatterStrength");
        private static readonly int IdDetailStr = Shader.PropertyToID("_DetailNormalStrength");
        private static readonly int IdDetailScale = Shader.PropertyToID("_DetailScale");
        private static readonly int IdDetailFade = Shader.PropertyToID("_DetailFadeDistance");
        private static readonly int IdFoamShore = Shader.PropertyToID("_FoamShoreDepth");
        private static readonly int IdFoamCrest = Shader.PropertyToID("_FoamCrest");
        private static readonly int IdShore = Shader.PropertyToID("_ShoreParams");
        private static readonly int IdUseShore = Shader.PropertyToID("_UseShore");
        private static readonly int[] IdWaves =
        {
            Shader.PropertyToID("_WaveA"), Shader.PropertyToID("_WaveB"),
            Shader.PropertyToID("_WaveC"), Shader.PropertyToID("_WaveD")
        };

        private Material material;
        private Mesh mesh;

        public OceanSettings Settings { get; private set; }
        public Material Material => material;
        /// <summary>Temps des vagues (identique côté shader).</summary>
        public float WaveTime { get; private set; }

        public static OceanSurface Create(Transform parent, OceanSettings settings, ShaderSet shaders)
        {
            var go = new GameObject("Ocean");
            go.transform.SetParent(parent, false);
            settings ??= new OceanSettings();
            go.transform.position = new Vector3(settings.centerXZ.x, settings.waterLevel, settings.centerXZ.y);

            var ocean = go.AddComponent<OceanSurface>();
            ocean.Settings = settings;
            ocean.mesh = BuildGrid(Mathf.Clamp(settings.resolution, 16, 512), settings.halfSize);
            go.AddComponent<MeshFilter>().sharedMesh = ocean.mesh;

            ocean.material = ShaderSet.CreateMaterial(shaders != null ? shaders.ocean : null, ShaderSet.OceanName, "Ocean (runtime)");
            var mr = go.AddComponent<MeshRenderer>();
            mr.sharedMaterial = ocean.material;
            mr.shadowCastingMode = ShadowCastingMode.Off;
            mr.receiveShadows = false;
            mr.lightProbeUsage = LightProbeUsage.Off;
            mr.reflectionProbeUsage = ReflectionProbeUsage.Off;

            ocean.PushParameters();
            ocean.UpdateTime();
            return ocean;
        }

        private void Update()
        {
            UpdateTime();
            PushParameters(); // bon marché : permet le réglage en direct dans l'Inspector
        }

        private void UpdateTime()
        {
            WaveTime = Time.timeSinceLevelLoad;
            Shader.SetGlobalFloat(IdWaveTime, WaveTime);
        }

        /// <summary>Hauteur monde de la surface à la verticale de (x, z).</summary>
        public float SampleHeight(Vector3 worldPos)
        {
            return WaveFunction.SampleHeight(Settings, worldPos.x, worldPos.z, WaveTime);
        }

        public void Sample(Vector3 worldPos, out float height, out Vector3 normal)
        {
            WaveFunction.Sample(Settings, worldPos.x, worldPos.z, WaveTime, out height, out normal);
        }

        public void PushParameters()
        {
            if (material == null || Settings == null) return;
            OceanSettings s = Settings;
            material.SetColor(IdDeep, s.deepColor);
            material.SetColor(IdShallow, s.shallowColor);
            material.SetColor(IdScatter, s.scatterColor);
            material.SetColor(IdFoam, s.foamColor);
            material.SetFloat(IdDepthRange, s.depthRange);
            material.SetFloat(IdFresnel, s.fresnelPower);
            material.SetFloat(IdRefl, s.reflectionStrength);
            material.SetFloat(IdSpecPow, s.sunSpecPower);
            material.SetFloat(IdSpecInt, s.sunSpecIntensity);
            material.SetFloat(IdPath, s.sunPathIntensity);
            material.SetFloat(IdScatterStr, s.scatterStrength);
            material.SetFloat(IdDetailStr, s.detailNormalStrength);
            material.SetFloat(IdDetailScale, s.detailScale);
            material.SetFloat(IdDetailFade, s.detailFadeDistance);
            material.SetFloat(IdFoamShore, s.foamShoreDepth);
            material.SetFloat(IdFoamCrest, s.foamCrest);
            material.SetVector(IdShore, new Vector4(s.shoreZ, s.shoreSlope, s.shoreDampDepth, s.shoreMinAmplitude));
            material.SetFloat(IdUseShore, s.useShore ? 1f : 0f);
            for (int i = 0; i < IdWaves.Length; i++)
            {
                Vector4 w = (s.waves != null && i < s.waves.Length && s.waves[i] != null)
                    ? s.waves[i].ToVector()
                    : new Vector4(0f, -1f, 0f, 10f); // vague nulle
                material.SetVector(IdWaves[i], w);
            }
        }

        /// <summary>
        /// Grille carrée centrée ; coordonnée u ∈ [-1,1] remappée par
        /// x = H·(0,15·u + 0,85·u³) : ~1,4 m entre sommets au centre, plusieurs
        /// dizaines de mètres au bord (caché par le brouillard).
        /// </summary>
        private static Mesh BuildGrid(int res, float halfSize)
        {
            int n = res + 1;
            var verts = new Vector3[n * n];
            var uvs = new Vector2[n * n];
            var normals = new Vector3[n * n];
            for (int j = 0; j < n; j++)
            {
                float v = j / (float)res * 2f - 1f;
                float z = Remap(v) * halfSize;
                for (int i = 0; i < n; i++)
                {
                    float u = i / (float)res * 2f - 1f;
                    float x = Remap(u) * halfSize;
                    int k = j * n + i;
                    verts[k] = new Vector3(x, 0f, z);
                    uvs[k] = new Vector2(i / (float)res, j / (float)res);
                    normals[k] = Vector3.up;
                }
            }

            var tris = new int[res * res * 6];
            int t = 0;
            for (int j = 0; j < res; j++)
            {
                for (int i = 0; i < res; i++)
                {
                    int a = j * n + i;
                    int b = a + 1;
                    int c = a + n;
                    int d = c + 1;
                    // sens horaire vu du dessus (face avant Unity)
                    tris[t++] = a; tris[t++] = c; tris[t++] = b;
                    tris[t++] = b; tris[t++] = c; tris[t++] = d;
                }
            }

            var mesh = new Mesh { name = "OceanGrid" };
            mesh.indexFormat = verts.Length > 65000 ? IndexFormat.UInt32 : IndexFormat.UInt16;
            mesh.SetVertices(verts);
            mesh.SetNormals(normals);
            mesh.SetUVs(0, uvs);
            mesh.SetTriangles(tris, 0, false);
            // bornes élargies : le shader déplace les sommets
            mesh.bounds = new Bounds(Vector3.zero, new Vector3(halfSize * 2f, 30f, halfSize * 2f));
            return mesh;
        }

        private static float Remap(float u)
        {
            float a = Mathf.Abs(u);
            return Mathf.Sign(u) * (0.15f * a + 0.85f * a * a * a);
        }

        private void OnDestroy()
        {
            if (material != null) Destroy(material);
            if (mesh != null) Destroy(mesh);
        }
    }
}
