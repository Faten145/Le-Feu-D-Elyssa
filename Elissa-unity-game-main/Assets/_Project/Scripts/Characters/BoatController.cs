using UnityEngine;

namespace Tunisie.Intro
{
    /// <summary>
    /// Approche du bateau (de la brume jusqu'au rivage, ralentissement final)
    /// et FLOTTAISON RÉELLE : hauteur, tangage et roulis calculés avec
    /// WaveFunction (la même somme de Gerstner que le shader de la mer).
    /// </summary>
    [DisallowMultipleComponent]
    public sealed class BoatController : MonoBehaviour
    {
        private OceanSurface ocean;
        private BoatSettings s;
        private BoatRig rig;
        private AmbientAudio audioRef;
        private float progress;   // 0..1
        private bool moving;
        private float creakTimer = 3f;
        private Quaternion floatRot = Quaternion.identity;
        private float floatY;

        public BoatRig Rig => rig;
        public float Progress => progress;
        public bool IsMoving => moving;
        public bool HasArrived => progress >= 1f;
        public Vector3 Heading { get; private set; } = Vector3.back;

        public void Initialize(BoatRig boatRig, BoatSettings settings, OceanSurface oceanSurface, AmbientAudio audio)
        {
            rig = boatRig;
            s = settings ?? new BoatSettings();
            ocean = oceanSurface;
            audioRef = audio;
            Vector3 d = new Vector3(s.stopXZ.x - s.startXZ.x, 0f, s.stopXZ.y - s.startXZ.y);
            Heading = d.sqrMagnitude > 1e-4f ? d.normalized : Vector3.back;
            PlaceAt(0f);
        }

        public void Begin()
        {
            progress = 0f;
            moving = true;
        }

        public void PlaceAt(float p)
        {
            progress = Mathf.Clamp01(p);
            moving = false;
            ApplyTransform(0f, true);
        }

        private void Update()
        {
            if (rig == null || rig.Root == null) return;
            if (moving)
            {
                progress += Time.deltaTime / Mathf.Max(1f, s.approachDuration);
                if (progress >= 1f)
                {
                    progress = 1f;
                    moving = false;
                }
            }
            ApplyTransform(Time.deltaTime, false);

            // craquements du bois, plus forts quand le bateau est proche
            creakTimer -= Time.deltaTime;
            if (creakTimer <= 0f)
            {
                creakTimer = Random.Range(4f, 9f);
                if (audioRef != null && Camera.main != null)
                {
                    float dist = Vector3.Distance(Camera.main.transform.position, rig.Root.position);
                    audioRef.PlayOneShot(audioRef.WoodCreak, Mathf.Clamp01(25f / Mathf.Max(1f, dist)));
                }
            }
        }

        /// <summary>Position le long de la trajectoire : rapide au début, arrêt en douceur.</summary>
        private Vector3 PathPosition(float p)
        {
            float e = 1f - Mathf.Pow(1f - Mathf.Clamp01(p), 2.2f);
            Vector2 xz = Vector2.Lerp(s.startXZ, s.stopXZ, e);
            return new Vector3(xz.x, 0f, xz.y);
        }

        private void ApplyTransform(float dt, bool snap)
        {
            Vector3 pos = PathPosition(progress);
            Quaternion yaw = Quaternion.LookRotation(Heading, Vector3.up);

            float targetY = pos.y;
            Quaternion tilt = Quaternion.identity;
            if (ocean != null && ocean.Settings != null)
            {
                float half = rig.Length * 0.35f;
                float side = rig.Beam * 0.4f;
                Vector3 fwd = Heading;
                Vector3 right = Vector3.Cross(Vector3.up, fwd);
                float hb = ocean.SampleHeight(pos + fwd * half);
                float hs = ocean.SampleHeight(pos - fwd * half);
                float hp = ocean.SampleHeight(pos - right * side);
                float hr = ocean.SampleHeight(pos + right * side);
                float k = s.floatResponse;
                targetY = (hb + hs + hp + hr) * 0.25f;
                float pitch = -Mathf.Atan2(hb - hs, half * 2f) * Mathf.Rad2Deg * k;
                float roll = Mathf.Atan2(hp - hr, side * 2f) * Mathf.Rad2Deg * k;
                tilt = Quaternion.Euler(pitch, 0f, roll);
            }

            if (snap || dt <= 0f)
            {
                floatY = targetY;
                floatRot = tilt;
            }
            else
            {
                // inertie de la coque : filtre les petites vagues
                float a = 1f - Mathf.Exp(-3f * dt);
                floatY = Mathf.Lerp(floatY, targetY, a);
                floatRot = Quaternion.Slerp(floatRot, tilt, a);
            }
            rig.Root.SetPositionAndRotation(new Vector3(pos.x, floatY, pos.z), yaw * floatRot);
        }
    }
}
