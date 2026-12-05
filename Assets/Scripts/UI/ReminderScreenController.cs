using System.Collections;
using System.Collections.Generic;
using TanamCepat.Services;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace TanamCepat.UI
{
    public class ReminderScreenController : MonoBehaviour
    {
        public TMP_Text activeCountBadgeText;
        public TMP_Text nextWateringTimeText;
        public Button wateringActionButton;
        public Image wateringActionBg;
        public Image wateringActionIcon;
        public TMP_Text wateringActionText;
        public Sprite checkDefaultSprite;
        public Sprite checkDoneSprite;

        public RectTransform listContainer;
        public GameObject scheduleCardPrefab;
        public Button addScheduleButton;
        public Transform ctaButtonTransform;
        public float resetDelaySeconds = 1.5f;

        private AppDataStore _store;
        private ModalController _modal;
        private readonly List<GameObject> _spawnedCards = new List<GameObject>();
        private bool _wired;
        private bool _showingWateredFeedback;
        private Coroutine _resetButtonCoroutine;

        public void Initialize(AppDataStore store, ModalController modal)
        {
            _store = store;
            _modal = modal;

            if (!_wired)
            {
                _wired = true;
                if (wateringActionButton != null)
                    wateringActionButton.onClick.AddListener(OnWateringActionClicked);
                if (addScheduleButton != null)
                    addScheduleButton.onClick.AddListener(() => _modal?.OpenAddSchedule());
            }

            Refresh();
        }

        public void Refresh()
        {
            if (_store == null)
                return;

            if (_resetButtonCoroutine != null)
            {
                StopCoroutine(_resetButtonCoroutine);
                _resetButtonCoroutine = null;
            }
            _showingWateredFeedback = false;

            foreach (var go in _spawnedCards)
            {
                if (go != null)
                {
                    if (Application.isPlaying)
                        Destroy(go);
                    else
                        DestroyImmediate(go);
                }
            }
            _spawnedCards.Clear();

            if (listContainer != null)
            {
                for (int i = listContainer.childCount - 1; i >= 0; i--)
                {
                    var child = listContainer.GetChild(i);
                    if (child.GetComponent<ScheduleCardView>() != null)
                    {
                        if (Application.isPlaying)
                            Destroy(child.gameObject);
                        else
                            DestroyImmediate(child.gameObject);
                    }
                }
            }

            var schedules = _store.Data.schedules;
            if (listContainer != null && scheduleCardPrefab != null)
            {
                foreach (var sched in schedules)
                {
                    var cardGo = Instantiate(scheduleCardPrefab, listContainer);
                    cardGo.SetActive(true);
                    var view = cardGo.GetComponent<ScheduleCardView>();
                    if (view != null)
                    {
                        view.Bind(sched, () =>
                        {
                            _store.Data.useDefaultNextWatering = false;
                            _store.ResetWateredRotation();
                            _store.Save();
                            RefreshHeaderAndNextCard();
                        }, record => _modal?.OpenScheduleDetail(record));
                    }
                    _spawnedCards.Add(cardGo);
                }

                if (ctaButtonTransform != null)
                    ctaButtonTransform.SetAsLastSibling();

                LayoutRebuilder.ForceRebuildLayoutImmediate(listContainer);
            }

            RefreshHeaderAndNextCard();
            RefreshWateringButton();
        }

        public void RefreshHeaderAndNextCard()
        {
            if (_store == null)
                return;

            int activeCount = 0;
            foreach (var s in _store.Data.schedules)
            {
                if (s.isEnabled)
                    activeCount++;
            }

            if (activeCountBadgeText != null)
                activeCountBadgeText.text = $"{activeCount} Aktif";

            if (nextWateringTimeText != null)
                nextWateringTimeText.text = _store.GetNextWateringLabel();
        }

        public void RefreshWateringButton()
        {
            if (_store == null)
                return;

            bool isDone = _showingWateredFeedback;
            if (wateringActionBg != null)
            {
                wateringActionBg.color = isDone
                    ? new Color32(0x1F, 0x1E, 0x1A, 0xFF) // #1f1e1a
                    : new Color32(0x2D, 0x7F, 0x8E, 0xFF); // #2d7f8e
            }

            if (wateringActionIcon != null)
                wateringActionIcon.sprite = isDone ? checkDoneSprite : checkDefaultSprite;

            if (wateringActionText != null)
                wateringActionText.text = isDone ? "Sudah Disiram Hari Ini!" : "Tandai Sudah Disiram";
        }

        public void OnWateringActionClicked()
        {
            if (_store == null || _showingWateredFeedback)
                return;

            _store.MarkCurrentScheduleWatered();
            _showingWateredFeedback = true;
            RefreshWateringButton();

            if (gameObject.activeInHierarchy)
            {
                if (_resetButtonCoroutine != null)
                    StopCoroutine(_resetButtonCoroutine);
                _resetButtonCoroutine = StartCoroutine(ResetWateringButtonAfterDelay());
            }
            else
            {
                _showingWateredFeedback = false;
                RefreshHeaderAndNextCard();
                RefreshWateringButton();
            }
        }

        private IEnumerator ResetWateringButtonAfterDelay()
        {
            yield return new WaitForSecondsRealtime(Mathf.Max(0.2f, resetDelaySeconds));
            _resetButtonCoroutine = null;
            _showingWateredFeedback = false;
            RefreshHeaderAndNextCard();
            RefreshWateringButton();
        }

        private void OnDisable()
        {
            if (_resetButtonCoroutine != null)
            {
                StopCoroutine(_resetButtonCoroutine);
                _resetButtonCoroutine = null;
            }
            _showingWateredFeedback = false;
        }
    }
}
