using System.Collections;
using UnityEngine;

namespace Tunisie.Intro
{
    /// <summary>
    /// PHASE C (Lot 3) — La découpe de la peau de taureau (~1:10 → 1:25).
    /// La peau se déroule au sol ; le joueur maintient le bouton (ou glisse le
    /// pointeur) pour découper la lanière en spirale. Une cape en peau avec le
    /// pendentif de Tanit est remise à l'enfant.
    /// </summary>
    public sealed class CutPhase : IntroPhaseRunner
    {
        public override IntroPhase Phase => IntroPhase.Decoupe;

        public override IEnumerator Run(IntroContext ctx)
        {
            if (ctx?.HideCutter == null || ctx.Cast == null)
            {
                Debug.LogWarning("[Intro] CutPhase : contexte incomplet, phase ignorée.");
                yield break;
            }

            StoryCast cast = ctx.Cast;
            cast.Hide.gameObject.SetActive(false);
            ctx.HideCutter.SetVisible(true);
            ctx.HideCutter.SetProgress(0f);

            Vector3 center = ctx.HideCutter.Center;
            cast.ChildAnim.FaceTowards(center);
            cast.ChildAnim.LookAt(center);
            cast.ChildAnim.SetArmPose(true, new Vector3(-48f, 0f, -8f));

            ctx.CameraDirector?.BlendTo(
                new StaticShot(center + new Vector3(1.8f, 2.2f, -2.1f), center + Vector3.up * 0.1f, 40f),
                1.6f);

            ctx.Ui?.Subtitles?.ShowLine(
                "La peau est découpée en lanières si fines qu'elles peuvent ceindre une colline.",
                "The hide is cut into strips so fine they can encircle a whole hill.",
                "تُقطع الجلد إلى شرائط رفيعة تحيط بهضبة كاملة.",
                4.2f);

            yield return new WaitForSeconds(0.8f);
            ctx.Ui?.Prompt?.Show(true);

            float idleTimer = 0f;
            Vector2 lastPointer = InputBridge.PointerPosition;
            while (!ctx.HideCutter.IsDone)
            {
                float dt = Time.deltaTime;
                bool active = InputBridge.ActionHeld || InputBridge.PointerHeld;
                Vector2 curPtr = InputBridge.PointerPosition;
                if (InputBridge.PointerHeld && (curPtr - lastPointer).sqrMagnitude > 2f) active = true;
                lastPointer = curPtr;

                if (active)
                {
                    idleTimer = 0f;
                    ctx.HideCutter.Advance(dt * 0.34f);
                }
                else
                {
                    idleTimer += dt;
                    // Filet de sécurité anti-blocage après 2.5 s d'attente
                    if (idleTimer > 2.5f)
                        ctx.HideCutter.Advance(dt * 0.24f);
                }
                yield return null;
            }

            ctx.Ui?.Prompt?.Show(false);
            if (ctx.Audio != null) ctx.Audio.PlayOneShot(ctx.Audio.FlameIgnite, 0.55f);
            ctx.PostFx?.Pulse(0.28f, 0.7f);

            // Cape + pendentif Tanit sur l'enfant
            cast.Child.SetCapeVisible(true);
            cast.ChildAnim.ClearArmPose(true);
            cast.ChildAnim.SetArmPose(false, StoryCast.ChildLanternPose);
            IntroEvents.RaiseStripReady();

            ctx.Ui?.Subtitles?.ShowLine(
                "« Toi, petit, allume. Ce feu marquera le début de notre histoire. »",
                "\"You, little one, light it. This fire will mark the beginning of our story.\"",
                "يا صغيري، أشعل النار، فهذه الشعلة بداية حكايتنا.",
                3.6f);

            yield return new WaitForSeconds(2.6f);
            ctx.HideCutter.SetVisible(false);
        }

        public override void Abort(IntroContext ctx)
        {
            ctx?.Ui?.Prompt?.Show(false);
        }

        public override void ResetState(IntroContext ctx)
        {
            if (ctx?.HideCutter != null)
            {
                ctx.HideCutter.SetProgress(0f);
                ctx.HideCutter.SetVisible(false);
            }
            ctx?.Cast?.Child?.SetCapeVisible(false);
            ctx?.Ui?.Prompt?.Show(false);
        }

        public override void ApplyEndState(IntroContext ctx)
        {
            if (ctx?.HideCutter != null)
            {
                ctx.HideCutter.SetProgress(1f);
                ctx.HideCutter.SetVisible(false);
            }
            if (ctx?.Cast != null)
            {
                ctx.Cast.Hide.gameObject.SetActive(false);
                ctx.Cast.Child?.SetCapeVisible(true);
            }
            IntroEvents.RaiseStripReady();
        }
    }
}
