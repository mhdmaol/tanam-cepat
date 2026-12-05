using System.Collections.Generic;
using TanamCepat.Services;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace TanamCepat.UI
{
    public class SeedScreenController : MonoBehaviour
    {
        public TMP_Text summaryBadgeText;
        public RectTransform listContainer;
        public GameObject seedCardPrefab;
        public Button addSeedButton;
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
                if (addSeedButton != null)
                    addSeedButton.onClick.AddListener(() => _modal?.OpenAddSeed());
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
                    if (child.GetComponent<SeedCardView>() != null)
                    {
                        if (Application.isPlaying)
                            Destroy(child.gameObject);
                        else
                            DestroyImmediate(child.gameObject);
                    }
                }
            }

            var seeds = _store.Data.seeds;
            int totalQty = 0;
            foreach (var s in seeds)
                totalQty += s.quantity;

            if (summaryBadgeText != null)
                summaryBadgeText.text = $"{seeds.Count} Jenis • {totalQty} Butir";

            if (listContainer != null && seedCardPrefab != null)
            {
                foreach (var seed in seeds)
                {
                    var cardGo = Instantiate(seedCardPrefab, listContainer);
                    cardGo.SetActive(true);
                    var view = cardGo.GetComponent<SeedCardView>();
                    if (view != null)
                    {
                        view.Bind(seed, () => _store.Save(), record => _modal?.OpenSeedDetail(record));
                    }
                    _spawnedCards.Add(cardGo);
                }

                if (ctaButtonTransform != null)
                    ctaButtonTransform.SetAsLastSibling();

                LayoutRebuilder.ForceRebuildLayoutImmediate(listContainer);
            }
        }
    }
}
