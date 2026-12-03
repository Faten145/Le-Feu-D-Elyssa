using UnityEngine;
using UnityEngine.UI;

namespace Tunisie.Intro
{
    /// <summary>
    /// Canvas unique de la scène (Screen Space Overlay, 1920x1080 de référence).
    /// Crée : sous-titres, inventaire, papier-indice plein écran, invite "bouton".
    /// uGUI + police intégrée : rien à importer (TextMeshPro non requis).
    /// </summary>
    [DisallowMultipleComponent]
    public sealed class UiRoot : MonoBehaviour
    {
        public Canvas Canvas { get; private set; }
        public RectTransform Rect { get; private set; }
        public SubtitleUI Subtitles { get; private set; }
        public InventoryUI Inventory { get; private set; }
        public PaperHintUI PaperHint { get; private set; }
        public PromptUI Prompt { get; private set; }
        public Font LatinFont { get; private set; }

        public static UiRoot Create(Transform parent, UiSettings settings, ContourData contour)
        {
            settings ??= new UiSettings();
            var go = new GameObject("UI");
            go.transform.SetParent(parent, false);
            var ui = go.AddComponent<UiRoot>();

            ui.Canvas = go.AddComponent<Canvas>();
            ui.Canvas.renderMode = RenderMode.ScreenSpaceOverlay;
            ui.Canvas.sortingOrder = 50;
            var scaler = go.AddComponent<CanvasScaler>();
            scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
            scaler.referenceResolution = new Vector2(1920f, 1080f);
            scaler.matchWidthOrHeight = 0.5f;
            ui.Rect = go.GetComponent<RectTransform>();

            ui.LatinFont = settings.latinFont != null ? settings.latinFont : LoadBuiltinFont();

            ui.Inventory = InventoryUI.Create(ui.Rect);
            ui.PaperHint = PaperHintUI.Create(ui.Rect, PaperArt.HintPaper(contour));
            ui.Inventory.SetPaperTexture(ui.PaperHint.PaperTexture);
            ui.Prompt = PromptUI.Create(ui.Rect);
            ui.Subtitles = SubtitleUI.Create(ui.Rect, settings, ui.LatinFont);
            return ui;
        }

        /// <summary>Police intégrée d'Unity (nom selon la version).</summary>
        public static Font LoadBuiltinFont()
        {
            Font f = null;
            try { f = Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf"); } catch { /* version différente */ }
            if (f == null)
            {
                try { f = Resources.GetBuiltinResource<Font>("Arial.ttf"); } catch { /* ignoré */ }
            }
            if (f == null) f = Font.CreateDynamicFontFromOSFont(new[] { "Segoe UI", "Arial" }, 32);
            return f;
        }

        /// <summary>Crée un RectTransform enfant ancré.</summary>
        public static RectTransform MakeRect(string name, Transform parent, Vector2 anchorMin, Vector2 anchorMax, Vector2 pivot, Vector2 pos, Vector2 size)
        {
            var go = new GameObject(name, typeof(RectTransform));
            go.transform.SetParent(parent, false);
            var rt = (RectTransform)go.transform;
            rt.anchorMin = anchorMin;
            rt.anchorMax = anchorMax;
            rt.pivot = pivot;
            rt.anchoredPosition = pos;
            rt.sizeDelta = size;
            return rt;
        }

        public static RawImage MakeImage(string name, Transform parent, Texture tex, Vector2 anchor, Vector2 pos, Vector2 size)
        {
            RectTransform rt = MakeRect(name, parent, anchor, anchor, new Vector2(0.5f, 0.5f), pos, size);
            var img = rt.gameObject.AddComponent<RawImage>();
            img.texture = tex;
            img.raycastTarget = false;
            return img;
        }
    }

    /// <summary>Invite sans texte : anneau lumineux qui pulse ("appuie sur le bouton").</summary>
    [DisallowMultipleComponent]
    public sealed class PromptUI : MonoBehaviour
    {
        private CanvasGroup group;
        private RectTransform ring;
        private bool visible;

        public static PromptUI Create(RectTransform parent)
        {
            RectTransform rt = UiRoot.MakeRect("Invite", parent, new Vector2(0.5f, 0f), new Vector2(0.5f, 0f), new Vector2(0.5f, 0.5f), new Vector2(0f, 230f), new Vector2(110f, 110f));
            var p = rt.gameObject.AddComponent<PromptUI>();
            p.group = rt.gameObject.AddComponent<CanvasGroup>();
            p.group.alpha = 0f;
            p.group.blocksRaycasts = false;
            p.ring = UiRoot.MakeImage("Anneau", rt, PaperArt.PromptRing(), new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(110f, 110f)).rectTransform;
            return p;
        }

        public void Show(bool show) => visible = show;

        private void Update()
        {
            if (group == null) return;
            group.alpha = Mathf.MoveTowards(group.alpha, visible ? 1f : 0f, Time.unscaledDeltaTime * 4f);
            float s = 1f + 0.08f * Mathf.Sin(Time.unscaledTime * 5f);
            if (ring != null) ring.localScale = new Vector3(s, s, 1f);
        }
    }
}
