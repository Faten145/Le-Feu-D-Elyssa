using System;
using System.Collections.Generic;
using Tunisie.Intro;
using UnityEngine;

namespace Tunisie.Game
{
    public sealed class InteractablePoint
    {
        public string Id;
        public Transform Transform;
        public float Radius = 2.4f;
        public string PromptFr;
        public string PromptAr;
        public Func<bool> IsAvailable;
        public Action OnInteract;
    }

    /// <summary>
    /// Contrôleur à la troisième personne pour l'enfant dans les chapitres 3D :
    /// marcher, courir (Shift), sauter (Espace), gravir de petits dénivelés,
    /// lanterne-boussole qui penche vers l'objectif, et retour doux au dernier
    /// point de repère en cas de sortie de zone ("pas de mort").
    /// </summary>
    [DisallowMultipleComponent]
    public sealed class ChapterPlayerController : MonoBehaviour
    {
        private FigureRig rig;
        private FigureAnimator anim;
        private LanternLight lantern;
        private CameraDirector camDirector;
        private Func<float, float, float> groundHeight;

        private readonly List<InteractablePoint> interactables = new List<InteractablePoint>();
        private Vector3 position;
        private Vector3 velocity;
        private Vector3 safeCheckpoint;
        private float boundsRadius = 42f;
        private float minSafeY = -2.5f;
        private float cameraYaw;
        private bool grounded = true;
        private bool controlsEnabled = true;

        public Vector3 Position => position;
        public Vector3? ObjectiveTarget { get; set; }
        public InteractablePoint NearestInteractable { get; private set; }
        public bool ControlsEnabled { get => controlsEnabled; set => controlsEnabled = value; }

        public static ChapterPlayerController Create(
            Transform parent,
            Vector3 startPos,
            Func<float, float, float> heightFunc,
            MaterialCache mats,
            CastSettings castSettings,
            AmbientAudio audio,
            CameraDirector cameraDirector,
            float arenaRadius = 42f,
            float minY = -2.5f)
        {
            var go = new GameObject("PlayerController");
            go.transform.SetParent(parent, false);
            var ctrl = go.AddComponent<ChapterPlayerController>();
            ctrl.groundHeight = heightFunc ?? ((x, z) => 0f);
            ctrl.camDirector = cameraDirector;
            ctrl.boundsRadius = arenaRadius;
            ctrl.minSafeY = minY;

            ctrl.rig = FigureBuilder.BuildChild(go.transform, castSettings, mats);
            ctrl.rig.SetCapeVisible(true);
            ctrl.rig.SetCapeMosaic(
                SaveManager.Data.kairouanCompleted,
                SaveManager.Data.tunisCompleted,
                SaveManager.Data.andalousCompleted,
                SaveManager.Data.tozeurCompleted);

            ctrl.anim = ctrl.rig.Root.gameObject.AddComponent<FigureAnimator>();
            ctrl.anim.Initialize(ctrl.rig, ctrl.groundHeight);
            ctrl.anim.FollowGround = false; // géré ici pour permettre saut et escalade douce
            ctrl.anim.ControlTransform = true;
            ctrl.anim.SetFadeImmediate(1f);
            ctrl.anim.SetArmPose(false, StoryCast.ChildLanternPose);

            ctrl.lantern = LanternLight.Create(go.transform, castSettings, mats, audio);
            ctrl.lantern.SetHolder(ctrl.rig.HandR);
            ctrl.lantern.SetLit(true);
            ctrl.lantern.Brightness = 1.6f;

            ctrl.position = startPos;
            ctrl.position.y = ctrl.groundHeight(startPos.x, startPos.z);
            ctrl.safeCheckpoint = ctrl.position;
            ctrl.rig.Root.position = ctrl.position;

            ctrl.AttachFollowCamera();
            return ctrl;
        }

        public void AttachFollowCamera()
        {
            if (camDirector == null || rig == null) return;
            camDirector.HandheldScale = 0.25f;
            camDirector.BlendTo(
                new LookAtShot(
                    () =>
                    {
                        Quaternion rot = Quaternion.Euler(0f, cameraYaw, 0f);
                        return position + rot * new Vector3(0f, 3.6f, -6.2f);
                    },
                    () => position + Vector3.up * 1.1f,
                    48f),
                0.7f);
        }

        public void SetCheckpoint(Vector3 pos)
        {
            pos.y = groundHeight(pos.x, pos.z);
            safeCheckpoint = pos;
        }

        public void SetLanternBrightness(float b)
        {
            if (lantern != null) lantern.Brightness = b;
        }

        public void RegisterInteractable(InteractablePoint pt)
        {
            if (pt != null) interactables.Add(pt);
        }

        public void ClearInteractables()
        {
            interactables.Clear();
            NearestInteractable = null;
        }

        public void Teleport(Vector3 pos, float yaw = 0f)
        {
            pos.y = groundHeight(pos.x, pos.z);
            position = pos;
            velocity = Vector3.zero;
            grounded = true;
            anim?.Teleport(pos, yaw);
        }

        private void Update()
        {
            if (rig == null || anim == null) return;
            float dt = Time.deltaTime;

            if (lantern != null) lantern.CompassTarget = ObjectiveTarget;

            // Rotation douce de caméra (PageUp/Down ou Q/E selon Input System)
            cameraYaw += InputBridge.CameraYawAxis * 95f * dt;

            Vector2 move = controlsEnabled ? InputBridge.Move : Vector2.zero;
            bool running = controlsEnabled && InputBridge.RunHeld;
            float moveSpeed = running ? 6.6f : 4.1f;

            Vector3 forward = Quaternion.Euler(0f, cameraYaw, 0f) * Vector3.forward;
            Vector3 right = Quaternion.Euler(0f, cameraYaw, 0f) * Vector3.right;
            Vector3 wish = forward * move.y + right * move.x;
            if (wish.sqrMagnitude > 1e-4f)
            {
                wish.Normalize();
                Vector3 nextXZ = position + wish * moveSpeed * dt;
                float currentGround = groundHeight(position.x, position.z);
                float nextGround = groundHeight(nextXZ.x, nextXZ.z);
                // Permet de grimper de petits obstacles (<= 0.95 m) mais bloque les falaises abruptes
                if (nextGround - currentGround <= 0.95f || !grounded)
                {
                    position.x = nextXZ.x;
                    position.z = nextXZ.z;
                }
                anim.FaceYaw(Quaternion.LookRotation(wish).eulerAngles.y);
                DriveWalkAnimation(moveSpeed, dt);
            }
            else
            {
                DriveWalkAnimation(0f, dt);
            }

            if (controlsEnabled && grounded && InputBridge.JumpDown && NearestInteractable == null)
            {
                velocity.y = 5.4f;
                grounded = false;
            }

            float floorY = groundHeight(position.x, position.z);
            if (!grounded)
            {
                velocity.y -= 15.5f * dt;
                position.y += velocity.y * dt;
                if (position.y <= floorY)
                {
                    position.y = floorY;
                    velocity.y = 0f;
                    grounded = true;
                }
            }
            else
            {
                position.y = Mathf.Lerp(position.y, floorY, 1f - Mathf.Exp(-14f * dt));
            }

            // "Pas de mort" : retour doux au dernier point de repère
            Vector2 planar = new Vector2(position.x, position.z);
            if (planar.magnitude > boundsRadius || position.y < minSafeY)
            {
                position = safeCheckpoint;
                velocity = Vector3.zero;
                grounded = true;
            }

            rig.Root.position = position;
            UpdateNearestInteractable();

            if (controlsEnabled && NearestInteractable != null && InputBridge.InteractDown)
            {
                NearestInteractable.OnInteract?.Invoke();
            }
        }

        private float walkCycle;

        private void DriveWalkAnimation(float speedNow, float dt)
        {
            float moving = Mathf.Clamp01(speedNow / 5f);
            walkCycle += dt * speedNow * 3.4f;
            float s = Mathf.Sin(walkCycle * Mathf.PI);
            if (rig.Body != null) rig.Body.localPosition = new Vector3(0f, Mathf.Abs(s) * 0.03f * moving, 0f);
            if (rig.LegL != null) rig.LegL.localRotation = Quaternion.Euler(s * 30f * moving, 0f, 0f);
            if (rig.LegR != null) rig.LegR.localRotation = Quaternion.Euler(-s * 30f * moving, 0f, 0f);
        }

        private void UpdateNearestInteractable()
        {
            InteractablePoint best = null;
            float bestDist = float.MaxValue;
            foreach (InteractablePoint p in interactables)
            {
                if (p == null || p.Transform == null) continue;
                if (p.IsAvailable != null && !p.IsAvailable()) continue;
                float d = Vector3.Distance(position, p.Transform.position);
                if (d <= p.Radius && d < bestDist)
                {
                    bestDist = d;
                    best = p;
                }
            }
            NearestInteractable = best;
        }
    }
}
