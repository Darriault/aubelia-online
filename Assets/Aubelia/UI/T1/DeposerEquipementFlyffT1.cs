using UnityEngine;
using UnityEngine.EventSystems;

namespace Aubelia.UI.T1
{
    /// <summary>Drop target sur les 11 emplacements du paper doll.</summary>
    public sealed class DeposerEquipementFlyffT1 : MonoBehaviour, IDropHandler
    {
        InventaireFlyffT1 _inventaire;
        string _slot;

        public void Configurer(InventaireFlyffT1 inventaire, string slot)
        { _inventaire = inventaire; _slot = slot; }

        public void OnDrop(PointerEventData eventData)
        {
            var glisseur = eventData.pointerDrag != null
                ? eventData.pointerDrag.GetComponent<GlisserItemFlyffT1>() : null;
            if (glisseur != null)
                _inventaire.DeposerSurSlot(glisseur.ItemId, _slot,
                                           glisseur.SlotOrigine);
        }
    }
}
