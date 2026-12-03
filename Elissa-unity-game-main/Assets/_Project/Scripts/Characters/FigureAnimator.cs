using System;
using UnityEngine;

namespace Tunisie.Intro
{
    /// <summary>
    /// Animation procédurale simple : marche (rebond, balancier des bras et
    /// des jambes), respiration, orientation douce, poses de bras (donner,
    /// recevoir, lever la lanterne), saut en arc (descente du bateau), fondu.
    /// Les phases pilotent l'animateur et attendent IsWalking / IsJumping.
    /// </summary>
    [DisallowMultipleComponent]
    public sealed class FigureAnimator : MonoBehaviour
    {
        private FigureRig rig;
        private Func<float, float, float> ground;

        private Vector3? walkTarget;
        private float speed = 1.2f;
        private float currentSpeed;
        private float walkPhase;
        private float desiredYaw;
        private Vector3? lookPoint;

        private bool jumping;
        private Vector3 jumpFrom, jumpTo;
        private float jumpT, jumpDuration;

        private Vector3 armLTarget, armRTarget;   // angles (x avant, z écart)
        private bool armLOverride, armROverride;
        private Vector3 armLCurrent, armRCurrent;
        private float fade = 1f, fadeTarget = 1f, fadeSpeed = 1f;

        public FigureRig Rig => rig;
        public bool IsWalking => walkTarget.HasValue;
        public bool IsJumping => jumping;
        public bool IsFading => !Mathf.Approximately(fade, fadeTarget);
        public bool FollowGround { get; set; } = true;
        /// <summary>false = le personnage est porté par un parent (bateau) : pas de déplacement ni de rotation imposés.</summary>
        public bool ControlTransform { get; set; } = true;
        public float BreathAmount { get; set; } = 1f;

        public void Initialize(FigureRig figure, Func<float, float, float> groundHeight)
        {
            rig = figure;
            ground = groundHeight;
            desiredYaw = transform.eulerAngles.y;
        }

        // ------------------------------------------------------------- API
        public void WalkTo(Vector3 target, float walkSpeed)
        {
            walkTarget = new Vector3(target.x, 0f, target.z);
            speed = Mathf.Max(0.1f, walkSpeed);
        }

        public void StopWalking()
        {
            walkTarget = null;
        }

        public void FaceTowards(Vector3 point)
        {
            Vector3 d = point - transform.position;
            d.y = 0f;
            if (d.sqrMagnitude > 1e-4f) desiredYaw = Quaternion.LookRotation(d).eulerAngles.y;
        }

        public void FaceYaw(float yaw) => desiredYaw = yaw;

        /// <summary>Tête orientée vers un point (null = droit devant).</summary>
        public void LookAt(Vector3? point) => lookPoint = point;

        /// <summary>Pose d'un bras : x = levée vers l'avant (degrés, négatif = vers l'avant), z = écart.</summary>
        public void SetArmPose(bool left, Vector3 euler)
        {
            if (left) { armLTarget = euler; armLOverride = true; }
            else { armRTarget = euler; armROverride = true; }
        }

        public void ClearArmPose(bool left)
        {
            if (left) armLOverride = false;
            else armROverride = false;
        }

        public void ClearArmPoses()
        {
            armLOverride = false;
            armROverride = false;
        }

        /// <summary>Saut en arc vers une position monde (descente du bateau).</summary>
        public void JumpTo(Vector3 worldTarget, float duration)
        {
            jumpFrom = transform.position;
            jumpTo = worldTarget;
            jumpT = 0f;
            jumpDuration = Mathf.Max(0.1f, duration);
            jumping = true;
            walkTarget = null;
        }

        public void FadeTo(float target, float seconds)
        {
            fadeTarget = Mathf.Clamp01(target);
            fadeSpeed = 1f / Mathf.Max(0.01f, seconds);
            // réapparition : le personnage a pu être désactivé à fondu 0
            if (fadeTarget > 0f && rig != null && rig.Root != null && !rig.Root.gameObject.activeSelf)
            {
                fade = Mathf.Max(fade, 0.002f);
                rig.SetFade(fade);
            }
        }

        public void SetFadeImmediate(float f)
        {
            fade = fadeTarget = Mathf.Clamp01(f);
            rig?.SetFade(fade);
        }

        /// <summary>Place instantanément (sauts debug).</summary>
        public void Teleport(Vector3 pos, float yaw)
        {
            walkTarget = null;
            jumping = false;
            if (FollowGround && ground != null) pos.y = ground(pos.x, pos.z);
            transform.SetPositionAndRotation(pos, Quaternion.Euler(0f, yaw, 0f));
            desiredYaw = yaw;
        }

        // ----------------------------------------------------------- update
        private void Update()
        {
            if (rig == null) return;
            float dt = Time.deltaTime;
            Vector3 pos = transform.position;

            if (!ControlTransform && !jumping)
            {
                // porté par le bateau : seul le corps s'anime (voir plus bas)
                currentSpeed = 0f;
            }
            else if (jumping)
            {
                jumpT += dt / jumpDuration;
                float t = Mathf.Clamp01(jumpT);
                pos = Vector3.Lerp(jumpFrom, jumpTo, t) + Vector3.up * Mathf.Sin(Mathf.PI * t) * 0.45f;
                if (t >= 1f) jumping = false;
                transform.position = pos;
            }
            else if (walkTarget.HasValue)
            {
                Vector3 to = walkTarget.Value - new Vector3(pos.x, 0f, pos.z);
                float dist = to.magnitude;
                // accélère au départ, ralentit à l'arrivée
                float wanted = dist < 0.6f ? speed * Mathf.Clamp01(dist / 0.6f + 0.2f) : speed;
                currentSpeed = Mathf.MoveTowards(currentSpeed, wanted, dt * 2.5f);
                if (dist < 0.04f)
                {
                    walkTarget = null;
                    currentSpeed = 0f;
                }
                else
                {
                    Vector3 step = to / dist * Mathf.Min(dist, currentSpeed * dt);
                    pos += step;
                    desiredYaw = Quaternion.LookRotation(to).eulerAngles.y;
                }
            }
            else
            {
                currentSpeed = Mathf.MoveTowards(currentSpeed, 0f, dt * 3f);
            }

            if (ControlTransform && !jumping)
            {
                if (FollowGround && ground != null) pos.y = ground(pos.x, pos.z);
                transform.position = pos;
            }

            // orientation douce
            if (ControlTransform || jumping)
            {
                float yaw = Mathf.MoveTowardsAngle(transform.eulerAngles.y, desiredYaw, 220f * dt);
                transform.rotation = Quaternion.Euler(0f, yaw, 0f);
            }

            // cycle de marche
            float moving = Mathf.Clamp01(currentSpeed / Mathf.Max(0.1f, speed));
            walkPhase += dt * currentSpeed * (rig.Height < 1.4f ? 3.6f : 2.6f);
            float s = Mathf.Sin(walkPhase * Mathf.PI);
            float breath = Mathf.Sin(Time.time * 1.6f) * 0.006f * BreathAmount;
            if (rig.Body != null) rig.Body.localPosition = new Vector3(0f, Mathf.Abs(s) * 0.025f * moving + breath, 0f);
            if (rig.LegL != null) rig.LegL.localRotation = Quaternion.Euler(s * 28f * moving, 0f, 0f);
            if (rig.LegR != null) rig.LegR.localRotation = Quaternion.Euler(-s * 28f * moving, 0f, 0f);

            // bras : balancier par défaut (légèrement écartés à l'arrêt pour les manches royales), ou pose imposée (lissée)
            float armSpread = Mathf.Lerp(13f, 8f, moving);
            Vector3 swingL = new Vector3(-s * 16f * moving, 0f, -armSpread);
            Vector3 swingR = new Vector3(s * 16f * moving, 0f, armSpread);
            armLCurrent = Vector3.Lerp(armLCurrent, armLOverride ? armLTarget : swingL, 1f - Mathf.Exp(-8f * dt));
            armRCurrent = Vector3.Lerp(armRCurrent, armROverride ? armRTarget : swingR, 1f - Mathf.Exp(-8f * dt));
            if (rig.IsProcedural)
            {
                if (rig.ArmL != null) rig.ArmL.localRotation = Quaternion.Euler(armLCurrent);
                if (rig.ArmR != null) rig.ArmR.localRotation = Quaternion.Euler(armRCurrent);
            }

            // tête
            if (rig.Head != null)
            {
                Quaternion target = Quaternion.identity;
                if (lookPoint.HasValue)
                {
                    Vector3 d = rig.Head.parent.InverseTransformDirection(lookPoint.Value - rig.Head.position);
                    if (d.sqrMagnitude > 1e-4f)
                    {
                        Quaternion q = Quaternion.LookRotation(d);
                        Vector3 e = q.eulerAngles;
                        float pitch = Mathf.Clamp(Mathf.DeltaAngle(0f, e.x), -25f, 25f);
                        float hyaw = Mathf.Clamp(Mathf.DeltaAngle(0f, e.y), -60f, 60f);
                        target = Quaternion.Euler(pitch, hyaw, 0f);
                    }
                }
                rig.Head.localRotation = Quaternion.Slerp(rig.Head.localRotation, target, 1f - Mathf.Exp(-5f * dt));
            }

            // fondu
            if (!Mathf.Approximately(fade, fadeTarget))
            {
                fade = Mathf.MoveTowards(fade, fadeTarget, fadeSpeed * dt);
                rig.SetFade(fade);
            }
        }
    }
}
