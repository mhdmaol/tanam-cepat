using System;
using TanamCepat.Models;
using TanamCepat.Services;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace TanamCepat.UI
{
    public class SeedCardView : MonoBehaviour
    {
        public Button cardButton;
        public Button photoSlotButton;
        public GameObject plusIconObj;
        public GameObject photoMaskObj;
        public Image photoPreviewImage;
        public AspectRatioFitter photoAspectFitter;

        public TMP_Text seedNameText;
        public Image quantityBadgeBg;
        public TMP_Text quantityBadgeText;
        public TMP_Text stockStatusText;

        public Sprite neutralBadgeSprite;
        public Sprite warningBadgeSprite;

        private SeedRecord _record;
        private Action _onChanged;
        private Action<SeedRecord> _onCardClicked;
        private bool _wired;

        public void Bind(SeedRecord record, Action onChanged, Action<SeedRecord> onCardClicked = null)
        {
            _record = record;
            _onChanged = onChanged;
            _onCardClicked = onCardClicked;

            if (!_wired)
            {
                _wired = true;
                if (cardButton != null)
                    cardButton.onClick.AddListener(() => _onCardClicked?.Invoke(_record));
                if (photoSlotButton != null)
                    photoSlotButton.onClick.AddListener(OnPickPhoto);
            }

            RefreshVisuals();
        }

        public void RefreshVisuals()
        {
            if (_record == null)
                return;

            if (seedNameText != null)
                seedNameText.text = _record.name;

            if (quantityBadgeText != null)
                quantityBadgeText.text = $"{_record.quantity} Butir";

            bool low = _record.IsLowStock;
            if (quantityBadgeBg != null)
                quantityBadgeBg.sprite = low ? warningBadgeSprite : neutralBadgeSprite;

            if (quantityBadgeText != null)
            {
                quantityBadgeText.color = low
                    ? new Color32(0xA6, 0x3D, 0x1F, 0xFF) // #a63d1f
                    : new Color32(0x3E, 0x3B, 0x34, 0xFF); // #3e3b34
            }

            if (stockStatusText != null)
            {
                stockStatusText.text = string.IsNullOrWhiteSpace(_record.description)
                    ? "Belum ada deskripsi"
                    : _record.description.Trim();
                stockStatusText.enableWordWrapping = false;
                stockStatusText.overflowMode = TextOverflowModes.Ellipsis;

                var le = stockStatusText.GetComponent<UnityEngine.UI.LayoutElement>();
                if (le == null)
                    le = stockStatusText.gameObject.AddComponent<UnityEngine.UI.LayoutElement>();
                le.minWidth = 0f;
                le.preferredWidth = 0f;
                le.flexibleWidth = 1f;
            }

            Sprite photo = PhotoPickerService.LoadSpriteFromPath(_record.photoPath);
            bool hasPhoto = photo != null;
            if (plusIconObj != null)
                plusIconObj.SetActive(!hasPhoto);
            if (photoMaskObj != null)
                photoMaskObj.SetActive(hasPhoto);
            if (hasPhoto && photoPreviewImage != null)
            {
                photoPreviewImage.sprite = photo;
                if (photoAspectFitter != null && photo.rect.height > 0f)
                    photoAspectFitter.aspectRatio = photo.rect.width / photo.rect.height;
            }
        }

        private void OnPickPhoto()
        {
            if (_record == null)
                return;

            PhotoPickerService.PickAndSavePhoto(savedPath =>
            {
                _record.photoPath = savedPath;
                RefreshVisuals();
                _onChanged?.Invoke();
            });
        }
    }
}
