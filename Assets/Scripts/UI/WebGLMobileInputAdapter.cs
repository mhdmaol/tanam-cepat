using System.Collections;
using TanamCepat.Services;
using TMPro;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

namespace TanamCepat.UI
{
    public class WebGLMobileInputAdapter : MonoBehaviour, IPointerClickHandler
    {
        private TMP_InputField _field;
        private bool _wired;

        public static void Attach(TMP_InputField field)
        {
            if (field == null)
                return;

#if UNITY_WEBGL && !UNITY_EDITOR
            field.shouldHideSoftKeyboard = true;
            field.shouldHideMobileInput = true;

            var adapter = field.GetComponent<WebGLMobileInputAdapter>();
            if (adapter == null)
                adapter = field.gameObject.AddComponent<WebGLMobileInputAdapter>();
            adapter.Bind(field);
#endif
        }

        private void Bind(TMP_InputField field)
        {
            _field = field;
            if (!_wired && _field != null)
            {
                _wired = true;
                _field.onSelect.AddListener(OnFieldSelected);
            }
        }

        private void OnFieldSelected(string _)
        {
            TryOpenNativeInput();
        }

        public void OnPointerClick(PointerEventData eventData)
        {
            if (eventData != null && eventData.pointerCurrentRaycast.gameObject != null)
            {
                var hitBtn = eventData.pointerCurrentRaycast.gameObject.GetComponentInParent<Button>();
                if (hitBtn != null && hitBtn.gameObject != gameObject)
                    return;
            }

            TryOpenNativeInput();
        }

        private void TryOpenNativeInput()
        {
            if (_field == null || !WebGLNativeBridge.IsMobileOrTouch())
                return;

            if (WebGLNativeBridge.IsTextOverlayOpen)
                return;

            if (Time.unscaledTime - WebGLNativeBridge.LastOverlayCloseTime < 0.25f)
                return;

            string label = ResolveFieldLabel();
            string placeholder = (_field.placeholder as TMP_Text)?.text ?? string.Empty;
            bool multiline = _field.lineType != TMP_InputField.LineType.SingleLine;

            WebGLNativeBridge.OpenTextInput(_field, label, placeholder, multiline);

            _field.DeactivateInputField(true);
            if (gameObject.activeInHierarchy)
                StartCoroutine(ClearSelectionNextFrame());
        }

        private string ResolveFieldLabel()
        {
            Transform parent = transform.parent;
            if (parent != null)
            {
                Transform labelTr = parent.Find("Label");
                if (labelTr != null)
                {
                    var labelTxt = labelTr.GetComponent<TMP_Text>();
                    if (labelTxt != null && !string.IsNullOrWhiteSpace(labelTxt.text))
                        return labelTxt.text.Trim();
                }
            }
            return "Masukkan Teks";
        }

        private IEnumerator ClearSelectionNextFrame()
        {
            yield return null;
            if (EventSystem.current != null && EventSystem.current.currentSelectedGameObject == gameObject)
                EventSystem.current.SetSelectedGameObject(null);
        }
    }
}
