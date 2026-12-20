using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

namespace Aubelia.UI.T1
{
    /// <summary>Glisser une icône du sac ou du paper doll.</summary>
    public sealed class GlisserItemFlyffT1 : MonoBehaviour,
        IBeginDragHandler, IDragHandler, IEndDragHandler
    {
        CanvasGroup _groupe;
        Image _fantome;
        Sprite _icone;
        public string ItemId { get; private set; }
        public string SlotOrigine { get; private set; }

        public void Configurer(string itemId, Sprite icone,
                               string slotOrigine = null)
        { ItemId = itemId; _icone = icone; SlotOrigine = slotOrigine; }

        public void OnBeginDrag(PointerEventData eventData)
        {
            if (_icone == null) return;
            _groupe = GetComponent<CanvasGroup>()
                ?? gameObject.AddComponent<CanvasGroup>();
            _groupe.alpha = 0.48f;
            _groupe.blocksRaycasts = false;
            var canvas = GetComponentInParent<Canvas>();
            if (canvas == null) return;
            var go = new GameObject("ApercuGlisserObjet", typeof(RectTransform),
                typeof(CanvasGroup), typeof(Image));
            go.transform.SetParent(canvas.transform, false);
            var groupe = go.GetComponent<CanvasGroup>();
            groupe.alpha = 0.88f;
            groupe.blocksRaycasts = false;
            groupe.interactable = false;
            _fantome = go.GetComponent<Image>();
            _fantome.sprite = _icone;
            _fantome.preserveAspect = true;
            _fantome.raycastTarget = false;
            var rect = (RectTransform)go.transform;
            rect.sizeDelta = new Vector2(56f, 56f);
            rect.position = eventData.position;
        }

        public void OnDrag(PointerEventData eventData)
        {
            if (_fantome != null)
                ((RectTransform)_fantome.transform).position = eventData.position;
        }

        public void OnEndDrag(PointerEventData eventData)
        {
            if (_groupe != null)
            {
                _groupe.alpha = 1f;
                _groupe.blocksRaycasts = true;
            }
            if (_fantome != null) Destroy(_fantome.gameObject);
            _fantome = null;
        }
    }
}
