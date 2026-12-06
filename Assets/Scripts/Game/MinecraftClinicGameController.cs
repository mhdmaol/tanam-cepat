using System;
using System.Collections.Generic;
using TMPro;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

namespace TanamCepat.Game
{
    public class MinecraftStageDragHandler : MonoBehaviour, IDragHandler
    {
        public Action<float> OnHorizontalDrag;

        public void OnDrag(PointerEventData eventData)
        {
            OnHorizontalDrag?.Invoke(eventData.delta.x);
        }
    }

    public class MinecraftClinicGameController : MonoBehaviour
    {
        private class ChoiceButtonSlot
        {
            public Button button;
            public Image bgImage;
            public Image borderImage;
            public Image iconImage;
            public TMP_Text labelText;
        }

        private static readonly Color ColHeaderGreen = new Color32(0x44, 0xA3, 0x48, 0xFF);
        private static readonly Color ColGreenPrimary = new Color32(0x3F, 0x9E, 0x43, 0xFF);
        private static readonly Color ColCreamBg = new Color32(0xF7, 0xF5, 0xF0, 0xFF);
        private static readonly Color ColDarkSlate = new Color32(0x1F, 0x1E, 0x1A, 0xFF);
        private static readonly Color ColTextPrimary = new Color32(0x1F, 0x1E, 0x1A, 0xFF);
        private static readonly Color ColTextSecondary = new Color32(0x5B, 0x57, 0x4E, 0xFF);
        private static readonly Color ColCardBorder = new Color32(0xDF, 0xDA, 0xCF, 0xFF);
        private static readonly Color ColChoiceNormal = Color.white;
        private static readonly Color ColChoiceTriedWrong = new Color32(0xF0, 0xEB, 0xE1, 0xFF);

        private Transform _overlayParent;
        private TMP_FontAsset _titleFont;
        private TMP_FontAsset _semiBoldFont;
        private TMP_FontAsset _bodyFont;
        private Sprite _pillSprite;
        private Sprite _cardSprite;
        private Sprite _cardBorderSprite;

        private GameObject _overlayObj;
        private MinecraftVoxelStage _stage;

        private AudioSource _sfxSource;
        private AudioClip _sfxClick;
        private AudioClip _sfxCorrect;
        private AudioClip _sfxWrong;
        private AudioClip _sfxFanfare;
        private AudioClip _sfxGameOver;

        private readonly Dictionary<string, Sprite> _loadedSprites = new Dictionary<string, Sprite>();
        private readonly List<ClinicCase> _cases = new List<ClinicCase>();
        private readonly HashSet<int> _triedWrongIndices = new HashSet<int>();

        private int _currentCaseIndex;
        private int _score;
        private int _hearts;
        private bool _wrongOnCurrentCase;
        private bool _built;

        // UI refs
        private TMP_Text _scoreText;
        private readonly Image[] _heartImages = new Image[3];
        private TMP_Text _progressLabel;
        private readonly Image[] _progressBars = new Image[5];
        private TMP_Text _symptomTagText;

        private GameObject _dialogueCardObj;
        private Image _portraitImage;
        private TMP_Text _speakerTitleText;
        private TMP_Text _dialogueBodyText;

        private GameObject _actionContainerObj;
        private GameObject _choosingPanelObj;
        private readonly List<ChoiceButtonSlot> _choiceSlots = new List<ChoiceButtonSlot>();

        private GameObject _feedbackPanelObj;
        private Image _feedbackBannerBg;
        private TMP_Text _feedbackBannerText;
        private Button _feedbackActionButton;
        private Image _feedbackActionBtnBg;
        private TMP_Text _feedbackActionBtnText;

        private GameObject _summaryPanelObj;
        private TMP_Text _summaryRankText;
        private TMP_Text _summaryScoreText;
        private TMP_Text _summaryTakeawaysText;

        private GameObject _gameOverPanelObj;
        private TMP_Text _gameOverSubtitleText;
        private TMP_Text _gameOverReasonText;

        public void Initialize(
            Transform overlayParent,
            TMP_FontAsset titleFont,
            TMP_FontAsset semiBoldFont,
            TMP_FontAsset bodyFont,
            Sprite pillSprite,
            Sprite cardSprite,
            Sprite cardBorderSprite)
        {
            if (_built)
                return;

            _built = true;
            _overlayParent = overlayParent;
            _titleFont = titleFont != null ? titleFont : TMP_Settings.defaultFontAsset;
            _semiBoldFont = semiBoldFont != null ? semiBoldFont : _titleFont;
            _bodyFont = bodyFont != null ? bodyFont : _semiBoldFont;
            _pillSprite = pillSprite;
            _cardSprite = cardSprite;
            _cardBorderSprite = cardBorderSprite;

            _cases.Clear();
            _cases.AddRange(MinecraftClinicData.BuildCases());

            SetupAudio();
            SetupStage();
            BuildUi();

            _overlayObj.SetActive(false);
            _stage.SetStageActive(false);
        }

        public void OpenGame()
        {
            if (!_built || _overlayObj == null)
                return;

            _overlayObj.transform.SetAsLastSibling();
            _overlayObj.SetActive(true);
            _stage.SetStageActive(true);

            StartNewSession();
        }

        public void CloseGame()
        {
            if (_overlayObj != null)
                _overlayObj.SetActive(false);
            if (_stage != null)
                _stage.SetStageActive(false);
        }

        private void OnDestroy()
        {
            if (_overlayObj != null)
                Destroy(_overlayObj);
            if (_stage != null)
                Destroy(_stage.gameObject);

            if (_sfxClick != null) Destroy(_sfxClick);
            if (_sfxCorrect != null) Destroy(_sfxCorrect);
            if (_sfxWrong != null) Destroy(_sfxWrong);
            if (_sfxFanfare != null) Destroy(_sfxFanfare);
            if (_sfxGameOver != null) Destroy(_sfxGameOver);

            foreach (var kv in _loadedSprites)
            {
                if (kv.Value != null)
                    Destroy(kv.Value);
            }
            _loadedSprites.Clear();
        }

        private void SetupAudio()
        {
            _sfxSource = gameObject.AddComponent<AudioSource>();
            _sfxSource.playOnAwake = false;
            _sfxSource.loop = false;

            _sfxClick = MinecraftSfxGenerator.CreateClickClip();
            _sfxCorrect = MinecraftSfxGenerator.CreateCorrectClip();
            _sfxWrong = MinecraftSfxGenerator.CreateWrongClip();
            _sfxFanfare = MinecraftSfxGenerator.CreateFanfareClip();
            _sfxGameOver = MinecraftSfxGenerator.CreateGameOverClip();
        }

        private void SetupStage()
        {
            var stageGo = new GameObject("MinecraftClinicWorld");
            _stage = stageGo.AddComponent<MinecraftVoxelStage>();
            _stage.Initialize();
        }

        private void StartNewSession()
        {
            _currentCaseIndex = 0;
            _score = 0;
            _hearts = 3;
            _wrongOnCurrentCase = false;
            _triedWrongIndices.Clear();

            _dialogueCardObj.SetActive(true);
            _actionContainerObj.SetActive(true);
            _summaryPanelObj.SetActive(false);
            if (_gameOverPanelObj != null)
                _gameOverPanelObj.SetActive(false);

            _stage.ResetOrbit();
            ShowCurrentCase();
            PlaySfx(_sfxClick);
        }

        private void ShowCurrentCase()
        {
            if (_currentCaseIndex < 0 || _currentCaseIndex >= _cases.Count)
                return;

            var c = _cases[_currentCaseIndex];
            _wrongOnCurrentCase = false;
            _triedWrongIndices.Clear();

            UpdateHeaderAndProgress(completedAll: false);

            _stage.ShowCase(c.visualPreset, healed: false);
            if (_symptomTagText != null)
                _symptomTagText.text = c.symptomTag;

            ShowDialoguePrompt(c);
            ShowChoicesPanel(c);
        }

        private void ShowDialoguePrompt(ClinicCase c)
        {
            _portraitImage.sprite = LoadPixelSprite("Minecraft/mc_face_villager");
            _speakerTitleText.text = $"{c.villagerName}  •  Kasus #{c.caseNumber}";
            _speakerTitleText.color = ColTextPrimary;
            _dialogueBodyText.text = c.villagerDialogue;
        }

        private void ShowChoicesPanel(ClinicCase c)
        {
            _choosingPanelObj.SetActive(true);
            _feedbackPanelObj.SetActive(false);

            for (int i = 0; i < _choiceSlots.Count; i++)
            {
                var slot = _choiceSlots[i];
                if (i >= c.choices.Count)
                {
                    slot.button.gameObject.SetActive(false);
                    continue;
                }

                slot.button.gameObject.SetActive(true);
                var ch = c.choices[i];
                bool alreadyWrong = _triedWrongIndices.Contains(i);

                slot.iconImage.sprite = LoadPixelSprite(ch.iconResource);
                slot.iconImage.color = alreadyWrong ? new Color(1f, 1f, 1f, 0.45f) : Color.white;
                slot.bgImage.color = alreadyWrong ? ColChoiceTriedWrong : ColChoiceNormal;
                if (slot.borderImage != null)
                    slot.borderImage.color = alreadyWrong ? new Color32(0xD8, 0xC6, 0xB8, 0xFF) : ColCardBorder;
                slot.button.interactable = !alreadyWrong;
                slot.labelText.color = alreadyWrong ? ColTextSecondary : ColTextPrimary;
                slot.labelText.text = alreadyWrong
                    ? $"{ch.label}  <color=#A63D1F><i>(Sudah dicoba)</i></color>"
                    : ch.label;
            }
        }

        private void OnChoiceSelected(int choiceIndex)
        {
            if (_currentCaseIndex < 0 || _currentCaseIndex >= _cases.Count)
                return;

            var c = _cases[_currentCaseIndex];
            if (choiceIndex < 0 || choiceIndex >= c.choices.Count)
                return;

            var choice = c.choices[choiceIndex];
            if (choice.isCorrect)
            {
                int reward = _wrongOnCurrentCase ? 50 : 100;
                _score += reward;
                UpdateHeaderAndProgress(completedAll: false);

                _stage.ShowCase(c.visualPreset, healed: true);
                _stage.TriggerReaction(true);
                PlaySfx(_sfxCorrect);

                _portraitImage.sprite = LoadPixelSprite("Minecraft/mc_face_steve");
                _speakerTitleText.text = c.factTitle;
                _speakerTitleText.color = new Color32(0x2E, 0x7D, 0x32, 0xFF);
                _dialogueBodyText.text = c.factBody;

                _choosingPanelObj.SetActive(false);
                _feedbackPanelObj.SetActive(true);
                _feedbackBannerBg.color = new Color32(0xE8, 0xF5, 0xE9, 0xFF);
                _feedbackBannerText.color = new Color32(0x1B, 0x5E, 0x20, 0xFF);
                _feedbackBannerText.text = $"Tanaman berhasil disembuhkan!\nKamu mendapat +{reward} Emerald.";

                _feedbackActionBtnBg.color = ColGreenPrimary;
                _feedbackActionBtnText.text = _currentCaseIndex < _cases.Count - 1
                    ? "Lanjut ke Kasus Berikutnya"
                    : "Lihat Hasil Klinik";

                _feedbackActionButton.onClick.RemoveAllListeners();
                _feedbackActionButton.onClick.AddListener(OnNextAfterCorrect);
            }
            else
            {
                _wrongOnCurrentCase = true;
                _triedWrongIndices.Add(choiceIndex);
                if (_hearts > 0)
                    _hearts--;

                if (_hearts <= 0)
                {
                    ShowGameOverScreen(c, choice);
                    return;
                }

                UpdateHeaderAndProgress(completedAll: false);
                _stage.TriggerReaction(false);
                PlaySfx(_sfxWrong);

                _portraitImage.sprite = LoadPixelSprite("Minecraft/mc_face_steve");
                _speakerTitleText.text = "Kurang Tepat  •  Evaluasi Dokter";
                _speakerTitleText.color = new Color32(0xB4, 0x53, 0x09, 0xFF);
                _dialogueBodyText.text = choice.wrongFeedback;

                _choosingPanelObj.SetActive(false);
                _feedbackPanelObj.SetActive(true);
                _feedbackBannerBg.color = new Color32(0xFF, 0xF4, 0xE5, 0xFF);
                _feedbackBannerText.color = new Color32(0x9A, 0x34, 0x12, 0xFF);
                _feedbackBannerText.text = "Tindakan ini belum menyembuhkan tanaman (-1 Nyawa).\nPelajari alasannya lalu coba pilih solusi lain!";

                _feedbackActionBtnBg.color = new Color32(0x2D, 0x7F, 0x8E, 0xFF);
                _feedbackActionBtnText.text = "Coba Pilih Solusi Lain";

                _feedbackActionButton.onClick.RemoveAllListeners();
                _feedbackActionButton.onClick.AddListener(() =>
                {
                    PlaySfx(_sfxClick);
                    ShowDialoguePrompt(c);
                    ShowChoicesPanel(c);
                });
            }
        }

        private void OnNextAfterCorrect()
        {
            PlaySfx(_sfxClick);
            _currentCaseIndex++;
            if (_currentCaseIndex >= _cases.Count)
            {
                ShowSummaryScreen();
                return;
            }

            ShowCurrentCase();
        }

        private void ShowSummaryScreen()
        {
            UpdateHeaderAndProgress(completedAll: true);
            _stage.ShowCase(ClinicVisualPreset.GrandFinale, healed: true);
            _stage.TriggerReaction(true);
            PlaySfx(_sfxFanfare);

            if (_symptomTagText != null)
                _symptomTagText.text = "Panen Raya Desa Minecraft!";

            _dialogueCardObj.SetActive(false);
            _actionContainerObj.SetActive(false);
            _summaryPanelObj.SetActive(true);

            string rank = _hearts >= 3
                ? "Master Dokter Tanaman Desa"
                : (_hearts == 2 ? "Dokter Tanaman Teladan" : "Asisten Kebun Semangat");
            _summaryRankText.text = rank;
            _summaryScoreText.text = $"Skor Akhir: {_score} Emerald  •  Sisa Nyawa: {_hearts} / 3";

            var sb = new System.Text.StringBuilder();
            for (int i = 0; i < _cases.Count; i++)
            {
                if (i > 0) sb.Append("\n\n");
                sb.Append(_cases[i].takeawaySummary);
            }
            _summaryTakeawaysText.text = sb.ToString();
        }

        private void ShowGameOverScreen(ClinicCase failedCase, ClinicChoice lastWrongChoice)
        {
            UpdateHeaderAndProgress(completedAll: false, failed: true);
            _stage.ShowGameOverMood();
            PlaySfx(_sfxGameOver);

            if (_symptomTagText != null)
                _symptomTagText.text = "Gagal! Nyawa Klinik Habis (0 / 3)";

            _dialogueCardObj.SetActive(false);
            _actionContainerObj.SetActive(false);
            _summaryPanelObj.SetActive(false);
            if (_gameOverPanelObj != null)
                _gameOverPanelObj.SetActive(true);

            if (_gameOverSubtitleText != null)
                _gameOverSubtitleText.text = $"Terhenti di Kasus #{failedCase.caseNumber} ({failedCase.plantTitle})  •  Skor: {_score} Emerald";

            if (_gameOverReasonText != null)
            {
                _gameOverReasonText.text =
                    $"{lastWrongChoice.wrongFeedback}\n\n" +
                    "Jangan menyerah! Tekan Ulangi untuk mencoba kembali dari Kasus #1 dengan 3 nyawa penuh.";
            }
        }

        private void UpdateHeaderAndProgress(bool completedAll, bool failed = false)
        {
            if (_scoreText != null)
                _scoreText.text = $"{_score}";

            Sprite fullHeart = LoadPixelSprite("Minecraft/mc_icon_heart_full");
            Sprite emptyHeart = LoadPixelSprite("Minecraft/mc_icon_heart_empty");
            for (int i = 0; i < _heartImages.Length; i++)
            {
                if (_heartImages[i] != null)
                    _heartImages[i].sprite = i < _hearts ? fullHeart : emptyHeart;
            }

            if (_progressLabel != null)
            {
                if (completedAll)
                    _progressLabel.text = "Selesai! 5 dari 5 Tanaman Sembuh";
                else if (failed)
                    _progressLabel.text = $"Gagal di Kasus {_currentCaseIndex + 1} dari {_cases.Count}  •  {_cases[_currentCaseIndex].plantTitle}";
                else
                    _progressLabel.text = $"Kasus {_currentCaseIndex + 1} dari {_cases.Count}  •  {_cases[_currentCaseIndex].plantTitle}";
            }

            for (int i = 0; i < _progressBars.Length; i++)
            {
                if (_progressBars[i] == null)
                    continue;
                if (completedAll || i < _currentCaseIndex)
                    _progressBars[i].color = ColGreenPrimary;
                else if (i == _currentCaseIndex)
                    _progressBars[i].color = failed ? new Color32(0xC0, 0x5A, 0x2B, 0xFF) : new Color32(0xF5, 0x9E, 0x0B, 0xFF);
                else
                    _progressBars[i].color = new Color32(0xDC, 0xD6, 0xC9, 0xFF);
            }
        }

        private void PlaySfx(AudioClip clip)
        {
            if (_sfxSource != null && clip != null)
                _sfxSource.PlayOneShot(clip);
        }

        private Sprite LoadPixelSprite(string resourcePath)
        {
            if (string.IsNullOrEmpty(resourcePath))
                return null;

            if (_loadedSprites.TryGetValue(resourcePath, out Sprite cached) && cached != null)
                return cached;

            Texture2D tex = Resources.Load<Texture2D>(resourcePath);
            if (tex == null)
                return null;

            tex.filterMode = FilterMode.Point;
            var sp = Sprite.Create(tex, new Rect(0, 0, tex.width, tex.height), new Vector2(0.5f, 0.5f), 100f);
            _loadedSprites[resourcePath] = sp;
            return sp;
        }

        private void BuildUi()
        {
            _overlayObj = CreateRect("MinecraftClinicGameOverlay", _overlayParent);
            StretchFull(_overlayObj.GetComponent<RectTransform>());
            var bg = _overlayObj.AddComponent<Image>();
            bg.color = ColCreamBg;
            bg.raycastTarget = true;

            BuildHeaderBar(_overlayObj.transform);
            BuildProgressRow(_overlayObj.transform);
            BuildViewportCard(_overlayObj.transform);
            BuildDialogueCard(_overlayObj.transform);
            BuildActionArea(_overlayObj.transform);
            BuildSummaryPanel(_overlayObj.transform);
            BuildGameOverPanel(_overlayObj.transform);
        }

        private void BuildHeaderBar(Transform parent)
        {
            var header = CreateRect("Game Header", parent);
            SetTopStretch(header.GetComponent<RectTransform>(), 0f, 0f, 0f, 96f);
            header.AddComponent<Image>().color = ColHeaderGreen;

            // Back pill button (left)
            var backGo = CreateRect("Back Button", header.transform);
            SetTopLeft(backGo.GetComponent<RectTransform>(), 20f, -27f, 114f, 42f);
            var backImg = backGo.AddComponent<Image>();
            backImg.sprite = _pillSprite;
            if (_pillSprite != null) backImg.type = Image.Type.Sliced;
            backImg.color = new Color(1f, 1f, 1f, 0.22f);
            var backBtn = backGo.AddComponent<Button>();
            backBtn.targetGraphic = backImg;
            backBtn.onClick.AddListener(() =>
            {
                PlaySfx(_sfxClick);
                CloseGame();
            });
            var backTxt = CreateTmp("Label", backGo.transform, "< Kembali", _semiBoldFont, 15.5f, Color.white, TextAlignmentOptions.Center);
            StretchFull(backTxt.GetComponent<RectTransform>());

            // Title (center-left)
            var titleTxt = CreateTmp("Title", header.transform, "Klinik Tanaman", _titleFont, 26f, Color.white, TextAlignmentOptions.Left);
            SetTopStretch(titleTxt.GetComponent<RectTransform>(), 146f, -214f, -24f, 48f);
            titleTxt.enableWordWrapping = false;
            titleTxt.overflowMode = TextOverflowModes.Ellipsis;

            // Emerald score pill (top-right before hearts)
            var emPill = CreateRect("Emerald Score", header.transform);
            SetTopRight(emPill.GetComponent<RectTransform>(), -108f, -29f, 94f, 38f);
            var emImg = emPill.AddComponent<Image>();
            emImg.sprite = _pillSprite;
            if (_pillSprite != null) emImg.type = Image.Type.Sliced;
            emImg.color = new Color(0f, 0f, 0f, 0.24f);

            var emIcon = CreateRect("Icon", emPill.transform);
            SetTopLeft(emIcon.GetComponent<RectTransform>(), 10f, -8f, 22f, 22f);
            var eiImg = emIcon.AddComponent<Image>();
            eiImg.sprite = LoadPixelSprite("Minecraft/mc_icon_emerald");
            eiImg.preserveAspect = true;
            eiImg.raycastTarget = false;

            _scoreText = CreateTmp("Score", emPill.transform, "0", _semiBoldFont, 16f, Color.white, TextAlignmentOptions.Left);
            SetTopStretch(_scoreText.GetComponent<RectTransform>(), 38f, -8f, -4f, 30f);

            // 3 fixed Hearts (far right)
            for (int i = 0; i < 3; i++)
            {
                var h = CreateRect($"Heart_{i}", header.transform);
                float rightOffset = -22f - (2 - i) * 26f;
                SetTopRight(h.GetComponent<RectTransform>(), rightOffset, -37f, 22f, 22f);
                var hImg = h.AddComponent<Image>();
                hImg.sprite = LoadPixelSprite("Minecraft/mc_icon_heart_full");
                hImg.preserveAspect = true;
                hImg.raycastTarget = false;
                _heartImages[i] = hImg;
            }
        }

        private void BuildProgressRow(Transform parent)
        {
            var strip = CreateRect("Progress Row", parent);
            SetTopStretch(strip.GetComponent<RectTransform>(), 24f, -24f, -108f, 28f);

            _progressLabel = CreateTmp("Progress Text", strip.transform, "Kasus 1 dari 5", _semiBoldFont, 15.5f, ColTextPrimary, TextAlignmentOptions.Left);
            SetTopStretch(_progressLabel.GetComponent<RectTransform>(), 0f, -172f, 0f, 28f);
            _progressLabel.enableWordWrapping = false;
            _progressLabel.overflowMode = TextOverflowModes.Ellipsis;

            for (int i = 0; i < 5; i++)
            {
                var b = CreateRect($"Bar_{i}", strip.transform);
                float rightOffset = -(4 - i) * 34f;
                SetTopRight(b.GetComponent<RectTransform>(), rightOffset, -10f, 28f, 8f);
                var img = b.AddComponent<Image>();
                img.sprite = _pillSprite;
                if (_pillSprite != null) img.type = Image.Type.Sliced;
                img.raycastTarget = false;
                _progressBars[i] = img;
            }
        }

        private void BuildViewportCard(Transform parent)
        {
            var vpCard = CreateRect("Minecraft 3D Viewport", parent);
            SetTopStretch(vpCard.GetComponent<RectTransform>(), 24f, -24f, -146f, 334f);

            var cardImg = vpCard.AddComponent<Image>();
            cardImg.sprite = _cardSprite;
            if (_cardSprite != null) cardImg.type = Image.Type.Sliced;
            cardImg.color = new Color32(0x28, 0x26, 0x21, 0xFF);
            var mask = vpCard.AddComponent<Mask>();
            mask.showMaskGraphic = true;

            var dragHandler = vpCard.AddComponent<MinecraftStageDragHandler>();
            dragHandler.OnHorizontalDrag = deltaX => _stage?.AddOrbitYaw(deltaX * 0.25f);

            var rawGo = CreateRect("StageRawImage", vpCard.transform);
            StretchFull(rawGo.GetComponent<RectTransform>());
            var rawImg = rawGo.AddComponent<RawImage>();
            rawImg.texture = _stage.TargetTexture;
            rawImg.raycastTarget = false;
            var fitter = rawGo.AddComponent<AspectRatioFitter>();
            fitter.aspectMode = AspectRatioFitter.AspectMode.EnvelopeParent;
            fitter.aspectRatio = 720f / 450f;

            // Top-left symptom tag
            var tagPill = CreateRect("Symptom Tag", vpCard.transform);
            var tagRt = tagPill.GetComponent<RectTransform>();
            SetTopLeft(tagRt, 14f, -14f, 320f, 32f);
            var tagBg = tagPill.AddComponent<Image>();
            tagBg.sprite = _pillSprite;
            if (_pillSprite != null) tagBg.type = Image.Type.Sliced;
            tagBg.color = new Color(0f, 0f, 0f, 0.65f);
            tagBg.raycastTarget = false;
            var tagCsf = tagPill.AddComponent<ContentSizeFitter>();
            tagCsf.horizontalFit = ContentSizeFitter.FitMode.PreferredSize;
            tagCsf.verticalFit = ContentSizeFitter.FitMode.Unconstrained;
            var tagHlg = tagPill.AddComponent<HorizontalLayoutGroup>();
            tagHlg.padding = new RectOffset(14, 14, 0, 0);
            tagHlg.childAlignment = TextAnchor.MiddleCenter;
            tagHlg.childControlWidth = true;
            tagHlg.childControlHeight = true;
            _symptomTagText = CreateTmp("Symptom Text", tagPill.transform, "Gejala: ...", _semiBoldFont, 14f, Color.white, TextAlignmentOptions.Left);

            // Bottom-right hint
            var hintPill = CreateRect("Orbit Hint", vpCard.transform);
            var hintRt = hintPill.GetComponent<RectTransform>();
            hintRt.anchorMin = new Vector2(1f, 0f);
            hintRt.anchorMax = new Vector2(1f, 0f);
            hintRt.pivot = new Vector2(1f, 0f);
            hintRt.anchoredPosition = new Vector2(-14f, 14f);
            hintRt.sizeDelta = new Vector2(132f, 28f);
            var hintBg = hintPill.AddComponent<Image>();
            hintBg.sprite = _pillSprite;
            if (_pillSprite != null) hintBg.type = Image.Type.Sliced;
            hintBg.color = new Color(0f, 0f, 0f, 0.55f);
            hintBg.raycastTarget = false;
            var hintTxt = CreateTmp("Hint Text", hintPill.transform, "Geser putar 3D", _bodyFont, 12.5f, new Color(1f, 1f, 1f, 0.92f), TextAlignmentOptions.Center);
            StretchFull(hintTxt.GetComponent<RectTransform>());

            AddCardBorderOverlay(vpCard.transform, new Color32(0xC9, 0xC3, 0xB6, 0xFF));
        }

        private void BuildDialogueCard(Transform parent)
        {
            _dialogueCardObj = CreateRect("Dialogue Card", parent);
            SetTopStretch(_dialogueCardObj.GetComponent<RectTransform>(), 24f, -24f, -494f, 224f);

            var cardImg = _dialogueCardObj.AddComponent<Image>();
            cardImg.sprite = _cardSprite;
            if (_cardSprite != null) cardImg.type = Image.Type.Sliced;
            cardImg.color = Color.white;
            AddCardBorderOverlay(_dialogueCardObj.transform, ColCardBorder);

            // Minecraft-styled beveled portrait box (top-left)
            var portraitSlot = CreateMinecraftInventorySlot("Portrait Slot", _dialogueCardObj.transform, out _portraitImage);
            SetTopLeft(portraitSlot.GetComponent<RectTransform>(), 18f, -16f, 52f, 52f);

            _speakerTitleText = CreateTmp("Speaker Title", _dialogueCardObj.transform, "Pak Tani", _titleFont, 21f, ColTextPrimary, TextAlignmentOptions.Left);
            SetTopStretch(_speakerTitleText.GetComponent<RectTransform>(), 84f, -18f, -22f, 40f);
            _speakerTitleText.enableWordWrapping = false;
            _speakerTitleText.overflowMode = TextOverflowModes.Ellipsis;

            _dialogueBodyText = CreateTmp("Dialogue Body", _dialogueCardObj.transform, "...", _bodyFont, 16.5f, ColTextSecondary, TextAlignmentOptions.TopLeft);
            SetTopStretch(_dialogueBodyText.GetComponent<RectTransform>(), 18f, -18f, -78f, 132f);
            _dialogueBodyText.enableWordWrapping = true;
            _dialogueBodyText.lineSpacing = 4f;
        }

        private void BuildActionArea(Transform parent)
        {
            _actionContainerObj = CreateRect("Action Area", parent);
            StretchRegion(_actionContainerObj.GetComponent<RectTransform>(), 24f, -24f, 20f, -732f);

            // Choosing Panel
            _choosingPanelObj = CreateRect("Choosing Panel", _actionContainerObj.transform);
            StretchFull(_choosingPanelObj.GetComponent<RectTransform>());

            var promptLbl = CreateTmp("Choice Prompt", _choosingPanelObj.transform, "Pilih dialog tindakan untuk menyembuhkan tanaman:", _semiBoldFont, 15.5f, ColTextSecondary, TextAlignmentOptions.Left);
            SetTopStretch(promptLbl.GetComponent<RectTransform>(), 2f, -2f, 0f, 26f);

            _choiceSlots.Clear();
            for (int i = 0; i < 3; i++)
            {
                int captured = i;
                var slotGo = CreateRect($"Choice Card {i}", _choosingPanelObj.transform);
                SetTopStretch(slotGo.GetComponent<RectTransform>(), 0f, 0f, -(36f + i * 138f), 124f);

                var slotImg = slotGo.AddComponent<Image>();
                slotImg.sprite = _cardSprite;
                if (_cardSprite != null) slotImg.type = Image.Type.Sliced;
                slotImg.color = ColChoiceNormal;

                var btn = slotGo.AddComponent<Button>();
                btn.targetGraphic = slotImg;
                btn.onClick.AddListener(() => OnChoiceSelected(captured));

                var borderImg = AddCardBorderOverlay(slotGo.transform, ColCardBorder);

                var invSlot = CreateMinecraftInventorySlot("Inventory Slot", slotGo.transform, out Image iconImg);
                SetTopLeft(invSlot.GetComponent<RectTransform>(), 18f, -30f, 64f, 64f);

                var lbl = CreateTmp("Choice Label", slotGo.transform, "Pilihan", _semiBoldFont, 16f, ColTextPrimary, TextAlignmentOptions.Left);
                StretchRegion(lbl.GetComponent<RectTransform>(), 98f, -18f, 12f, -12f);
                lbl.enableWordWrapping = true;
                lbl.lineSpacing = 3f;

                _choiceSlots.Add(new ChoiceButtonSlot
                {
                    button = btn,
                    bgImage = slotImg,
                    borderImage = borderImg,
                    iconImage = iconImg,
                    labelText = lbl
                });
            }

            // Feedback Panel
            _feedbackPanelObj = CreateRect("Feedback Panel", _actionContainerObj.transform);
            StretchFull(_feedbackPanelObj.GetComponent<RectTransform>());

            var bannerGo = CreateRect("Result Banner", _feedbackPanelObj.transform);
            SetTopStretch(bannerGo.GetComponent<RectTransform>(), 0f, 0f, -8f, 134f);
            _feedbackBannerBg = bannerGo.AddComponent<Image>();
            _feedbackBannerBg.sprite = _cardSprite;
            if (_cardSprite != null) _feedbackBannerBg.type = Image.Type.Sliced;
            AddCardBorderOverlay(bannerGo.transform, ColCardBorder);

            _feedbackBannerText = CreateTmp("Banner Text", bannerGo.transform, "", _semiBoldFont, 17f, ColTextPrimary, TextAlignmentOptions.Center);
            StretchRegion(_feedbackBannerText.GetComponent<RectTransform>(), 20f, -20f, 14f, -14f);
            _feedbackBannerText.enableWordWrapping = true;
            _feedbackBannerText.lineSpacing = 4f;

            var actionBtnGo = CreateRect("Feedback Action Button", _feedbackPanelObj.transform);
            SetTopStretch(actionBtnGo.GetComponent<RectTransform>(), 0f, 0f, -162f, 76f);
            _feedbackActionBtnBg = actionBtnGo.AddComponent<Image>();
            _feedbackActionBtnBg.sprite = _pillSprite;
            if (_pillSprite != null) _feedbackActionBtnBg.type = Image.Type.Sliced;
            _feedbackActionBtnBg.color = ColGreenPrimary;
            _feedbackActionButton = actionBtnGo.AddComponent<Button>();
            _feedbackActionButton.targetGraphic = _feedbackActionBtnBg;
            _feedbackActionBtnText = CreateTmp("Button Text", actionBtnGo.transform, "Lanjut", _titleFont, 24f, Color.white, TextAlignmentOptions.Center);
            StretchFull(_feedbackActionBtnText.GetComponent<RectTransform>());
        }

        private void BuildSummaryPanel(Transform parent)
        {
            _summaryPanelObj = CreateRect("Summary Panel", parent);
            StretchRegion(_summaryPanelObj.GetComponent<RectTransform>(), 24f, -24f, 22f, -494f);

            var heroCard = CreateRect("Rank Card", _summaryPanelObj.transform);
            SetTopStretch(heroCard.GetComponent<RectTransform>(), 0f, 0f, 0f, 108f);
            var heroImg = heroCard.AddComponent<Image>();
            heroImg.sprite = _cardSprite;
            if (_cardSprite != null) heroImg.type = Image.Type.Sliced;
            heroImg.color = new Color32(0xE8, 0xF5, 0xE9, 0xFF);
            AddCardBorderOverlay(heroCard.transform, new Color32(0xA5, 0xD6, 0xA7, 0xFF));

            _summaryRankText = CreateTmp("Rank", heroCard.transform, "Master Dokter Tanaman Desa", _titleFont, 25f, new Color32(0x1B, 0x5E, 0x20, 0xFF), TextAlignmentOptions.Center);
            SetTopStretch(_summaryRankText.GetComponent<RectTransform>(), 16f, -16f, -18f, 36f);

            _summaryScoreText = CreateTmp("Score", heroCard.transform, "Skor Akhir: 500 Emerald", _semiBoldFont, 16.5f, new Color32(0x2E, 0x7D, 0x32, 0xFF), TextAlignmentOptions.Center);
            SetTopStretch(_summaryScoreText.GetComponent<RectTransform>(), 16f, -16f, -60f, 32f);

            var tipsCard = CreateRect("Takeaways Card", _summaryPanelObj.transform);
            StretchRegion(tipsCard.GetComponent<RectTransform>(), 0f, 0f, 88f, -122f);
            var tipsImg = tipsCard.AddComponent<Image>();
            tipsImg.sprite = _cardSprite;
            if (_cardSprite != null) tipsImg.type = Image.Type.Sliced;
            tipsImg.color = Color.white;
            AddCardBorderOverlay(tipsCard.transform, ColCardBorder);

            var tipHeader = CreateTmp("Header", tipsCard.transform, "Ringkasan Ilmu Berkebun yang Dipelajari:", _titleFont, 20f, ColTextPrimary, TextAlignmentOptions.Left);
            SetTopStretch(tipHeader.GetComponent<RectTransform>(), 18f, -18f, -16f, 32f);

            _summaryTakeawaysText = CreateTmp("Body", tipsCard.transform, "", _bodyFont, 15.5f, ColTextSecondary, TextAlignmentOptions.TopLeft);
            StretchRegion(_summaryTakeawaysText.GetComponent<RectTransform>(), 18f, -18f, 16f, -54f);
            _summaryTakeawaysText.enableWordWrapping = true;
            _summaryTakeawaysText.lineSpacing = 4f;

            // Bottom Action Row
            var replayBtn = BuildSummaryButton(_summaryPanelObj.transform, "Main Lagi", ColGreenPrimary, StartNewSession);
            var repRt = replayBtn.GetComponent<RectTransform>();
            repRt.anchorMin = new Vector2(0f, 0f);
            repRt.anchorMax = new Vector2(0.5f, 0f);
            repRt.pivot = new Vector2(0.5f, 0f);
            repRt.offsetMin = new Vector2(0f, 0f);
            repRt.offsetMax = new Vector2(-8f, 70f);

            var closeBtn = BuildSummaryButton(_summaryPanelObj.transform, "Kembali ke Video", ColDarkSlate, () =>
            {
                PlaySfx(_sfxClick);
                CloseGame();
            });
            var clsRt = closeBtn.GetComponent<RectTransform>();
            clsRt.anchorMin = new Vector2(0.5f, 0f);
            clsRt.anchorMax = new Vector2(1f, 0f);
            clsRt.pivot = new Vector2(0.5f, 0f);
            clsRt.offsetMin = new Vector2(8f, 0f);
            clsRt.offsetMax = new Vector2(0f, 70f);

            _summaryPanelObj.SetActive(false);
        }

        private void BuildGameOverPanel(Transform parent)
        {
            _gameOverPanelObj = CreateRect("Game Over Panel", parent);
            StretchRegion(_gameOverPanelObj.GetComponent<RectTransform>(), 24f, -24f, 22f, -494f);

            var failCard = CreateRect("Fail Banner Card", _gameOverPanelObj.transform);
            SetTopStretch(failCard.GetComponent<RectTransform>(), 0f, 0f, 0f, 116f);
            var failImg = failCard.AddComponent<Image>();
            failImg.sprite = _cardSprite;
            if (_cardSprite != null) failImg.type = Image.Type.Sliced;
            failImg.color = new Color32(0xFD, 0xEC, 0xEC, 0xFF);
            AddCardBorderOverlay(failCard.transform, new Color32(0xE5, 0xA3, 0xA3, 0xFF));

            var heartIconGo = CreateRect("Broken Heart Icon", failCard.transform);
            SetTopLeft(heartIconGo.GetComponent<RectTransform>(), 20f, -36f, 44f, 44f);
            var heartIconImg = heartIconGo.AddComponent<Image>();
            heartIconImg.sprite = LoadPixelSprite("Minecraft/mc_icon_heart_empty");
            heartIconImg.preserveAspect = true;
            heartIconImg.raycastTarget = false;

            var failTitle = CreateTmp("Fail Title", failCard.transform, "Gagal! Nyawa Habis", _titleFont, 26f, new Color32(0x99, 0x1B, 0x1B, 0xFF), TextAlignmentOptions.Left);
            SetTopStretch(failTitle.GetComponent<RectTransform>(), 78f, -18f, -18f, 38f);

            _gameOverSubtitleText = CreateTmp("Fail Subtitle", failCard.transform, "Terhenti di Kasus #1", _semiBoldFont, 15.5f, new Color32(0xB9, 0x1C, 0x1C, 0xFF), TextAlignmentOptions.Left);
            SetTopStretch(_gameOverSubtitleText.GetComponent<RectTransform>(), 78f, -18f, -58f, 42f);
            _gameOverSubtitleText.enableWordWrapping = true;

            var evalCard = CreateRect("Evaluation Card", _gameOverPanelObj.transform);
            StretchRegion(evalCard.GetComponent<RectTransform>(), 0f, 0f, 88f, -130f);
            var evalImg = evalCard.AddComponent<Image>();
            evalImg.sprite = _cardSprite;
            if (_cardSprite != null) evalImg.type = Image.Type.Sliced;
            evalImg.color = Color.white;
            AddCardBorderOverlay(evalCard.transform, ColCardBorder);

            var evalHeader = CreateTmp("Eval Header", evalCard.transform, "Evaluasi Kesalahan Terakhir:", _titleFont, 20f, ColTextPrimary, TextAlignmentOptions.Left);
            SetTopStretch(evalHeader.GetComponent<RectTransform>(), 18f, -18f, -18f, 32f);

            _gameOverReasonText = CreateTmp("Eval Body", evalCard.transform, "", _bodyFont, 16f, ColTextSecondary, TextAlignmentOptions.TopLeft);
            StretchRegion(_gameOverReasonText.GetComponent<RectTransform>(), 18f, -18f, 18f, -58f);
            _gameOverReasonText.enableWordWrapping = true;
            _gameOverReasonText.lineSpacing = 4f;

            var retryBtn = BuildSummaryButton(_gameOverPanelObj.transform, "Ulangi", ColGreenPrimary, StartNewSession);
            var retRt = retryBtn.GetComponent<RectTransform>();
            retRt.anchorMin = new Vector2(0f, 0f);
            retRt.anchorMax = new Vector2(0.5f, 0f);
            retRt.pivot = new Vector2(0.5f, 0f);
            retRt.offsetMin = new Vector2(0f, 0f);
            retRt.offsetMax = new Vector2(-8f, 70f);

            var exitBtn = BuildSummaryButton(_gameOverPanelObj.transform, "Keluar", ColDarkSlate, () =>
            {
                PlaySfx(_sfxClick);
                CloseGame();
            });
            var exRt = exitBtn.GetComponent<RectTransform>();
            exRt.anchorMin = new Vector2(0.5f, 0f);
            exRt.anchorMax = new Vector2(1f, 0f);
            exRt.pivot = new Vector2(0.5f, 0f);
            exRt.offsetMin = new Vector2(8f, 0f);
            exRt.offsetMax = new Vector2(0f, 70f);

            _gameOverPanelObj.SetActive(false);
        }

        private GameObject BuildSummaryButton(Transform parent, string label, Color bgColor, UnityEngine.Events.UnityAction onClick)
        {
            var go = CreateRect($"Btn_{label}", parent);
            var img = go.AddComponent<Image>();
            img.sprite = _pillSprite;
            if (_pillSprite != null) img.type = Image.Type.Sliced;
            img.color = bgColor;
            var btn = go.AddComponent<Button>();
            btn.targetGraphic = img;
            btn.onClick.AddListener(onClick);
            var txt = CreateTmp("Label", go.transform, label, _titleFont, 22f, Color.white, TextAlignmentOptions.Center);
            StretchFull(txt.GetComponent<RectTransform>());
            return go;
        }

        private GameObject CreateMinecraftInventorySlot(string name, Transform parent, out Image itemIconImg)
        {
            var slot = CreateRect(name, parent);
            var darkBevel = slot.AddComponent<Image>();
            darkBevel.color = new Color32(0x37, 0x37, 0x37, 0xFF);
            darkBevel.raycastTarget = false;

            var hi = CreateRect("Highlight", slot.transform);
            StretchRegion(hi.GetComponent<RectTransform>(), 3f, 0f, 0f, -3f);
            var hiImg = hi.AddComponent<Image>();
            hiImg.color = new Color32(0xE6, 0xE6, 0xE6, 0xFF);
            hiImg.raycastTarget = false;

            var center = CreateRect("Center", slot.transform);
            StretchRegion(center.GetComponent<RectTransform>(), 3f, -3f, 3f, -3f);
            var centerImg = center.AddComponent<Image>();
            centerImg.color = new Color32(0x8B, 0x8B, 0x8B, 0xFF);
            centerImg.raycastTarget = false;

            var iconGo = CreateRect("Item Icon", center.transform);
            StretchRegion(iconGo.GetComponent<RectTransform>(), 6f, -6f, 6f, -6f);
            itemIconImg = iconGo.AddComponent<Image>();
            itemIconImg.preserveAspect = true;
            itemIconImg.raycastTarget = false;

            return slot;
        }

        private Image AddCardBorderOverlay(Transform parent, Color color)
        {
            if (_cardBorderSprite == null)
                return null;

            var go = CreateRect("Card Border", parent);
            StretchFull(go.GetComponent<RectTransform>());
            var img = go.AddComponent<Image>();
            img.sprite = _cardBorderSprite;
            img.type = Image.Type.Sliced;
            img.color = color;
            img.raycastTarget = false;
            return img;
        }

        private static GameObject CreateRect(string name, Transform parent)
        {
            var go = new GameObject(name, typeof(RectTransform));
            go.transform.SetParent(parent, false);
            return go;
        }

        private static void StretchFull(RectTransform rt)
        {
            rt.anchorMin = Vector2.zero;
            rt.anchorMax = Vector2.one;
            rt.offsetMin = Vector2.zero;
            rt.offsetMax = Vector2.zero;
        }

        private static void StretchRegion(RectTransform rt, float left, float right, float bottom, float top)
        {
            rt.anchorMin = Vector2.zero;
            rt.anchorMax = Vector2.one;
            rt.offsetMin = new Vector2(left, bottom);
            rt.offsetMax = new Vector2(right, top);
        }

        private static void SetTopStretch(RectTransform rt, float left, float right, float topY, float height)
        {
            rt.anchorMin = new Vector2(0f, 1f);
            rt.anchorMax = new Vector2(1f, 1f);
            rt.pivot = new Vector2(0.5f, 1f);
            rt.offsetMin = new Vector2(left, topY - height);
            rt.offsetMax = new Vector2(right, topY);
        }

        private static void SetTopLeft(RectTransform rt, float x, float y, float width, float height)
        {
            rt.anchorMin = new Vector2(0f, 1f);
            rt.anchorMax = new Vector2(0f, 1f);
            rt.pivot = new Vector2(0f, 1f);
            rt.anchoredPosition = new Vector2(x, y);
            rt.sizeDelta = new Vector2(width, height);
        }

        private static void SetTopRight(RectTransform rt, float x, float y, float width, float height)
        {
            rt.anchorMin = new Vector2(1f, 1f);
            rt.anchorMax = new Vector2(1f, 1f);
            rt.pivot = new Vector2(1f, 1f);
            rt.anchoredPosition = new Vector2(x, y);
            rt.sizeDelta = new Vector2(width, height);
        }

        private static TMP_Text CreateTmp(
            string name,
            Transform parent,
            string text,
            TMP_FontAsset font,
            float size,
            Color color,
            TextAlignmentOptions alignment)
        {
            var go = CreateRect(name, parent);
            var tmp = go.AddComponent<TextMeshProUGUI>();
            if (font != null)
                tmp.font = font;
            tmp.text = text;
            tmp.fontSize = size;
            tmp.color = color;
            tmp.alignment = alignment;
            tmp.raycastTarget = false;
            return tmp;
        }
    }
}
