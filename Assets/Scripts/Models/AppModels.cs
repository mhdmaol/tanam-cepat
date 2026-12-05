using System;
using System.Collections.Generic;
using System.Globalization;
using UnityEngine;

namespace TanamCepat.Models
{
    [Serializable]
    public class PlantRecord
    {
        public string id;
        public string name;
        public string plantedDateIso; // yyyy-MM-dd
        public string statusText = "Aktif";
        public string subtitleNote = "Dipantau rutin • Sehat";
        public string description = "";
        public string photoPath = "";
        public bool isActive = true;

        public int GetDayNumber()
        {
            if (DateTime.TryParseExact(
                    plantedDateIso,
                    "yyyy-MM-dd",
                    CultureInfo.InvariantCulture,
                    DateTimeStyles.None,
                    out DateTime plantedDate))
            {
                int days = (DateTime.Today - plantedDate.Date).Days + 1;
                return Mathf.Max(1, days);
            }
            return 1;
        }

        public string GetFormattedDate()
        {
            return FormatIsoDate(plantedDateIso);
        }

        public static string FormatIsoDate(string iso)
        {
            if (DateTime.TryParseExact(
                    iso,
                    "yyyy-MM-dd",
                    CultureInfo.InvariantCulture,
                    DateTimeStyles.None,
                    out DateTime dt))
            {
                return dt.ToString("dd / MM / yyyy");
            }
            return DateTime.Today.ToString("dd / MM / yyyy");
        }
    }

    [Serializable]
    public class SeedRecord
    {
        public string id;
        public string name;
        public int quantity;
        public string description = "";
        public string recordedDateIso = "";
        public string photoPath = "";

        public bool IsLowStock => quantity <= 20;

        public string GetFormattedDate()
        {
            return PlantRecord.FormatIsoDate(recordedDateIso);
        }
    }

    [Serializable]
    public class ScheduleRecord
    {
        public string id;
        public string name;
        public string timeLabel; // e.g. "07:00 WIB"
        public int hour;
        public int minute;
        public string repeatRule = "Setiap hari";
        public string description = "";
        public string scheduleDateIso = "";
        public bool isEnabled = true;
        public bool isNight = false;

        public string GetFormattedDate()
        {
            return PlantRecord.FormatIsoDate(scheduleDateIso);
        }
    }

    [Serializable]
    public class VideoTutorialItem
    {
        public string id;
        public string title;
        public string description;
        public float durationSeconds;
        public string durationLabel;
        public string levelLabel;
        public float initialTimeSeconds;
    }

    [Serializable]
    public class TanamCepatSaveData
    {
        public List<PlantRecord> plants = new List<PlantRecord>();
        public List<SeedRecord> seeds = new List<SeedRecord>();
        public List<ScheduleRecord> schedules = new List<ScheduleRecord>();
        public string lastWateredDateIso = "";
        public bool useDefaultNextWatering = true;
    }
}
