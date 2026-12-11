using System;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

namespace VRSurat.PuzzleSiap
{
    public sealed class PuzzleDrag : MonoBehaviour, IBeginDragHandler, IDragHandler, IEndDragHandler
    {
        public Action<Button> onDrop;
        private RawImage ghost;
        private RectTransform canvasRect;
        private int pointer;

        public void OnBeginDrag(PointerEventData e)
        {
            if (ghost != null) return;
            pointer = e.pointerId;
            e.eligibleForClick = false;
            canvasRect = (RectTransform)GetComponentInParent<Canvas>().transform;
            var source = GetComponentInChildren<RawImage>();
            ghost = new GameObject("Potongan di tangan", typeof(RectTransform), typeof(RawImage)).GetComponent<RawImage>();
            ghost.rectTransform.SetParent(canvasRect, false);
            ghost.rectTransform.sizeDelta = source.rectTransform.rect.size;
            ghost.texture = source.texture;
            ghost.raycastTarget = false;
            Move(e);
        }

        public void OnDrag(PointerEventData e)
        {
            if (ghost != null && e.pointerId == pointer) Move(e);
        }

        private void Move(PointerEventData e)
        {
            if (RectTransformUtility.ScreenPointToWorldPointInRectangle(canvasRect, e.position,
                e.pressEventCamera, out var point)) ghost.rectTransform.position = point;
        }

        public void OnEndDrag(PointerEventData e)
        {
            if (ghost == null || e.pointerId != pointer) return;
            Clear();
            var hit = e.pointerCurrentRaycast.gameObject;
            if (hit != null) onDrop?.Invoke(hit.GetComponentInParent<Button>());
        }

        private void OnDisable() => Clear();
        private void Clear()
        {
            if (ghost != null) Destroy(ghost.gameObject);
            ghost = null;
        }
    }
}
