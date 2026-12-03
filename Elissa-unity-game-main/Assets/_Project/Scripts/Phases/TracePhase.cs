using System.Collections;
using UnityEngine;

namespace Tunisie.Intro
{
    /// <summary>
    /// PHASE D (Lot 4) — Le tracé du feu (~1:25 → 1:50).
    /// La nuit tombe : seule la lanterne éclaire. L'enfant part de Carthage (point 0)
    /// et court le long de la lanière en allumant le contour de la Tunisie.
    /// </summary>
    public sealed class TracePhase : IntroPhaseRunner
    {
        public override IntroPhase Phase => IntroPhase.Trace;

        public override IEnumerator Run(IntroContext ctx)
        {
            if (ctx?.Map == null || ctx.Tracer == null || ctx.Cast == null)
            {
                Debug.LogWarning("[Intro] TracePhase : contexte incomplet, phase ignorée.");
                yield break;
            }

            StoryCast cast = ctx.Cast;
            cast.Child.SetCapeVisible(true);
            cast.ChildAnim.SetArmPose(false, StoryCast.ChildLanternPose);
            cast.Lantern.Brightness = 2.1f;

            ctx.Map.Root.gameObject.SetActive(true);
            ctx.Tracer.SetActive(true);
            ctx.Tracer.ResetTrace();

            Vector3 startPos = ctx.Tracer.EvaluatePosition(0f, out Vector3 startTan);
            float startYaw = startTan.sqrMagnitude > 1e-4f ? Quaternion.LookRotation(startTan).eulerAngles.y : 0f;
            cast.ChildAnim.Teleport(startPos, startYaw);

            // Transition vers le crépuscule nocturne et suivi caméra
            ctx.CameraDirector?.BlendTo(
                new FollowShot(cast.Child.Root, new Vector3(0f, 6.2f, -6.5f), Vector3.up * 0.8f, 46f, 4.5f),
                1.4f);

            float darkenT = 0f;
            while (darkenT < 1f)
            {
                darkenT += Time.deltaTime * 0.9f;
                if (ctx.Lighting != null) ctx.Lighting.Brightness = Mathf.Lerp(1f, 0.16f, Mathf.Clamp01(darkenT));
                yield return null;
            }

            if (ctx.Audio != null) ctx.Audio.PlayOneShot(ctx.Audio.FlameIgnite, 0.85f);
            ctx.PostFx?.Pulse(0.45f, 1.0f);

            ctx.Ui?.Subtitles?.ShowLine(
                "Avance avec la flamme pour tracer les contours du pays.",
                "Walk with the flame to trace the borders of the land.",
                "تقدّم بالشعلة لترسم حدود البلاد.",
                3.6f);

            float idleTimer = 0f;
            const float tourDurationSeconds = 18f; // rythme fluide et lisible
            while (!ctx.Tracer.IsComplete)
            {
                float dt = Time.deltaTime;
                Vector2 move = InputBridge.Move;
                bool pressing = move.sqrMagnitude > 0.04f || InputBridge.ActionHeld || InputBridge.PointerHeld;

                float speedMul = 0f;
                if (pressing)
                {
                    idleTimer = 0f;
                    speedMul = 1.25f;
                }
                else
                {
                    idleTimer += dt;
                    // Après 1.8 s sans appui, la flamme entraîne doucement l'enfant
                    if (idleTimer > 1.8f) speedMul = 0.85f;
                }

                if (speedMul > 0f)
                {
                    ctx.Tracer.Step((dt / tourDurationSeconds) * speedMul, cast);
                }
                yield return null;
            }

            if (ctx.Audio != null) ctx.Audio.PlayOneShot(ctx.Audio.FlameIgnite, 0.95f);
            ctx.PostFx?.Pulse(0.6f, 1.2f);
            IntroEvents.RaiseTraceCompleted();
            yield return new WaitForSeconds(0.9f);
        }

        public override void ResetState(IntroContext ctx)
        {
            if (ctx?.Lighting != null) ctx.Lighting.Brightness = 1f;
            if (ctx?.Cast?.Lantern != null) ctx.Cast.Lantern.Brightness = 1f;
            if (ctx?.Tracer != null)
            {
                ctx.Tracer.ResetTrace();
                ctx.Tracer.SetActive(false);
            }
            if (ctx?.Map?.Root != null) ctx.Map.Root.gameObject.SetActive(false);
        }

        public override void ApplyEndState(IntroContext ctx)
        {
            if (ctx?.Lighting != null) ctx.Lighting.Brightness = 0.16f;
            if (ctx?.Cast?.Lantern != null) ctx.Cast.Lantern.Brightness = 2.1f;
            if (ctx?.Map?.Root != null) ctx.Map.Root.gameObject.SetActive(true);
            if (ctx?.Tracer != null)
            {
                ctx.Tracer.SetActive(true);
                ctx.Tracer.CompleteImmediate();
            }
            IntroEvents.RaiseTraceCompleted();
        }
    }
}
