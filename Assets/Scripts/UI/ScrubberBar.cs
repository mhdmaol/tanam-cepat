using System;
using UnityEngine;
using UnityEngine.EventSystems;

namespace TanamCepat.UI
{
    public class ScrubberBar : MonoBehaviour, IPointerDownHandler, IDragHandler
    {
        public RectTransform trackRect;
        public RectTransform fillRect;
        public RectTransform thumbRect;

        public Action<float> OnSeekNormalized;

        public void SetProgress(float normalized)
        {
            normalized = Mathf.Clamp01(normalized);
            if (trackRect == null)
                return;

            float width = trackRect.rect.width;
            if (width <= 0f)
                width = 488f;

            if (fillRect != null)
            {
                fillRect.SetSizeWithCurrentAnchors(RectTransform.Axis.Horizontal, width * normalized);
            }

            if (thumbRect != null)
            {
                float thumbX = width * normalized;
                var pos = thumbRect.anchoredPosition;
                pos.x = thumbX;
                thumbRect.anchoredPosition = pos;
            }
        }

        public void OnPointerDown(PointerEventData eventData)
        {
            HandlePointer(eventData);
        }

        public void OnDrag(PointerEventData eventData)
        {
            HandlePointer(eventData);
        }

        private void HandlePointer(PointerEventData eventData)
        {
            if (trackRect == null)
                return;

            if (RectTransformUtility.ScreenPointToLocalPointInRectangle(
                trackRect, eventData.position, eventData.pressEventCamera, out Vector2 localPoint))
            {
                float width = trackRect.rect.width;
                if (width <= 0f)
                    width = 488f;

                // Track pivot is left-center (0, 0.5) or center (0.5, 0.5)
                float minX = -trackRect.pivot.x * width;
                float t = Mathf.Clamp01((localPoint.x - minX) / width);
                SetProgress(t);
                OnSeekNormalized?.Invoke(t);
            }
        }
    }
}
