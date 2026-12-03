using TMPro;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

namespace SecondPerson.UnityRuntime
{
    // The same component acts as a card, a slot background or the evidence shelf.
    // Drops on a card resolve to its containing slot, never duplicate a card.
    public sealed class EvidenceDragCard : MonoBehaviour, IBeginDragHandler, IDragHandler, IEndDragHandler, IDropHandler
    {
        public ReportWorkbench owner;
        public string evidenceId;
        public bool isSlot;
        public bool onShelf;
        public ReportSlot slot;
        public TMP_Text title;
        public TMP_Text summary;
        public TMP_Text location;
        public Button removeButton;
        public CanvasGroup group;
        public Image background;

        public void ClickTarget()
        {
            if (!owner) return;
            if (onShelf) owner.ReturnSelected(); else owner.PlaceSelected(slot);
        }

        public void OnBeginDrag(PointerEventData data)
        {
            if (data.button != PointerEventData.InputButton.Left || !owner || string.IsNullOrEmpty(evidenceId)) return;
            if (!owner.BeginCardDrag(this, data)) return;
            if (group) { group.alpha = .45f; group.blocksRaycasts = false; }
        }

        public void OnDrag(PointerEventData data)
        {
            if (owner) owner.MoveCardDrag(this, data);
        }

        public void OnEndDrag(PointerEventData data)
        {
            if (owner) owner.EndCardDrag(this);
            RestoreAppearance();
        }

        public void OnDrop(PointerEventData data)
        {
            if (!owner || !owner.HasCardDrag) return;
            if (onShelf) owner.DropOnShelf();
            else owner.DropInSlot(slot);
        }

        public void RestoreAppearance()
        {
            if (group) { group.alpha = 1; group.blocksRaycasts = true; }
        }

        void OnDisable()
        {
            if (owner) owner.EndCardDrag(this);
            RestoreAppearance();
        }
    }
}
