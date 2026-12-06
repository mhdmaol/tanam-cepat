using System;
using System.Collections.Generic;
using System.IO;
using TanamCepat.Models;
using UnityEngine;

namespace TanamCepat.Services
{
    public class AppDataStore
    {
        private const string WebGlSaveKey = "TanamCepat_SaveJson";
        private readonly string _savePath;
        public TanamCepatSaveData Data { get; private set; }
        public List<VideoTutorialItem> VideoPlaylist { get; }

        public AppDataStore()
        {
            _savePath = Path.Combine(Application.persistentDataPath, "tanam_cepat_data.json");
            VideoPlaylist = BuildVideoPlaylist();
            LoadOrCreateDefault();
        }

        public void LoadOrCreateDefault()
        {
#if UNITY_WEBGL && !UNITY_EDITOR
            string webJson = PlayerPrefs.GetString(WebGlSaveKey, string.Empty);
            if (!string.IsNullOrEmpty(webJson))
            {
                try
                {
                    var loaded = JsonUtility.FromJson<TanamCepatSaveData>(webJson);
                    if (loaded != null && loaded.plants != null && loaded.seeds != null && loaded.schedules != null)
                    {
                        NormalizeLoadedDates(loaded);
                        Data = loaded;
                        return;
                    }
                }
                catch (Exception ex)
                {
                    Debug.LogWarning($"[AppDataStore] Failed reading WebGL save data, resetting defaults: {ex.Message}");
                }
            }
#else
            if (File.Exists(_savePath))
            {
                try
                {
                    string json = File.ReadAllText(_savePath);
                    var loaded = JsonUtility.FromJson<TanamCepatSaveData>(json);
                    if (loaded != null && loaded.plants != null && loaded.seeds != null && loaded.schedules != null)
                    {
                        NormalizeLoadedDates(loaded);
                        Data = loaded;
                        return;
                    }
                }
                catch (Exception ex)
                {
                    Debug.LogWarning($"[AppDataStore] Failed reading save file, resetting defaults: {ex.Message}");
                }
            }
#endif

            Data = CreateDefaultSaveData();
        }

        private static void NormalizeLoadedDates(TanamCepatSaveData loaded)
        {
            string todayIso = DateTime.Today.ToString("yyyy-MM-dd");
            foreach (var s in loaded.seeds)
            {
                if (string.IsNullOrEmpty(s.recordedDateIso))
                    s.recordedDateIso = todayIso;
            }
            foreach (var sc in loaded.schedules)
            {
                if (string.IsNullOrEmpty(sc.scheduleDateIso))
                    sc.scheduleDateIso = todayIso;
            }
        }

        public void Save()
        {
            try
            {
                string json = JsonUtility.ToJson(Data, true);
#if UNITY_WEBGL && !UNITY_EDITOR
                PlayerPrefs.SetString(WebGlSaveKey, json);
                PlayerPrefs.Save();
#else
                string dir = Path.GetDirectoryName(_savePath);
                if (!string.IsNullOrEmpty(dir) && !Directory.Exists(dir))
                    Directory.CreateDirectory(dir);

                File.WriteAllText(_savePath, json);
#endif
            }
            catch (Exception ex)
            {
                Debug.LogError($"[AppDataStore] Failed saving data: {ex.Message}");
            }
        }

        private int _wateredStepOffset;

        public bool IsWateredToday()
        {
            return Data != null && Data.lastWateredDateIso == DateTime.Today.ToString("yyyy-MM-dd");
        }

        public void ToggleWateredToday()
        {
            if (IsWateredToday())
                Data.lastWateredDateIso = "";
            else
                Data.lastWateredDateIso = DateTime.Today.ToString("yyyy-MM-dd");

            Save();
        }

        public void MarkCurrentScheduleWatered()
        {
            if (Data == null)
                return;

            Data.lastWateredDateIso = DateTime.Today.ToString("yyyy-MM-dd");
            Data.useDefaultNextWatering = false;
            _wateredStepOffset++;
            Save();
        }

        public void ResetWateredRotation()
        {
            _wateredStepOffset = 0;
        }

        public string GetNextWateringLabel()
        {
            if (Data.useDefaultNextWatering)
                return "17:00 WIB";

            var enabled = new List<ScheduleRecord>();
            foreach (var s in Data.schedules)
            {
                if (s.isEnabled)
                    enabled.Add(s);
            }

            if (enabled.Count == 0)
                return "--:-- WIB";

            enabled.Sort((a, b) => (a.hour * 60 + a.minute).CompareTo(b.hour * 60 + b.minute));

            DateTime now = DateTime.Now;
            int nowMinutes = now.Hour * 60 + now.Minute;

            int baseIndex = 0;
            for (int i = 0; i < enabled.Count; i++)
            {
                int targetMinutes = enabled[i].hour * 60 + enabled[i].minute;
                if (targetMinutes >= nowMinutes)
                {
                    baseIndex = i;
                    break;
                }
            }

            int index = (baseIndex + _wateredStepOffset) % enabled.Count;
            if (index < 0)
                index += enabled.Count;

            return enabled[index].timeLabel;
        }

        public static TanamCepatSaveData CreateDefaultSaveData()
        {
            var data = new TanamCepatSaveData
            {
                useDefaultNextWatering = true,
                lastWateredDateIso = ""
            };

            data.plants.Add(new PlantRecord
            {
                id = "plant_jagung",
                name = "Jagung",
                plantedDateIso = DateTime.Today.AddDays(-2).ToString("yyyy-MM-dd"),
                statusText = "Aktif",
                subtitleNote = "Dipantau rutin • Sehat",
                description = "Media tanah gembur campur kompos, disiram rutin setiap pagi dan sore.",
                isActive = true,
                photoPath = ""
            });

            data.plants.Add(new PlantRecord
            {
                id = "plant_blewah",
                name = "Blewah",
                plantedDateIso = DateTime.Today.AddDays(-1).ToString("yyyy-MM-dd"),
                statusText = "Aktif",
                subtitleNote = "Dipantau rutin • Tunas baru",
                description = "Tunas baru mulai muncul, cukup sinar matahari pagi di pot berdrainase baik.",
                isActive = true,
                photoPath = ""
            });

            string todayIso = DateTime.Today.ToString("yyyy-MM-dd");

            data.seeds.Add(new SeedRecord
            {
                id = "seed_jagung",
                name = "Benih Jagung",
                quantity = 150,
                description = "Benih jagung manis hibrida simpan di wadah kering dan sejuk.",
                recordedDateIso = todayIso,
                photoPath = ""
            });

            data.seeds.Add(new SeedRecord
            {
                id = "seed_cabai",
                name = "Benih Cabai",
                quantity = 10,
                description = "Benih cabai rawit unggul, stok menipis dan perlu restock.",
                recordedDateIso = todayIso,
                photoPath = ""
            });

            data.seeds.Add(new SeedRecord
            {
                id = "seed_padi",
                name = "Benih Padi",
                quantity = 140,
                description = "Benih padi varietas tahan hama siap semai.",
                recordedDateIso = todayIso,
                photoPath = ""
            });

            data.schedules.Add(new ScheduleRecord
            {
                id = "sched_pagi",
                name = "Pagi",
                timeLabel = "07:00 WIB",
                hour = 7,
                minute = 0,
                repeatRule = "Setiap hari",
                description = "Penyiraman rutin pagi sebelum matahari terik.",
                scheduleDateIso = todayIso,
                isEnabled = true,
                isNight = false
            });

            data.schedules.Add(new ScheduleRecord
            {
                id = "sched_malam",
                name = "Malam",
                timeLabel = "20:00 WIB",
                hour = 20,
                minute = 0,
                repeatRule = "Setiap hari",
                description = "Penyiraman tambahan malam hari saat cuaca panas.",
                scheduleDateIso = todayIso,
                isEnabled = false,
                isNight = true
            });

            return data;
        }

        private static List<VideoTutorialItem> BuildVideoPlaylist()
        {
            return new List<VideoTutorialItem>
            {
                new VideoTutorialItem
                {
                    id = "vid_1",
                    title = "Video Tutorial Edukasi Berkebun",
                    description = "Pelajari langkah dasar menyiapkan media tanam, teknik penyiraman rutin, serta perawatan harian agar tanaman tumbuh subur dan cepat panen.",
                    durationSeconds = 99f,
                    durationLabel = "01:39",
                    levelLabel = "Pemula",
                    initialTimeSeconds = 0f
                }
            };
        }
    }
}
