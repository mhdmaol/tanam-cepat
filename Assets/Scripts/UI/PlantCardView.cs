using System;
using TanamCepat.Models;
using TanamCepat.Services;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace TanamCepat.UI
{
    public class PlantCardView : MonoBehaviour
    {
        public Button cardButton;
        public Button photoSlotButton;
        public GameObject plusIconObj;
        public GameObject photoMaskObj;
        public Image photoPreviewImage;
        public AspectRatioFitter photoAspectFitter;

        public TMP_Text plantNameText;
        public Button statusBadgeButton;
        public Image statusDotImage;
        public TMP_Text statusBadgeText;
        public TMP_Text dayCountText;
        public TMP_Text subtitleText;

        private PlantRecord _record;
        private Action _onChanged;
        private Action<PlantRecord> _onCardClicked;
        private bool _wired;

        public void Bind(PlantRecord record, Action onChanged, Action<PlantRecord> onCardClicked = null)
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
                if (statusBadgeButton != null)
                    statusBadgeButton.onClick.AddListener(OnToggleStatus);
            }

            RefreshVisuals();
        }

        public void RefreshVisuals()
        {
            if (_record == null)
                return;

            if (plantNameText != null)
                plantNameText.text = _record.name;

            if (dayCountText != null)
                dayCountText.text = $"Hari ke-{_record.GetDayNumber()}";

            if (subtitleText != null)
            {
                subtitleText.text = string.IsNullOrWhiteSpace(_record.description)
                    ? "Belum ada deskripsi"
                    : _record.description.Trim();
                subtitleText.enableWordWrapping = false;
                subtitleText.overflowMode = TextOverflowModes.Ellipsis;

                var le = subtitleText.GetComponent<UnityEngine.UI.LayoutElement>();
                if (le == null)
                    le = subtitleText.gameObject.AddComponent<UnityEngine.UI.LayoutElement>();
                le.minWidth = 0f;
                le.preferredWidth = 0f;
                le.flexibleWidth = 1f;
                le.preferredHeight = 20f;
            }

            if (statusBadgeText != null)
                statusBadgeText.text = string.IsNullOrEmpty(_record.statusText) ? "Aktif" : _record.statusText;

            if (statusDotImage != null)
            {
                statusDotImage.color = _record.isActive
                    ? new Color32(0xC0, 0x5A, 0x2B, 0xFF) // terracotta active dot
                    : new Color32(0x3F, 0x9E, 0x43, 0xFF); // green harvested dot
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

        private void OnToggleStatus()
        {
            if (_record == null)
                return;

            _record.isActive = !_record.isActive;
            _record.statusText = _record.isActive ? "Aktif" : "Panen";
            RefreshVisuals();
            _onChanged?.Invoke();
        }
    }
}
