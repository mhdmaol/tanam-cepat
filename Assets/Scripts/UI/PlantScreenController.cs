using System.Collections.Generic;
using TanamCepat.Services;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace TanamCepat.UI
{
    public class PlantScreenController : MonoBehaviour
    {
        public TMP_Text countBadgeText;
        public RectTransform listContainer;
        public GameObject plantCardPrefab;
        public Button addPlantButton;
        public Transform ctaButtonTransform;

        private AppDataStore _store;
        private ModalController _modal;
        private readonly List<GameObject> _spawnedCards = new List<GameObject>();
        private bool _wired;

        public void Initialize(AppDataStore store, ModalController modal)
        {
            _store = store;
            _modal = modal;

            if (!_wired)
            {
                _wired = true;
                if (addPlantButton != null)
                    addPlantButton.onClick.AddListener(() => _modal?.OpenAddPlant());
            }

            Refresh();
        }

        public void Refresh()
        {
            if (_store == null)
                return;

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
                    if (child.GetComponent<PlantCardView>() != null)
                    {
                        if (Application.isPlaying)
                            Destroy(child.gameObject);
                        else
                            DestroyImmediate(child.gameObject);
                    }
                }
            }

            var plants = _store.Data.plants;
            if (countBadgeText != null)
                countBadgeText.text = $"{plants.Count} Tanaman";

            if (listContainer != null && plantCardPrefab != null)
            {
                foreach (var plant in plants)
                {
                    var cardGo = Instantiate(plantCardPrefab, listContainer);
                    cardGo.SetActive(true);
                    var view = cardGo.GetComponent<PlantCardView>();
                    if (view != null)
                    {
                        view.Bind(plant, () =>
                        {
                            _store.Save();
                            RefreshBadgeOnly();
                        }, record => _modal?.OpenPlantDetail(record));
                    }
                    _spawnedCards.Add(cardGo);
                }

                if (ctaButtonTransform != null)
                    ctaButtonTransform.SetAsLastSibling();

                LayoutRebuilder.ForceRebuildLayoutImmediate(listContainer);
            }
        }

        private void RefreshBadgeOnly()
        {
            if (_store != null && countBadgeText != null)
                countBadgeText.text = $"{_store.Data.plants.Count} Tanaman";
        }
    }
}
