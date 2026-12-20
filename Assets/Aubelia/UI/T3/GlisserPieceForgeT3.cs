// Glisser-déposer de la forge T3 (menu forge façon Diablo 4,
// 2026-12-17) : une tuile de pièce se glisse vers le grand slot
// central, le clic reste le secours (sélection directe). Aucun
// art nouveau : le fantôme de glisser est l'icône peinte existante
// de la pièce (AubeliaItems), le code ne fait que l'intégration.
// Conflit ScrollRect : un glisser surtout vertical fait défiler la
// liste (événements relayés au ScrollRect parent), un glisser
// surtout horizontal prend la pièce. Le slot de dépôt s'illumine
// au survol d'une pièce glissée (teinte chaude sur l'art peint).
using System;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

namespace Aubelia.UI.T3
{
    /// <summary>Tuile de pièce glissable + cliquable (forge).</summary>
    public class PieceGlissableForge : MonoBehaviour,
        IBeginDragHandler, IDragHandler, IEndDragHandler,
        IPointerClickHandler
    {
        public string ItemId;
        public Sprite Icone;
        public Canvas CanvasRacine;
        public Action<string> SurSelection;

        ScrollRect _scroll;
        GameObject _fantome;
        RectTransform _fantomeRect;
        bool _modeScroll;
        bool _aGlisse;
        float _finGlisser = -10f;

        void Awake() => _scroll = GetComponentInParent<ScrollRect>();

        public void OnBeginDrag(PointerEventData e)
        {
            _aGlisse = false;
            Vector2 delta = e.position - e.pressPosition;
            _modeScroll = _scroll != null
                && Mathf.Abs(delta.y) > Mathf.Abs(delta.x);
            if (_modeScroll)
            {
                ExecuteEvents.Execute(_scroll.gameObject, e,
                    ExecuteEvents.beginDragHandler);
                return;
            }
            _aGlisse = true;
            if (CanvasRacine == null || Icone == null) return;
            _fantome = new GameObject("FantomePieceForge",
                typeof(RectTransform), typeof(Image), typeof(CanvasGroup));
            _fantome.transform.SetParent(CanvasRacine.transform, false);
            _fantome.transform.SetAsLastSibling();
            _fantomeRect = _fantome.GetComponent<RectTransform>();
            _fantomeRect.sizeDelta = new Vector2(84, 84);
            var img = _fantome.GetComponent<Image>();
            img.sprite = Icone;
            img.preserveAspect = true;
            img.raycastTarget = false;
            var groupe = _fantome.GetComponent<CanvasGroup>();
            groupe.alpha = 0.92f;
            groupe.blocksRaycasts = false;
            Suivre(e);
        }

        public void OnDrag(PointerEventData e)
        {
            if (_modeScroll)
            {
                ExecuteEvents.Execute(_scroll.gameObject, e,
                    ExecuteEvents.dragHandler);
                return;
            }
            Suivre(e);
        }

        public void OnEndDrag(PointerEventData e)
        {
            if (_modeScroll)
            {
                ExecuteEvents.Execute(_scroll.gameObject, e,
                    ExecuteEvents.endDragHandler);
                _modeScroll = false;
                return;
            }
            _finGlisser = Time.unscaledTime;
            DetruireFantome();
        }

        public void OnPointerClick(PointerEventData e)
        {
            // Le clic qui termine un glisser ne re-sélectionne pas
            // (le dépôt, lui, a déjà sélectionné via le slot).
            if (_aGlisse && Time.unscaledTime - _finGlisser < 0.3f)
                return;
            SurSelection?.Invoke(ItemId);
        }

        void Suivre(PointerEventData e)
        {
            if (_fantomeRect == null || CanvasRacine == null) return;
            var parent = (RectTransform)CanvasRacine.transform;
            if (RectTransformUtility.ScreenPointToLocalPointInRectangle(
                    parent, e.position, e.pressEventCamera, out var local))
                _fantomeRect.anchoredPosition = local;
        }

        void DetruireFantome()
        {
            if (_fantome != null) Destroy(_fantome);
            _fantome = null;
            _fantomeRect = null;
        }

        // Rafraîchissement de la fenêtre pendant un glisser (dépôt
        // -> rebuild) : jamais de fantôme orphelin à l'écran.
        void OnDestroy() => DetruireFantome();
        void OnDisable() => DetruireFantome();
    }

    /// <summary>Grand slot central de la forge : reçoit la pièce
    /// glissée, s'illumine quand une pièce le survole.</summary>
    public class SlotDepotForge : MonoBehaviour, IDropHandler,
        IPointerEnterHandler, IPointerExitHandler
    {
        public Action<string> SurDepot;
        public Image Fond;
        public Color TeinteNormale = Color.white;
        public Color TeinteSurvol =
            new Color(1.35f, 1.18f, 0.82f, 1f); // or chaud

        public void OnPointerEnter(PointerEventData e)
        {
            if (Fond != null && PieceGlissee(e) != null)
                Fond.color = TeinteSurvol;
        }

        public void OnPointerExit(PointerEventData e)
        {
            if (Fond != null) Fond.color = TeinteNormale;
        }

        public void OnDrop(PointerEventData e)
        {
            if (Fond != null) Fond.color = TeinteNormale;
            var piece = PieceGlissee(e);
            if (piece != null && !string.IsNullOrEmpty(piece.ItemId))
                SurDepot?.Invoke(piece.ItemId);
        }

        static PieceGlissableForge PieceGlissee(PointerEventData e) =>
            e.pointerDrag != null
                ? e.pointerDrag.GetComponent<PieceGlissableForge>()
                : null;
    }
}
