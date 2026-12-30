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
        public string cropKey;
        public float growth;
        public bool watered;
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
        public int saveVersion = 2;
        public int coins = 60;
        public int selectedHotbarSlot = 0;
        public long lastSavedUnixSeconds;
        public bool pondEggReady = true;
        public float eggRemainingSeconds = 0f;
        public CozyAppearance appearance = new CozyAppearance();
        public List<CozyItemStack> inventorySlots = new List<CozyItemStack>();
        public List<SavedPlotData> plots = new List<SavedPlotData>();

        // รองรับการอัปเกรดจากไฟล์เซฟเวอร์ชันเก่า
        public string selectedSeed = "herb";
        public List<SavedBasketItem> basket = new List<SavedBasketItem>();
    }

    /// <summary>
    /// ระบบเซฟเกมข้ามแพลตฟอร์ม รองรับครบทั้ง 3 ระบบ:
    /// - Web (Unity WebGL): บันทึกลง PlayerPrefs (IndexedDB ของเบราว์เซอร์)
    /// - Android & iOS: บันทึกไฟล์ JSON ออฟไลน์ลง Application.persistentDataPath
    /// พร้อมคำนวณเวลาโตของผักและเวลาออกไข่เป็ดย้อนหลังเมื่อปิดเกมแล้วเปิดใหม่!
    /// </summary>
    public static class CozyFarmSaveSystem
    {
        private const string WebPrefsKey = "CozyFarm_CrossPlatform_Save_v2";
        private const string LegacyWebPrefsKey = "CozyFarm_CrossPlatform_Save_v1";
        private static string SaveFilePath => Path.Combine(Application.persistentDataPath, "cozy_farm_offline_save_v2.json");

        public static void Save(CozyFarmSaveData data)
        {
            try
            {
                data.saveVersion = 2;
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
                if (PlayerPrefs.HasKey(LegacyWebPrefsKey))
                    return JsonUtility.FromJson<CozyFarmSaveData>(PlayerPrefs.GetString(LegacyWebPrefsKey));
                return null;
#else
                if (File.Exists(SaveFilePath))
                {
                    string json = File.ReadAllText(SaveFilePath);
                    return JsonUtility.FromJson<CozyFarmSaveData>(json);
                }
                if (PlayerPrefs.HasKey(WebPrefsKey))
                    return JsonUtility.FromJson<CozyFarmSaveData>(PlayerPrefs.GetString(WebPrefsKey));
                if (PlayerPrefs.HasKey(LegacyWebPrefsKey))
                    return JsonUtility.FromJson<CozyFarmSaveData>(PlayerPrefs.GetString(LegacyWebPrefsKey));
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
            if (File.Exists(SaveFilePath))
                File.Delete(SaveFilePath);
            string oldPath = Path.Combine(Application.persistentDataPath, "cozy_farm_offline_save.json");
            if (File.Exists(oldPath))
                File.Delete(oldPath);
            PlayerPrefs.DeleteKey(WebPrefsKey);
            PlayerPrefs.DeleteKey(LegacyWebPrefsKey);
            PlayerPrefs.Save();
        }
    }
}
