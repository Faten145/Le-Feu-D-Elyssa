using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;

namespace Tunisie.Intro
{
    /// <summary>
    /// Inventaire : 3 cases en bas à droite (lanterne, peau, papier), sans texte.
    /// Un objet reçu apparaît avec un petit rebond. Invisible tant qu'il est vide.
    /// </summary>
    [DisallowMultipleComponent]
    public sealed class InventoryUI : MonoBehaviour
    {
        private const float SlotSize = 104f;
        private readonly Dictionary<InventoryItem, RectTransform> icons = new Dictionary<InventoryItem, RectTransform>();
        private readonly Dictionary<InventoryItem, RectTransform> slots = new Dictionary<InventoryItem, RectTransform>();
        private readonly HashSet<InventoryItem> owned = new HashSet<InventoryItem>();
        private readonly Dictionary<InventoryItem, float> popTime = new Dictionary<InventoryItem, float>();
        private CanvasGroup group;
        private RawImage paperIcon;

        public static InventoryUI Create(RectTransform parent)
        {
            RectTransform rt = UiRoot.MakeRect("Inventaire", parent, new Vector2(1f, 0f), new Vector2(1f, 0f), new Vector2(1f, 0f), new Vector2(-36f, 36f), new Vector2(SlotSize * 3f + 24f, SlotSize));
            var inv = rt.gameObject.AddComponent<InventoryUI>();
            inv.group = rt.gameObject.AddComponent<CanvasGroup>();
            inv.group.alpha = 0f;
            inv.group.blocksRaycasts = false;

            Texture2D bg = PaperArt.SlotBackground();
            Texture[] tex = { PaperArt.LanternIcon(), PaperArt.HideIcon(), null };
            for (int i = 0; i < 3; i++)
            {
                var kind = (InventoryItem)i;
                RectTransform slot = UiRoot.MakeImage("Case_" + kind, rt, bg, new Vector2(0f, 0.5f), new Vector2(SlotSize * 0.5f + i * (SlotSize + 12f), 0f), new Vector2(SlotSize, SlotSize)).rectTransform;
                RawImage icon = UiRoot.MakeImage("Icone_" + kind, slot, tex[i], new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(SlotSize * 0.78f, SlotSize * 0.78f));
                icon.rectTransform.localScale = Vector3.zero;
                if (kind == InventoryItem.Paper)
                {
                    inv.paperIcon = icon;
                    icon.rectTransform.sizeDelta = new Vector2(SlotSize * 0.66f, SlotSize * 0.82f);
                }
                inv.slots[kind] = slot;
                inv.icons[kind] = icon.rectTransform;
            }
            return inv;
        }

        /// <summary>Le papier utilise la même texture que la vue plein écran.</summary>
        public void SetPaperTexture(Texture tex)
        {
            if (paperIcon != null) paperIcon.texture = tex;
        }

        public RectTransform GetSlot(InventoryItem kind) => slots.TryGetValue(kind, out RectTransform r) ? r : null;
        public bool Has(InventoryItem kind) => owned.Contains(kind);

        public void Add(InventoryItem kind)
        {
            if (!owned.Add(kind)) return;
            popTime[kind] = Time.time;
        }

        public void AddImmediate(InventoryItem kind)
        {
            owned.Add(kind);
            popTime[kind] = -100f;
        }

        public void Clear()
        {
            owned.Clear();
            popTime.Clear();
            foreach (RectTransform r in icons.Values) r.localScale = Vector3.zero;
        }

        private void Update()
        {
            if (group == null) return;
            group.alpha = Mathf.MoveTowards(group.alpha, owned.Count > 0 ? 1f : 0f, Time.deltaTime * 2f);
            foreach (KeyValuePair<InventoryItem, RectTransform> kv in icons)
            {
                float s = 0f;
                if (owned.Contains(kv.Key))
                {
                    float t = Mathf.Clamp01((Time.time - popTime[kv.Key]) / 0.45f);
                    // rebond : dépasse 1 puis revient
                    s = 1f + Mathf.Sin(t * Mathf.PI) * 0.25f * (1f - t);
                    s *= Mathf.SmoothStep(0f, 1f, Mathf.Min(1f, t * 2f));
                }
                kv.Value.localScale = new Vector3(s, s, 1f);
            }
        }
    }
}
