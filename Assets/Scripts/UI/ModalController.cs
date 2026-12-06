using System;
using System.Globalization;
using System.Text.RegularExpressions;
using TanamCepat.Models;
using TanamCepat.Services;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace TanamCepat.UI
{
    public class ModalController : MonoBehaviour
    {
        private enum DetailKind
        {
            None,
            Plant,
            Seed,
            Schedule
        }

        public GameObject overlayRoot;
        public Button scrimCloseButton;

        public Sprite inputNormalSprite;
        public Sprite inputErrorSprite;
        public Sprite chipActiveSprite;
        public Sprite chipInactiveSprite;

        [Header("Modal - Tambah Tanaman Baru")]
        public GameObject plantModalPanel;
        public Button plantCloseButton;
        public TMP_InputField plantNameInput;
        public Image plantNameBoxBg;
        public TMP_InputField plantDateInput;
        public Image plantDateBoxBg;
        public Button plantCalendarButton;
        public TMP_InputField plantDescriptionInput;
        public Button plantDropzoneButton;
        public TMP_Text plantDropzoneLabel;
        public GameObject plantDropzoneIconObj;
        public Image plantDropzonePreview;
        public Button plantSubmitButton;

        [Header("Modal - Tambah Benih")]
        public GameObject seedModalPanel;
        public Button seedCloseButton;
        public TMP_InputField seedNameInput;
        public Image seedNameBoxBg;
        public TMP_InputField seedQtyInput;
        public Image seedQtyBoxBg;
        public TMP_InputField seedDescriptionInput;
        public Button seedDropzoneButton;
        public TMP_Text seedDropzoneLabel;
        public GameObject seedDropzoneIconObj;
        public Image seedDropzonePreview;
        public Button seedSubmitButton;

        [Header("Modal - Tambah Jadwal")]
        public GameObject scheduleModalPanel;
        public Button scheduleCloseButton;
        public TMP_InputField scheduleNameInput;
        public Image scheduleNameBoxBg;
        public TMP_InputField scheduleTimeInput;
        public Image scheduleTimeBoxBg;
        public Button scheduleClockButton;
        public TMP_InputField scheduleDescriptionInput;
        public Button repeatSetiapHariBtn;
        public Image repeatSetiapHariBg;
        public TMP_Text repeatSetiapHariText;
        public Button repeatDuaHariBtn;
        public Image repeatDuaHariBg;
        public TMP_Text repeatDuaHariText;
        public Button repeatMingguanBtn;
        public Image repeatMingguanBg;
        public TMP_Text repeatMingguanText;
        public Button scheduleSubmitButton;

        [Header("Modal - Detail Item")]
        public GameObject detailModalPanel;
        public TMP_Text detailTitleText;
        public TMP_Text detailMetaText;
        public Button detailCloseButton;
        public TMP_InputField detailDescriptionInput;
        public TMP_Text detailDateLabelText;
        public TMP_InputField detailDateInput;
        public Image detailDateBoxBg;
        public Button detailCalendarButton;
        public GameObject detailExtraFieldObj;
        public TMP_Text detailExtraLabelText;
        public TMP_InputField detailExtraInput;
        public Image detailExtraBoxBg;
        public Button detailExtraClockButton;
        public Button detailDeleteButton;
        public Button detailSaveButton;

        private AppDataStore _store;
        private PlantScreenController _plantScreen;
        private SeedScreenController _seedScreen;
        private ReminderScreenController _reminderScreen;

        private string _pendingPlantPhoto = "";
        private string _pendingSeedPhoto = "";
        private string _selectedRepeat = "Setiap hari";
        private int _clockCycleIndex = 2;
        private int _detailClockCycleIndex = 0;

        private DetailKind _activeDetailKind = DetailKind.None;
        private PlantRecord _editingPlant;
        private SeedRecord _editingSeed;
        private ScheduleRecord _editingSchedule;

        private static readonly string[] ClockPresets = { "07:00 WIB", "12:00 WIB", "17:00 WIB", "20:00 WIB" };
        private bool _wired;

        public void Initialize(
            AppDataStore store,
            PlantScreenController plantScreen,
            SeedScreenController seedScreen,
            ReminderScreenController reminderScreen)
        {
            _store = store;
            _plantScreen = plantScreen;
            _seedScreen = seedScreen;
            _reminderScreen = reminderScreen;

            if (!_wired)
            {
                _wired = true;
                WebGLNativeBridge.EnsureInitialized();
                AttachMobileInputAdapters();

                if (scrimCloseButton != null)
                    scrimCloseButton.onClick.AddListener(CloseAll);

                if (plantCloseButton != null)
                    plantCloseButton.onClick.AddListener(CloseAll);
                if (plantCalendarButton != null)
                    plantCalendarButton.onClick.AddListener(FillTodayDate);
                if (plantDropzoneButton != null)
                    plantDropzoneButton.onClick.AddListener(PickPlantModalPhoto);
                if (plantSubmitButton != null)
                    plantSubmitButton.onClick.AddListener(SubmitPlant);

                if (seedCloseButton != null)
                    seedCloseButton.onClick.AddListener(CloseAll);
                if (seedDropzoneButton != null)
                    seedDropzoneButton.onClick.AddListener(PickSeedModalPhoto);
                if (seedSubmitButton != null)
                    seedSubmitButton.onClick.AddListener(SubmitSeed);

                if (scheduleCloseButton != null)
                    scheduleCloseButton.onClick.AddListener(CloseAll);
                if (scheduleClockButton != null)
                    scheduleClockButton.onClick.AddListener(CycleScheduleClock);
                if (repeatSetiapHariBtn != null)
                    repeatSetiapHariBtn.onClick.AddListener(() => SetRepeatOption("Setiap hari"));
                if (repeatDuaHariBtn != null)
                    repeatDuaHariBtn.onClick.AddListener(() => SetRepeatOption("2 Hari Sekali"));
                if (repeatMingguanBtn != null)
                    repeatMingguanBtn.onClick.AddListener(() => SetRepeatOption("Mingguan"));
                if (scheduleSubmitButton != null)
                    scheduleSubmitButton.onClick.AddListener(SubmitSchedule);

                if (detailCloseButton != null)
                    detailCloseButton.onClick.AddListener(CloseAll);
                if (detailCalendarButton != null)
                    detailCalendarButton.onClick.AddListener(FillDetailTodayDate);
                if (detailExtraClockButton != null)
                    detailExtraClockButton.onClick.AddListener(CycleDetailClock);
                if (detailSaveButton != null)
                    detailSaveButton.onClick.AddListener(SaveDetailChanges);
                if (detailDeleteButton != null)
                    detailDeleteButton.onClick.AddListener(DeleteCurrentDetailItem);
            }

            CloseAll();
        }

        private void AttachMobileInputAdapters()
        {
            TMP_InputField[] fields =
            {
                plantNameInput,
                plantDateInput,
                plantDescriptionInput,
                seedNameInput,
                seedQtyInput,
                seedDescriptionInput,
                scheduleNameInput,
                scheduleTimeInput,
                scheduleDescriptionInput,
                detailDescriptionInput,
                detailDateInput,
                detailExtraInput
            };

            foreach (TMP_InputField field in fields)
                WebGLMobileInputAdapter.Attach(field);
        }

        public void CloseAll()
        {
            WebGLNativeBridge.CloseTextInput();
            _activeDetailKind = DetailKind.None;
            _editingPlant = null;
            _editingSeed = null;
            _editingSchedule = null;

            if (plantModalPanel != null) plantModalPanel.SetActive(false);
            if (seedModalPanel != null) seedModalPanel.SetActive(false);
            if (scheduleModalPanel != null) scheduleModalPanel.SetActive(false);
            if (detailModalPanel != null) detailModalPanel.SetActive(false);
            if (overlayRoot != null) overlayRoot.SetActive(false);
        }

        public void OpenAddPlant()
        {
            _pendingPlantPhoto = "";
            if (plantNameInput != null) plantNameInput.text = "";
            if (plantDateInput != null) plantDateInput.text = "";
            if (plantDescriptionInput != null) plantDescriptionInput.text = "";
            SetInputValid(plantNameBoxBg, true);
            SetInputValid(plantDateBoxBg, true);
            ResetDropzone(plantDropzoneLabel, plantDropzoneIconObj, plantDropzonePreview);

            ShowOnlyModal(plantModalPanel);
        }

        public void OpenAddSeed()
        {
            _pendingSeedPhoto = "";
            if (seedNameInput != null) seedNameInput.text = "";
            if (seedQtyInput != null) seedQtyInput.text = "";
            if (seedDescriptionInput != null) seedDescriptionInput.text = "";
            SetInputValid(seedNameBoxBg, true);
            SetInputValid(seedQtyBoxBg, true);
            ResetDropzone(seedDropzoneLabel, seedDropzoneIconObj, seedDropzonePreview);

            ShowOnlyModal(seedModalPanel);
        }

        public void OpenAddSchedule()
        {
            if (scheduleNameInput != null) scheduleNameInput.text = "";
            if (scheduleTimeInput != null) scheduleTimeInput.text = "";
            if (scheduleDescriptionInput != null) scheduleDescriptionInput.text = "";
            SetInputValid(scheduleNameBoxBg, true);
            SetInputValid(scheduleTimeBoxBg, true);
            _clockCycleIndex = 2; // 17:00 WIB next cycle
            SetRepeatOption("Setiap hari");

            ShowOnlyModal(scheduleModalPanel);
        }

        public void OpenPlantDetail(PlantRecord plant)
        {
            if (plant == null) return;
            _activeDetailKind = DetailKind.Plant;
            _editingPlant = plant;
            _editingSeed = null;
            _editingSchedule = null;

            if (detailTitleText != null) detailTitleText.text = plant.name;
            if (detailMetaText != null)
            {
                string st = string.IsNullOrEmpty(plant.statusText) ? "Aktif" : plant.statusText;
                detailMetaText.text = $"Tanaman • Hari ke-{plant.GetDayNumber()} • {st}";
            }
            if (detailDescriptionInput != null) detailDescriptionInput.text = plant.description ?? "";
            if (detailDateLabelText != null) detailDateLabelText.text = "Tanggal Tanam";
            if (detailDateInput != null) detailDateInput.text = plant.GetFormattedDate();
            SetInputValid(detailDateBoxBg, true);

            if (detailExtraFieldObj != null) detailExtraFieldObj.SetActive(false);

            ShowOnlyModal(detailModalPanel);
        }

        public void OpenSeedDetail(SeedRecord seed)
        {
            if (seed == null) return;
            _activeDetailKind = DetailKind.Seed;
            _editingPlant = null;
            _editingSeed = seed;
            _editingSchedule = null;

            if (detailTitleText != null) detailTitleText.text = seed.name;
            if (detailMetaText != null)
            {
                string stok = seed.IsLowStock ? "Stok menipis" : "Stok aman";
                detailMetaText.text = $"Benih • {seed.quantity} Butir • {stok}";
            }
            if (detailDescriptionInput != null) detailDescriptionInput.text = seed.description ?? "";
            if (detailDateLabelText != null) detailDateLabelText.text = "Tanggal Dicatat";
            if (detailDateInput != null) detailDateInput.text = seed.GetFormattedDate();
            SetInputValid(detailDateBoxBg, true);

            if (detailExtraFieldObj != null) detailExtraFieldObj.SetActive(true);
            if (detailExtraLabelText != null) detailExtraLabelText.text = "Jumlah Benih";
            if (detailExtraInput != null) detailExtraInput.text = $"{seed.quantity} Butir";
            SetInputValid(detailExtraBoxBg, true);
            if (detailExtraClockButton != null) detailExtraClockButton.gameObject.SetActive(false);

            ShowOnlyModal(detailModalPanel);
        }

        public void OpenScheduleDetail(ScheduleRecord sched)
        {
            if (sched == null) return;
            _activeDetailKind = DetailKind.Schedule;
            _editingPlant = null;
            _editingSeed = null;
            _editingSchedule = sched;

            if (detailTitleText != null) detailTitleText.text = sched.name;
            if (detailMetaText != null)
                detailMetaText.text = $"Jadwal • {sched.timeLabel} • {sched.repeatRule}";
            if (detailDescriptionInput != null) detailDescriptionInput.text = sched.description ?? "";
            if (detailDateLabelText != null) detailDateLabelText.text = "Tanggal Jadwal";
            if (detailDateInput != null) detailDateInput.text = sched.GetFormattedDate();
            SetInputValid(detailDateBoxBg, true);

            if (detailExtraFieldObj != null) detailExtraFieldObj.SetActive(true);
            if (detailExtraLabelText != null) detailExtraLabelText.text = "Waktu Siram";
            if (detailExtraInput != null) detailExtraInput.text = sched.timeLabel;
            SetInputValid(detailExtraBoxBg, true);
            if (detailExtraClockButton != null) detailExtraClockButton.gameObject.SetActive(true);
            _detailClockCycleIndex = 0;

            ShowOnlyModal(detailModalPanel);
        }

        private void ShowOnlyModal(GameObject target)
        {
            if (overlayRoot != null) overlayRoot.SetActive(true);
            if (plantModalPanel != null) plantModalPanel.SetActive(plantModalPanel == target);
            if (seedModalPanel != null) seedModalPanel.SetActive(seedModalPanel == target);
            if (scheduleModalPanel != null) scheduleModalPanel.SetActive(scheduleModalPanel == target);
            if (detailModalPanel != null) detailModalPanel.SetActive(detailModalPanel == target);

            if (target != null)
            {
                Canvas.ForceUpdateCanvases();
                LayoutRebuilder.ForceRebuildLayoutImmediate(target.GetComponent<RectTransform>());
            }
        }

        private void FillTodayDate()
        {
            if (plantDateInput != null)
                plantDateInput.text = DateTime.Today.ToString("dd / MM / yyyy");
            SetInputValid(plantDateBoxBg, true);
        }

        private void FillDetailTodayDate()
        {
            if (detailDateInput != null)
                detailDateInput.text = DateTime.Today.ToString("dd / MM / yyyy");
            SetInputValid(detailDateBoxBg, true);
        }

        private void PickPlantModalPhoto()
        {
            PhotoPickerService.PickAndSavePhoto(path =>
            {
                _pendingPlantPhoto = path;
                ApplyDropzonePhoto(path, plantDropzoneLabel, plantDropzoneIconObj, plantDropzonePreview);
            });
        }

        private void PickSeedModalPhoto()
        {
            PhotoPickerService.PickAndSavePhoto(path =>
            {
                _pendingSeedPhoto = path;
                ApplyDropzonePhoto(path, seedDropzoneLabel, seedDropzoneIconObj, seedDropzonePreview);
            });
        }

        private static void ResetDropzone(TMP_Text label, GameObject iconObj, Image preview)
        {
            if (label != null) label.text = "Ketuk untuk unggah foto";
            if (iconObj != null) iconObj.SetActive(true);
            if (preview != null)
            {
                preview.sprite = null;
                preview.gameObject.SetActive(false);
            }
        }

        private static void ApplyDropzonePhoto(string path, TMP_Text label, GameObject iconObj, Image preview)
        {
            Sprite spr = PhotoPickerService.LoadSpriteFromPath(path);
            if (spr == null)
                return;

            if (label != null) label.text = "Foto dipilih ✓";
            if (iconObj != null) iconObj.SetActive(false);
            if (preview != null)
            {
                preview.sprite = spr;
                preview.preserveAspect = true;
                preview.gameObject.SetActive(true);
            }
        }

        public void SubmitPlant()
        {
            string name = plantNameInput != null ? plantNameInput.text.Trim() : "";
            if (string.IsNullOrEmpty(name))
            {
                SetInputValid(plantNameBoxBg, false);
                return;
            }
            SetInputValid(plantNameBoxBg, true);

            if (!TryParseUserDate(plantDateInput != null ? plantDateInput.text : "", out DateTime plantedDate))
            {
                SetInputValid(plantDateBoxBg, false);
                return;
            }
            SetInputValid(plantDateBoxBg, true);

            string desc = plantDescriptionInput != null ? plantDescriptionInput.text.Trim() : "";

            _store.Data.plants.Add(new PlantRecord
            {
                id = $"plant_{Guid.NewGuid():N}",
                name = name,
                plantedDateIso = plantedDate.ToString("yyyy-MM-dd"),
                statusText = "Aktif",
                subtitleNote = "Dipantau rutin • Baru dicatat",
                description = desc,
                isActive = true,
                photoPath = _pendingPlantPhoto
            });
            _store.Save();
            _plantScreen?.Refresh();
            CloseAll();
        }

        public void SubmitSeed()
        {
            string name = seedNameInput != null ? seedNameInput.text.Trim() : "";
            if (string.IsNullOrEmpty(name))
            {
                SetInputValid(seedNameBoxBg, false);
                return;
            }
            SetInputValid(seedNameBoxBg, true);

            string qtyRaw = seedQtyInput != null ? seedQtyInput.text.Trim() : "";
            var match = Regex.Match(qtyRaw, @"\d+");
            if (!match.Success || !int.TryParse(match.Value, out int qty) || qty <= 0)
            {
                SetInputValid(seedQtyBoxBg, false);
                return;
            }
            SetInputValid(seedQtyBoxBg, true);

            string desc = seedDescriptionInput != null ? seedDescriptionInput.text.Trim() : "";

            _store.Data.seeds.Add(new SeedRecord
            {
                id = $"seed_{Guid.NewGuid():N}",
                name = name,
                quantity = qty,
                description = desc,
                recordedDateIso = DateTime.Today.ToString("yyyy-MM-dd"),
                photoPath = _pendingSeedPhoto
            });
            _store.Save();
            _seedScreen?.Refresh();
            CloseAll();
        }

        private void CycleScheduleClock()
        {
            if (scheduleTimeInput != null)
                scheduleTimeInput.text = ClockPresets[_clockCycleIndex];
            _clockCycleIndex = (_clockCycleIndex + 1) % ClockPresets.Length;
            SetInputValid(scheduleTimeBoxBg, true);
        }

        private void CycleDetailClock()
        {
            if (detailExtraInput != null)
                detailExtraInput.text = ClockPresets[_detailClockCycleIndex];
            _detailClockCycleIndex = (_detailClockCycleIndex + 1) % ClockPresets.Length;
            SetInputValid(detailExtraBoxBg, true);
        }

        private void SetRepeatOption(string repeat)
        {
            _selectedRepeat = repeat;
            ApplyChipVisual(repeatSetiapHariBg, repeatSetiapHariText, repeat == "Setiap hari");
            ApplyChipVisual(repeatDuaHariBg, repeatDuaHariText, repeat == "2 Hari Sekali");
            ApplyChipVisual(repeatMingguanBg, repeatMingguanText, repeat == "Mingguan");
        }

        private void ApplyChipVisual(Image bg, TMP_Text txt, bool active)
        {
            if (bg != null)
            {
                bg.sprite = active ? chipActiveSprite : chipInactiveSprite;
                bg.color = active ? new Color32(0x1F, 0x1E, 0x1A, 0xFF) : Color.white;
            }
            if (txt != null)
            {
                txt.color = active ? Color.white : new Color32(0x66, 0x62, 0x58, 0xFF);
            }
        }

        public void SubmitSchedule()
        {
            string name = scheduleNameInput != null ? scheduleNameInput.text.Trim() : "";
            if (string.IsNullOrEmpty(name))
            {
                SetInputValid(scheduleNameBoxBg, false);
                return;
            }
            SetInputValid(scheduleNameBoxBg, true);

            string timeRaw = scheduleTimeInput != null ? scheduleTimeInput.text.Trim() : "";
            if (string.IsNullOrEmpty(timeRaw))
                timeRaw = "17:00 WIB";

            if (!TryParseTime(timeRaw, out int hour, out int minute))
            {
                SetInputValid(scheduleTimeBoxBg, false);
                return;
            }
            SetInputValid(scheduleTimeBoxBg, true);

            string desc = scheduleDescriptionInput != null ? scheduleDescriptionInput.text.Trim() : "";
            string formattedTime = $"{hour:00}:{minute:00} WIB";
            _store.Data.schedules.Add(new ScheduleRecord
            {
                id = $"sched_{Guid.NewGuid():N}",
                name = name,
                timeLabel = formattedTime,
                hour = hour,
                minute = minute,
                repeatRule = _selectedRepeat,
                description = desc,
                scheduleDateIso = DateTime.Today.ToString("yyyy-MM-dd"),
                isEnabled = true,
                isNight = hour >= 18 || hour < 5
            });
            _store.Data.useDefaultNextWatering = false;
            _store.Save();
            _reminderScreen?.Refresh();
            CloseAll();
        }

        public void SaveDetailChanges()
        {
            if (_activeDetailKind == DetailKind.None)
                return;

            string dateRaw = detailDateInput != null ? detailDateInput.text : "";
            if (!TryParseUserDate(dateRaw, out DateTime parsedDate))
            {
                SetInputValid(detailDateBoxBg, false);
                return;
            }
            SetInputValid(detailDateBoxBg, true);

            string desc = detailDescriptionInput != null ? detailDescriptionInput.text.Trim() : "";
            string dateIso = parsedDate.ToString("yyyy-MM-dd");

            switch (_activeDetailKind)
            {
                case DetailKind.Plant:
                    if (_editingPlant != null)
                    {
                        _editingPlant.description = desc;
                        _editingPlant.plantedDateIso = dateIso;
                        _store.Save();
                        _plantScreen?.Refresh();
                    }
                    break;

                case DetailKind.Seed:
                    if (_editingSeed != null)
                    {
                        string qtyRaw = detailExtraInput != null ? detailExtraInput.text.Trim() : "";
                        var match = Regex.Match(qtyRaw, @"\d+");
                        if (!match.Success || !int.TryParse(match.Value, out int qty) || qty <= 0)
                        {
                            SetInputValid(detailExtraBoxBg, false);
                            return;
                        }
                        SetInputValid(detailExtraBoxBg, true);

                        _editingSeed.description = desc;
                        _editingSeed.recordedDateIso = dateIso;
                        _editingSeed.quantity = qty;
                        _store.Save();
                        _seedScreen?.Refresh();
                    }
                    break;

                case DetailKind.Schedule:
                    if (_editingSchedule != null)
                    {
                        string timeRaw = detailExtraInput != null ? detailExtraInput.text.Trim() : "";
                        if (!TryParseTime(timeRaw, out int hour, out int minute))
                        {
                            SetInputValid(detailExtraBoxBg, false);
                            return;
                        }
                        SetInputValid(detailExtraBoxBg, true);

                        _editingSchedule.description = desc;
                        _editingSchedule.scheduleDateIso = dateIso;
                        _editingSchedule.hour = hour;
                        _editingSchedule.minute = minute;
                        _editingSchedule.timeLabel = $"{hour:00}:{minute:00} WIB";
                        _editingSchedule.isNight = hour >= 18 || hour < 5;
                        _store.Data.useDefaultNextWatering = false;
                        _store.Save();
                        _reminderScreen?.Refresh();
                    }
                    break;
            }

            CloseAll();
        }

        public void DeleteCurrentDetailItem()
        {
            switch (_activeDetailKind)
            {
                case DetailKind.Plant:
                    if (_editingPlant != null)
                    {
                        _store.Data.plants.Remove(_editingPlant);
                        _store.Save();
                        _plantScreen?.Refresh();
                    }
                    break;

                case DetailKind.Seed:
                    if (_editingSeed != null)
                    {
                        _store.Data.seeds.Remove(_editingSeed);
                        _store.Save();
                        _seedScreen?.Refresh();
                    }
                    break;

                case DetailKind.Schedule:
                    if (_editingSchedule != null)
                    {
                        _store.Data.schedules.Remove(_editingSchedule);
                        _store.Data.useDefaultNextWatering = false;
                        _store.Save();
                        _reminderScreen?.Refresh();
                    }
                    break;
            }

            CloseAll();
        }

        private static bool TryParseUserDate(string raw, out DateTime parsedDate)
        {
            string trimmed = string.IsNullOrEmpty(raw) ? "" : raw.Trim();
            if (string.IsNullOrEmpty(trimmed))
            {
                parsedDate = DateTime.Today;
                return true;
            }

            string compact = trimmed.Replace(" ", "");
            string[] formats = { "dd/MM/yyyy", "d/M/yyyy", "dd-MM-yyyy", "d-M-yyyy", "yyyy-MM-dd" };
            return DateTime.TryParseExact(
                compact,
                formats,
                CultureInfo.InvariantCulture,
                DateTimeStyles.None,
                out parsedDate);
        }

        private static bool TryParseTime(string raw, out int hour, out int minute)
        {
            hour = 0;
            minute = 0;
            if (string.IsNullOrEmpty(raw))
                return false;

            var match = Regex.Match(raw, @"(\d{1,2})[:.](\d{2})");
            if (!match.Success ||
                !int.TryParse(match.Groups[1].Value, out hour) ||
                !int.TryParse(match.Groups[2].Value, out minute) ||
                hour < 0 || hour > 23 || minute < 0 || minute > 59)
            {
                return false;
            }
            return true;
        }

        private void SetInputValid(Image boxBg, bool valid)
        {
            if (boxBg != null)
                boxBg.sprite = valid ? inputNormalSprite : inputErrorSprite;
        }
    }
}
