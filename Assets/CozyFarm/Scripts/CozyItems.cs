using System;
using System.Collections.Generic;
using UnityEngine;

namespace CozyFarm
{
    public enum CozyItemKind { Tool, Seed, Produce }

    /// <summary>ข้อมูลไอเท็ม 1 ชนิด (เครื่องมือ / เมล็ด / ผลผลิต)</summary>
    public class CozyItemDef
    {
        public string key;
        public string thaiName;
        public string desc;
        public CozyItemKind kind;
        public string cropKey;
        public int buyPrice;
        public int sellPrice;
        public float growSeconds;
        public int maxStack = 99;
    }

    /// <summary>
    /// ฐานข้อมูลไอเท็มทั้งหมดในเกม
    /// เวลาโตของผัก: ต่ำสุด 2 นาที ไล่ขึ้นตามชนิด (เวลานี้คือเวลาเมื่อรดน้ำแล้ว / ถ้าไม่รดน้ำจะโตช้าลงครึ่งหนึ่ง)
    /// </summary>
    public static class CozyItemDB
    {
        public const string WateringCan = "can";
        public const string Hoe = "hoe";
        public const string FishingRod = "rod";
        public const string DuckEgg = "egg";
        public const string ChickenEgg = "chicken_egg";
        public const string Milk = "milk";
        public const float DuckEggSeconds = 150f;     // ไข่เป็ดออกทุก 2 นาทีครึ่ง
        public const float ChickenEggSeconds = 120f;  // ไข่ไก่ออกทุก 2 นาที
        public const float MilkSeconds = 180f;        // นมวัวออกทุก 3 นาที
        public const float UnwateredSpeed = 0.5f;     // ไม่รดน้ำ = โตช้าลงครึ่งหนึ่ง

        public static readonly List<string> CropOrder = new List<string> { "herb", "carrot", "corn", "tomato", "pumpkin", "strawberry" };
        public static readonly List<string> FreshFishOrder = new List<string> { "tilapia", "catfish", "carp", "snakehead" };
        public static readonly List<string> SeaFishOrder = new List<string> { "mackerel", "seabass", "squid", "clownfish" };

        private static Dictionary<string, CozyItemDef> _items;

        public static Dictionary<string, CozyItemDef> Items
        {
            get
            {
                if (_items == null) Build();
                return _items;
            }
        }

        private static void Build()
        {
            _items = new Dictionary<string, CozyItemDef>();
            Add(new CozyItemDef { key = WateringCan, thaiName = "บัวรดน้ำ", kind = CozyItemKind.Tool, maxStack = 1, desc = "รดน้ำแปลงผักให้โตเต็มสปีด" });
            Add(new CozyItemDef { key = Hoe, thaiName = "จอบขุดดิน", kind = CozyItemKind.Tool, maxStack = 1, desc = "ใช้ขุดแปลงผักใหม่บนพื้นหญ้าฟาร์ม" });
            Add(new CozyItemDef { key = FishingRod, thaiName = "เบ็ดตกปลา", kind = CozyItemKind.Tool, maxStack = 1, desc = "ใช้ตกปลาน้ำจืดที่แม่น้ำ และปลาทะเลที่ชายหาด" });

            //       key           ชื่อ              ราคาเมล็ด  ราคาขาย  เวลาโต(วินาที)
            AddCrop("herb",       "ผักกาดหอม",      2,   12,  120f);   // 2 นาที
            AddCrop("carrot",     "แครอท",          5,   22,  180f);   // 3 นาที
            AddCrop("corn",       "ข้าวโพด",        8,   32,  240f);   // 4 นาที
            AddCrop("tomato",     "มะเขือเทศ",      12,  45,  300f);   // 5 นาที
            AddCrop("pumpkin",    "ฟักทอง",         20,  75,  420f);   // 7 นาที
            AddCrop("strawberry", "สตรอว์เบอร์รี",  30,  110, 600f);   // 10 นาที

            // ผลผลิตจากสัตว์
            Add(new CozyItemDef { key = DuckEgg, thaiName = "ไข่เป็ดทองคำ", kind = CozyItemKind.Produce, sellPrice = 35, desc = "เป็ดน้อยออกไข่ทุก 2 นาทีครึ่ง" });
            Add(new CozyItemDef { key = ChickenEgg, thaiName = "ไข่ไก่สด", kind = CozyItemKind.Produce, sellPrice = 25, desc = "แม่ไก่ฟาร์มออกไข่ทุก 2 นาที" });
            Add(new CozyItemDef { key = Milk, thaiName = "นมวัวอุ่นๆ", kind = CozyItemKind.Produce, sellPrice = 48, desc = "แม่วัวใจดีให้นมสดทุก 3 นาที" });

            // ปลาน้ำจืด (แม่น้ำ)
            Add(new CozyItemDef { key = "tilapia", thaiName = "ปลานิล", kind = CozyItemKind.Produce, sellPrice = 24, desc = "ปลาน้ำจืดจากแม่น้ำ ขายได้ 24 เหรียญ" });
            Add(new CozyItemDef { key = "catfish", thaiName = "ปลาดุก", kind = CozyItemKind.Produce, sellPrice = 30, desc = "ปลาน้ำจืดจากแม่น้ำ ขายได้ 30 เหรียญ" });
            Add(new CozyItemDef { key = "carp", thaiName = "ปลาคาร์ป", kind = CozyItemKind.Produce, sellPrice = 45, desc = "ปลาน้ำจืดสีสวย ขายได้ 45 เหรียญ" });
            Add(new CozyItemDef { key = "snakehead", thaiName = "ปลาช่อน", kind = CozyItemKind.Produce, sellPrice = 55, desc = "ปลาน้ำจืดตัวโต ขายได้ 55 เหรียญ" });

            // ปลาทะเล (ชายหาด/ทะเล)
            Add(new CozyItemDef { key = "mackerel", thaiName = "ปลาทู", kind = CozyItemKind.Produce, sellPrice = 32, desc = "ปลาทะเลสดใหม่ ขายได้ 32 เหรียญ" });
            Add(new CozyItemDef { key = "seabass", thaiName = "ปลากะพง", kind = CozyItemKind.Produce, sellPrice = 50, desc = "ปลาทะเลเนื้อแน่น ขายได้ 50 เหรียญ" });
            Add(new CozyItemDef { key = "squid", thaiName = "ปลาหมึก", kind = CozyItemKind.Produce, sellPrice = 65, desc = "ปลาหมึกทะเล ขายได้ 65 เหรียญ" });
            Add(new CozyItemDef { key = "clownfish", thaiName = "ปลาการ์ตูน", kind = CozyItemKind.Produce, sellPrice = 85, desc = "ปลาทะเลหายาก ขายได้ 85 เหรียญ" });
        }

        private static void AddCrop(string key, string name, int seedCost, int sell, float seconds)
        {
            Add(new CozyItemDef
            {
                key = "seed_" + key, thaiName = "เมล็ด" + name, kind = CozyItemKind.Seed, cropKey = key,
                buyPrice = seedCost, sellPrice = Mathf.Max(1, seedCost / 2), growSeconds = seconds,
                desc = $"ปลูกแล้วโตใน {FormatTime(seconds)} (ถ้ารดน้ำ)"
            });
            Add(new CozyItemDef
            {
                key = key, thaiName = name, kind = CozyItemKind.Produce, cropKey = key,
                sellPrice = sell, growSeconds = seconds, desc = $"ขายได้ {sell} เหรียญ"
            });
        }

        private static void Add(CozyItemDef d) => _items[d.key] = d;

        public static CozyItemDef Get(string key)
        {
            if (string.IsNullOrEmpty(key)) return null;
            return Items.TryGetValue(key, out CozyItemDef d) ? d : null;
        }

        public static CozyItemDef Crop(string cropKey) => Get(cropKey);

        public static string FormatTime(float seconds)
        {
            int s = Mathf.Max(0, Mathf.CeilToInt(seconds));
            return $"{s / 60}:{(s % 60):00}";
        }
    }

    [Serializable]
    public class CozyItemStack
    {
        public string key;
        public int count;
        public bool IsEmpty => string.IsNullOrEmpty(key) || count <= 0;
        public void Clear() { key = null; count = 0; }
    }

    /// <summary>กระเป๋า: ช่อง 0-4 = แถบไอเท็มกลางจอ (Hotbar), ช่อง 5-24 = ในกระเป๋า</summary>
    public class CozyInventory
    {
        public const int HotbarSize = 5;
        public const int BagSize = 20;
        public const int Total = HotbarSize + BagSize;

        public readonly CozyItemStack[] slots = new CozyItemStack[Total];
        public event Action OnChanged;

        public CozyInventory()
        {
            for (int i = 0; i < Total; i++) slots[i] = new CozyItemStack();
        }

        public CozyItemStack Get(int i) => (i >= 0 && i < Total) ? slots[i] : null;

        public void NotifyChanged() => OnChanged?.Invoke();

        /// <summary>เพิ่มของ คืนค่าจำนวนที่ใส่ไม่ลง (กระเป๋าเต็ม)</summary>
        public int Add(string key, int count)
        {
            CozyItemDef def = CozyItemDB.Get(key);
            if (def == null || count <= 0) return count;
            int max = def.maxStack;

            // 1) เติมกองเดิมก่อน
            for (int i = 0; i < Total && count > 0; i++)
            {
                CozyItemStack s = slots[i];
                if (!s.IsEmpty && s.key == key && s.count < max)
                {
                    int put = Mathf.Min(max - s.count, count);
                    s.count += put;
                    count -= put;
                }
            }
            // 2) ช่องว่างใน Hotbar แล้วค่อยในกระเป๋า
            for (int i = 0; i < Total && count > 0; i++)
            {
                CozyItemStack s = slots[i];
                if (s.IsEmpty)
                {
                    int put = Mathf.Min(max, count);
                    s.key = key;
                    s.count = put;
                    count -= put;
                }
            }
            NotifyChanged();
            return count;
        }

        public bool RemoveAt(int index, int n)
        {
            CozyItemStack s = Get(index);
            if (s == null || s.IsEmpty || s.count < n) return false;
            s.count -= n;
            if (s.count <= 0) s.Clear();
            NotifyChanged();
            return true;
        }

        public int CountOf(string key)
        {
            int c = 0;
            foreach (CozyItemStack s in slots)
                if (!s.IsEmpty && s.key == key) c += s.count;
            return c;
        }

        public void MoveOrSwap(int from, int to)
        {
            if (from == to) return;
            CozyItemStack a = Get(from);
            CozyItemStack b = Get(to);
            if (a == null || b == null || a.IsEmpty) return;

            if (!b.IsEmpty && b.key == a.key)
            {
                int max = CozyItemDB.Get(a.key)?.maxStack ?? 99;
                int put = Mathf.Min(max - b.count, a.count);
                b.count += put;
                a.count -= put;
                if (a.count <= 0) a.Clear();
            }
            else
            {
                string k = b.key; int c = b.count;
                b.key = a.key; b.count = a.count;
                a.key = k; a.count = c;
            }
            NotifyChanged();
        }

        public void ClearAll()
        {
            foreach (CozyItemStack s in slots) s.Clear();
        }

        public List<CozyItemStack> ToList()
        {
            List<CozyItemStack> list = new List<CozyItemStack>();
            foreach (CozyItemStack s in slots) list.Add(new CozyItemStack { key = s.IsEmpty ? "" : s.key, count = s.IsEmpty ? 0 : s.count });
            return list;
        }

        public void FromList(List<CozyItemStack> list)
        {
            ClearAll();
            if (list == null) return;
            for (int i = 0; i < Mathf.Min(list.Count, Total); i++)
            {
                if (list[i] == null || string.IsNullOrEmpty(list[i].key) || CozyItemDB.Get(list[i].key) == null) continue;
                slots[i].key = list[i].key;
                slots[i].count = list[i].count;
            }
        }
    }

    // ====================================================================
    // การแต่งตัวละคร
    // ====================================================================
    [Serializable]
    public class CozyAppearance
    {
        public int gender = 0, face = 0, skin = 1, eye = 0, hair = 0, hat = 1, top = 0, bottom = 0, shoes = 0;

        public int Get(int cat)
        {
            switch (cat)
            {
                case 0: return gender; case 1: return face; case 2: return skin; case 3: return eye; case 4: return hair;
                case 5: return hat; case 6: return top; case 7: return bottom; default: return shoes;
            }
        }

        public void Set(int cat, int v)
        {
            switch (cat)
            {
                case 0: gender = v; break; case 1: face = v; break; case 2: skin = v; break; case 3: eye = v; break; case 4: hair = v; break;
                case 5: hat = v; break; case 6: top = v; break; case 7: bottom = v; break; default: shoes = v; break;
            }
        }

        public CozyAppearance Clone() => (CozyAppearance)MemberwiseClone();
    }

    public static class CozyAppearanceOptions
    {
        public static readonly string[] Categories = { "เพศ", "หน้าตา", "สีผิว", "สีตา", "สีผม", "หมวก", "เสื้อ", "กางเกง", "รองเท้า" };

        public static readonly string[] GenderNames = { "ผู้ชาย", "ผู้หญิง" };
        public static readonly string[] FaceNames = { "ยิ้มหวาน", "ตาโตวิ้งๆ", "ยิ้มตาปิด", "ง่วงนอน", "ขยิบตา", "ตื่นเต้น", "แมวเหมียว", "ดีใจสุดๆ", "เขินอาย", "เท่ๆ" };
        public static readonly string[] SkinHex = { "#FFF0E1", "#FFE2C6", "#F9D3B0", "#F1C094", "#E3A977", "#D09262", "#B9774A", "#9A5F3A", "#7A472A", "#5C3420" };
        public static readonly string[] EyeHex = { "#2C1E16", "#111111", "#2F6FD6", "#2E9B4E", "#8A5A2B", "#7B4BC4", "#C2413B", "#6B7280", "#C99A1E", "#E0609A" };
        public static readonly string[] HairHex = { "#6A412A", "#2B1D14", "#E2B65B", "#C8642F", "#F3E7C9", "#8E8E93", "#F49AC1", "#5B8DEF", "#6CC24A", "#9B6BD6" };
        public static readonly string[] HatNames = { "ไม่ใส่", "แก๊ปโคลเวอร์", "หมวกฟาง", "บีนนี่", "มงกุฎดอกไม้", "หูกระต่าย", "หมวกกบ", "หมวกเชฟ", "หูแมว", "บักเก็ต" };

        // เสื้อ: style, สีหลัก, สีรอง
        public static readonly string[] TopNames = { "กั๊กฟ้า", "เสื้อยืดแดง", "ฮู้ดเขียว", "ลายทาง", "เอี๊ยมยีนส์", "สเวตเตอร์ชมพู", "แจ็กเก็ตเหลือง", "ผ้ากันเปื้อน", "เสื้อยืดม่วง", "เสื้อกล้าม" };
        public static readonly int[] TopStyle = { 0, 1, 2, 3, 4, 5, 6, 7, 1, 8 };
        public static readonly string[] TopMain = { "#4A74B0", "#E5534B", "#5DAA4E", "#3D5A99", "#4F78B8", "#F49AC1", "#F2C14E", "#F7F3EA", "#9B6BD6", "#F7F3EA" };
        public static readonly string[] TopAccent = { "#FFF7EA", "#FFF7EA", "#3E8A36", "#FFFFFF", "#FFF7EA", "#FFFFFF", "#FFF7EA", "#E07A5F", "#FFFFFF", "#7FB8E8" };

        // กางเกง: style (0 ขาสั้น 1 ขายาว 2 กระโปรง), สี
        public static readonly string[] BottomNames = { "ขาสั้นน้ำตาล", "ยีนส์ขายาว", "กระโปรงชมพู", "ขาสั้นเขียว", "ขายาวดำ", "กระโปรงฟ้า", "ขาสั้นแดง", "ขายาวครีม", "กระโปรงเหลือง", "ขาสั้นม่วง" };
        public static readonly int[] BottomStyle = { 0, 1, 2, 0, 1, 2, 0, 1, 2, 0 };
        public static readonly string[] BottomHex = { "#5B4636", "#3F6CB0", "#F49AC1", "#4E8F3E", "#2E2B2A", "#7FB8E8", "#D9483B", "#EADBC0", "#F2C14E", "#8A63C9" };

        // รองเท้า: style (0 บูท 1 ผ้าใบ 2 แตะ), สี
        public static readonly string[] ShoeNames = { "บูทน้ำตาล", "ผ้าใบแดง", "ผ้าใบขาว", "บูทยางเหลือง", "รองเท้าแตะ", "บูทดำ", "ผ้าใบฟ้า", "รองเท้าชมพู", "บูทเขียว", "ผ้าใบม่วง" };
        public static readonly int[] ShoeStyle = { 0, 1, 1, 0, 2, 0, 1, 1, 0, 1 };
        public static readonly string[] ShoeHex = { "#6E4528", "#E5534B", "#F5F5F5", "#F2C14E", "#C68B59", "#2E2B2A", "#5B8DEF", "#F49AC1", "#4E8F3E", "#9B6BD6" };

        public static int OptionCount(int cat) => cat == 0 ? 2 : 10;

        public static string OptionName(int cat, int i)
        {
            switch (cat)
            {
                case 0: return GenderNames[i];
                case 1: return FaceNames[i];
                case 2: return $"ผิว {i + 1}";
                case 3: return $"ตา {i + 1}";
                case 4: return $"ผม {i + 1}";
                case 5: return HatNames[i];
                case 6: return TopNames[i];
                case 7: return BottomNames[i];
                default: return ShoeNames[i];
            }
        }

        public static Color Swatch(int cat, int i)
        {
            switch (cat)
            {
                case 0: return CozyModelFactory.Hex(i == 0 ? "#7FB8E8" : "#F49AC1");
                case 1: return CozyModelFactory.Hex("#FFE2C6");
                case 2: return CozyModelFactory.Hex(SkinHex[i]);
                case 3: return CozyModelFactory.Hex(EyeHex[i]);
                case 4: return CozyModelFactory.Hex(HairHex[i]);
                case 5: return CozyModelFactory.Hex(new[] { "#E5E7EB", "#FFFFFF", "#E9C46A", "#E5534B", "#F49AC1", "#FFFFFF", "#6CC24A", "#FFFFFF", "#6A412A", "#5B8DEF" }[i]);
                case 6: return CozyModelFactory.Hex(TopMain[i]);
                case 7: return CozyModelFactory.Hex(BottomHex[i]);
                default: return CozyModelFactory.Hex(ShoeHex[i]);
            }
        }

        public static CozyAppearance Random()
        {
            CozyAppearance a = new CozyAppearance();
            for (int c = 0; c < Categories.Length; c++)
                a.Set(c, UnityEngine.Random.Range(0, OptionCount(c)));
            return a;
        }
    }

    // ====================================================================
    // การตั้งค่า (เสียง / การบังคับ) เก็บใน PlayerPrefs
    // ====================================================================
    public enum CozyControlMode { Tap = 0, Joystick = 1, Both = 2 }

    public static class CozySettings
    {
        public static float Volume = 0.8f;
        public static bool Muted;
        public static CozyControlMode ControlMode = CozyControlMode.Both;
        public static int JoystickSize = 1; // 0 เล็ก 1 กลาง 2 ใหญ่
        public static event Action OnChanged;

        private const string Key = "CozyFarm_Settings_v1";

        [Serializable]
        private class Data { public float volume = 0.8f; public bool muted; public int mode = 2; public int joySize = 1; }

        public static void Load()
        {
            try
            {
                if (!PlayerPrefs.HasKey(Key)) return;
                Data d = JsonUtility.FromJson<Data>(PlayerPrefs.GetString(Key));
                if (d == null) return;
                Volume = Mathf.Clamp01(d.volume);
                Muted = d.muted;
                ControlMode = (CozyControlMode)Mathf.Clamp(d.mode, 0, 2);
                JoystickSize = Mathf.Clamp(d.joySize, 0, 2);
            }
            catch (Exception) { }
        }

        public static void Save()
        {
            Data d = new Data { volume = Volume, muted = Muted, mode = (int)ControlMode, joySize = JoystickSize };
            PlayerPrefs.SetString(Key, JsonUtility.ToJson(d));
            PlayerPrefs.Save();
            OnChanged?.Invoke();
        }
    }
}
