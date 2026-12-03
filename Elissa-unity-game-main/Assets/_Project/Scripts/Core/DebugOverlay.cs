using UnityEngine;

namespace Tunisie.Intro
{
    /// <summary>
    /// Mode debug : phase courante, FPS, aide des touches.
    /// F1 = afficher/masquer, F2 = vitesse x4, 1..7 = sauter à une phase.
    /// IMGUI volontairement (aucune dépendance, fonctionne en build).
    /// </summary>
    [DisallowMultipleComponent]
    public sealed class DebugOverlay : MonoBehaviour
    {
        private IntroContext ctx;
        private float fps;
        private float fpsAccum;
        private int fpsFrames;
        private float fpsTimer;
        private bool fast;
        private GUIStyle style;

        public void Initialize(IntroContext context)
        {
            ctx = context;
        }

        private void Update()
        {
            // FPS moyen sur 0,5 s (temps non affecté par timeScale)
            fpsAccum += Time.unscaledDeltaTime;
            fpsFrames++;
            fpsTimer += Time.unscaledDeltaTime;
            if (fpsTimer >= 0.5f)
            {
                fps = fpsFrames / Mathf.Max(1e-5f, fpsAccum);
                fpsAccum = 0f;
                fpsFrames = 0;
                fpsTimer = 0f;
            }

            if (ctx == null || ctx.Settings == null || ctx.Settings.debug == null) return;
            DebugSettings dbg = ctx.Settings.debug;
            if (!dbg.enableDebugKeys) return;

            if (InputBridge.ToggleOverlayDown) dbg.showOverlay = !dbg.showOverlay;
            if (InputBridge.FastForwardDown)
            {
                fast = !fast;
                Time.timeScale = fast ? 4f : 1f;
            }

            if (ctx.Flow != null)
            {
                for (int n = 1; n <= 7; n++)
                {
                    if (InputBridge.DigitDown(n))
                    {
                        ctx.Flow.JumpTo((IntroPhase)(n - 1));
                        break;
                    }
                }
            }
        }

        private void OnDisable()
        {
            if (fast) Time.timeScale = 1f;
            fast = false;
        }

        private void OnGUI()
        {
            if (ctx == null || ctx.Settings == null || ctx.Settings.debug == null || !ctx.Settings.debug.showOverlay) return;
            if (style == null)
            {
                style = new GUIStyle(GUI.skin.box)
                {
                    alignment = TextAnchor.UpperLeft,
                    fontSize = 13,
                    richText = true,
                    padding = new RectOffset(10, 10, 8, 8)
                };
            }

            string phase = ctx.Flow != null ? ctx.Flow.CurrentPhase.ToString() : "-";
            float elapsed = ctx.Flow != null ? ctx.Flow.PhaseElapsed : 0f;
            string fpsColor = fps >= 58f ? "#7CFC7C" : (fps >= 40f ? "#FFD966" : "#FF6B6B");
            string text =
                $"<b>Phase</b> : {phase}  ({elapsed:0.0} s)\n" +
                $"<b>FPS</b> : <color={fpsColor}>{fps:0}</color>   {(fast ? "<color=#FFD966>x4</color>" : "")}\n" +
                "1 Arrivée  2 Transmission  3 Découpe  4 Tracé\n" +
                "5 ZoomOut  6 Remplissage  7 Fin\n" +
                "F1 masquer  ·  F2 vitesse x4" +
                (ctx.Contour != null ? "\n" + ctx.Contour.Summary : "");
            GUI.Box(new Rect(10, 10, 430, ctx.Contour != null ? 122 : 100), text, style);
        }
    }
}
