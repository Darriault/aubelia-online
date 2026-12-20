using UnityEngine;
using UnityEngine.EventSystems;

namespace Aubelia.UI.T1
{
    /// <summary>Drop target du sac : retirer une pièce du paper doll.</summary>
    public sealed class DeposerDansSacFlyffT1 : MonoBehaviour, IDropHandler
    {
        InventaireFlyffT1 _inventaire;

        public void Configurer(InventaireFlyffT1 inventaire)
        { _inventaire = inventaire; }

        public void OnDrop(PointerEventData eventData)
        {
            var glisseur = eventData.pointerDrag != null
                ? eventData.pointerDrag.GetComponent<GlisserItemFlyffT1>() : null;
            if (glisseur != null && glisseur.SlotOrigine != null)
                _inventaire.DeposerDansSac(glisseur.ItemId,
                                           glisseur.SlotOrigine);
        }
    }
}
