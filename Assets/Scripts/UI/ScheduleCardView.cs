using System;
using TanamCepat.Models;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace TanamCepat.UI
{
    public class ScheduleCardView : MonoBehaviour
    {
        public Button cardButton;
        public Image timeIconBox;
        public Image timeIconImage;
        public TMP_Text titleText;
        public TMP_Text subtitleText;
        public Button toggleButton;
        public Image toggleImage;

        public Sprite sunSprite;
        public Sprite moonSprite;
        public Sprite toggleOnSprite;
        public Sprite toggleOffSprite;

        private ScheduleRecord _record;
        private Action _onToggled;
        private Action<ScheduleRecord> _onCardClicked;
        private bool _wired;

        public void Bind(ScheduleRecord record, Action onToggled, Action<ScheduleRecord> onCardClicked = null)
        {
            _record = record;
            _onToggled = onToggled;
            _onCardClicked = onCardClicked;

            if (!_wired)
            {
                _wired = true;
                if (cardButton != null)
                    cardButton.onClick.AddListener(() => _onCardClicked?.Invoke(_record));
                if (toggleButton != null)
                    toggleButton.onClick.AddListener(OnToggleClicked);
            }

            RefreshVisuals();
        }

        public void RefreshVisuals()
        {
            if (_record == null)
                return;

            if (titleText != null)
                titleText.text = $"{_record.name}  •  {_record.timeLabel}";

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
            }

            if (timeIconBox != null)
            {
                timeIconBox.color = _record.isNight
                    ? new Color32(0xF1, 0xF5, 0xF9, 0xFF) // #f1f5f9
                    : new Color32(0xFF, 0xF7, 0xE6, 0xFF); // #fff7e6
            }

            if (timeIconImage != null)
                timeIconImage.sprite = _record.isNight ? moonSprite : sunSprite;

            if (toggleImage != null)
                toggleImage.sprite = _record.isEnabled ? toggleOnSprite : toggleOffSprite;
        }

        private void OnToggleClicked()
        {
            if (_record == null)
                return;

            _record.isEnabled = !_record.isEnabled;
            RefreshVisuals();
            _onToggled?.Invoke();
        }
    }
}
