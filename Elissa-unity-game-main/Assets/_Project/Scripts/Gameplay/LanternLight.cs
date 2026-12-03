using UnityEngine;
using UnityEngine.Rendering;

namespace Tunisie.Intro
{
    /// <summary>
    /// La lanterne : la SEULE couleur chaude vive de la scène.
    /// - modèle procédural (ou slot "lanternModel")
    /// - flamme HDR vacillante (alimente le Bloom)
    /// - Point Light URP (éclaire sable et objets URP/Lit)
    /// - variables globales _TunisieLanternPos/Color (éclaire les shaders maison)
    /// - suit une main avec un léger balancement de pendule
    /// - TransferTo() : passe de main en main en douceur
    /// </summary>
    [DisallowMultipleComponent]
    public sealed class LanternLight : MonoBehaviour
    {
        private static readonly int IdPos = Shader.PropertyToID("_TunisieLanternPos");
        private static readonly int IdColor = Shader.PropertyToID("_TunisieLanternColor");

        public static readonly Color FlameColor = new Color(1f, 0.58f, 0.24f);

        private Light pointLight;
        private Transform flame;
        private Transform holder;
        private Vector3 holderOffset;
        private AudioSource loop;

        // pendule
        private Vector2 swing;       // angles (x, z)
        private Vector2 swingVel;
        private Vector3 lastHolderPos;
        private bool hasLast;

        // transfert entre deux mains
        private Vector3 transferStartPos;
        private float transferT = 1f, transferDuration;

        public float Intensity = 2.4f;
        public float Range = 7f;
        /// <summary>Multiplicateur global (Lot 4 : la lanterne grandit).</summary>
        public float Brightness { get; set; } = 1f;
        /// <summary>Position cible optionnelle vers laquelle la flamme penche (boussole-mémoire).</summary>
        public Vector3? CompassTarget { get; set; }
        public bool IsLit { get; private set; } = true;
        public bool IsTransferring => transferT < 1f;
        public Transform Holder => holder;
        public Vector3 FlamePosition => flame != null ? flame.position : transform.position;

        public static LanternLight Create(Transform parent, CastSettings cast, MaterialCache mats, AmbientAudio audio)
        {
            var go = new GameObject("Lanterne");
            go.transform.SetParent(parent, false);
            var lantern = go.AddComponent<LanternLight>();
            var model = new GameObject("Modele").transform;
            model.SetParent(go.transform, false);
            // pivot = anneau de la poignée (la lanterne pend sous la main)
            model.localPosition = new Vector3(0f, -0.36f, 0f);

            if (cast != null && cast.lanternModel != null)
            {
                Instantiate(cast.lanternModel, model, false);
                lantern.flame = new GameObject("Flamme").transform;
                lantern.flame.SetParent(model, false);
                lantern.flame.localPosition = new Vector3(0f, 0.12f, 0f);
            }
            else
            {
                BuildModel(model, mats, out lantern.flame);
            }

            var lightGo = new GameObject("Lumiere");
            lightGo.transform.SetParent(lantern.flame, false);
            lantern.pointLight = lightGo.AddComponent<Light>();
            lantern.pointLight.type = LightType.Point;
            lantern.pointLight.color = FlameColor;
            lantern.pointLight.range = lantern.Range;
            lantern.pointLight.intensity = lantern.Intensity;
            lantern.pointLight.shadows = LightShadows.None;

            if (audio != null && audio.FlameLoop != null)
            {
                lantern.loop = go.AddComponent<AudioSource>();
                lantern.loop.clip = audio.FlameLoop;
                lantern.loop.loop = true;
                lantern.loop.spatialBlend = 1f;
                lantern.loop.minDistance = 1.5f;
                lantern.loop.maxDistance = 25f;
                lantern.loop.rolloffMode = AudioRolloffMode.Linear;
                lantern.loop.volume = 0.35f;
                lantern.loop.Play();
            }
            return lantern;
        }

        private static void BuildModel(Transform model, MaterialCache mats, out Transform flame)
        {
            Material metal = mats.Lit(new Color(0.16f, 0.12f, 0.08f), 0.55f);
            Material glass = mats.Glow(new Color(1f, 0.55f, 0.22f), 1.4f);
            Material fire = mats.Glow(new Color(1f, 0.62f, 0.25f), 9f);
            Material core = mats.Glow(new Color(1f, 0.85f, 0.55f), 14f);

            Shapes.Prim("Socle", model, PrimitiveType.Cube, metal, new Vector3(0f, 0f, 0f), Vector3.zero, new Vector3(0.16f, 0.03f, 0.16f));
            Shapes.Prim("Verre", model, PrimitiveType.Cube, glass, new Vector3(0f, 0.12f, 0f), Vector3.zero, new Vector3(0.12f, 0.2f, 0.12f), false);
            for (int i = 0; i < 4; i++)
            {
                float x = (i % 2 == 0 ? -1f : 1f) * 0.07f;
                float z = (i < 2 ? -1f : 1f) * 0.07f;
                Shapes.Prim("Montant", model, PrimitiveType.Cube, metal, new Vector3(x, 0.12f, z), Vector3.zero, new Vector3(0.018f, 0.22f, 0.018f));
            }
            Shapes.Part("Toit", model, Shapes.Lathe(new System.Collections.Generic.List<Vector2>
            {
                new Vector2(0.11f, 0.23f), new Vector2(0.10f, 0.25f), new Vector2(0.02f, 0.33f), new Vector2(0.015f, 0.34f)
            }, 4, "LanternRoof"), metal, Vector3.zero, new Vector3(0f, 45f, 0f), Vector3.one);
            Shapes.Prim("Anneau", model, PrimitiveType.Cylinder, metal, new Vector3(0f, 0.36f, 0f), new Vector3(90f, 0f, 0f), new Vector3(0.05f, 0.006f, 0.05f));

            flame = new GameObject("Flamme").transform;
            flame.SetParent(model, false);
            flame.localPosition = new Vector3(0f, 0.1f, 0f);
            Shapes.Prim("Feu", flame, PrimitiveType.Sphere, fire, Vector3.zero, Vector3.zero, new Vector3(0.045f, 0.09f, 0.045f), false);
            Shapes.Prim("Coeur", flame, PrimitiveType.Sphere, core, new Vector3(0f, -0.01f, 0f), Vector3.zero, new Vector3(0.022f, 0.045f, 0.022f), false);
            foreach (Renderer r in flame.GetComponentsInChildren<Renderer>()) r.shadowCastingMode = ShadowCastingMode.Off;
        }

        /// <summary>Accroche immédiatement la lanterne à une main.</summary>
        public void SetHolder(Transform hand, Vector3 offset = default)
        {
            holder = hand;
            holderOffset = offset;
            transferT = 1f;
            hasLast = false;
            if (hand != null) transform.position = hand.TransformPoint(offset);
        }

        /// <summary>Passe la lanterne à une autre main, en arc, sur 'duration' secondes.</summary>
        public void TransferTo(Transform hand, float duration, Vector3 offset = default)
        {
            transferStartPos = transform.position;
            holder = hand;
            holderOffset = offset;
            transferDuration = Mathf.Max(0.05f, duration);
            transferT = 0f;
        }

        public void SetLit(bool lit)
        {
            IsLit = lit;
            if (flame != null) flame.gameObject.SetActive(lit);
            if (loop != null) { if (lit && !loop.isPlaying) loop.Play(); else if (!lit) loop.Stop(); }
        }

        private void LateUpdate()
        {
            float dt = Mathf.Max(Time.deltaTime, 1e-4f);
            if (holder != null)
            {
                Vector3 target = holder.TransformPoint(holderOffset);
                if (transferT < 1f)
                {
                    transferT = Mathf.Min(1f, transferT + dt / transferDuration);
                    float e = transferT * transferT * (3f - 2f * transferT);
                    target = Vector3.Lerp(transferStartPos, target, e) + Vector3.up * Mathf.Sin(Mathf.PI * transferT) * 0.12f;
                }

                // pendule amorti, excité par l'accélération de la main
                if (hasLast)
                {
                    Vector3 v = (target - lastHolderPos) / dt;
                    Vector3 local = Quaternion.Inverse(Quaternion.Euler(0f, holder.eulerAngles.y, 0f)) * v;
                    swingVel += new Vector2(local.z, -local.x) * 18f * dt;
                }
                swingVel += -swing * 40f * dt;     // ressort
                swingVel *= Mathf.Exp(-3.5f * dt); // amortissement
                swing += swingVel * dt;
                swing = Vector2.ClampMagnitude(swing, 25f);
                lastHolderPos = target;
                hasLast = true;

                transform.SetPositionAndRotation(target, Quaternion.Euler(swing.x, holder.eulerAngles.y, swing.y));
            }

            // vacillement de la flamme + inclinaison vers l'objectif (boussole-mémoire)
            float t = Time.time;
            float n = Mathf.PerlinNoise(t * 7.3f, 0.3f) * 0.6f + Mathf.PerlinNoise(t * 17f, 2.1f) * 0.4f;
            float flicker = 0.85f + 0.3f * n;
            float b = IsLit ? Brightness : 0f;
            if (flame != null)
            {
                flame.localScale = new Vector3(1f, 0.9f + 0.25f * n, 1f);
                Quaternion targetFlameRot = Quaternion.identity;
                if (CompassTarget.HasValue)
                {
                    Vector3 toObj = CompassTarget.Value - flame.position;
                    toObj.y = 0f;
                    if (toObj.sqrMagnitude > 0.25f)
                    {
                        Vector3 localDir = flame.parent != null
                            ? flame.parent.InverseTransformDirection(toObj.normalized)
                            : toObj.normalized;
                        float leanX = Mathf.Clamp(localDir.z * 26f, -26f, 26f);
                        float leanZ = Mathf.Clamp(-localDir.x * 26f, -26f, 26f);
                        targetFlameRot = Quaternion.Euler(leanX, 0f, leanZ);
                    }
                }
                flame.localRotation = Quaternion.Slerp(flame.localRotation, targetFlameRot, 1f - Mathf.Exp(-6f * dt));
            }
            if (pointLight != null)
            {
                pointLight.intensity = Intensity * flicker * b;
                pointLight.range = Range * Mathf.Max(0.2f, Mathf.Sqrt(Mathf.Max(b, 0f)));
                pointLight.enabled = b > 0.001f;
            }

            Vector3 p = FlamePosition;
            Shader.SetGlobalVector(IdPos, new Vector4(p.x, p.y, p.z, Range * Mathf.Max(0.2f, Mathf.Sqrt(Mathf.Max(b, 0f)))));
            Shader.SetGlobalVector(IdColor, ColorUtil.ToShader(FlameColor, Intensity * 0.9f * flicker * b));
        }

        private void OnDisable()
        {
            Shader.SetGlobalVector(IdColor, Vector4.zero);
        }
    }
}
