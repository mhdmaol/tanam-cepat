var LibraryTanamCepatWebGLBridge = {
    WebGLBridge_Init: function () {
        if (window.__tcBridge && window.__tcBridge.initialized) {
            return;
        }

        var b = window.__tcBridge = window.__tcBridge || {};
        b.initialized = true;
        b.lastInputWasTouch = false;
        b.lastTouchTime = 0;

        b.sendToUnity = function (go, method, value) {
            var strVal = (value === undefined || value === null) ? '' : String(value);
            try {
                if (typeof SendMessage === 'function') {
                    SendMessage(go, method, strVal);
                    return;
                }
            } catch (e1) {}
            try {
                if (typeof Module !== 'undefined' && Module && typeof Module.SendMessage === 'function') {
                    Module.SendMessage(go, method, strVal);
                    return;
                }
            } catch (e2) {}
            try {
                if (window.unityInstance && typeof window.unityInstance.SendMessage === 'function') {
                    window.unityInstance.SendMessage(go, method, strVal);
                }
            } catch (e3) {}
        };

        b.stopCanvasLeak = function (el) {
            var events = ['mousedown', 'mouseup', 'pointerdown', 'pointerup', 'touchstart', 'touchend', 'click'];
            for (var i = 0; i < events.length; i++) {
                el.addEventListener(events[i], function (e) {
                    e.stopPropagation();
                }, false);
            }
        };

        b.hideOverlaySafely = function (overlay, timerKey) {
            if (!overlay) return;
            if (b[timerKey]) {
                clearTimeout(b[timerKey]);
                b[timerKey] = null;
            }
            overlay.style.opacity = '0';
            overlay.style.pointerEvents = 'auto';
            b[timerKey] = setTimeout(function () {
                overlay.style.display = 'none';
                overlay.style.opacity = '1';
                b[timerKey] = null;
            }, 140);
        };

        b.showOverlay = function (overlay, timerKey) {
            if (!overlay) return;
            if (b[timerKey]) {
                clearTimeout(b[timerKey]);
                b[timerKey] = null;
            }
            overlay.style.opacity = '1';
            overlay.style.pointerEvents = 'auto';
            overlay.style.display = 'flex';
        };

        document.addEventListener('touchstart', function () {
            b.lastInputWasTouch = true;
            b.lastTouchTime = Date.now();
        }, { capture: true, passive: true });

        document.addEventListener('mousedown', function () {
            if (Date.now() - b.lastTouchTime > 600) {
                b.lastInputWasTouch = false;
            }
        }, { capture: true, passive: true });
    },

    WebGLBridge_IsMobileOrTouch: function () {
        var b = window.__tcBridge;
        if (b && b.lastInputWasTouch) {
            return 1;
        }
        var ua = (typeof navigator !== 'undefined' && navigator.userAgent) ? navigator.userAgent : '';
        if (/Android|webOS|iPhone|iPad|iPod|BlackBerry|IEMobile|Opera Mini|Mobile/i.test(ua)) {
            return 1;
        }
        if (typeof navigator !== 'undefined' && navigator.maxTouchPoints && navigator.maxTouchPoints > 1 && /Macintosh/i.test(ua)) {
            return 1;
        }
        if (typeof window !== 'undefined' && window.matchMedia) {
            try {
                if (window.matchMedia('(pointer: coarse)').matches) {
                    return 1;
                }
            } catch (e) {}
        }
        return 0;
    },

    WebGLBridge_OpenPhotoPicker__deps: ['WebGLBridge_Init'],
    WebGLBridge_OpenPhotoPicker: function (goNamePtr, onSuccessPtr, onCancelPtr) {
        var goName = UTF8ToString(goNamePtr);
        var onSuccess = UTF8ToString(onSuccessPtr);
        var onCancel = UTF8ToString(onCancelPtr);

        if (!window.__tcBridge || !window.__tcBridge.initialized) {
            _WebGLBridge_Init();
        }
        var b = window.__tcBridge;
        b.photoGo = goName;
        b.photoOnSuccess = onSuccess;
        b.photoOnCancel = onCancel;

        if (!b.photoOverlay) {
            var overlay = document.createElement('div');
            overlay.id = 'tc-photo-overlay';
            overlay.style.cssText = 'position:fixed;inset:0;z-index:2147483647;background:rgba(20,26,20,0.55);display:none;align-items:center;justify-content:center;padding:16px;box-sizing:border-box;font-family:-apple-system,BlinkMacSystemFont,"Segoe UI",Roboto,sans-serif;';

            var card = document.createElement('div');
            card.style.cssText = 'width:100%;max-width:340px;background:#F7F5F0;border:2px solid #44A348;border-radius:16px;padding:18px;box-sizing:border-box;box-shadow:0 12px 32px rgba(0,0,0,0.28);text-align:center;color:#1F1E1A;';

            var title = document.createElement('div');
            title.textContent = 'Tambah Gambar';
            title.style.cssText = 'font-size:18px;font-weight:700;margin-bottom:6px;color:#1F1E1A;';

            var subtitle = document.createElement('div');
            subtitle.textContent = 'Pilih foto dari galeri atau kamera';
            subtitle.style.cssText = 'font-size:13px;color:#666258;margin-bottom:14px;';

            var pickBtn = document.createElement('div');
            pickBtn.style.cssText = 'position:relative;overflow:hidden;background:#44A348;color:#FFFFFF;border-radius:12px;padding:13px 16px;font-size:15px;font-weight:700;cursor:pointer;user-select:none;-webkit-user-select:none;';
            pickBtn.appendChild(document.createTextNode('Pilih Gambar'));

            var fileInput = document.createElement('input');
            fileInput.id = 'tc-photo-input';
            fileInput.type = 'file';
            fileInput.accept = 'image/*';
            fileInput.style.cssText = 'position:absolute;inset:0;width:100%;height:100%;opacity:0;cursor:pointer;margin:0;padding:0;font-size:100px;';
            pickBtn.appendChild(fileInput);

            var statusEl = document.createElement('div');
            statusEl.id = 'tc-photo-status';
            statusEl.style.cssText = 'font-size:12px;color:#A63D1F;min-height:18px;margin-top:10px;margin-bottom:6px;';

            var cancelBtn = document.createElement('button');
            cancelBtn.type = 'button';
            cancelBtn.textContent = 'Batal';
            cancelBtn.style.cssText = 'width:100%;background:#EAE6DC;color:#3E3B34;border:none;border-radius:10px;padding:11px 14px;font-size:14px;font-weight:600;cursor:pointer;';

            card.appendChild(title);
            card.appendChild(subtitle);
            card.appendChild(pickBtn);
            card.appendChild(statusEl);
            card.appendChild(cancelBtn);
            overlay.appendChild(card);
            document.body.appendChild(overlay);

            b.stopCanvasLeak(overlay);

            var finishCancel = function () {
                statusEl.textContent = '';
                b.hideOverlaySafely(overlay, 'photoHideTimer');
                b.sendToUnity(b.photoGo, b.photoOnCancel, '');
            };

            overlay.addEventListener('click', function (e) {
                if (e.target === overlay) {
                    finishCancel();
                }
            }, false);

            cancelBtn.addEventListener('click', function (e) {
                e.stopPropagation();
                finishCancel();
            }, false);

            fileInput.addEventListener('cancel', function () {
                finishCancel();
            }, false);

            fileInput.addEventListener('change', function () {
                if (!fileInput.files || fileInput.files.length === 0) {
                    return;
                }
                var file = fileInput.files[0];
                statusEl.style.color = '#4B5E4B';
                statusEl.textContent = 'Memproses foto...';

                var reader = new FileReader();
                reader.onerror = function () {
                    statusEl.style.color = '#A63D1F';
                    statusEl.textContent = 'Gagal membaca gambar. Gunakan JPG/PNG.';
                };
                reader.onload = function (ev) {
                    var img = new Image();
                    img.onerror = function () {
                        statusEl.style.color = '#A63D1F';
                        statusEl.textContent = 'Gagal membaca gambar. Gunakan JPG/PNG.';
                    };
                    img.onload = function () {
                        try {
                            var w = img.naturalWidth || img.width || 256;
                            var h = img.naturalHeight || img.height || 256;
                            var maxDim = 512;
                            var scale = Math.min(1, maxDim / Math.max(w, h));
                            var outW = Math.max(1, Math.round(w * scale));
                            var outH = Math.max(1, Math.round(h * scale));

                            var canvas = document.createElement('canvas');
                            canvas.width = outW;
                            canvas.height = outH;
                            var ctx = canvas.getContext('2d');
                            ctx.fillStyle = '#FFFFFF';
                            ctx.fillRect(0, 0, outW, outH);
                            ctx.drawImage(img, 0, 0, outW, outH);

                            var dataUrl = canvas.toDataURL('image/jpeg', 0.82);
                            var commaIdx = dataUrl.indexOf(',');
                            var base64 = commaIdx >= 0 ? dataUrl.substring(commaIdx + 1) : dataUrl;

                            statusEl.textContent = '';
                            b.hideOverlaySafely(overlay, 'photoHideTimer');
                            b.sendToUnity(b.photoGo, b.photoOnSuccess, base64);
                        } catch (err) {
                            statusEl.style.color = '#A63D1F';
                            statusEl.textContent = 'Gagal membaca gambar. Gunakan JPG/PNG.';
                        }
                    };
                    img.src = ev.target.result;
                };
                reader.readAsDataURL(file);
            }, false);

            b.photoOverlay = overlay;
            b.photoInput = fileInput;
            b.photoStatus = statusEl;
        }

        b.photoStatus.textContent = '';
        b.photoInput.value = '';
        b.showOverlay(b.photoOverlay, 'photoHideTimer');

        try {
            b.photoInput.click();
        } catch (e) {}
    },

    WebGLBridge_OpenTextInput__deps: ['WebGLBridge_Init'],
    WebGLBridge_OpenTextInput: function (goNamePtr, onChangePtr, onCommitPtr, onCancelPtr, labelPtr, initialTextPtr, placeholderPtr, multiline) {
        var goName = UTF8ToString(goNamePtr);
        var onChange = UTF8ToString(onChangePtr);
        var onCommit = UTF8ToString(onCommitPtr);
        var onCancel = UTF8ToString(onCancelPtr);
        var labelText = UTF8ToString(labelPtr);
        var initialText = UTF8ToString(initialTextPtr);
        var placeholderText = UTF8ToString(placeholderPtr);
        var isMultiline = (multiline !== 0);

        if (!window.__tcBridge || !window.__tcBridge.initialized) {
            _WebGLBridge_Init();
        }
        var b = window.__tcBridge;
        b.inputGo = goName;
        b.inputOnChange = onChange;
        b.inputOnCommit = onCommit;
        b.inputOnCancel = onCancel;
        b.inputIsMultiline = isMultiline;

        if (!b.textOverlay) {
            var overlay = document.createElement('div');
            overlay.id = 'tc-input-overlay';
            overlay.style.cssText = 'position:fixed;inset:0;z-index:2147483647;background:rgba(20,26,20,0.48);display:none;align-items:flex-start;justify-content:center;padding:14px;box-sizing:border-box;font-family:-apple-system,BlinkMacSystemFont,"Segoe UI",Roboto,sans-serif;';

            var card = document.createElement('div');
            card.style.cssText = 'width:100%;max-width:420px;background:#F7F5F0;border:2px solid #44A348;border-radius:16px;padding:16px;box-sizing:border-box;box-shadow:0 12px 32px rgba(0,0,0,0.28);color:#1F1E1A;';

            var labelEl = document.createElement('div');
            labelEl.id = 'tc-input-label';
            labelEl.style.cssText = 'font-size:15px;font-weight:700;color:#1F1E1A;margin-bottom:8px;';

            var fieldSlot = document.createElement('div');
            fieldSlot.style.cssText = 'width:100%;margin-bottom:12px;';

            var btnRow = document.createElement('div');
            btnRow.style.cssText = 'display:flex;gap:10px;justify-content:flex-end;';

            var cancelBtn = document.createElement('button');
            cancelBtn.type = 'button';
            cancelBtn.textContent = 'Batal';
            cancelBtn.style.cssText = 'flex:1;background:#EAE6DC;color:#3E3B34;border:none;border-radius:10px;padding:11px 14px;font-size:15px;font-weight:600;cursor:pointer;';

            var doneBtn = document.createElement('button');
            doneBtn.type = 'button';
            doneBtn.textContent = 'Selesai';
            doneBtn.style.cssText = 'flex:1.4;background:#44A348;color:#FFFFFF;border:none;border-radius:10px;padding:11px 14px;font-size:15px;font-weight:700;cursor:pointer;';

            btnRow.appendChild(cancelBtn);
            btnRow.appendChild(doneBtn);
            card.appendChild(labelEl);
            card.appendChild(fieldSlot);
            card.appendChild(btnRow);
            overlay.appendChild(card);
            document.body.appendChild(overlay);

            b.stopCanvasLeak(overlay);

            var stopKeyEvents = function (el) {
                var kEvents = ['keydown', 'keyup', 'keypress'];
                for (var i = 0; i < kEvents.length; i++) {
                    el.addEventListener(kEvents[i], function (e) {
                        e.stopPropagation();
                    }, false);
                }
            };
            stopKeyEvents(overlay);

            b.commitTextOverlay = function () {
                var curField = b.activeHtmlField;
                var val = curField ? curField.value : '';
                if (curField && typeof curField.blur === 'function') {
                    curField.blur();
                }
                b.hideOverlaySafely(overlay, 'inputHideTimer');
                b.sendToUnity(b.inputGo, b.inputOnCommit, val);
            };

            b.cancelTextOverlay = function () {
                var curField = b.activeHtmlField;
                if (curField && typeof curField.blur === 'function') {
                    curField.blur();
                }
                b.hideOverlaySafely(overlay, 'inputHideTimer');
                b.sendToUnity(b.inputGo, b.inputOnCancel, '');
            };

            overlay.addEventListener('click', function (e) {
                if (e.target === overlay) {
                    b.cancelTextOverlay();
                }
            }, false);

            cancelBtn.addEventListener('click', function (e) {
                e.stopPropagation();
                b.cancelTextOverlay();
            }, false);

            doneBtn.addEventListener('click', function (e) {
                e.stopPropagation();
                b.commitTextOverlay();
            }, false);

            b.textOverlay = overlay;
            b.textLabelEl = labelEl;
            b.textFieldSlot = fieldSlot;
        }

        b.textLabelEl.textContent = labelText || 'Masukkan Teks';

        var existing = b.activeHtmlField;
        var expectedTag = isMultiline ? 'TEXTAREA' : 'INPUT';
        if (!existing || existing.tagName !== expectedTag) {
            b.textFieldSlot.innerHTML = '';
            var field = document.createElement(isMultiline ? 'textarea' : 'input');
            field.id = 'tc-text-field';
            if (!isMultiline) {
                field.type = 'text';
            } else {
                field.rows = 3;
            }
            field.style.cssText = 'width:100%;box-sizing:border-box;font-size:16px;line-height:1.4;padding:11px 12px;border:1.5px solid #C9C3B4;border-radius:10px;background:#FFFFFF;color:#1F1E1A;outline:none;font-family:inherit;resize:vertical;';

            var kList = ['keydown', 'keyup', 'keypress'];
            for (var k = 0; k < kList.length; k++) {
                field.addEventListener(kList[k], function (e) {
                    e.stopPropagation();
                }, false);
            }

            field.addEventListener('input', function () {
                b.sendToUnity(b.inputGo, b.inputOnChange, field.value);
            }, false);

            field.addEventListener('keydown', function (e) {
                e.stopPropagation();
                var key = e.key || e.code;
                if (key === 'Escape' || e.keyCode === 27) {
                    e.preventDefault();
                    b.cancelTextOverlay();
                    return;
                }
                if (!b.inputIsMultiline && (key === 'Enter' || e.keyCode === 13)) {
                    e.preventDefault();
                    b.commitTextOverlay();
                }
            }, false);

            b.textFieldSlot.appendChild(field);
            b.activeHtmlField = field;
        }

        var activeField = b.activeHtmlField;
        activeField.placeholder = placeholderText || '';
        activeField.value = initialText || '';

        b.showOverlay(b.textOverlay, 'inputHideTimer');

        try {
            activeField.focus();
            var endPos = activeField.value.length;
            if (typeof activeField.setSelectionRange === 'function') {
                activeField.setSelectionRange(endPos, endPos);
            }
        } catch (e) {}
    },

    WebGLBridge_CloseTextInput: function () {
        var b = window.__tcBridge;
        if (!b || !b.textOverlay) {
            return;
        }
        if (b.activeHtmlField && typeof b.activeHtmlField.blur === 'function') {
            try { b.activeHtmlField.blur(); } catch (e) {}
        }
        b.hideOverlaySafely(b.textOverlay, 'inputHideTimer');
    }
};

mergeInto(LibraryManager.library, LibraryTanamCepatWebGLBridge);
