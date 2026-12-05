using TanamCepat.Services;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace TanamCepat.UI
{
    public class TanamCepatAppController : MonoBehaviour
    {
        public Button headerLogoButton;
        public TMP_Text headerSubtitleText;

        public GameObject[] screenPanels; // 0: Tanam, 1: Video, 2: Benih, 3: Pengingat
        public NavTabButton[] navTabs;

        public PlantScreenController plantScreen;
        public VideoPlayerController videoScreen;
        public SeedScreenController seedScreen;
        public ReminderScreenController reminderScreen;
        public ModalController modalController;

        private static readonly string[] TabSubtitles =
        {
            "Catat Waktu Tanam",
            "Edukasi Berkebun",
            "Stok Benih",
            "Pengingat Siram"
        };

        private AppDataStore _store;
        private int _activeTab = 0;

        private void Awake()
        {
#if UNITY_STANDALONE && !UNITY_EDITOR
            if (Screen.fullScreen)
                Screen.SetResolution(480, 1044, FullScreenMode.Windowed);
#endif
            InitializeApp();
        }

        public void InitializeApp()
        {
            if (_store == null)
                _store = new AppDataStore();

            if (headerLogoButton != null)
            {
                headerLogoButton.onClick.RemoveAllListeners();
                headerLogoButton.onClick.AddListener(() => SelectTab(0));
            }

            if (navTabs != null)
            {
                for (int i = 0; i < navTabs.Length; i++)
                {
                    if (navTabs[i] == null) continue;
                    navTabs[i].tabIndex = i;
                    navTabs[i].OnTabSelected = SelectTab;
                }
            }

            if (plantScreen != null) plantScreen.Initialize(_store, modalController);
            if (videoScreen != null) videoScreen.Initialize(_store);
            if (seedScreen != null) seedScreen.Initialize(_store, modalController);
            if (reminderScreen != null) reminderScreen.Initialize(_store, modalController);
            if (modalController != null) modalController.Initialize(_store, plantScreen, seedScreen, reminderScreen);

            SelectTab(_activeTab);
        }

        public void SelectTab(int index)
        {
            if (screenPanels == null || screenPanels.Length == 0)
                return;

            _activeTab = Mathf.Clamp(index, 0, screenPanels.Length - 1);

            for (int i = 0; i < screenPanels.Length; i++)
            {
                if (screenPanels[i] != null)
                    screenPanels[i].SetActive(i == _activeTab);
            }

            if (navTabs != null)
            {
                for (int i = 0; i < navTabs.Length; i++)
                {
                    if (navTabs[i] != null)
                        navTabs[i].SetActive(i == _activeTab);
                }
            }

            if (headerSubtitleText != null && _activeTab < TabSubtitles.Length)
                headerSubtitleText.text = TabSubtitles[_activeTab];
        }
    }
}
