using UnityEngine;
using System.Collections;

namespace Tunisie.Intro
{
    /// <summary>
    /// PHASE A — L'arrivée (0:00 → ~0:40).
    /// La caméra, posée sur la plage, suit le bateau qui sort de la brume.
    /// Élissa est debout à la proue (lanterne allumée, peau roulée).
    /// À l'arrêt du bateau : BoatArrived, bascule fluide de la caméra sur
    /// Élissa, elle descend dans l'eau peu profonde et marche jusqu'au sable.
    /// </summary>
    public sealed class ArrivalPhase : IntroPhaseRunner
    {
        public override IntroPhase Phase => IntroPhase.Arrivee;

        public override IEnumerator Run(IntroContext ctx)
        {
            if (ctx?.Cast == null || ctx.CameraDirector == null)
            {
                Debug.LogWarning("[Intro] ArrivalPhase : contexte incomplet (Cast/Camera), phase ignorée.");
                yield break;
            }
            StoryCast cast = ctx.Cast;
            CameraDirector cam = ctx.CameraDirector;
            CameraSettings c = ctx.Settings.camera;

            cast.ResetToStart();
            ctx.Ui?.Inventory?.Clear();

            // 1) plan large de plage, puis la caméra suit le bateau (panoramique, focale plus serrée)
            cam.Cut(new StaticShot(c.beachPosition, c.beachLookTarget, c.fov));
            cast.BoatCtrl.Begin();
            yield return new WaitForSeconds(2f);
            Transform boat = cast.Boat.Root;
            cam.BlendTo(new LookAtShot(
                () => c.beachPosition,
                () => boat.position + Vector3.up * 3.2f,
                c.fov - 10f), 4f);

            // l'enfant attend, regarde la mer puis le bateau
            cast.ChildAnim.LookAt(boat.position + Vector3.up * 2f);
            while (!cast.BoatCtrl.HasArrived)
            {
                cast.ChildAnim.LookAt(boat.position + Vector3.up * 2f);
                yield return null;
            }
            IntroEvents.RaiseBoatArrived();

            // 2) bascule caméra : du bateau vers Élissa (fondu fluide, cible mobile)
            Transform elissa = cast.Elissa.Root;
            cam.BlendTo(new FollowShot(elissa, new Vector3(2.4f, 0.6f, -4.2f), new Vector3(0f, 1.35f, 0f), c.fov - 6f, 2.5f), 3f);
            yield return new WaitForSeconds(1.6f);

            // elle baisse la lanterne et saute dans l'eau peu profonde, devant la proue
            cast.ElissaAnim.SetArmPose(false, new Vector3(-30f, 0f, 10f));
            yield return new WaitForSeconds(0.6f);
            cast.DetachElissaFromBoat();
            Vector3 fwd = cast.BoatCtrl.Heading;
            Vector3 land = cast.Boat.BowTip.position + fwd * 1.3f;
            land.y = cast.Ground(land.x, land.z);
            cast.ElissaAnim.JumpTo(land, 0.85f);
            if (ctx.Audio != null) ctx.Audio.PlayOneShot(ctx.Audio.WoodCreak, 0.6f);
            while (cast.ElissaAnim.IsJumping) yield return null;

            // 3) elle marche jusqu'au sable sec ; la caméra recule devant elle
            cam.BlendTo(new FollowShot(elissa, new Vector3(1.8f, 1.0f, -3.6f), new Vector3(0f, 1.3f, 0f), c.fov - 4f, 2f), 2.5f);
            cast.ElissaAnim.SetArmPose(false, new Vector3(-40f, 0f, 8f));
            cast.ElissaAnim.WalkTo(cast.LandingPosition, cast.Settings.elissaWalkSpeed);
            cast.ChildAnim.LookAt(null);
            float timeout = 20f;
            while (cast.ElissaAnim.IsWalking && timeout > 0f)
            {
                timeout -= Time.deltaTime;
                cast.ChildAnim.LookAt(elissa.position + Vector3.up * 1.5f);
                yield return null;
            }
        }

        public override void Abort(IntroContext ctx)
        {
            ctx?.Cast?.ElissaAnim?.StopWalking();
        }

        public override void ResetState(IntroContext ctx)
        {
            if (ctx?.Cast == null) return;
            ctx.Cast.ResetToStart();
            if (ctx.CameraDirector != null && ctx.Settings != null)
            {
                CameraSettings c = ctx.Settings.camera;
                ctx.CameraDirector.Cut(new StaticShot(c.beachPosition, c.beachLookTarget, c.fov));
            }
        }

        public override void ApplyEndState(IntroContext ctx)
        {
            ctx?.Cast?.SetElissaLanded();
        }
    }
}
