using System;
using System.Collections.Generic;
using System.IO;
using UnityEngine;

namespace CozyFarm
{
    [Serializable]
    public class SavedPlotData
    {
        public int id;
        public float x;
        public float z;
        public bool isCustomDug;
        public string cropKey;
        public float growth;
        public bool watered;
    }

    [Serializable]
    public class SavedPlacedDecor
    {
        public string itemKey;
        public float x;
        public float z;
        public float rotY;
    }

    [Serializable]
    public class SavedBasketItem
    {
        public string itemName;
        public int sellPrice;
    }

    [Serializable]
    public class CozyFarmSaveData
    {
        public int saveVersion = 3;
        public int coins = 80;
        public int selectedHotbarSlot = 3;
        public long lastSavedUnixSeconds;
        public bool pondEggReady = true;
        public float eggRemainingSeconds = 0f;

        // สกิล & เลเวล
        public CozySkillProgression skills = new CozySkillProgression();

        // ปศุสัตว์ (เล้าไก่ & โรงนาวัว)
        public int chickenCount = 2;
        public int cowCount = 1;
        public List<float> chickenTimers = new List<float>();
        public List<float> cowTimers = new List<float>();

        // บ้านของเรา & ของตกแต่งสิ่งปลูกสร้าง
        public int houseWallTheme = 0;
        public int houseRoofTheme = 0;
        public List<SavedPlacedDecor> placedDecors = new List<SavedPlacedDecor>();

        // แฟชั่นที่คราฟปลดล็อกแล้ว
        public List<string> unlockedFashions = new List<string>();

        // เควสต์หมู่บ้าน
        public int schoolQuestStep = 0;
        public int policeBountyStep = 0;
        public string chefSpecialKey = "carrot";

        public CozyAppearance appearance = new CozyAppearance();
        public List<CozyItemStack> inventorySlots = new List<CozyItemStack>();
        public List<SavedPlotData> plots = new List<SavedPlotData>();

        // รองรับเซฟเก่า
        public string selectedSeed = "herb";
        public List<SavedBasketItem> basket = new List<SavedBasketItem>();
    }

    /// <summary>
    /// ระบบเซฟเกมข้ามแพลตฟอร์ม (WebGL, Android, iOS, PC)
    /// บันทึกเลเวล สกิล สัตว์เลี้ยงในฟาร์ม แปลงที่ขุดเพิ่ม บ้านและเฟอร์นิเจอร์ที่วาง รวมถึงชุดแฟชั่นที่คราฟแล้ว
    /// </summary>
    public static class CozyFarmSaveSystem
    {
        private const string WebPrefsKey = "CozyFarm_CrossPlatform_Save_v3";
        private const string LegacyV2Key = "CozyFarm_CrossPlatform_Save_v2";
        private const string LegacyV1Key = "CozyFarm_CrossPlatform_Save_v1";
        private static string SaveFilePath => Path.Combine(Application.persistentDataPath, "cozy_farm_offline_save_v3.json");
        private static string LegacyV2FilePath => Path.Combine(Application.persistentDataPath, "cozy_farm_offline_save_v2.json");

        public static void Save(CozyFarmSaveData data)
        {
            try
            {
                data.saveVersion = 3;
                data.lastSavedUnixSeconds = DateTimeOffset.UtcNow.ToUnixTimeSeconds();
                string json = JsonUtility.ToJson(data, false);

#if UNITY_WEBGL && !UNITY_EDITOR
                PlayerPrefs.SetString(WebPrefsKey, json);
                PlayerPrefs.Save();
#else
                File.WriteAllText(SaveFilePath, json);
                PlayerPrefs.SetString(WebPrefsKey, json);
                PlayerPrefs.Save();
#endif
            }
            catch (Exception e)
            {
                Debug.LogWarning($"[CozyFarm] บันทึกเซฟไม่สำเร็จ: {e.Message}");
            }
        }

        public static CozyFarmSaveData Load()
        {
            try
            {
#if UNITY_WEBGL && !UNITY_EDITOR
                if (PlayerPrefs.HasKey(WebPrefsKey))
                    return JsonUtility.FromJson<CozyFarmSaveData>(PlayerPrefs.GetString(WebPrefsKey));
                if (PlayerPrefs.HasKey(LegacyV2Key))
                    return JsonUtility.FromJson<CozyFarmSaveData>(PlayerPrefs.GetString(LegacyV2Key));
                if (PlayerPrefs.HasKey(LegacyV1Key))
                    return JsonUtility.FromJson<CozyFarmSaveData>(PlayerPrefs.GetString(LegacyV1Key));
                return null;
#else
                if (File.Exists(SaveFilePath))
                    return JsonUtility.FromJson<CozyFarmSaveData>(File.ReadAllText(SaveFilePath));
                if (File.Exists(LegacyV2FilePath))
                    return JsonUtility.FromJson<CozyFarmSaveData>(File.ReadAllText(LegacyV2FilePath));
                if (PlayerPrefs.HasKey(WebPrefsKey))
                    return JsonUtility.FromJson<CozyFarmSaveData>(PlayerPrefs.GetString(WebPrefsKey));
                if (PlayerPrefs.HasKey(LegacyV2Key))
                    return JsonUtility.FromJson<CozyFarmSaveData>(PlayerPrefs.GetString(LegacyV2Key));
                if (PlayerPrefs.HasKey(LegacyV1Key))
                    return JsonUtility.FromJson<CozyFarmSaveData>(PlayerPrefs.GetString(LegacyV1Key));
                return null;
#endif
            }
            catch (Exception e)
            {
                Debug.LogWarning($"[CozyFarm] โหลดเซฟไม่สำเร็จ: {e.Message}");
                return null;
            }
        }

        public static void DeleteSave()
        {
            if (File.Exists(SaveFilePath)) File.Delete(SaveFilePath);
            if (File.Exists(LegacyV2FilePath)) File.Delete(LegacyV2FilePath);
            string oldPath = Path.Combine(Application.persistentDataPath, "cozy_farm_offline_save.json");
            if (File.Exists(oldPath)) File.Delete(oldPath);

            PlayerPrefs.DeleteKey(WebPrefsKey);
            PlayerPrefs.DeleteKey(LegacyV2Key);
            PlayerPrefs.DeleteKey(LegacyV1Key);
            PlayerPrefs.Save();
        }
    }
}
