using System.Collections;
using UnityEngine;

namespace Tunisie.Intro
{
    /// <summary>
    /// PHASE E2 (Lot 5) — La lumière et le sable emplissent la Tunisie et les îles,
    /// puis les 11 repères du pays émergent avant la réplique finale d'Élyssa.
    /// </summary>
    public sealed class FillPhase : IntroPhaseRunner
    {
        public override IntroPhase Phase => IntroPhase.Remplissage;

        public override IEnumerator Run(IntroContext ctx)
        {
            if (ctx?.Map == null || ctx.MapReveal == null)
            {
                yield break;
            }

            ctx.Map.Root.gameObject.SetActive(true);
            float t = 0f;
            const float fillDuration = 3.2f;
            while (t < fillDuration)
            {
                t += Time.deltaTime;
                float k = Mathf.Clamp01(t / fillDuration);
                float ease = k * k * (3f - 2f * k);
                ctx.MapReveal.SetFillAmount(ease);
                ctx.Details?.SetEmergeProgress(ease);
                if (ctx.Lighting != null) ctx.Lighting.Brightness = Mathf.Lerp(0.16f, 0.72f, ease);
                yield return null;
            }

            ctx.MapReveal.SetFillAmount(1f);
            ctx.Details?.SetEmergeProgress(1f);
            IntroEvents.RaiseMapFilled();

            ctx.Ui?.Subtitles?.ShowLine(
                "« Cette terre est à toi maintenant. Va, découvre-la, et n'oublie jamais ceux qui l'ont bâtie. »",
                "\"This land is yours now. Go, discover it, and never forget those who built it.\"",
                "هذه الأرض لك الآن. اذهب واكتشفها، ولا تنسَ أبداً من بنوها.",
                4.5f);

            yield return new WaitForSeconds(4.6f);
        }

        public override void ResetState(IntroContext ctx)
        {
            ctx?.MapReveal?.SetFillAmount(0f);
            ctx?.Details?.HideImmediate();
        }

        public override void ApplyEndState(IntroContext ctx)
        {
            ctx?.MapReveal?.SetFullLit();
            ctx?.Details?.SetEmergeProgress(1f);
            if (ctx?.Lighting != null) ctx.Lighting.Brightness = 0.72f;
            IntroEvents.RaiseMapFilled();
        }
    }
}
