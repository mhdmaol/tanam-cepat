using System.Collections.Generic;
using TanamCepat.Game;
using TanamCepat.Models;
using TanamCepat.Services;
using TMPro;
using UnityEngine;
using UnityEngine.UI;
using UnityEngine.Video;

namespace TanamCepat.UI
{
    public class VideoPlayerController : MonoBehaviour
    {
        public TMP_Text headerBadgeText;
        public TMP_Text viewportDurationText;
        public TMP_Text currentTimeText;
        public TMP_Text totalTimeText;
        public TMP_Text videoTitleText;
        public TMP_Text videoDescriptionText;

        public Button viewportButton;
        public GameObject centerPlayButtonObj;
        public Button centerPlayButton;

        public Button transportPlayPauseButton;
        public Image transportPlayPauseIcon;
        public RectTransform transportPlayPauseIconRect;
        public Sprite playDarkSprite;
        public Sprite pauseDarkSprite;

        public Button rewindButton;
        public Button forwardButton;
        public ScrubberBar scrubberBar;

        public Button upNextCardButton;
        public TMP_Text upNextTitleText;
        public TMP_Text upNextMetaText;

        [Header("Video Asset")]
        public VideoClip videoClip;
        public string streamingVideoFileName = "animasi_minecraft_mata_kuliah_animul.mp4";

        private AppDataStore _store;
        private List<VideoTutorialItem> _playlist;
        private int _currentIndex = 0;
        private float _currentTime = 0f;
        private bool _isPlaying = false;
        private bool _wired = false;

        private VideoPlayer _videoPlayer;
        private AudioSource _audioSource;
        private RenderTexture _renderTexture;
        private RawImage _viewportRawImage;
        private AspectRatioFitter _viewportAspectFitter;
        private RawImage _fsRawImage;
        private AspectRatioFitter _fsVideoAspectFitter;
        private bool _videoEngineBuilt;
        private bool _isPreparing;
        private bool _wantsPlay;
        private bool _pauseAfterFirstFrame;
        private bool _isSeeking;
        private float _pendingSeekTime;

        private bool UseStreamingUrl =>
            !string.IsNullOrEmpty(streamingVideoFileName) &&
            (Application.platform == RuntimePlatform.WebGLPlayer || videoClip == null);

        private bool HasRealVideo => _videoPlayer != null && (UseStreamingUrl || videoClip != null);

        private bool _fullscreenUiBuilt;
        private bool _isFullscreen;
        private bool _isLandscapeFullscreen = true;
        private Button _enterFullscreenButton;
        private GameObject _fsOverlayObj;
        private RectTransform _fsOverlayRect;
        private RectTransform _fsStageRect;
        private GameObject _fsControlsObj;
        private TMP_Text _fsTitleText;
        private TMP_Text _fsBadgeText;
        private TMP_Text _fsCurrentTimeText;
        private TMP_Text _fsTotalTimeText;
        private Image _fsPlayPauseIcon;
        private RectTransform _fsPlayPauseIconRect;
        private ScrubberBar _fsScrubberBar;
        private readonly List<Texture2D> _generatedTextures = new List<Texture2D>();
        private readonly List<Sprite> _generatedSprites = new List<Sprite>();
        private MinecraftClinicGameController _clinicGame;

        public void Initialize(AppDataStore store)
        {
            _store = store;
            _playlist = store.VideoPlaylist;

            if (!_wired)
            {
                _wired = true;
                if (viewportButton != null)
                    viewportButton.onClick.AddListener(TogglePlayPause);
                if (centerPlayButton != null)
                    centerPlayButton.onClick.AddListener(TogglePlayPause);
                if (transportPlayPauseButton != null)
                    transportPlayPauseButton.onClick.AddListener(TogglePlayPause);
                if (rewindButton != null)
                    rewindButton.onClick.AddListener(() => SeekBy(-10f));
                if (forwardButton != null)
                    forwardButton.onClick.AddListener(() => SeekBy(10f));
                if (scrubberBar != null)
                    scrubberBar.OnSeekNormalized += OnScrubberSeek;
                if (upNextCardButton != null)
                    upNextCardButton.onClick.AddListener(SelectUpNextVideo);
            }

            EnsureVideoEngine();
            EnsureFullscreenUi();
            EnsureMiniGameEntryUi();
            LoadVideo(_currentIndex, _playlist[_currentIndex].initialTimeSeconds, false);
        }

        private void Update()
        {
            if (_isFullscreen && Input.GetKeyDown(KeyCode.Escape))
                ExitFullscreen();

            if (!_isPlaying || _playlist == null || _playlist.Count == 0)
                return;

            if (HasRealVideo)
            {
                if (_videoPlayer.isPlaying && !_isSeeking)
                {
                    _currentTime = Mathf.Clamp((float)_videoPlayer.time, 0f, GetCurrentDuration());
                    RefreshTimeAndScrubber();
                }
                return;
            }

            var item = _playlist[_currentIndex];
            _currentTime += Time.deltaTime;
            if (_currentTime >= item.durationSeconds)
            {
                _currentTime = item.durationSeconds;
                _isPlaying = false;
                RefreshPlaybackUI();
                return;
            }

            RefreshTimeAndScrubber();
        }

        private void OnEnable()
        {
            if (HasRealVideo && !_videoPlayer.isPrepared && !_isPreparing)
                PrepareVideo(_wantsPlay);
        }

        private void OnDisable()
        {
            if (_isFullscreen)
                ExitFullscreen();

            if (HasRealVideo && _videoPlayer.isPlaying)
                _videoPlayer.Pause();

            _isPreparing = false;
            _isPlaying = false;
            _wantsPlay = false;
            _pauseAfterFirstFrame = false;
            _isSeeking = false;
            RefreshPlaybackUI();
        }

        private void OnDestroy()
        {
            if (_videoPlayer != null)
            {
                _videoPlayer.prepareCompleted -= OnVideoPrepared;
                _videoPlayer.loopPointReached -= OnVideoFinished;
                _videoPlayer.seekCompleted -= OnVideoSeekCompleted;
                _videoPlayer.frameReady -= OnVideoFrameReady;
                _videoPlayer.errorReceived -= OnVideoError;
                _videoPlayer.targetTexture = null;
            }

            if (_renderTexture != null)
            {
                _renderTexture.Release();
                Destroy(_renderTexture);
                _renderTexture = null;
            }

            if (_fsOverlayObj != null)
                Destroy(_fsOverlayObj);

            if (_clinicGame != null)
                Destroy(_clinicGame);

            foreach (var sp in _generatedSprites)
            {
                if (sp != null)
                    Destroy(sp);
            }
            _generatedSprites.Clear();

            foreach (var tex in _generatedTextures)
            {
                if (tex != null)
                    Destroy(tex);
            }
            _generatedTextures.Clear();
        }

        public void TogglePlayPause()
        {
            if (_playlist == null || _playlist.Count == 0)
                return;

            float duration = GetCurrentDuration();
            if (!_isPlaying && duration > 0.1f && _currentTime >= duration - 0.1f)
            {
                _currentTime = 0f;
                _pendingSeekTime = 0f;
            }

            if (HasRealVideo)
            {
                if (_isPlaying)
                {
                    _videoPlayer.Pause();
                    _isPlaying = false;
                    _wantsPlay = false;
                    _pauseAfterFirstFrame = false;
                }
                else
                {
                    _isPlaying = true;
                    _wantsPlay = true;
                    _pauseAfterFirstFrame = false;

                    if (_videoPlayer.isPrepared)
                    {
                        SetVideoMuted(false);
                        _videoPlayer.sendFrameReadyEvents = false;
                        if (Mathf.Abs((float)_videoPlayer.time - _currentTime) > 0.25f)
                        {
                            _isSeeking = true;
                            _videoPlayer.time = _currentTime;
                        }
                        _videoPlayer.Play();
                        EnableVideoSurfaces(true);
                    }
                    else
                    {
                        PrepareVideo(true);
                    }
                }

                RefreshPlaybackUI();
                RefreshTimeAndScrubber();
                return;
            }

            _isPlaying = !_isPlaying;
            RefreshPlaybackUI();
        }

        public void SeekBy(float deltaSeconds)
        {
            if (_playlist == null || _playlist.Count == 0)
                return;

            float duration = GetCurrentDuration();
            _currentTime = Mathf.Clamp(_currentTime + deltaSeconds, 0f, duration);
            ApplySeekToVideoPlayer(_currentTime);
            RefreshTimeAndScrubber();
        }

        private void OnScrubberSeek(float normalized)
        {
            if (_playlist == null || _playlist.Count == 0)
                return;

            float duration = GetCurrentDuration();
            _currentTime = Mathf.Clamp01(normalized) * duration;
            ApplySeekToVideoPlayer(_currentTime);
            RefreshTimeAndScrubber();
        }

        /// <summary>
        /// Opens the interactive Minecraft Plant Clinic mini-game from the bottom card.
        /// </summary>
        public void SelectUpNextVideo()
        {
            if (_isFullscreen)
                ExitFullscreen();

            if (_isPlaying)
                TogglePlayPause();

            EnsureMiniGameController();
            if (_clinicGame != null)
                _clinicGame.OpenGame();
        }

        public void LoadVideo(int index, float startTime, bool autoPlay)
        {
            if (_playlist == null || _playlist.Count == 0)
                return;

            _currentIndex = ((index % _playlist.Count) + _playlist.Count) % _playlist.Count;
            var item = _playlist[_currentIndex];
            if (videoClip != null && videoClip.length > 0.1)
            {
                item.durationSeconds = (float)videoClip.length;
                item.durationLabel = FormatTime(item.durationSeconds);
            }

            _currentTime = Mathf.Clamp(startTime, 0f, item.durationSeconds);
            _isPlaying = autoPlay;
            _wantsPlay = autoPlay;

            RefreshVideoMetadataLabels();

            if (HasRealVideo)
            {
                _pendingSeekTime = _currentTime;
                if (_videoPlayer.isPrepared)
                {
                    if (Mathf.Abs((float)_videoPlayer.time - _currentTime) > 0.1f)
                    {
                        _isSeeking = true;
                        _videoPlayer.time = _currentTime;
                    }

                    if (autoPlay)
                    {
                        SetVideoMuted(false);
                        _pauseAfterFirstFrame = false;
                        _videoPlayer.sendFrameReadyEvents = false;
                        _videoPlayer.Play();
                        EnableVideoSurfaces(true);
                    }
                    else
                    {
                        _videoPlayer.Pause();
                    }
                }
                else
                {
                    PrepareVideo(autoPlay);
                }
            }

            RefreshPlaybackUI();
            RefreshTimeAndScrubber();
        }

        private void RefreshVideoMetadataLabels()
        {
            if (_playlist == null || _playlist.Count == 0)
                return;

            var item = _playlist[_currentIndex];
            if (headerBadgeText != null)
                headerBadgeText.text = $"HD • {item.durationLabel}";
            if (viewportDurationText != null)
                viewportDurationText.text = item.durationLabel;
            if (totalTimeText != null)
                totalTimeText.text = item.durationLabel;
            if (videoTitleText != null)
                videoTitleText.text = item.title;
            if (videoDescriptionText != null)
                videoDescriptionText.text = item.description;

            if (_fsTitleText != null)
                _fsTitleText.text = item.title;
            if (_fsBadgeText != null)
                _fsBadgeText.text = $"HD • {item.durationLabel}";
            if (_fsTotalTimeText != null)
                _fsTotalTimeText.text = item.durationLabel;

            if (upNextTitleText != null)
                upNextTitleText.text = "Klinik Tanaman Desa Minecraft";
            if (upNextMetaText != null)
                upNextMetaText.text = "5 Kasus Edukasi • Pilih Dialog & Solusi";
        }

        private void EnsureMiniGameEntryUi()
        {
            var allTexts = GetComponentsInChildren<TMP_Text>(true);
            for (int i = 0; i < allTexts.Length; i++)
            {
                if (allTexts[i] != null &&
                    (allTexts[i].text == "Materi Selanjutnya" || allTexts[i].text == "Game yang Bisa Dicoba"))
                {
                    allTexts[i].text = "Game yang Bisa Dicoba";
                }
            }

            if (upNextCardButton != null)
            {
                Transform miniThumb = upNextCardButton.transform.Find("Mini Thumbnail");
                if (miniThumb != null)
                {
                    Transform playIcon = miniThumb.Find("Play Icon");
                    if (playIcon != null)
                        playIcon.gameObject.SetActive(false);

                    Texture2D thumbTex = Resources.Load<Texture2D>("Minecraft/mc_thumb_clinic");
                    if (thumbTex != null && miniThumb.Find("ClinicThumb") == null)
                    {
                        thumbTex.filterMode = FilterMode.Point;
                        var mask = miniThumb.GetComponent<Mask>();
                        if (mask == null)
                            mask = miniThumb.gameObject.AddComponent<Mask>();
                        mask.showMaskGraphic = true;

                        var thumbGo = CreateUiObject("ClinicThumb", miniThumb);
                        StretchFull(thumbGo.GetComponent<RectTransform>());
                        var thumbImg = thumbGo.AddComponent<Image>();
                        var sp = Sprite.Create(thumbTex, new Rect(0, 0, thumbTex.width, thumbTex.height), new Vector2(0.5f, 0.5f), 100f);
                        _generatedSprites.Add(sp);
                        thumbImg.sprite = sp;
                        thumbImg.preserveAspect = false;
                        thumbImg.raycastTarget = false;
                    }
                }
            }

            if (upNextTitleText != null)
                upNextTitleText.text = "Klinik Tanaman Desa Minecraft";
            if (upNextMetaText != null)
                upNextMetaText.text = "5 Kasus Edukasi • Pilih Dialog & Solusi";
        }

        private void EnsureMiniGameController()
        {
            if (_clinicGame != null)
                return;

            Transform overlayParent = FindOverlayParent();
            if (overlayParent == null)
                return;

            TMP_FontAsset titleFont = videoTitleText != null ? videoTitleText.font : TMP_Settings.defaultFontAsset;
            TMP_FontAsset semiBoldFont = currentTimeText != null ? currentTimeText.font : titleFont;
            TMP_FontAsset bodyFont = totalTimeText != null
                ? totalTimeText.font
                : (videoDescriptionText != null ? videoDescriptionText.font : semiBoldFont);

            Sprite pillSprite = viewportDurationText != null && viewportDurationText.transform.parent != null
                ? viewportDurationText.transform.parent.GetComponent<Image>()?.sprite
                : null;
            Sprite cardSprite = upNextCardButton != null
                ? upNextCardButton.GetComponent<Image>()?.sprite
                : null;
            Sprite cardBorderSprite = transform.Find("Video Player Card/Card Border")?.GetComponent<Image>()?.sprite;

            _clinicGame = gameObject.AddComponent<MinecraftClinicGameController>();
            _clinicGame.Initialize(overlayParent, titleFont, semiBoldFont, bodyFont, pillSprite, cardSprite, cardBorderSprite);
        }

        private void RefreshPlaybackUI()
        {
            if (centerPlayButtonObj != null)
                centerPlayButtonObj.SetActive(!_isPlaying);

            if (transportPlayPauseIcon != null)
            {
                transportPlayPauseIcon.sprite = _isPlaying ? pauseDarkSprite : playDarkSprite;
            }

            if (transportPlayPauseIconRect != null)
            {
                transportPlayPauseIconRect.anchoredPosition = Vector2.zero;
            }

            if (_fsPlayPauseIcon != null)
                _fsPlayPauseIcon.sprite = _isPlaying ? pauseDarkSprite : playDarkSprite;

            if (_fsPlayPauseIconRect != null)
            {
                _fsPlayPauseIconRect.anchoredPosition = Vector2.zero;
            }
        }

        private void RefreshTimeAndScrubber()
        {
            if (_playlist == null || _playlist.Count == 0)
                return;

            float duration = GetCurrentDuration();
            string formattedCurrent = FormatTime(_currentTime);
            float norm = duration > 0f ? _currentTime / duration : 0f;

            if (currentTimeText != null)
                currentTimeText.text = formattedCurrent;

            if (scrubberBar != null)
                scrubberBar.SetProgress(norm);

            if (_fsCurrentTimeText != null)
                _fsCurrentTimeText.text = formattedCurrent;

            if (_fsScrubberBar != null)
                _fsScrubberBar.SetProgress(norm);
        }

        private float GetCurrentDuration()
        {
            if (HasRealVideo && _videoPlayer.isPrepared && _videoPlayer.length > 0.1)
                return (float)_videoPlayer.length;
            if (videoClip != null && videoClip.length > 0.1)
                return (float)videoClip.length;
            if (_playlist != null && _playlist.Count > 0)
                return _playlist[_currentIndex].durationSeconds;
            return 0f;
        }

        private void ApplySeekToVideoPlayer(float targetTime)
        {
            if (!HasRealVideo)
                return;

            _pendingSeekTime = targetTime;
            if (_videoPlayer.isPrepared)
            {
                _isSeeking = true;
                _videoPlayer.time = targetTime;
            }
        }

        private void EnsureVideoEngine()
        {
            if (_videoEngineBuilt)
                return;

            _videoEngineBuilt = true;

            if (FindObjectOfType<AudioListener>() == null && Camera.main != null)
                Camera.main.gameObject.AddComponent<AudioListener>();

            _audioSource = GetComponent<AudioSource>();
            if (_audioSource == null)
                _audioSource = gameObject.AddComponent<AudioSource>();
            _audioSource.playOnAwake = false;
            _audioSource.loop = false;

            _videoPlayer = GetComponent<VideoPlayer>();
            if (_videoPlayer == null)
                _videoPlayer = gameObject.AddComponent<VideoPlayer>();
            _videoPlayer.playOnAwake = false;
            _videoPlayer.isLooping = false;
            _videoPlayer.waitForFirstFrame = true;
            _videoPlayer.skipOnDrop = true;
            _videoPlayer.renderMode = VideoRenderMode.RenderTexture;
            _videoPlayer.aspectRatio = VideoAspectRatio.Stretch;
            _videoPlayer.source = UseStreamingUrl ? VideoSource.Url : VideoSource.VideoClip;
            _videoPlayer.audioOutputMode = UseStreamingUrl ? VideoAudioOutputMode.Direct : VideoAudioOutputMode.AudioSource;

            _videoPlayer.prepareCompleted += OnVideoPrepared;
            _videoPlayer.loopPointReached += OnVideoFinished;
            _videoPlayer.seekCompleted += OnVideoSeekCompleted;
            _videoPlayer.frameReady += OnVideoFrameReady;
            _videoPlayer.errorReceived += OnVideoError;

            if (viewportButton != null)
            {
                var vpMask = viewportButton.GetComponent<Mask>();
                if (vpMask == null)
                    vpMask = viewportButton.gameObject.AddComponent<Mask>();
                vpMask.showMaskGraphic = true;

                var surfaceGo = CreateUiObject("VideoRenderSurface", viewportButton.transform);
                surfaceGo.transform.SetSiblingIndex(0);
                StretchFull(surfaceGo.GetComponent<RectTransform>());
                _viewportRawImage = surfaceGo.AddComponent<RawImage>();
                _viewportRawImage.raycastTarget = false;
                _viewportRawImage.color = Color.white;
                _viewportRawImage.enabled = false;

                _viewportAspectFitter = surfaceGo.AddComponent<AspectRatioFitter>();
                _viewportAspectFitter.aspectMode = AspectRatioFitter.AspectMode.EnvelopeParent;
                _viewportAspectFitter.aspectRatio = 16f / 9f;
            }

            if (centerPlayButtonObj != null)
            {
                var playIcon = centerPlayButtonObj.transform.Find("Play Icon") as RectTransform;
                if (playIcon != null)
                    playIcon.anchoredPosition = Vector2.zero;
            }
        }

        private void PrepareVideo(bool playWhenReady)
        {
            if (!HasRealVideo)
                return;

            _wantsPlay = playWhenReady;
            if (!gameObject.activeInHierarchy)
                return;

            if (UseStreamingUrl)
            {
                _videoPlayer.source = VideoSource.Url;
                string basePath = Application.streamingAssetsPath.TrimEnd('/', '\\');
                _videoPlayer.url = basePath + "/" + streamingVideoFileName;
                _videoPlayer.audioOutputMode = VideoAudioOutputMode.Direct;
            }
            else
            {
                _videoPlayer.source = VideoSource.VideoClip;
                _videoPlayer.clip = videoClip;
                _videoPlayer.audioOutputMode = VideoAudioOutputMode.AudioSource;
                _videoPlayer.EnableAudioTrack(0, true);
                _videoPlayer.SetTargetAudioSource(0, _audioSource);
            }

            _isPreparing = true;
            _pauseAfterFirstFrame = !playWhenReady;
            _videoPlayer.Prepare();
        }

        private void SetVideoMuted(bool muted)
        {
            if (UseStreamingUrl)
            {
                if (_videoPlayer != null)
                    _videoPlayer.SetDirectAudioMute(0, muted);
            }
            else if (_audioSource != null)
            {
                _audioSource.mute = muted;
            }
        }

        private void OnVideoPrepared(VideoPlayer vp)
        {
            _isPreparing = false;
            if (_playlist != null && _playlist.Count > 0 && vp.length > 0.1)
            {
                var item = _playlist[_currentIndex];
                item.durationSeconds = (float)vp.length;
                item.durationLabel = FormatTime(item.durationSeconds);
                RefreshVideoMetadataLabels();
            }

            int srcW = vp.width > 0 ? (int)vp.width : 1280;
            int srcH = vp.height > 0 ? (int)vp.height : 720;
            float scale = Mathf.Min(1f, Mathf.Min(1920f / srcW, 1080f / srcH));
            int rtW = Mathf.Max(2, Mathf.RoundToInt(srcW * scale));
            int rtH = Mathf.Max(2, Mathf.RoundToInt(srcH * scale));

            if (_renderTexture == null || _renderTexture.width != rtW || _renderTexture.height != rtH)
            {
                if (_renderTexture != null)
                {
                    vp.targetTexture = null;
                    _renderTexture.Release();
                    Destroy(_renderTexture);
                }

                _renderTexture = new RenderTexture(rtW, rtH, 0, RenderTextureFormat.ARGB32)
                {
                    name = "TanamCepatVideoRT",
                    filterMode = FilterMode.Bilinear,
                    wrapMode = TextureWrapMode.Clamp
                };
                _renderTexture.Create();
            }

            vp.targetTexture = _renderTexture;
            if (_viewportRawImage != null)
                _viewportRawImage.texture = _renderTexture;
            if (_fsRawImage != null)
                _fsRawImage.texture = _renderTexture;

            float aspect = srcH > 0 ? (float)srcW / srcH : (16f / 9f);
            if (_viewportAspectFitter != null)
                _viewportAspectFitter.aspectRatio = aspect;
            if (_fsVideoAspectFitter != null)
                _fsVideoAspectFitter.aspectRatio = aspect;

            if (_pendingSeekTime > 0.01f)
            {
                _isSeeking = true;
                vp.time = _pendingSeekTime;
            }

            if (_wantsPlay)
            {
                SetVideoMuted(false);
                _isPlaying = true;
                _pauseAfterFirstFrame = false;
                vp.sendFrameReadyEvents = false;
                vp.Play();
                EnableVideoSurfaces(true);
            }
            else
            {
                _isPlaying = false;
                if (Application.platform == RuntimePlatform.WebGLPlayer)
                {
                    _pauseAfterFirstFrame = false;
                    vp.sendFrameReadyEvents = false;
                    vp.Pause();
                }
                else
                {
                    SetVideoMuted(true);
                    _pauseAfterFirstFrame = true;
                    vp.sendFrameReadyEvents = true;
                    vp.Play();
                }
            }

            RefreshPlaybackUI();
            RefreshTimeAndScrubber();
        }

        private void OnVideoFrameReady(VideoPlayer vp, long frameIdx)
        {
            if (!_pauseAfterFirstFrame)
                return;

            vp.Pause();
            vp.sendFrameReadyEvents = false;
            _pauseAfterFirstFrame = false;
            SetVideoMuted(false);
            EnableVideoSurfaces(true);
            RefreshPlaybackUI();
        }

        private void OnVideoSeekCompleted(VideoPlayer vp)
        {
            _isSeeking = false;
            if (!_isPlaying && vp.isPrepared && Application.platform != RuntimePlatform.WebGLPlayer)
            {
                SetVideoMuted(true);
                _pauseAfterFirstFrame = true;
                vp.sendFrameReadyEvents = true;
                vp.Play();
            }
        }

        private void OnVideoFinished(VideoPlayer vp)
        {
            _isPlaying = false;
            _wantsPlay = false;
            _pauseAfterFirstFrame = false;
            _currentTime = GetCurrentDuration();
            RefreshPlaybackUI();
            RefreshTimeAndScrubber();
        }

        private void OnVideoError(VideoPlayer vp, string message)
        {
            Debug.LogWarning($"[VideoPlayerController] Video error: {message}");
            _isPreparing = false;
        }

        private void EnableVideoSurfaces(bool visible)
        {
            if (_viewportRawImage != null)
                _viewportRawImage.enabled = visible;
            if (_fsRawImage != null)
                _fsRawImage.enabled = visible;
        }

        public void EnterFullscreen()
        {
            EnsureFullscreenUi();
            if (_fsOverlayObj == null)
                return;

            _isFullscreen = true;
            _fsOverlayObj.transform.SetAsLastSibling();
            _fsOverlayObj.SetActive(true);
            if (_fsControlsObj != null)
                _fsControlsObj.SetActive(true);

            ApplyFullscreenOrientation();
            Canvas.ForceUpdateCanvases();
            if (_fsStageRect != null)
                LayoutRebuilder.ForceRebuildLayoutImmediate(_fsStageRect);

            RefreshPlaybackUI();
            RefreshTimeAndScrubber();
        }

        public void ExitFullscreen()
        {
            _isFullscreen = false;
            if (_fsOverlayObj != null)
                _fsOverlayObj.SetActive(false);

            RefreshPlaybackUI();
            RefreshTimeAndScrubber();
        }

        public void ToggleFullscreenOrientation()
        {
            _isLandscapeFullscreen = !_isLandscapeFullscreen;
            ApplyFullscreenOrientation();
            Canvas.ForceUpdateCanvases();
            if (_fsStageRect != null)
                LayoutRebuilder.ForceRebuildLayoutImmediate(_fsStageRect);

            RefreshTimeAndScrubber();
        }

        private void ToggleFullscreenControls()
        {
            if (_fsControlsObj != null)
                _fsControlsObj.SetActive(!_fsControlsObj.activeSelf);
        }

        private void ApplyFullscreenOrientation()
        {
            if (_fsOverlayRect == null || _fsStageRect == null)
                return;

            float w = _fsOverlayRect.rect.width > 1f ? _fsOverlayRect.rect.width : 603f;
            float h = _fsOverlayRect.rect.height > 1f ? _fsOverlayRect.rect.height : 1311f;

            if (_isLandscapeFullscreen)
            {
                _fsStageRect.sizeDelta = new Vector2(h, w);
                _fsStageRect.localEulerAngles = new Vector3(0f, 0f, -90f);
            }
            else
            {
                _fsStageRect.sizeDelta = new Vector2(w, h);
                _fsStageRect.localEulerAngles = Vector3.zero;
            }
        }

        private void EnsureFullscreenUi()
        {
            if (_fullscreenUiBuilt || viewportButton == null)
                return;

            _fullscreenUiBuilt = true;

            Sprite pillSprite = viewportDurationText != null && viewportDurationText.transform.parent != null
                ? viewportDurationText.transform.parent.GetComponent<Image>()?.sprite
                : null;
            Image vpImg = viewportButton.GetComponent<Image>();
            Sprite viewportSprite = vpImg != null ? vpImg.sprite : null;
            Sprite circleSprite = transportPlayPauseButton != null
                ? transportPlayPauseButton.GetComponent<Image>()?.sprite
                : null;
            Sprite rewindSprite = rewindButton != null ? rewindButton.GetComponent<Image>()?.sprite : null;
            Sprite forwardSprite = forwardButton != null ? forwardButton.GetComponent<Image>()?.sprite : null;

            Image fillImg = scrubberBar != null && scrubberBar.fillRect != null
                ? scrubberBar.fillRect.GetComponent<Image>()
                : null;
            Sprite trackSprite = fillImg != null ? fillImg.sprite : null;
            Color fillColor = fillImg != null ? fillImg.color : new Color32(0x4C, 0xAF, 0x50, 0xFF);
            Sprite thumbSprite = scrubberBar != null && scrubberBar.thumbRect != null
                ? scrubberBar.thumbRect.GetComponent<Image>()?.sprite
                : null;

            TMP_FontAsset titleFont = videoTitleText != null ? videoTitleText.font : TMP_Settings.defaultFontAsset;
            TMP_FontAsset semiBoldFont = currentTimeText != null ? currentTimeText.font : titleFont;
            TMP_FontAsset mediumFont = totalTimeText != null ? totalTimeText.font : semiBoldFont;

            Sprite expandSprite = CreateExpandIconSprite();
            Sprite compressSprite = CreateCompressIconSprite();
            Sprite rotateSprite = CreateRotateIconSprite();

            // Top-right Fullscreen button on main video viewport
            _enterFullscreenButton = CreateIconPillButton(
                "Fullscreen Button",
                viewportButton.transform,
                42f,
                22f,
                pillSprite,
                expandSprite,
                new Color(0f, 0f, 0f, 0.55f),
                EnterFullscreen);
            var enterRt = _enterFullscreenButton.GetComponent<RectTransform>();
            enterRt.anchorMin = new Vector2(1f, 1f);
            enterRt.anchorMax = new Vector2(1f, 1f);
            enterRt.pivot = new Vector2(1f, 1f);
            enterRt.anchoredPosition = new Vector2(-15f, -16f);

            // Overlay parented to AppFrame (above header, sheet, and bottom navigation)
            Transform overlayParent = FindOverlayParent();
            if (overlayParent == null)
                return;

            _fsOverlayObj = CreateUiObject("VideoFullscreenOverlay", overlayParent);
            _fsOverlayRect = _fsOverlayObj.GetComponent<RectTransform>();
            StretchFull(_fsOverlayRect);
            var overlayBg = _fsOverlayObj.AddComponent<Image>();
            overlayBg.color = new Color32(0x0B, 0x0E, 0x0F, 0xFF);
            overlayBg.raycastTarget = true;

            var stageGo = CreateUiObject("StageRoot", _fsOverlayObj.transform);
            _fsStageRect = stageGo.GetComponent<RectTransform>();
            _fsStageRect.anchorMin = new Vector2(0.5f, 0.5f);
            _fsStageRect.anchorMax = new Vector2(0.5f, 0.5f);
            _fsStageRect.pivot = new Vector2(0.5f, 0.5f);
            _fsStageRect.anchoredPosition = Vector2.zero;

            // 1. Tap anywhere on cinema backdrop to toggle controls
            var backdropHit = CreateUiObject("BackdropHit", stageGo.transform);
            StretchFull(backdropHit.GetComponent<RectTransform>());
            var backdropImg = backdropHit.AddComponent<Image>();
            backdropImg.color = new Color(0f, 0f, 0f, 0f);
            var backdropBtn = backdropHit.AddComponent<Button>();
            backdropBtn.targetGraphic = backdropImg;
            backdropBtn.transition = Selectable.Transition.None;
            backdropBtn.onClick.AddListener(ToggleFullscreenControls);

            // 2. Placeholder 16:9 Video Surface
            var surfaceGo = CreateUiObject("VideoSurface", stageGo.transform);
            StretchFull(surfaceGo.GetComponent<RectTransform>());
            var surfaceImg = surfaceGo.AddComponent<Image>();
            surfaceImg.sprite = viewportSprite;
            if (vpImg != null)
                surfaceImg.type = vpImg.type;
            surfaceImg.preserveAspect = false;
            var surfaceFitter = surfaceGo.AddComponent<AspectRatioFitter>();
            surfaceFitter.aspectMode = AspectRatioFitter.AspectMode.FitInParent;
            surfaceFitter.aspectRatio = 16f / 9f;
            _fsVideoAspectFitter = surfaceFitter;

            var fsRawGo = CreateUiObject("FullscreenVideoRawImage", surfaceGo.transform);
            StretchFull(fsRawGo.GetComponent<RectTransform>());
            _fsRawImage = fsRawGo.AddComponent<RawImage>();
            _fsRawImage.raycastTarget = false;
            _fsRawImage.color = Color.white;
            _fsRawImage.texture = _renderTexture;
            _fsRawImage.enabled = _renderTexture != null && _viewportRawImage != null && _viewportRawImage.enabled;
            var surfaceBtn = surfaceGo.AddComponent<Button>();
            surfaceBtn.targetGraphic = surfaceImg;
            surfaceBtn.transition = Selectable.Transition.None;
            surfaceBtn.onClick.AddListener(ToggleFullscreenControls);

            // 3. Fullscreen HUD Controls
            _fsControlsObj = CreateUiObject("FullscreenControls", stageGo.transform);
            StretchFull(_fsControlsObj.GetComponent<RectTransform>());

            // Top Bar
            var topBar = CreateUiObject("TopBar", _fsControlsObj.transform);
            var tbRt = topBar.GetComponent<RectTransform>();
            tbRt.anchorMin = new Vector2(0f, 1f);
            tbRt.anchorMax = new Vector2(1f, 1f);
            tbRt.pivot = new Vector2(0.5f, 1f);
            tbRt.anchoredPosition = Vector2.zero;
            tbRt.sizeDelta = new Vector2(0f, 78f);
            topBar.AddComponent<Image>().color = new Color(0f, 0f, 0f, 0.58f);
            var tbHlg = topBar.AddComponent<HorizontalLayoutGroup>();
            tbHlg.padding = new RectOffset(24, 24, 14, 14);
            tbHlg.spacing = 14f;
            tbHlg.childAlignment = TextAnchor.MiddleLeft;
            tbHlg.childControlWidth = true;
            tbHlg.childControlHeight = true;
            tbHlg.childForceExpandWidth = false;
            tbHlg.childForceExpandHeight = false;

            _fsTitleText = CreateTmpLabel("FS Video Title", topBar.transform, titleFont, 24f, Color.white, TextAlignmentOptions.Left);
            _fsTitleText.enableWordWrapping = false;
            _fsTitleText.overflowMode = TextOverflowModes.Ellipsis;
            var titleLe = _fsTitleText.gameObject.AddComponent<LayoutElement>();
            titleLe.minWidth = 0f;
            titleLe.preferredWidth = 0f;
            titleLe.flexibleWidth = 1f;

            _fsBadgeText = CreateTmpLabel("FS Badge", topBar.transform, semiBoldFont, 15f, new Color(1f, 1f, 1f, 0.85f), TextAlignmentOptions.Right);
            var badgeLe = _fsBadgeText.gameObject.AddComponent<LayoutElement>();
            badgeLe.minWidth = 90f;

            var rotateBtn = CreateIconPillButton(
                "Rotate Button",
                topBar.transform,
                42f,
                22f,
                pillSprite,
                rotateSprite,
                new Color(1f, 1f, 1f, 0.16f),
                ToggleFullscreenOrientation);
            var rotLe = rotateBtn.gameObject.AddComponent<LayoutElement>();
            rotLe.preferredWidth = 42f;
            rotLe.preferredHeight = 42f;

            var topExitBtn = CreateIconPillButton(
                "Exit Fullscreen Top",
                topBar.transform,
                42f,
                22f,
                pillSprite,
                compressSprite,
                new Color(1f, 1f, 1f, 0.16f),
                ExitFullscreen);
            var exitTopLe = topExitBtn.gameObject.AddComponent<LayoutElement>();
            exitTopLe.preferredWidth = 42f;
            exitTopLe.preferredHeight = 42f;

            // Center Transport Controls
            var centerControls = CreateUiObject("CenterControls", _fsControlsObj.transform);
            var ccRt = centerControls.GetComponent<RectTransform>();
            ccRt.anchorMin = new Vector2(0.5f, 0.5f);
            ccRt.anchorMax = new Vector2(0.5f, 0.5f);
            ccRt.pivot = new Vector2(0.5f, 0.5f);
            ccRt.sizeDelta = new Vector2(320f, 84f);
            var ccHlg = centerControls.AddComponent<HorizontalLayoutGroup>();
            ccHlg.spacing = 44f;
            ccHlg.childAlignment = TextAnchor.MiddleCenter;
            ccHlg.childControlWidth = true;
            ccHlg.childControlHeight = true;
            ccHlg.childForceExpandWidth = false;
            ccHlg.childForceExpandHeight = false;

            CreateTransportActionButton("FS Rewind", centerControls.transform, 40f, rewindSprite, () => SeekBy(-10f));

            var ppGo = CreateUiObject("FS Play Pause", centerControls.transform);
            var ppLe = ppGo.AddComponent<LayoutElement>();
            ppLe.preferredWidth = 74f;
            ppLe.preferredHeight = 74f;
            var ppBg = ppGo.AddComponent<Image>();
            ppBg.sprite = circleSprite;
            ppBg.color = Color.white;
            var ppBtn = ppGo.AddComponent<Button>();
            ppBtn.targetGraphic = ppBg;
            ppBtn.onClick.AddListener(TogglePlayPause);

            var ppIconGo = CreateUiObject("Icon", ppGo.transform);
            _fsPlayPauseIconRect = ppIconGo.GetComponent<RectTransform>();
            _fsPlayPauseIconRect.anchorMin = new Vector2(0.5f, 0.5f);
            _fsPlayPauseIconRect.anchorMax = new Vector2(0.5f, 0.5f);
            _fsPlayPauseIconRect.pivot = new Vector2(0.5f, 0.5f);
            _fsPlayPauseIconRect.sizeDelta = new Vector2(30f, 30f);
            _fsPlayPauseIconRect.anchoredPosition = Vector2.zero;
            _fsPlayPauseIcon = ppIconGo.AddComponent<Image>();
            _fsPlayPauseIcon.sprite = playDarkSprite;
            _fsPlayPauseIcon.preserveAspect = true;
            _fsPlayPauseIcon.raycastTarget = false;

            CreateTransportActionButton("FS Forward", centerControls.transform, 40f, forwardSprite, () => SeekBy(10f));

            // Bottom Bar
            var bottomBar = CreateUiObject("BottomBar", _fsControlsObj.transform);
            var bbRt = bottomBar.GetComponent<RectTransform>();
            bbRt.anchorMin = new Vector2(0f, 0f);
            bbRt.anchorMax = new Vector2(1f, 0f);
            bbRt.pivot = new Vector2(0.5f, 0f);
            bbRt.anchoredPosition = Vector2.zero;
            bbRt.sizeDelta = new Vector2(0f, 102f);
            bottomBar.AddComponent<Image>().color = new Color(0f, 0f, 0f, 0.62f);
            var bbVlg = bottomBar.AddComponent<VerticalLayoutGroup>();
            bbVlg.padding = new RectOffset(28, 28, 14, 16);
            bbVlg.spacing = 10f;
            bbVlg.childAlignment = TextAnchor.UpperLeft;
            bbVlg.childControlWidth = true;
            bbVlg.childControlHeight = true;
            bbVlg.childForceExpandWidth = true;
            bbVlg.childForceExpandHeight = false;

            var trackGo = CreateUiObject("FS Progress Track", bottomBar.transform);
            var trkLe = trackGo.AddComponent<LayoutElement>();
            trkLe.preferredHeight = 22f;
            var trkHit = trackGo.AddComponent<Image>();
            trkHit.color = new Color(0f, 0f, 0f, 0f);

            var trkBg = CreateUiObject("Track Background", trackGo.transform);
            var trkBgRt = trkBg.GetComponent<RectTransform>();
            trkBgRt.anchorMin = new Vector2(0f, 0.5f);
            trkBgRt.anchorMax = new Vector2(1f, 0.5f);
            trkBgRt.pivot = new Vector2(0.5f, 0.5f);
            trkBgRt.sizeDelta = new Vector2(0f, 8f);
            var trkBgImg = trkBg.AddComponent<Image>();
            trkBgImg.sprite = trackSprite;
            if (trackSprite != null)
                trkBgImg.type = Image.Type.Sliced;
            trkBgImg.color = new Color(1f, 1f, 1f, 0.35f);
            trkBgImg.raycastTarget = false;

            var trkFill = CreateUiObject("Track Fill", trackGo.transform);
            var trkFillRt = trkFill.GetComponent<RectTransform>();
            trkFillRt.anchorMin = new Vector2(0f, 0.5f);
            trkFillRt.anchorMax = new Vector2(0f, 0.5f);
            trkFillRt.pivot = new Vector2(0f, 0.5f);
            trkFillRt.anchoredPosition = Vector2.zero;
            trkFillRt.sizeDelta = new Vector2(200f, 8f);
            var trkFillImg = trkFill.AddComponent<Image>();
            trkFillImg.sprite = trackSprite;
            if (trackSprite != null)
                trkFillImg.type = Image.Type.Sliced;
            trkFillImg.color = fillColor;
            trkFillImg.raycastTarget = false;

            var thumbGo = CreateUiObject("Scrubber Thumb", trackGo.transform);
            var thumbRt = thumbGo.GetComponent<RectTransform>();
            thumbRt.anchorMin = new Vector2(0f, 0.5f);
            thumbRt.anchorMax = new Vector2(0f, 0.5f);
            thumbRt.pivot = new Vector2(0.5f, 0.5f);
            thumbRt.anchoredPosition = new Vector2(200f, 0f);
            thumbRt.sizeDelta = new Vector2(18f, 18f);
            var thumbImg = thumbGo.AddComponent<Image>();
            thumbImg.sprite = thumbSprite;
            thumbImg.preserveAspect = true;
            thumbImg.raycastTarget = false;

            _fsScrubberBar = trackGo.AddComponent<ScrubberBar>();
            _fsScrubberBar.trackRect = trackGo.GetComponent<RectTransform>();
            _fsScrubberBar.fillRect = trkFillRt;
            _fsScrubberBar.thumbRect = thumbRt;
            _fsScrubberBar.OnSeekNormalized += OnScrubberSeek;

            var timeRow = CreateUiObject("FS Time Row", bottomBar.transform);
            var rowLe = timeRow.AddComponent<LayoutElement>();
            rowLe.preferredHeight = 34f;
            var rowHlg = timeRow.AddComponent<HorizontalLayoutGroup>();
            rowHlg.spacing = 12f;
            rowHlg.childAlignment = TextAnchor.MiddleLeft;
            rowHlg.childControlWidth = true;
            rowHlg.childControlHeight = true;
            rowHlg.childForceExpandWidth = false;
            rowHlg.childForceExpandHeight = false;

            _fsCurrentTimeText = CreateTmpLabel("FS Current Time", timeRow.transform, semiBoldFont, 15f, Color.white, TextAlignmentOptions.Left);
            var curLe = _fsCurrentTimeText.gameObject.AddComponent<LayoutElement>();
            curLe.minWidth = 56f;

            var spacer = CreateUiObject("Spacer", timeRow.transform);
            spacer.AddComponent<LayoutElement>().flexibleWidth = 1f;

            _fsTotalTimeText = CreateTmpLabel("FS Total Time", timeRow.transform, mediumFont, 15f, new Color(1f, 1f, 1f, 0.9f), TextAlignmentOptions.Right);
            var totLe = _fsTotalTimeText.gameObject.AddComponent<LayoutElement>();
            totLe.minWidth = 56f;

            var exitBottomBtn = CreateIconPillButton(
                "Exit Fullscreen Bottom",
                timeRow.transform,
                34f,
                18f,
                pillSprite,
                compressSprite,
                new Color(1f, 1f, 1f, 0.16f),
                ExitFullscreen);
            var exitBottomLe = exitBottomBtn.gameObject.AddComponent<LayoutElement>();
            exitBottomLe.preferredWidth = 34f;
            exitBottomLe.preferredHeight = 34f;

            _fsOverlayObj.SetActive(false);
        }

        private Transform FindOverlayParent()
        {
            Transform cur = transform;
            while (cur != null)
            {
                if (cur.name == "AppFrame")
                    return cur;
                cur = cur.parent;
            }

            Canvas parentCanvas = GetComponentInParent<Canvas>();
            return parentCanvas != null ? parentCanvas.transform : null;
        }

        private static GameObject CreateUiObject(string name, Transform parent)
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

        private static TMP_Text CreateTmpLabel(
            string name,
            Transform parent,
            TMP_FontAsset font,
            float size,
            Color color,
            TextAlignmentOptions alignment)
        {
            var go = CreateUiObject(name, parent);
            var tmp = go.AddComponent<TextMeshProUGUI>();
            if (font != null)
                tmp.font = font;
            tmp.fontSize = size;
            tmp.color = color;
            tmp.alignment = alignment;
            tmp.raycastTarget = false;
            return tmp;
        }

        private static Button CreateIconPillButton(
            string name,
            Transform parent,
            float size,
            float iconSize,
            Sprite pillSprite,
            Sprite iconSprite,
            Color bgColor,
            UnityEngine.Events.UnityAction onClick)
        {
            var go = CreateUiObject(name, parent);
            go.GetComponent<RectTransform>().sizeDelta = new Vector2(size, size);
            var bg = go.AddComponent<Image>();
            bg.sprite = pillSprite;
            if (pillSprite != null)
                bg.type = Image.Type.Sliced;
            bg.color = bgColor;

            var btn = go.AddComponent<Button>();
            btn.targetGraphic = bg;
            if (onClick != null)
                btn.onClick.AddListener(onClick);

            var iconGo = CreateUiObject("Icon", go.transform);
            var iconRt = iconGo.GetComponent<RectTransform>();
            iconRt.anchorMin = new Vector2(0.5f, 0.5f);
            iconRt.anchorMax = new Vector2(0.5f, 0.5f);
            iconRt.pivot = new Vector2(0.5f, 0.5f);
            iconRt.sizeDelta = new Vector2(iconSize, iconSize);
            var iconImg = iconGo.AddComponent<Image>();
            iconImg.sprite = iconSprite;
            iconImg.color = Color.white;
            iconImg.preserveAspect = true;
            iconImg.raycastTarget = false;

            return btn;
        }

        private static void CreateTransportActionButton(
            string name,
            Transform parent,
            float size,
            Sprite iconSprite,
            UnityEngine.Events.UnityAction onClick)
        {
            var go = CreateUiObject(name, parent);
            var le = go.AddComponent<LayoutElement>();
            le.preferredWidth = size;
            le.preferredHeight = size;
            var img = go.AddComponent<Image>();
            img.sprite = iconSprite;
            img.color = Color.white;
            img.preserveAspect = true;
            var btn = go.AddComponent<Button>();
            btn.targetGraphic = img;
            if (onClick != null)
                btn.onClick.AddListener(onClick);
        }

        private Sprite CreateExpandIconSprite()
        {
            var pixels = CreateClearPixels(64);
            var white = new Color32(255, 255, 255, 255);
            const float r = 2.6f;

            // Top-left corner
            DrawSegment(pixels, 64, new Vector2(12, 52), new Vector2(26, 52), r, white);
            DrawSegment(pixels, 64, new Vector2(12, 52), new Vector2(12, 38), r, white);
            // Top-right corner
            DrawSegment(pixels, 64, new Vector2(52, 52), new Vector2(38, 52), r, white);
            DrawSegment(pixels, 64, new Vector2(52, 52), new Vector2(52, 38), r, white);
            // Bottom-left corner
            DrawSegment(pixels, 64, new Vector2(12, 12), new Vector2(26, 12), r, white);
            DrawSegment(pixels, 64, new Vector2(12, 12), new Vector2(12, 26), r, white);
            // Bottom-right corner
            DrawSegment(pixels, 64, new Vector2(52, 12), new Vector2(38, 12), r, white);
            DrawSegment(pixels, 64, new Vector2(52, 12), new Vector2(52, 26), r, white);

            return RegisterSprite(pixels, 64);
        }

        private Sprite CreateCompressIconSprite()
        {
            var pixels = CreateClearPixels(64);
            var white = new Color32(255, 255, 255, 255);
            const float r = 2.6f;

            // Top-left inward corner
            DrawSegment(pixels, 64, new Vector2(12, 39), new Vector2(25, 39), r, white);
            DrawSegment(pixels, 64, new Vector2(25, 39), new Vector2(25, 52), r, white);
            // Top-right inward corner
            DrawSegment(pixels, 64, new Vector2(52, 39), new Vector2(39, 39), r, white);
            DrawSegment(pixels, 64, new Vector2(39, 39), new Vector2(39, 52), r, white);
            // Bottom-left inward corner
            DrawSegment(pixels, 64, new Vector2(12, 25), new Vector2(25, 25), r, white);
            DrawSegment(pixels, 64, new Vector2(25, 25), new Vector2(25, 12), r, white);
            // Bottom-right inward corner
            DrawSegment(pixels, 64, new Vector2(52, 25), new Vector2(39, 25), r, white);
            DrawSegment(pixels, 64, new Vector2(39, 25), new Vector2(39, 12), r, white);

            return RegisterSprite(pixels, 64);
        }

        private Sprite CreateRotateIconSprite()
        {
            var pixels = CreateClearPixels(64);
            var white = new Color32(255, 255, 255, 255);
            const float r = 2.6f;

            var center = new Vector2(32f, 32f);
            float radius = 18f;
            int segments = 24;
            float startDeg = 35f;
            float endDeg = 310f;

            Vector2 prev = center + new Vector2(Mathf.Cos(startDeg * Mathf.Deg2Rad), Mathf.Sin(startDeg * Mathf.Deg2Rad)) * radius;
            for (int i = 1; i <= segments; i++)
            {
                float deg = Mathf.Lerp(startDeg, endDeg, (float)i / segments);
                Vector2 next = center + new Vector2(Mathf.Cos(deg * Mathf.Deg2Rad), Mathf.Sin(deg * Mathf.Deg2Rad)) * radius;
                DrawSegment(pixels, 64, prev, next, r, white);
                prev = next;
            }

            // Arrowhead at 35 deg
            Vector2 tip = center + new Vector2(Mathf.Cos(startDeg * Mathf.Deg2Rad), Mathf.Sin(startDeg * Mathf.Deg2Rad)) * radius;
            DrawSegment(pixels, 64, tip, tip + new Vector2(-10f, 1f), r, white);
            DrawSegment(pixels, 64, tip, tip + new Vector2(0f, 10f), r, white);

            return RegisterSprite(pixels, 64);
        }

        private static Color32[] CreateClearPixels(int size)
        {
            return new Color32[size * size];
        }

        private static void DrawSegment(Color32[] pixels, int size, Vector2 a, Vector2 b, float radius, Color32 color)
        {
            int minX = Mathf.Max(0, Mathf.FloorToInt(Mathf.Min(a.x, b.x) - radius - 1f));
            int maxX = Mathf.Min(size - 1, Mathf.CeilToInt(Mathf.Max(a.x, b.x) + radius + 1f));
            int minY = Mathf.Max(0, Mathf.FloorToInt(Mathf.Min(a.y, b.y) - radius - 1f));
            int maxY = Mathf.Min(size - 1, Mathf.CeilToInt(Mathf.Max(a.y, b.y) + radius + 1f));

            Vector2 ab = b - a;
            float lenSq = ab.sqrMagnitude;
            for (int y = minY; y <= maxY; y++)
            {
                for (int x = minX; x <= maxX; x++)
                {
                    Vector2 p = new Vector2(x, y);
                    float t = lenSq > 0.0001f ? Mathf.Clamp01(Vector2.Dot(p - a, ab) / lenSq) : 0f;
                    Vector2 proj = a + ab * t;
                    float dist = Vector2.Distance(p, proj);
                    if (dist <= radius + 0.7f)
                    {
                        byte alpha = dist <= radius - 0.3f
                            ? (byte)255
                            : (byte)Mathf.RoundToInt(Mathf.Clamp01(1f - (dist - (radius - 0.3f))) * 255f);
                        int idx = y * size + x;
                        if (alpha > pixels[idx].a)
                            pixels[idx] = new Color32(color.r, color.g, color.b, alpha);
                    }
                }
            }
        }

        private Sprite RegisterSprite(Color32[] pixels, int size)
        {
            var tex = new Texture2D(size, size, TextureFormat.RGBA32, false)
            {
                filterMode = FilterMode.Bilinear,
                wrapMode = TextureWrapMode.Clamp
            };
            tex.SetPixels32(pixels);
            tex.Apply(false, false);

            var sprite = Sprite.Create(tex, new Rect(0, 0, size, size), new Vector2(0.5f, 0.5f), 100f);
            _generatedTextures.Add(tex);
            _generatedSprites.Add(sprite);
            return sprite;
        }

        private static string FormatTime(float seconds)
        {
            int total = Mathf.Max(0, Mathf.FloorToInt(seconds));
            int mins = total / 60;
            int secs = total % 60;
            return $"{mins:00}:{secs:00}";
        }
    }
}
