using System;
using TMPro;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

namespace TanamCepat.UI
{
    public class NavTabButton : MonoBehaviour,
        IPointerEnterHandler,
        IPointerExitHandler,
        IPointerDownHandler,
        IPointerUpHandler,
        IPointerClickHandler
    {
        public Image pillBg;
        public Image iconImage;
        public TMP_Text labelText;

        public Sprite normalSprite;
        public Sprite hoverSprite;
        public Sprite pressedSprite;

        public TMP_FontAsset mediumFont;
        public TMP_FontAsset boldFont;

        public string inactiveLabel;
        public string activeLabel;

        public int tabIndex;
        public Action<int> OnTabSelected;

        private bool _isActive;
        private bool _isHovered;
        private bool _isPressed;

        public void SetActive(bool active)
        {
            _isActive = active;
            ApplyVisualState();
        }

        public void OnPointerEnter(PointerEventData eventData)
        {
            _isHovered = true;
            ApplyVisualState();
        }

        public void OnPointerExit(PointerEventData eventData)
        {
            _isHovered = false;
            _isPressed = false;
            ApplyVisualState();
        }

        public void OnPointerDown(PointerEventData eventData)
        {
            _isPressed = true;
            ApplyVisualState();
        }

        public void OnPointerUp(PointerEventData eventData)
        {
            _isPressed = false;
            ApplyVisualState();
        }

        public void OnPointerClick(PointerEventData eventData)
        {
            OnTabSelected?.Invoke(tabIndex);
        }

        private void ApplyVisualState()
        {
            if (pillBg != null)
            {
                pillBg.color = _isActive
                    ? new Color(1f, 1f, 1f, 0.24f)
                    : new Color(1f, 1f, 1f, 0f);
            }

            if (iconImage != null)
            {
                if (_isActive || _isPressed)
                    iconImage.sprite = pressedSprite != null ? pressedSprite : normalSprite;
                else if (_isHovered)
                    iconImage.sprite = hoverSprite != null ? hoverSprite : normalSprite;
                else
                    iconImage.sprite = normalSprite;
            }

            if (labelText != null)
            {
                if (!string.IsNullOrEmpty(activeLabel) && !string.IsNullOrEmpty(inactiveLabel))
                    labelText.text = _isActive ? activeLabel : inactiveLabel;

                if (_isActive && boldFont != null)
                    labelText.font = boldFont;
                else if (!_isActive && mediumFont != null)
                    labelText.font = mediumFont;

                labelText.color = _isActive
                    ? Color.white
                    : new Color(1f, 1f, 1f, 0.85f);
            }
        }
    }
}
