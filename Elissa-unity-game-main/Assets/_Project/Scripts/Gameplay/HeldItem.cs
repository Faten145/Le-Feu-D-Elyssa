using UnityEngine;

namespace Tunisie.Intro
{
    public enum InventoryItem { Lantern = 0, Hide = 1, Paper = 2 }

    /// <summary>
    /// Objet tenu en main (peau de taureau roulée, papier-indice roulé).
    /// Suit une attache (main, ceinture) ; TransferTo() fait un arc vers une autre.
    /// </summary>
    [DisallowMultipleComponent]
    public sealed class HeldItem : MonoBehaviour
    {
        private Transform holder;
        private Vector3 localOffset;
        private Quaternion localRot = Quaternion.identity;
        private Vector3 fromPos;
        private Quaternion fromRot;
        private float t = 1f, duration = 0.6f;

        public InventoryItem Kind { get; private set; }
        public bool IsTransferring => t < 1f;
        public Transform Holder => holder;

        public static HeldItem CreateHide(Transform parent, MaterialCache mats)
        {
            var go = new GameObject("Peau_de_taureau_roulee");
            go.transform.SetParent(parent, false);
            var item = go.AddComponent<HeldItem>();
            item.Kind = InventoryItem.Hide;
            Material fur = mats.Lit(new Color(0.40f, 0.29f, 0.19f), 0.15f);
            Material furLight = mats.Lit(new Color(0.55f, 0.43f, 0.30f), 0.15f);
            Material strap = mats.Lit(new Color(0.18f, 0.12f, 0.08f), 0.3f);
            Shapes.Prim("Rouleau", go.transform, PrimitiveType.Cylinder, fur, Vector3.zero, new Vector3(0f, 0f, 90f), new Vector3(0.10f, 0.16f, 0.10f));
            Shapes.Prim("Spirale_G", go.transform, PrimitiveType.Cylinder, furLight, new Vector3(-0.161f, 0f, 0f), new Vector3(0f, 0f, 90f), new Vector3(0.08f, 0.003f, 0.08f), false);
            Shapes.Prim("Spirale_D", go.transform, PrimitiveType.Cylinder, furLight, new Vector3(0.161f, 0f, 0f), new Vector3(0f, 0f, 90f), new Vector3(0.08f, 0.003f, 0.08f), false);
            Shapes.Prim("Lien", go.transform, PrimitiveType.Cylinder, strap, Vector3.zero, new Vector3(0f, 0f, 90f), new Vector3(0.106f, 0.018f, 0.106f));
            return item;
        }

        public static HeldItem CreatePaper(Transform parent, MaterialCache mats)
        {
            var go = new GameObject("Papier_indice_roule");
            go.transform.SetParent(parent, false);
            var item = go.AddComponent<HeldItem>();
            item.Kind = InventoryItem.Paper;
            Material paper = mats.Lit(new Color(0.80f, 0.72f, 0.55f), 0.1f);
            Material cord = mats.Lit(new Color(0.40f, 0.16f, 0.10f), 0.2f);
            Shapes.Prim("Rouleau", go.transform, PrimitiveType.Cylinder, paper, Vector3.zero, new Vector3(0f, 0f, 90f), new Vector3(0.06f, 0.12f, 0.06f));
            Shapes.Prim("Cordon", go.transform, PrimitiveType.Cylinder, cord, Vector3.zero, new Vector3(0f, 0f, 90f), new Vector3(0.064f, 0.008f, 0.064f));
            return item;
        }

        public void Attach(Transform hand, Vector3 offset, Vector3 euler)
        {
            holder = hand;
            localOffset = offset;
            localRot = Quaternion.Euler(euler);
            t = 1f;
            gameObject.SetActive(true);
            Snap();
        }

        public void TransferTo(Transform hand, Vector3 offset, Vector3 euler, float seconds)
        {
            fromPos = transform.position;
            fromRot = transform.rotation;
            holder = hand;
            localOffset = offset;
            localRot = Quaternion.Euler(euler);
            duration = Mathf.Max(0.05f, seconds);
            t = 0f;
            gameObject.SetActive(true);
        }

        private void Snap()
        {
            if (holder == null) return;
            transform.SetPositionAndRotation(holder.TransformPoint(localOffset), holder.rotation * localRot);
        }

        private void LateUpdate()
        {
            if (holder == null) return;
            Vector3 p = holder.TransformPoint(localOffset);
            Quaternion r = holder.rotation * localRot;
            if (t < 1f)
            {
                t = Mathf.Min(1f, t + Time.deltaTime / duration);
                float e = t * t * (3f - 2f * t);
                p = Vector3.Lerp(fromPos, p, e) + Vector3.up * Mathf.Sin(Mathf.PI * t) * 0.1f;
                r = Quaternion.Slerp(fromRot, r, e);
            }
            transform.SetPositionAndRotation(p, r);
        }
    }
}
