using UnityEngine;
using UnityEngine.UI;

namespace Tunisie.Intro
{
    /// <summary>
    /// Sous-titres FR / EN / AR (fondu entrée-sortie, contour sombre).
    /// Arabe : mise en forme par ArabicShaper + police dédiée (UiSettings.arabicFont).
    /// Sans police arabe fournie, Unity tente les polices du système (Windows :
    /// Arial / Segoe UI couvrent l'arabe) et un avertissement est affiché.
    /// </summary>
    [DisallowMultipleComponent]
    public sealed class SubtitleUI : MonoBehaviour
    {
        private UiSettings s;
        private Font latin;
        private Text primary;
        private Text secondary;
        private CanvasGroup group;
        private float hideAt = -1f;
        private bool warnedArabic;

        public bool IsShowing => group != null && group.alpha > 0.01f;

        public static SubtitleUI Create(RectTransform parent, UiSettings settings, Font latinFont)
        {
            RectTransform rt = UiRoot.MakeRect("Sous-titres", parent, new Vector2(0.5f, 0f), new Vector2(0.5f, 0f), new Vector2(0.5f, 0f), new Vector2(0f, 70f), new Vector2(1500f, 150f));
            var sub = rt.gameObject.AddComponent<SubtitleUI>();
            sub.s = settings;
            sub.latin = latinFont;
            sub.group = rt.gameObject.AddComponent<CanvasGroup>();
            sub.group.alpha = 0f;
            sub.group.blocksRaycasts = false;
            sub.primary = MakeText(rt, "Ligne", latinFont, settings.subtitleSize, new Vector2(0f, 50f));
            sub.secondary = MakeText(rt, "Ligne2", latinFont, Mathf.RoundToInt(settings.subtitleSize * 0.7f), new Vector2(0f, 0f));
            return sub;
        }

        private static Text MakeText(RectTransform parent, string name, Font font, int size, Vector2 pos)
        {
            RectTransform rt = UiRoot.MakeRect(name, parent, new Vector2(0.5f, 0f), new Vector2(0.5f, 0f), new Vector2(0.5f, 0f), pos, new Vector2(1500f, size * 1.6f));
            var t = rt.gameObject.AddComponent<Text>();
            t.font = font;
            t.fontSize = size;
            t.alignment = TextAnchor.MiddleCenter;
            t.color = new Color(1f, 0.95f, 0.88f, 1f);
            t.horizontalOverflow = HorizontalWrapMode.Overflow;
            t.verticalOverflow = VerticalWrapMode.Overflow;
            t.raycastTarget = false;
            var outline = rt.gameObject.AddComponent<Outline>();
            outline.effectColor = new Color(0f, 0f, 0f, 0.75f);
            outline.effectDistance = new Vector2(1.5f, -1.5f);
            var shadow = rt.gameObject.AddComponent<Shadow>();
            shadow.effectColor = new Color(0f, 0f, 0f, 0.5f);
            shadow.effectDistance = new Vector2(2f, -3f);
            return t;
        }

        /// <summary>Affiche la réplique dans la langue choisie (+ 2e langue éventuelle).</summary>
        public void ShowLine(string fr, string en, string ar, float duration)
        {
            Apply(primary, s.language, fr, en, ar);
            if (s.secondaryLanguage != s.language) Apply(secondary, s.secondaryLanguage, fr, en, ar);
            else secondary.text = string.Empty;
            hideAt = Time.time + Mathf.Max(0.5f, duration);
        }

        public void Hide()
        {
            hideAt = Time.time;
        }

        public void HideImmediate()
        {
            hideAt = -1f;
            if (group != null) group.alpha = 0f;
        }

        private void Apply(Text t, SubtitleLanguage lang, string fr, string en, string ar)
        {
            switch (lang)
            {
                case SubtitleLanguage.English:
                    t.font = latin;
                    t.text = en;
                    break;
                case SubtitleLanguage.Arabic:
                    if (s.arabicFont != null) t.font = s.arabicFont;
                    else
                    {
                        t.font = latin; // repli : polices du système
                        if (!warnedArabic)
                        {
                            warnedArabic = true;
                            Debug.LogWarning("[Intro] Sous-titres arabes sans police dédiée : assignez Settings > Ui > Arabic Font " +
                                             "(TTF couvrant Arabic Presentation Forms-B, ex. Amiri ou Noto Naskh Arabic).");
                        }
                    }
                    t.text = ArabicShaper.Shape(ar);
                    break;
                default:
                    t.font = latin;
                    t.text = fr;
                    break;
            }
        }

        private void Update()
        {
            if (group == null) return;
            bool on = hideAt > 0f && Time.time < hideAt;
            group.alpha = Mathf.MoveTowards(group.alpha, on ? 1f : 0f, Time.deltaTime * (on ? 3f : 2f));
        }
    }
}
