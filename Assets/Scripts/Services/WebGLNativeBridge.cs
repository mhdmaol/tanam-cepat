using System;
using System.Runtime.InteropServices;
using TMPro;
using UnityEngine;

namespace TanamCepat.Services
{
    public class WebGLNativeBridge : MonoBehaviour
    {
        private const string BridgeObjectName = "WebGLNativeBridge";

        private static WebGLNativeBridge _instance;
        private static bool _initialized;

        private Action<byte[]> _photoSuccessCallback;
        private Action _photoCancelCallback;
        private TMP_InputField _activeInput;
        private string _originalText = string.Empty;

        public static bool IsTextOverlayOpen { get; private set; }
        public static float LastOverlayCloseTime { get; private set; } = -10f;

#if UNITY_WEBGL && !UNITY_EDITOR
        [DllImport("__Internal")]
        private static extern void WebGLBridge_Init();

        [DllImport("__Internal")]
        private static extern int WebGLBridge_IsMobileOrTouch();

        [DllImport("__Internal")]
        private static extern void WebGLBridge_OpenPhotoPicker(string goName, string onSuccess, string onCancel);

        [DllImport("__Internal")]
        private static extern void WebGLBridge_OpenTextInput(
            string goName,
            string onChange,
            string onCommit,
            string onCancel,
            string label,
            string initialText,
            string placeholder,
            int multiline);

        [DllImport("__Internal")]
        private static extern void WebGLBridge_CloseTextInput();
#endif

        public static WebGLNativeBridge EnsureInitialized()
        {
            if (_instance == null)
            {
                var existing = GameObject.Find(BridgeObjectName);
                if (existing != null)
                {
                    _instance = existing.GetComponent<WebGLNativeBridge>();
                    if (_instance == null)
                        _instance = existing.AddComponent<WebGLNativeBridge>();
                }
                else
                {
                    var go = new GameObject(BridgeObjectName);
                    _instance = go.AddComponent<WebGLNativeBridge>();
                }
                DontDestroyOnLoad(_instance.gameObject);
            }

#if UNITY_WEBGL && !UNITY_EDITOR
            if (!_initialized)
            {
                _initialized = true;
                WebGLBridge_Init();
            }
#else
            _initialized = true;
#endif
            return _instance;
        }

        public static bool IsMobileOrTouch()
        {
#if UNITY_WEBGL && !UNITY_EDITOR
            EnsureInitialized();
            return WebGLBridge_IsMobileOrTouch() != 0;
#else
            return false;
#endif
        }

        public static void OpenPhotoPicker(Action<byte[]> onImageBytes, Action onCancelled = null)
        {
            var inst = EnsureInitialized();
            inst._photoSuccessCallback = onImageBytes;
            inst._photoCancelCallback = onCancelled;

#if UNITY_WEBGL && !UNITY_EDITOR
            WebGLBridge_OpenPhotoPicker(BridgeObjectName, nameof(OnWebPhotoSelected), nameof(OnWebPhotoCancelled));
#endif
        }

        public static void OpenTextInput(TMP_InputField field, string label, string placeholder, bool multiline)
        {
            if (field == null)
                return;

            var inst = EnsureInitialized();
            inst._activeInput = field;
            inst._originalText = field.text ?? string.Empty;
            IsTextOverlayOpen = true;

#if UNITY_WEBGL && !UNITY_EDITOR
            WebGLInput.captureAllKeyboardInput = false;
            WebGLBridge_OpenTextInput(
                BridgeObjectName,
                nameof(OnWebTextChanged),
                nameof(OnWebTextCommitted),
                nameof(OnWebTextCancelled),
                label ?? string.Empty,
                inst._originalText,
                placeholder ?? string.Empty,
                multiline ? 1 : 0);
#endif
        }

        public static void CloseTextInput()
        {
            if (_instance != null)
                _instance._activeInput = null;

            if (IsTextOverlayOpen)
                LastOverlayCloseTime = Time.unscaledTime;
            IsTextOverlayOpen = false;

#if UNITY_WEBGL && !UNITY_EDITOR
            if (_initialized)
                WebGLBridge_CloseTextInput();
            WebGLInput.captureAllKeyboardInput = true;
#endif
        }

        public void OnWebPhotoSelected(string base64)
        {
            var onSuccess = _photoSuccessCallback;
            var onCancel = _photoCancelCallback;
            _photoSuccessCallback = null;
            _photoCancelCallback = null;
            LastOverlayCloseTime = Time.unscaledTime;

            if (string.IsNullOrEmpty(base64))
            {
                onCancel?.Invoke();
                return;
            }

            try
            {
                byte[] bytes = Convert.FromBase64String(base64);
                onSuccess?.Invoke(bytes);
            }
            catch (Exception ex)
            {
                Debug.LogError($"[WebGLNativeBridge] Failed decoding photo base64: {ex.Message}");
                onCancel?.Invoke();
            }
        }

        public void OnWebPhotoCancelled(string _)
        {
            var onCancel = _photoCancelCallback;
            _photoSuccessCallback = null;
            _photoCancelCallback = null;
            LastOverlayCloseTime = Time.unscaledTime;
            onCancel?.Invoke();
        }

        public void OnWebTextChanged(string text)
        {
            if (_activeInput != null)
            {
                _activeInput.SetTextWithoutNotify(text ?? string.Empty);
                _activeInput.ForceLabelUpdate();
            }
        }

        public void OnWebTextCommitted(string text)
        {
            if (_activeInput != null)
            {
                _activeInput.text = text ?? string.Empty;
                _activeInput.ForceLabelUpdate();
            }

            _activeInput = null;
            IsTextOverlayOpen = false;
            LastOverlayCloseTime = Time.unscaledTime;
#if UNITY_WEBGL && !UNITY_EDITOR
            WebGLInput.captureAllKeyboardInput = true;
#endif
        }

        public void OnWebTextCancelled(string _)
        {
            if (_activeInput != null)
            {
                _activeInput.text = _originalText ?? string.Empty;
                _activeInput.ForceLabelUpdate();
            }

            _activeInput = null;
            IsTextOverlayOpen = false;
            LastOverlayCloseTime = Time.unscaledTime;
#if UNITY_WEBGL && !UNITY_EDITOR
            WebGLInput.captureAllKeyboardInput = true;
#endif
        }
    }
}
