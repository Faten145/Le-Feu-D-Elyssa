using UnityEngine;

namespace Tunisie.Intro
{
    /// <summary>
    /// Les acteurs de la scène (bateau, Élissa, l'enfant, la lanterne, la peau,
    /// le papier) et leurs ÉTATS de référence. Les phases utilisent ces états
    /// pour les sauts debug (ResetState / ApplyEndState) : un seul endroit
    /// décrit "où est quoi" à chaque étape.
    /// </summary>
    public sealed class StoryCast
    {
        public BoatRig Boat;
        public BoatController BoatCtrl;
        public FigureRig Elissa;
        public FigureAnimator ElissaAnim;
        public FigureRig Child;
        public FigureAnimator ChildAnim;
        public LanternLight Lantern;
        public HeldItem Hide;
        public HeldItem Paper;
        public CastSettings Settings;
        public System.Func<float, float, float> Ground;

        // poses de tenue (offsets dans le repère de la main)
        public static readonly Vector3 HideInHandOffset = new Vector3(0f, -0.03f, 0.05f);
        public static readonly Vector3 HideInHandEuler = new Vector3(0f, 90f, 0f);
        public static readonly Vector3 PaperInHandOffset = new Vector3(0f, -0.02f, 0.03f);
        /// <summary>L'enfant tient la lanterne devant lui, bras levé (elle ne touche pas le sable).</summary>
        public static readonly Vector3 ChildLanternPose = new Vector3(-58f, 0f, 4f);

        public static StoryCast Build(Transform parent, IntroSettings settings, MaterialCache mats, OceanSurface ocean, AmbientAudio audio, BeachBuilder.Result beach)
        {
            var root = new GameObject("Cast").transform;
            root.SetParent(parent, false);
            var cast = new StoryCast
            {
                Settings = settings.cast ?? new CastSettings(),
                Ground = beach != null && beach.HeightAt != null ? beach.HeightAt : (x, z) => 0f
            };

            cast.Boat = BoatBuilder.BuildPhoenicianShip(root, settings.boat, mats);
            cast.BoatCtrl = cast.Boat.Root.gameObject.AddComponent<BoatController>();
            cast.BoatCtrl.Initialize(cast.Boat, settings.boat, ocean, audio);

            cast.Elissa = FigureBuilder.BuildElissa(root, cast.Settings, mats);
            cast.ElissaAnim = cast.Elissa.Root.gameObject.AddComponent<FigureAnimator>();
            cast.ElissaAnim.Initialize(cast.Elissa, cast.Ground);

            cast.Child = FigureBuilder.BuildChild(root, cast.Settings, mats);
            cast.ChildAnim = cast.Child.Root.gameObject.AddComponent<FigureAnimator>();
            cast.ChildAnim.Initialize(cast.Child, cast.Ground);

            cast.Lantern = LanternLight.Create(root, cast.Settings, mats, audio);
            cast.Hide = HeldItem.CreateHide(root, mats);
            cast.Paper = HeldItem.CreatePaper(root, mats);

            cast.ResetToStart();
            return cast;
        }

        public Vector3 ChildPosition => new Vector3(Settings.childXZ.x, Ground(Settings.childXZ.x, Settings.childXZ.y), Settings.childXZ.y);
        public Vector3 LandingPosition => new Vector3(Settings.landingXZ.x, Ground(Settings.landingXZ.x, Settings.landingXZ.y), Settings.landingXZ.y);

        /// <summary>Point où Élissa s'arrête devant l'enfant pour donner.</summary>
        public Vector3 GivePosition
        {
            get
            {
                Vector3 c = ChildPosition;
                Vector3 dir = LandingPosition - c;
                dir.y = 0f;
                dir = dir.sqrMagnitude > 1e-4f ? dir.normalized : Vector3.forward;
                Vector3 p = c + dir * Settings.giveDistance;
                p.y = Ground(p.x, p.z);
                return p;
            }
        }

        // ------------------------------------------------------------ états
        /// <summary>Début de la phase A : bateau au loin, Élissa à la proue avec la lanterne et la peau.</summary>
        public void ResetToStart()
        {
            BoatCtrl.PlaceAt(0f);
            PutElissaOnBoat();
            GiveItemsToElissa();
            PlaceChildWaiting();
        }

        public void PutElissaOnBoat()
        {
            ElissaAnim.FollowGround = false;
            ElissaAnim.ControlTransform = false;
            Elissa.Root.SetParent(Boat.ProwAnchor, false);
            Elissa.Root.localPosition = Vector3.zero;
            Elissa.Root.localRotation = Quaternion.identity;
            ElissaAnim.FaceYaw(Boat.ProwAnchor.eulerAngles.y);
            ElissaAnim.SetFadeImmediate(1f);
            // bras droit levé (lanterne devant elle), bras gauche plié (peau roulée)
            ElissaAnim.SetArmPose(false, new Vector3(-55f, 0f, 8f));
            ElissaAnim.SetArmPose(true, new Vector3(-35f, 0f, -12f));
        }

        /// <summary>Élissa quitte le bateau : repère monde, suit le sol.</summary>
        public void DetachElissaFromBoat()
        {
            Vector3 p = Elissa.Root.position;
            float yaw = Elissa.Root.eulerAngles.y;
            Elissa.Root.SetParent(Boat.Root.parent, true);
            Elissa.Root.SetPositionAndRotation(p, Quaternion.Euler(0f, yaw, 0f));
            ElissaAnim.FollowGround = true;
            ElissaAnim.ControlTransform = true;
            ElissaAnim.FaceYaw(yaw);
        }

        public void GiveItemsToElissa()
        {
            Lantern.SetHolder(Elissa.HandR);
            Lantern.SetLit(true);
            Hide.Attach(Elissa.HandL, HideInHandOffset, HideInHandEuler);
            Paper.Attach(Elissa.Belt, Vector3.zero, Vector3.zero);
        }

        public void PlaceChildWaiting()
        {
            ChildAnim.Teleport(ChildPosition, 0f); // regarde la mer (+Z)
            ChildAnim.ClearArmPoses();
            ChildAnim.LookAt(null);
            ChildAnim.SetFadeImmediate(1f);
        }

        /// <summary>Fin de la phase A : bateau arrêté, Élissa sur le sable avec les objets.</summary>
        public void SetElissaLanded()
        {
            BoatCtrl.PlaceAt(1f);
            if (Elissa.Root.parent == Boat.ProwAnchor) DetachElissaFromBoat();
            Vector3 c = ChildPosition;
            Vector3 l = LandingPosition;
            ElissaAnim.Teleport(l, Quaternion.LookRotation(new Vector3(c.x - l.x, 0f, c.z - l.z)).eulerAngles.y);
            ElissaAnim.SetFadeImmediate(1f);
            ElissaAnim.ClearArmPoses();
            ElissaAnim.SetArmPose(false, new Vector3(-40f, 0f, 8f));
            GiveItemsToElissa();
        }

        /// <summary>Fin de la phase B : l'enfant tient la lanterne et la peau ; Élissa a disparu.</summary>
        public void SetItemsWithChild()
        {
            SetElissaLanded();
            PlaceChildWaiting();
            Lantern.SetHolder(Child.HandR);
            Hide.Attach(Child.HandL, HideInHandOffset, HideInHandEuler);
            Paper.gameObject.SetActive(false);
            ChildAnim.SetArmPose(false, ChildLanternPose);
            ChildAnim.SetArmPose(true, new Vector3(-25f, 0f, -6f));
            ElissaAnim.SetFadeImmediate(0f);
        }
    }
}
