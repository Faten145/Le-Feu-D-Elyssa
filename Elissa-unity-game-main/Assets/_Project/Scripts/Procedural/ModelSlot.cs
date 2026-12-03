using System;
using UnityEngine;

namespace Tunisie.Intro
{
    /// <summary>
    /// Emplacement de modèle : contient soit le modèle procédural, soit un
    /// prefab importé (champ "...Prefab"/"...Model" des réglages).
    /// Le slot (ce GameObject) porte la position ; le modèle est son enfant.
    /// Pour remplacer plus tard : glisser le prefab dans le champ correspondant
    /// d'IntroBootstrap, rien d'autre à changer.
    /// </summary>
    [DisallowMultipleComponent]
    public sealed class ModelSlot : MonoBehaviour
    {
        [SerializeField] private string slotName;
        [SerializeField] private bool usesOverride;

        public string SlotName => slotName;
        public bool UsesOverride => usesOverride;
        public GameObject Model { get; private set; }

        public static ModelSlot Create(string name, Transform parent, GameObject prefabOverride, Func<Transform, GameObject> buildProcedural)
        {
            var go = new GameObject("Slot_" + name);
            go.transform.SetParent(parent, false);
            var slot = go.AddComponent<ModelSlot>();
            slot.slotName = name;
            if (prefabOverride != null)
            {
                slot.Model = Instantiate(prefabOverride, go.transform, false);
                slot.usesOverride = true;
            }
            else if (buildProcedural != null)
            {
                try
                {
                    slot.Model = buildProcedural(go.transform);
                }
                catch (Exception e)
                {
                    Debug.LogException(e);
                }
            }
            return slot;
        }
    }
}
