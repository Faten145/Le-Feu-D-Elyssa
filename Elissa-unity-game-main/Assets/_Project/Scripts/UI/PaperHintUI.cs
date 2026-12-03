using UnityEngine;
using UnityEngine.UI;

namespace Tunisie.Intro
{
    /// <summary>
    /// Papier-indice plein écran : se déroule (0,5 s), reste affiché N secondes
    /// (3 par défaut), puis vole jusqu'à sa case d'inventaire.
    /// La texture est dessinée automatiquement à partir du contour (CSV).
    /// </summary>
    [DisallowMultipleComponent]
    public sealed class PaperHintUI : MonoBehaviour
    {
        private enum State { Hidden, Opening, Holding, Flying }

        private RectTransform root;
        private RawImage dim;
        private RawImage paper;
        private Vector2 paperSize;
        private State state = State.Hidden;
        private float t;
        private float holdSeconds = 3f;
        private RectTransform flyTarget;
        private Vector2 flyFromPos;

        public Texture PaperTexture { get; private set; }
        public bool IsBusy => state != State.Hidden;

        public static PaperHintUI Create(RectTransform parent, Texture2D paperTex)
        {
            RectTransform rt = UiRoot.MakeRect("Papier_indice", parent, Vector2.zero, Vector2.one, new Vector2(0.5f, 0.5f), Vector2.zero, Vector2.zero);
            var ui = rt.gameObject.AddComponent<PaperHintUI>();
            ui.root = rt;
            ui.PaperTexture = paperTex;

            RectTransform dimRt = UiRoot.MakeRect("Assombri", rt, Vector2.zero, Vector2.one, new Vector2(0.5f, 0.5f), Vector2.zero, Vector2.zero);
            ui.dim = dimRt.gameObject.AddComponent<RawImage>();
            ui.dim.texture = PaperArt.White();
            ui.dim.color = new Color(0f, 0f, 0f, 0f);
            ui.dim.raycastTarget = false;

            float aspect = paperTex != null ? paperTex.width / (float)paperTex.height : 0.8f;
            ui.paperSize = new Vector2(860f * aspect, 860f);
            ui.paper = UiRoot.MakeImage("Papier", rt, paperTex, new Vector2(0.5f, 0.5f), Vector2.zero, ui.paperSize);
            ui.paper.color = new Color(1f, 1f, 1f, 0f);
            rt.gameObject.SetActive(false);
            return ui;
        }

        /// <summary>Lance la séquence ; flyTo = case d'inventaire de destination.</summary>
        public void Play(float seconds, RectTransform flyTo)
        {
            holdSeconds = Mathf.Max(0.5f, seconds);
            flyTarget = flyTo;
            state = State.Opening;
            t = 0f;
            root.gameObject.SetActive(true);
            paper.rectTransform.anchoredPosition = Vector2.zero;
            paper.rectTransform.sizeDelta = paperSize;
            paper.rectTransform.localScale = new Vector3(1f, 0.05f, 1f);
        }

        public void HideImmediate()
        {
            state = State.Hidden;
            if (root != null) root.gameObject.SetActive(false);
        }

        private void Update()
        {
            if (state == State.Hidden) return;
            t += Time.deltaTime;
            switch (state)
            {
                case State.Opening:
                {
                    float k = Mathf.Clamp01(t / 0.5f);
                    float e = 1f - (1f - k) * (1f - k);
                    paper.rectTransform.localScale = new Vector3(1f, Mathf.Lerp(0.05f, 1f, e), 1f);
                    paper.color = new Color(1f, 1f, 1f, Mathf.Clamp01(k * 2f));
                    dim.color = new Color(0f, 0f, 0f, 0.65f * k);
                    if (k >= 1f) { state = State.Holding; t = 0f; }
                    break;
                }
                case State.Holding:
                    if (t >= holdSeconds)
                    {
                        state = State.Flying;
                        t = 0f;
                        flyFromPos = paper.rectTransform.anchoredPosition;
                    }
                    break;
                case State.Flying:
                {
                    float k = Mathf.Clamp01(t / 0.8f);
                    float e = k * k * (3f - 2f * k);
                    Vector2 targetPos = flyFromPos;
                    Vector2 targetSize = paperSize * 0.1f;
                    if (flyTarget != null)
                    {
                        Vector3 local = root.InverseTransformPoint(flyTarget.position);
                        targetPos = new Vector2(local.x, local.y);
                        targetSize = new Vector2(flyTarget.rect.width * 0.66f, flyTarget.rect.height * 0.82f);
                    }
                    paper.rectTransform.anchoredPosition = Vector2.Lerp(flyFromPos, targetPos, e);
                    paper.rectTransform.sizeDelta = Vector2.Lerp(paperSize, targetSize, e);
                    dim.color = new Color(0f, 0f, 0f, 0.65f * (1f - e));
                    if (k >= 1f) HideImmediate();
                    break;
                }
            }
        }
    }
}
