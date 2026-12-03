using System.Collections;
using UnityEngine;

namespace Tunisie.Intro
{
    /// <summary>
    /// PHASE E1 (Lot 5) — La caméra s'élève pour dévoiler toute la Tunisie tracée par le feu.
    /// </summary>
    public sealed class ZoomOutPhase : IntroPhaseRunner
    {
        public override IntroPhase Phase => IntroPhase.ZoomOut;

        public override IEnumerator Run(IntroContext ctx)
        {
            if (ctx?.Map == null || ctx.CameraDirector == null)
            {
                yield break;
            }

            Vector3 center = ctx.Map.MapCenterWorld;
            Vector3 fromPos = ctx.CameraDirector.LastPose.position;
            Vector3 toPos = center + new Vector3(0f, 34f, -19f);
            Vector3 toLook = center + new Vector3(0f, 0f, 1.2f);

            ctx.CameraDirector.BlendTo(new DollyShot(fromPos, toPos, center, toLook, 3.2f, 46f, 44f), 0.6f);
            ctx.Audio?.SetAmbienceLevel(0.65f);
            yield return new WaitForSeconds(3.3f);
        }

        public override void ResetState(IntroContext ctx)
        {
            ctx?.Audio?.SetAmbienceLevel(1f);
        }

        public override void ApplyEndState(IntroContext ctx)
        {
            if (ctx?.Map == null || ctx.CameraDirector == null) return;
            Vector3 center = ctx.Map.MapCenterWorld;
            ctx.CameraDirector.Cut(new StaticShot(center + new Vector3(0f, 34f, -19f), center + new Vector3(0f, 0f, 1.2f), 44f));
            ctx.Audio?.SetAmbienceLevel(0.65f);
        }
    }
}
