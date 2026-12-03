using System;
using UnityEngine;

namespace Tunisie.Intro
{
    /// <summary>Pose de caméra (position, rotation, champ de vision).</summary>
    public struct CameraPose
    {
        public Vector3 position;
        public Quaternion rotation;
        public float fov;

        public static CameraPose LookAt(Vector3 position, Vector3 target, float fov)
        {
            Vector3 d = target - position;
            Quaternion rot = d.sqrMagnitude > 1e-6f ? Quaternion.LookRotation(d, Vector3.up) : Quaternion.identity;
            return new CameraPose { position = position, rotation = rot, fov = fov };
        }

        public static CameraPose Lerp(CameraPose a, CameraPose b, float t)
        {
            return new CameraPose
            {
                position = Vector3.LerpUnclamped(a.position, b.position, t),
                rotation = Quaternion.Slerp(a.rotation, b.rotation, Mathf.Clamp01(t)),
                fov = Mathf.LerpUnclamped(a.fov, b.fov, t)
            };
        }
    }

    /// <summary>Un plan de caméra : renvoie une pose selon son temps local.</summary>
    public abstract class CameraShot
    {
        public abstract CameraPose Evaluate(float localTime);
    }

    /// <summary>Plan fixe.</summary>
    public sealed class StaticShot : CameraShot
    {
        private readonly CameraPose pose;
        public StaticShot(CameraPose pose) { this.pose = pose; }
        public StaticShot(Vector3 position, Vector3 target, float fov) { pose = CameraPose.LookAt(position, target, fov); }
        public override CameraPose Evaluate(float localTime) => pose;
    }

    /// <summary>Position et cible dynamiques (délégués) : suit un objet mobile.</summary>
    public sealed class LookAtShot : CameraShot
    {
        private readonly Func<Vector3> position;
        private readonly Func<Vector3> target;
        private readonly float fov;

        public LookAtShot(Func<Vector3> position, Func<Vector3> target, float fov)
        {
            this.position = position;
            this.target = target;
            this.fov = fov;
        }

        public override CameraPose Evaluate(float localTime)
        {
            Vector3 p = position != null ? position() : Vector3.zero;
            Vector3 t = target != null ? target() : p + Vector3.forward;
            return CameraPose.LookAt(p, t, fov);
        }
    }

    /// <summary>Travelling : de A vers B (position et cible), adouci.</summary>
    public sealed class DollyShot : CameraShot
    {
        private readonly Vector3 fromPos, toPos, fromLook, toLook;
        private readonly float duration, fromFov, toFov;

        public DollyShot(Vector3 fromPos, Vector3 toPos, Vector3 fromLook, Vector3 toLook, float duration, float fromFov, float toFov)
        {
            this.fromPos = fromPos;
            this.toPos = toPos;
            this.fromLook = fromLook;
            this.toLook = toLook;
            this.duration = Mathf.Max(0.01f, duration);
            this.fromFov = fromFov;
            this.toFov = toFov;
        }

        public override CameraPose Evaluate(float localTime)
        {
            float k = Mathf.SmoothStep(0f, 1f, Mathf.Clamp01(localTime / duration));
            return CameraPose.LookAt(Vector3.Lerp(fromPos, toPos, k), Vector3.Lerp(fromLook, toLook, k), Mathf.Lerp(fromFov, toFov, k));
        }
    }

    /// <summary>
    /// Suit une cible avec un décalage (repère monde ou local), amorti.
    /// Utilisé au Lot 2 (bateau, Élissa) et au Lot 4 (le joueur sur la carte).
    /// </summary>
    public sealed class FollowShot : CameraShot
    {
        private readonly Transform target;
        private readonly Vector3 offset;
        private readonly Vector3 lookOffset;
        private readonly bool localOffset;
        private readonly float damping;
        private readonly float fov;
        private Vector3 smoothed;
        private bool initialized;

        public FollowShot(Transform target, Vector3 offset, Vector3 lookOffset, float fov, float damping = 3f, bool localOffset = false)
        {
            this.target = target;
            this.offset = offset;
            this.lookOffset = lookOffset;
            this.fov = fov;
            this.damping = Mathf.Max(0f, damping);
            this.localOffset = localOffset;
        }

        public override CameraPose Evaluate(float localTime)
        {
            if (target == null) return CameraPose.LookAt(smoothed, smoothed + Vector3.forward, fov);
            Vector3 desired = target.position + (localOffset ? target.rotation * offset : offset);
            if (!initialized || damping <= 0f)
            {
                smoothed = desired;
                initialized = true;
            }
            else
            {
                smoothed = Vector3.Lerp(smoothed, desired, 1f - Mathf.Exp(-damping * Time.deltaTime));
            }
            return CameraPose.LookAt(smoothed, target.position + lookOffset, fov);
        }
    }

    /// <summary>
    /// Réalisateur caméra : coupe (Cut) ou fondu fluide (BlendTo) entre plans.
    /// Pendant un fondu, les DEUX plans restent évalués en direct : une
    /// transition depuis un objet mobile (bateau → Élissa) reste fluide.
    /// Ajoute un léger tremblé "caméra à l'épaule".
    /// Pas de Cinemachine : zéro dépendance, comportement maîtrisé.
    /// </summary>
    [DisallowMultipleComponent]
    public sealed class CameraDirector : MonoBehaviour
    {
        private Camera cam;
        private CameraSettings settings;
        private CameraShot current;
        private CameraShot previous;
        private float currentStart;
        private float previousStart;
        private float blendStart;
        private float blendDuration;
        private CameraPose lastPose;
        private bool hasPose;

        public Camera Camera => cam;
        public CameraShot Current => current;
        public bool IsBlending => previous != null;
        public CameraPose LastPose => lastPose;
        /// <summary>Multiplicateur du tremblé (0 = caméra parfaitement stable).</summary>
        public float HandheldScale { get; set; } = 1f;

        public void Initialize(Camera camera, CameraSettings cameraSettings)
        {
            cam = camera;
            settings = cameraSettings ?? new CameraSettings();
        }

        public void Cut(CameraShot shot)
        {
            if (shot == null) return;
            previous = null;
            current = shot;
            currentStart = Time.time;
        }

        public void BlendTo(CameraShot shot, float duration)
        {
            if (shot == null) return;
            if (current == null || duration <= 0f)
            {
                Cut(shot);
                return;
            }
            if (previous != null && hasPose)
            {
                // fondu interrompu : on part de la pose affichée actuellement
                previous = new StaticShot(lastPose);
                previousStart = Time.time;
            }
            else
            {
                previous = current;
                previousStart = currentStart;
            }
            current = shot;
            currentStart = Time.time;
            blendStart = Time.time;
            blendDuration = duration;
        }

        private void LateUpdate()
        {
            if (cam == null || current == null) return;
            float now = Time.time;
            CameraPose pose = current.Evaluate(now - currentStart);

            if (previous != null)
            {
                float k = (now - blendStart) / Mathf.Max(0.0001f, blendDuration);
                if (k >= 1f)
                {
                    previous = null;
                }
                else
                {
                    CameraPose from = previous.Evaluate(now - previousStart);
                    // smootherstep : départ et arrivée très doux
                    float e = k * k * k * (k * (k * 6f - 15f) + 10f);
                    pose = CameraPose.Lerp(from, pose, e);
                }
            }

            lastPose = pose;
            hasPose = true;

            // tremblé à l'épaule (bruit de Perlin, temps réel)
            float amp = settings != null ? settings.handheldAmplitude * HandheldScale : 0f;
            Quaternion shake = Quaternion.identity;
            if (amp > 0f)
            {
                float f = settings.handheldFrequency;
                float t = Time.time * f;
                float pitch = (Mathf.PerlinNoise(t, 0.37f) - 0.5f) * 2f * amp;
                float yaw = (Mathf.PerlinNoise(1.91f, t) - 0.5f) * 2f * amp;
                float roll = (Mathf.PerlinNoise(t * 0.7f, 5.3f) - 0.5f) * amp * 0.6f;
                shake = Quaternion.Euler(pitch, yaw, roll);
            }

            transform.SetPositionAndRotation(pose.position, pose.rotation * shake);
            if (pose.fov > 1f) cam.fieldOfView = pose.fov;
        }
    }
}
