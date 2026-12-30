using System;
using System.Collections.Generic;
using UnityEngine;

namespace CozyFarm
{
    public enum CozyItemKind { Tool, Seed, Produce, Material, Decor }

    /// <summary>ข้อมูลไอเท็ม 1 ชนิด (เครื่องมือ / เมล็ด / ผลผลิต / วัสดุคราฟ / เฟอร์นิเจอร์แต่งบ้าน)</summary>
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
        public int toolTier;       // 0 = ธรรมดา, 1 = เงิน, 2 = ทองคำ
        public int beautyScore;    // คะแนนความสวยงามเมื่อวางแต่งบ้าน/ฟาร์ม
    }

    /// <summary>
    /// ฐานข้อมูลไอเท็มทั้งหมดในเกม (อุปกรณ์อัปเกรด, ผัก 6 ชนิด, สัตว์เลี้ยง, ปลา 8 ชนิด, วัสดุคราฟ และของแต่งบ้าน 10 ชนิด)
    /// </summary>
    public static class CozyItemDB
    {
        public const string WateringCan = "can";
        public const string WateringCanSilver = "can_silver";
        public const string WateringCanGold = "can_gold";

        public const string Hoe = "hoe";
        public const string HoeSilver = "hoe_silver";
        public const string HoeGold = "hoe_gold";

        public const string FishingRod = "rod";
        public const string FishingRodSilver = "rod_silver";
        public const string FishingRodGold = "rod_gold";

        public const string DuckEgg = "egg";
        public const string ChickenEgg = "chicken_egg";
        public const string Milk = "milk";

        public const string MatWood = "mat_wood";
        public const string MatStone = "mat_stone";
        public const string MatIron = "mat_iron";
        public const string MatCloth = "mat_cloth";
        public const string MatPearl = "mat_pearl";
        public const string AnimalFeed = "animal_feed";

        public const float DuckEggSeconds = 150f;     // ไข่เป็ดออกทุก 2 นาทีครึ่ง
        public const float ChickenEggSeconds = 120f;  // ไข่ไก่ออกทุก 2 นาที
        public const float MilkSeconds = 180f;        // นมวัวออกทุก 3 นาที
        public const float UnwateredSpeed = 0.5f;     // ไม่รดน้ำ = โตช้าลงครึ่งหนึ่ง

        public static readonly List<string> CropOrder = new List<string> { "herb", "carrot", "corn", "tomato", "pumpkin", "strawberry" };
        public static readonly List<string> FreshFishOrder = new List<string> { "tilapia", "catfish", "carp", "snakehead" };
        public static readonly List<string> SeaFishOrder = new List<string> { "mackerel", "seabass", "squid", "clownfish" };
        public static readonly List<string> MaterialShopOrder = new List<string> { MatWood, MatStone, MatIron, MatCloth, "dec_lamp", "dec_flowerpot" };
        public static readonly List<string> DecorOrder = new List<string>
        {
            "dec_lamp", "dec_flowerpot", "dec_bench", "dec_table", "dec_bed",
            "dec_bookshelf", "dec_arch", "dec_fountain", "dec_windmill", "dec_duckstatue"
        };

        private static Dictionary<string, CozyItemDef> _items;

        public static Dictionary<string, CozyItemDef> Items
        {
            get
            {
                if (_items == null) Build();
                return _items;
            }
        }

        public static bool IsWateringCan(string key) => key == WateringCan || key == WateringCanSilver || key == WateringCanGold;
        public static bool IsHoe(string key) => key == Hoe || key == HoeSilver || key == HoeGold;
        public static bool IsFishingRod(string key) => key == FishingRod || key == FishingRodSilver || key == FishingRodGold;
        public static bool IsFish(string key) => FreshFishOrder.Contains(key) || SeaFishOrder.Contains(key);

        private static void Build()
        {
            _items = new Dictionary<string, CozyItemDef>();

            // อุปกรณ์เริ่มต้น & อัปเกรด (ธรรมดา / เงิน / ทองคำ)
            Add(new CozyItemDef { key = WateringCan, thaiName = "บัวรดน้ำ", kind = CozyItemKind.Tool, maxStack = 1, toolTier = 0, desc = "รดน้ำแปลงผักทีละ 1 แปลง" });
            Add(new CozyItemDef { key = WateringCanSilver, thaiName = "บัวรดน้ำสีเงิน", kind = CozyItemKind.Tool, maxStack = 1, toolTier = 1, desc = "รดน้ำชุ่มเป็นวงกว้าง 3x3 แปลงพร้อมกัน!" });
            Add(new CozyItemDef { key = WateringCanGold, thaiName = "บัวรดน้ำทองคำ", kind = CozyItemKind.Tool, maxStack = 1, toolTier = 2, desc = "รดน้ำ 5x5 แปลง + เร่งผักโตทันที 15%!" });

            Add(new CozyItemDef { key = Hoe, thaiName = "จอบขุดดิน", kind = CozyItemKind.Tool, maxStack = 1, toolTier = 0, desc = "ใช้ขุดแปลงผักใหม่บนพื้นหญ้าฟาร์ม" });
            Add(new CozyItemDef { key = HoeSilver, thaiName = "จอบเหล็กเงิน", kind = CozyItemKind.Tool, maxStack = 1, toolTier = 1, desc = "ขุดแปลงดิน + มีโอกาสขุดเจอหินแร่และเหรียญ!" });
            Add(new CozyItemDef { key = HoeGold, thaiName = "จอบทองคำ", kind = CozyItemKind.Tool, maxStack = 1, toolTier = 2, desc = "ขุดแปลงดินชุ่มน้ำทันที + โอกาสเจอแร่เหล็ก!" });

            Add(new CozyItemDef { key = FishingRod, thaiName = "เบ็ดตกปลา", kind = CozyItemKind.Tool, maxStack = 1, toolTier = 0, desc = "ตกปลาน้ำจืดที่แม่น้ำ และปลาทะเลที่ชายหาด" });
            Add(new CozyItemDef { key = FishingRodSilver, thaiName = "เบ็ดโปรคาร์บอน", kind = CozyItemKind.Tool, maxStack = 1, toolTier = 1, desc = "ปลากินเบ็ดไวขึ้น + โอกาสได้ปลาหายากสูงขึ้น!" });
            Add(new CozyItemDef { key = FishingRodGold, thaiName = "เบ็ดสมุทรทองคำ", kind = CozyItemKind.Tool, maxStack = 1, toolTier = 2, desc = "ตกไว 2 เท่า + โอกาสได้ปลา x2 และไข่มุกทะเล!" });

            // ผัก 6 ชนิด (เวลาโต 2 - 10 นาที)
            AddCrop("herb",       "ผักกาดหอม",      2,   12,  120f);   // 2 นาที
            AddCrop("carrot",     "แครอท",          5,   22,  180f);   // 3 นาที
            AddCrop("corn",       "ข้าวโพด",        8,   32,  240f);   // 4 นาที
            AddCrop("tomato",     "มะเขือเทศ",      12,  45,  300f);   // 5 นาที
            AddCrop("pumpkin",    "ฟักทอง",         20,  75,  420f);   // 7 นาที
            AddCrop("strawberry", "สตรอว์เบอร์รี",  30,  110, 600f);   // 10 นาที

            // ผลผลิตจากสัตว์
            Add(new CozyItemDef { key = DuckEgg, thaiName = "ไข่เป็ดทองคำ", kind = CozyItemKind.Produce, sellPrice = 35, desc = "เป็ดน้อยออกไข่ทุก 2 นาทีครึ่ง" });
            Add(new CozyItemDef { key = ChickenEgg, thaiName = "ไข่ไก่สด", kind = CozyItemKind.Produce, sellPrice = 25, desc = "แม่ไก่ในเล้าออกไข่ทุก 2 นาที" });
            Add(new CozyItemDef { key = Milk, thaiName = "นมวัวอุ่นๆ", kind = CozyItemKind.Produce, sellPrice = 48, desc = "แม่วัวในโรงนาให้นมสดทุก 3 นาที" });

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

            // วัสดุคราฟ & อาหารสัตว์
            Add(new CozyItemDef { key = MatWood, thaiName = "ไม้เนื้อดี", kind = CozyItemKind.Material, buyPrice = 12, sellPrice = 5, desc = "เก็บจากกองไม้หรือซื้อร้านค้า ใช้คราฟของและเฟอร์นิเจอร์" });
            Add(new CozyItemDef { key = MatStone, thaiName = "หินแร่ธรรมชาติ", kind = CozyItemKind.Material, buyPrice = 15, sellPrice = 6, desc = "สกัดจากโขดหินหรือซื้อร้านค้า ใช้สร้างสิ่งปลูกสร้าง" });
            Add(new CozyItemDef { key = MatIron, thaiName = "แร่เหล็กเงิน", kind = CozyItemKind.Material, buyPrice = 32, sellPrice = 14, desc = "แร่เนื้อแข็ง ใช้ตีอัปเกรดอุปกรณ์การเกษตร" });
            Add(new CozyItemDef { key = MatCloth, thaiName = "ผ้าฝ้ายทอมือ", kind = CozyItemKind.Material, buyPrice = 24, sellPrice = 10, desc = "ผ้านุ่มฟู ใช้ตัดเย็บชุดแฟชั่นและเตียงนอน" });
            Add(new CozyItemDef { key = MatPearl, thaiName = "ไข่มุกทะเล", kind = CozyItemKind.Material, buyPrice = 140, sellPrice = 90, desc = "อัญมณีแห่งท้องทะเล ใช้คราฟอุปกรณ์ทองคำและมงกุฎ" });
            Add(new CozyItemDef { key = AnimalFeed, thaiName = "หัวอาหารสัตว์พรีเมียม", kind = CozyItemKind.Material, buyPrice = 15, sellPrice = 7, desc = "ถือแล้วจิ้มไก่/วัว เร่งออกไข่และนมเร็วขึ้น 1 นาที!" });

            // เฟอร์นิเจอร์แต่งบ้าน & สิ่งปลูกสร้างฟาร์ม (ถือใน Hotbar แล้วจิ้มพื้นในบ้านหรือรอบบ้านเพื่อวางได้!)
            AddDecor("dec_lamp",       "โคมไฟสวนอบอุ่น",      45,  8,  "วางแต่งบ้าน/สวน เพิ่มความสวยงาม +8");
            AddDecor("dec_flowerpot",  "กระถางบอนไซดอกไม้",   50,  9,  "วางแต่งในบ้าน/หน้าบ้าน เพิ่มความสวยงาม +9");
            AddDecor("dec_bench",      "ม้านั่งไม้โอ๊ค",       80,  12, "ม้านั่งพักผ่อนน่ารัก เพิ่มความสวยงาม +12");
            AddDecor("dec_table",      "โต๊ะน้ำชาพาสเทล",      110, 16, "โต๊ะน้ำชาแต่งห้อง เพิ่มความสวยงาม +16");
            AddDecor("dec_bed",        "เตียงไม้ผ้านวมนุ่ม",    150, 22, "เตียงนอนแสนอบอุ่น เพิ่มความสวยงาม +22");
            AddDecor("dec_bookshelf",  "ตู้หนังสือไม้หอม",     140, 20, "ชั้นหนังสือแต่งห้อง เพิ่มความสวยงาม +20");
            AddDecor("dec_arch",       "ซุ้มกุหลาบหวาน",       220, 28, "ซุ้มดอกไม้แต่งสวน เพิ่มความสวยงาม +28");
            AddDecor("dec_fountain",   "น้ำพุหินอ่อน 2 ชั้น",  340, 38, "น้ำพุประดับลานบ้าน เพิ่มความสวยงาม +38");
            AddDecor("dec_windmill",   "กังหันลมไม้ฟาร์ม",     520, 52, "สิ่งปลูกสร้างใหญ่ใบพัดหมุนได้ เพิ่มความสวยงาม +52");
            AddDecor("dec_duckstatue", "รูปปั้นเป็ดทองนำโชค",  750, 70, "ประติมากรรมสุดหรู เพิ่มความสวยงาม +70");
        }

        private static void AddDecor(string key, string name, int buyPrice, int beauty, string desc)
        {
            Add(new CozyItemDef
            {
                key = key, thaiName = name, kind = CozyItemKind.Decor,
                buyPrice = buyPrice, sellPrice = buyPrice / 2, beautyScore = beauty, maxStack = 20,
                desc = desc + " (เลือกถือแล้วจิ้มพื้นเพื่อวาง)"
            });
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

    // ====================================================================
    // ระบบสกิล & เลเวลระยะยาว (XP มาจากการเก็บผลผลิตและขายของ ขึ้นยากกำลังดี เล่นได้ยาวๆ)
    // ====================================================================
    [Serializable]
    public class CozySkillProgression
    {
        public int level = 1;
        public int xp = 0;
        public int skillPoints = 0;

        public int ranchLv = 0;     // เพิ่มจำนวนไก่และวัวในฟาร์ม + ออกผลผลิตไวขึ้น
        public int builderLv = 0;   // สร้างสิ่งปลูกสร้างและวางของแต่งบ้านได้มากขึ้น
        public int harvestLv = 0;   // โอกาสเก็บเกี่ยว x2 + ขุดแปลงผักเพิ่มได้มากขึ้น
        public int merchantLv = 0;  // ขายของราคาแพงขึ้น + โอกาสตกปลาแรร์

        public const int MaxSkillLv = 8;

        public static int XpForNextLevel(int currentLv)
        {
            // โค้ง XP ระยะยาว: Lv1=260, Lv2=935, Lv3=1980, Lv4=3380, Lv5=5110, Lv8=12200...
            return Mathf.RoundToInt(260f * Mathf.Pow(Mathf.Max(1, currentLv), 1.85f));
        }

        public bool AddXp(int amount)
        {
            if (amount <= 0) return false;
            xp += amount;
            bool leveledUp = false;
            while (xp >= XpForNextLevel(level))
            {
                xp -= XpForNextLevel(level);
                level++;
                skillPoints++;
                leveledUp = true;
            }
            return leveledUp;
        }

        public int MaxChickens => 2 + ranchLv;                     // เริ่ม 2 ตัว สูงสุด 10 ตัว
        public int MaxCows => 1 + ranchLv;                         // เริ่ม 1 ตัว สูงสุด 9 ตัว
        public float AnimalSpeedMultiplier => 1f + ranchLv * 0.07f;

        public int MaxDecorStructures => 6 + builderLv * 5;        // เริ่มวางได้ 6 ชิ้น สูงสุด 46 ชิ้น
        public int MaxTotalPlots => 30 + harvestLv * 6;            // เริ่ม 30 แปลง สูงสุด 78 แปลง
        public float DoubleHarvestChance => harvestLv * 0.08f;     // โอกาสได้ผลผลิต x2 สูงสุด 64%

        public float GetSellPriceMultiplier(int homeBeauty)
        {
            float beautyBonus = Mathf.Min(0.40f, homeBeauty * 0.002f);
            return 1f + merchantLv * 0.07f + beautyBonus;
        }

        public int GetSkillLevel(int idx)
        {
            switch (idx) { case 0: return ranchLv; case 1: return builderLv; case 2: return harvestLv; default: return merchantLv; }
        }

        public bool TryUpgradeSkill(int idx)
        {
            if (skillPoints <= 0 || GetSkillLevel(idx) >= MaxSkillLv) return false;
            skillPoints--;
            switch (idx)
            {
                case 0: ranchLv++; break;
                case 1: builderLv++; break;
                case 2: harvestLv++; break;
                default: merchantLv++; break;
            }
            return true;
        }
    }

    // ====================================================================
    // ระบบคราฟอุปกรณ์อัปเกรด / เฟอร์นิเจอร์สิ่งปลูกสร้าง / ชุดแฟชั่นตัวละคร
    // ====================================================================
    public class CozyCraftIngredient
    {
        public string itemKey;
        public int count;
        public CozyCraftIngredient(string k, int c) { itemKey = k; count = c; }
    }

    public class CozyCraftRecipe
    {
        public string id;
        public int category;          // 0 = อุปกรณ์อัปเกรด, 1 = แต่งบ้าน & สิ่งปลูกสร้าง, 2 = แฟชั่นตัวละคร
        public string title;
        public string desc;
        public string resultItemKey;  // ถ้าคราฟเป็นไอเท็มเข้ากระเป๋า
        public int resultCount = 1;
        public string fashionUnlockId;// ถ้าคราฟเป็นชุดแฟชั่น (เช่น "hat_10", "top_10")
        public int fashionCat;
        public int fashionOptionIdx;
        public int coinCost;
        public List<CozyCraftIngredient> ingredients = new List<CozyCraftIngredient>();
    }

    public static class CozyCraftingDB
    {
        private static List<CozyCraftRecipe> _recipes;
        public static List<CozyCraftRecipe> Recipes
        {
            get { if (_recipes == null) Build(); return _recipes; }
        }

        private static void Build()
        {
            _recipes = new List<CozyCraftRecipe>
            {
                // หมวด 0: อัปเกรดอุปกรณ์การเกษตร & ประมง
                new CozyCraftRecipe {
                    id = "craft_can_s", category = 0, title = "บัวรดน้ำสีเงิน (รด 3x3)", desc = "รดน้ำทีเดียวชุ่ม 9 แปลงรอบตัว",
                    resultItemKey = CozyItemDB.WateringCanSilver, coinCost = 80,
                    ingredients = new List<CozyCraftIngredient> { new CozyCraftIngredient(CozyItemDB.MatIron, 3), new CozyCraftIngredient(CozyItemDB.MatWood, 4) }
                },
                new CozyCraftRecipe {
                    id = "craft_can_g", category = 0, title = "บัวรดน้ำทองคำ (รด 5x5 + เร่งโต)", desc = "รดน้ำ 25 แปลง + เร่งผักโตทันที 15%",
                    resultItemKey = CozyItemDB.WateringCanGold, coinCost = 260,
                    ingredients = new List<CozyCraftIngredient> { new CozyCraftIngredient(CozyItemDB.MatIron, 6), new CozyCraftIngredient(CozyItemDB.MatPearl, 2), new CozyCraftIngredient(CozyItemDB.DuckEgg, 2) }
                },
                new CozyCraftRecipe {
                    id = "craft_hoe_s", category = 0, title = "จอบเหล็กเงิน", desc = "ขุดแปลงดินพร้อมโอกาสได้หินแร่ & เหรียญ",
                    resultItemKey = CozyItemDB.HoeSilver, coinCost = 75,
                    ingredients = new List<CozyCraftIngredient> { new CozyCraftIngredient(CozyItemDB.MatIron, 3), new CozyCraftIngredient(CozyItemDB.MatWood, 5) }
                },
                new CozyCraftRecipe {
                    id = "craft_hoe_g", category = 0, title = "จอบทองคำ", desc = "ขุดแปลงดินชุ่มน้ำทันที + โอกาสเจอแร่เหล็ก",
                    resultItemKey = CozyItemDB.HoeGold, coinCost = 240,
                    ingredients = new List<CozyCraftIngredient> { new CozyCraftIngredient(CozyItemDB.MatIron, 5), new CozyCraftIngredient(CozyItemDB.MatPearl, 2), new CozyCraftIngredient("pumpkin", 2) }
                },
                new CozyCraftRecipe {
                    id = "craft_rod_s", category = 0, title = "เบ็ดโปรคาร์บอน", desc = "ปลากินเบ็ดไวขึ้น 40% + เพิ่มโอกาสปลาแรร์",
                    resultItemKey = CozyItemDB.FishingRodSilver, coinCost = 90,
                    ingredients = new List<CozyCraftIngredient> { new CozyCraftIngredient(CozyItemDB.MatWood, 5), new CozyCraftIngredient(CozyItemDB.MatCloth, 2), new CozyCraftIngredient(CozyItemDB.MatIron, 2) }
                },
                new CozyCraftRecipe {
                    id = "craft_rod_g", category = 0, title = "เบ็ดสมุทรทองคำ", desc = "ตกไว 2 เท่า + โอกาสได้ปลา x2 & ไข่มุกทะเล!",
                    resultItemKey = CozyItemDB.FishingRodGold, coinCost = 280,
                    ingredients = new List<CozyCraftIngredient> { new CozyCraftIngredient(CozyItemDB.MatIron, 4), new CozyCraftIngredient(CozyItemDB.MatPearl, 3), new CozyCraftIngredient("clownfish", 1) }
                },

                // หมวด 1: เฟอร์นิเจอร์แต่งบ้าน & สิ่งปลูกสร้างฟาร์ม
                new CozyCraftRecipe {
                    id = "craft_lamp", category = 1, title = "โคมไฟสวนอบอุ่น (+8 สวยงาม)", desc = "เสาไฟส่องสว่างแต่งบ้านและทางเดิน",
                    resultItemKey = "dec_lamp", coinCost = 15,
                    ingredients = new List<CozyCraftIngredient> { new CozyCraftIngredient(CozyItemDB.MatWood, 2), new CozyCraftIngredient(CozyItemDB.MatIron, 1) }
                },
                new CozyCraftRecipe {
                    id = "craft_bench", category = 1, title = "ม้านั่งไม้โอ๊ค (+12 สวยงาม)", desc = "ม้านั่งพักผ่อนในสวนหรือในบ้าน",
                    resultItemKey = "dec_bench", coinCost = 20,
                    ingredients = new List<CozyCraftIngredient> { new CozyCraftIngredient(CozyItemDB.MatWood, 4), new CozyCraftIngredient(CozyItemDB.MatStone, 1) }
                },
                new CozyCraftRecipe {
                    id = "craft_table", category = 1, title = "โต๊ะน้ำชาพาสเทล (+16 สวยงาม)", desc = "ชุดโต๊ะน้ำชาแสนหวานแต่งห้องรับแขก",
                    resultItemKey = "dec_table", coinCost = 25,
                    ingredients = new List<CozyCraftIngredient> { new CozyCraftIngredient(CozyItemDB.MatWood, 4), new CozyCraftIngredient(CozyItemDB.MatCloth, 2) }
                },
                new CozyCraftRecipe {
                    id = "craft_bed", category = 1, title = "เตียงไม้ผ้านวมนุ่ม (+22 สวยงาม)", desc = "เตียงนอนนุ่มฟูแต่งห้องนอนในบ้าน",
                    resultItemKey = "dec_bed", coinCost = 35,
                    ingredients = new List<CozyCraftIngredient> { new CozyCraftIngredient(CozyItemDB.MatWood, 5), new CozyCraftIngredient(CozyItemDB.MatCloth, 4) }
                },
                new CozyCraftRecipe {
                    id = "craft_shelf", category = 1, title = "ตู้หนังสือไม้หอม (+20 สวยงาม)", desc = "ชั้นหนังสือไม้คลาสสิกแต่งมุมห้อง",
                    resultItemKey = "dec_bookshelf", coinCost = 30,
                    ingredients = new List<CozyCraftIngredient> { new CozyCraftIngredient(CozyItemDB.MatWood, 6) }
                },
                new CozyCraftRecipe {
                    id = "craft_arch", category = 1, title = "ซุ้มกุหลาบหวาน (+28 สวยงาม)", desc = "ซุ้มไม้เลื้อยดอกกุหลาบแต่งหน้าบ้าน",
                    resultItemKey = "dec_arch", coinCost = 45,
                    ingredients = new List<CozyCraftIngredient> { new CozyCraftIngredient(CozyItemDB.MatWood, 5), new CozyCraftIngredient("strawberry", 2) }
                },
                new CozyCraftRecipe {
                    id = "craft_fountain", category = 1, title = "น้ำพุหินอ่อน 2 ชั้น (+38 สวยงาม)", desc = "น้ำพุประดับลานบ้านสุดหรูหรา",
                    resultItemKey = "dec_fountain", coinCost = 80,
                    ingredients = new List<CozyCraftIngredient> { new CozyCraftIngredient(CozyItemDB.MatStone, 8), new CozyCraftIngredient(CozyItemDB.MatPearl, 1) }
                },
                new CozyCraftRecipe {
                    id = "craft_windmill", category = 1, title = "กังหันลมไม้ฟาร์ม (+52 สวยงาม)", desc = "สิ่งปลูกสร้างกังหันลมใบพัดหมุนรับลม",
                    resultItemKey = "dec_windmill", coinCost = 140,
                    ingredients = new List<CozyCraftIngredient> { new CozyCraftIngredient(CozyItemDB.MatWood, 10), new CozyCraftIngredient(CozyItemDB.MatStone, 6), new CozyCraftIngredient(CozyItemDB.MatCloth, 4) }
                },
                new CozyCraftRecipe {
                    id = "craft_statue", category = 1, title = "รูปปั้นเป็ดทองนำโชค (+70 สวยงาม)", desc = "รูปปั้นทองคำแท้ เพิ่มโบนัสราคาขายสูงสุด",
                    resultItemKey = "dec_duckstatue", coinCost = 220,
                    ingredients = new List<CozyCraftIngredient> { new CozyCraftIngredient(CozyItemDB.MatStone, 6), new CozyCraftIngredient(CozyItemDB.DuckEgg, 3), new CozyCraftIngredient(CozyItemDB.MatPearl, 2) }
                },

                // หมวด 2: คราฟชุดแฟชั่นตัวละครสุดแรร์ (ปลดล็อกในห้องแต่งตัว + สวมใส่ทันที)
                new CozyCraftRecipe {
                    id = "fash_crown", category = 2, title = "มงกุฎราชาฟาร์มทองคำ", desc = "หมวกแฟชั่นแรร์ ประดับอัญมณีระยิบระยับ",
                    fashionUnlockId = "hat_10", fashionCat = 5, fashionOptionIdx = 10, coinCost = 180,
                    ingredients = new List<CozyCraftIngredient> { new CozyCraftIngredient(CozyItemDB.MatIron, 4), new CozyCraftIngredient(CozyItemDB.MatPearl, 2), new CozyCraftIngredient(CozyItemDB.DuckEgg, 2) }
                },
                new CozyCraftRecipe {
                    id = "fash_witch", category = 2, title = "หมวกแม่มดพฤกษา", desc = "หมวกทรงสูงสีม่วงประดับริบบิ้นทอง",
                    fashionUnlockId = "hat_11", fashionCat = 5, fashionOptionIdx = 11, coinCost = 110,
                    ingredients = new List<CozyCraftIngredient> { new CozyCraftIngredient(CozyItemDB.MatCloth, 4), new CozyCraftIngredient("pumpkin", 2) }
                },
                new CozyCraftRecipe {
                    id = "fash_piratehat", category = 2, title = "หมวกกัปตันโจรสลัด", desc = "หมวกกัปตันแห่งท้องทะเลสุดเท่",
                    fashionUnlockId = "hat_12", fashionCat = 5, fashionOptionIdx = 12, coinCost = 130,
                    ingredients = new List<CozyCraftIngredient> { new CozyCraftIngredient(CozyItemDB.MatCloth, 4), new CozyCraftIngredient("squid", 1), new CozyCraftIngredient(CozyItemDB.MatPearl, 1) }
                },
                new CozyCraftRecipe {
                    id = "fash_beehat", category = 2, title = "ที่คาดผมหนวดผึ้งน้อย", desc = "หนวดผึ้งดุ๊กดิ๊กสีเหลืองทองสุดคิ้วท์",
                    fashionUnlockId = "hat_13", fashionCat = 5, fashionOptionIdx = 13, coinCost = 95,
                    ingredients = new List<CozyCraftIngredient> { new CozyCraftIngredient(CozyItemDB.MatCloth, 3), new CozyCraftIngredient("corn", 3) }
                },
                new CozyCraftRecipe {
                    id = "fash_maid", category = 2, title = "ชุดเมดคาเฟ่พาสเทล", desc = "ชุดคาเฟ่ระบายลูกไม้สีชมพูหวาน",
                    fashionUnlockId = "top_10", fashionCat = 6, fashionOptionIdx = 10, coinCost = 140,
                    ingredients = new List<CozyCraftIngredient> { new CozyCraftIngredient(CozyItemDB.MatCloth, 5), new CozyCraftIngredient("strawberry", 2), new CozyCraftIngredient(CozyItemDB.Milk, 2) }
                },
                new CozyCraftRecipe {
                    id = "fash_captain", category = 2, title = "เสื้อโค้ทกัปตันทะเล", desc = "เสื้อโค้ทเดินเรือขลิบทองสุดสง่า",
                    fashionUnlockId = "top_11", fashionCat = 6, fashionOptionIdx = 11, coinCost = 160,
                    ingredients = new List<CozyCraftIngredient> { new CozyCraftIngredient(CozyItemDB.MatCloth, 5), new CozyCraftIngredient("seabass", 2), new CozyCraftIngredient(CozyItemDB.MatPearl, 1) }
                },
                new CozyCraftRecipe {
                    id = "fash_kimono", category = 2, title = "ชุดกิโมโนซากุระ", desc = "ชุดกิโมโนสีชมพูซากุระคาดโอบิสีแดง",
                    fashionUnlockId = "top_12", fashionCat = 6, fashionOptionIdx = 12, coinCost = 175,
                    ingredients = new List<CozyCraftIngredient> { new CozyCraftIngredient(CozyItemDB.MatCloth, 6), new CozyCraftIngredient("carp", 2) }
                },
                new CozyCraftRecipe {
                    id = "fash_beesuit", category = 2, title = "ชุดผึ้งน้อยดุ๊กดิ๊ก", desc = "เสื้อลายผึ้งน้อยสีเหลืองสลับดำสุดน่ารัก",
                    fashionUnlockId = "top_13", fashionCat = 6, fashionOptionIdx = 13, coinCost = 120,
                    ingredients = new List<CozyCraftIngredient> { new CozyCraftIngredient(CozyItemDB.MatCloth, 4), new CozyCraftIngredient("corn", 3), new CozyCraftIngredient(CozyItemDB.ChickenEgg, 2) }
                }
            };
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

        public int Add(string key, int count)
        {
            CozyItemDef def = CozyItemDB.Get(key);
            if (def == null || count <= 0) return count;
            int max = def.maxStack;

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

        public bool ConsumeKey(string key, int amount)
        {
            if (CountOf(key) < amount) return false;
            int left = amount;
            for (int i = Total - 1; i >= 0 && left > 0; i--)
            {
                CozyItemStack s = slots[i];
                if (!s.IsEmpty && s.key == key)
                {
                    int take = Mathf.Min(s.count, left);
                    s.count -= take;
                    if (s.count <= 0) s.Clear();
                    left -= take;
                }
            }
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
    // การแต่งตัวละคร (รวมชุดแฟชั่นพิเศษ 8 ชิ้นจากการคราฟ!)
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

        // หมวก 0..9 พื้นฐาน + 10..13 แฟชั่นคราฟพิเศษ
        public static readonly string[] HatNames =
        {
            "ไม่ใส่", "แก๊ปโคลเวอร์", "หมวกฟาง", "บีนนี่", "มงกุฎดอกไม้",
            "หูกระต่าย", "หมวกกบ", "หมวกเชฟ", "หูแมว", "บักเก็ต",
            "มงกุฎทอง", "หมวกแม่มด", "หมวกกัปตัน", "หนวดผึ้ง"
        };

        // เสื้อ 0..9 พื้นฐาน + 10..13 แฟชั่นคราฟพิเศษ
        public static readonly string[] TopNames =
        {
            "กั๊กฟ้า", "เสื้อยืดแดง", "ฮู้ดเขียว", "ลายทาง", "เอี๊ยมยีนส์",
            "สเวตเตอร์ชมพู", "แจ็กเก็ตเหลือง", "ผ้ากันเปื้อน", "เสื้อยืดม่วง", "เสื้อกล้าม",
            "เมดคาเฟ่", "โค้ทกัปตัน", "กิโมโนซากุระ", "ชุดผึ้งน้อย"
        };
        public static readonly int[] TopStyle = { 0, 1, 2, 3, 4, 5, 6, 7, 1, 8, 7, 6, 0, 3 };
        public static readonly string[] TopMain =
        {
            "#4A74B0", "#E5534B", "#5DAA4E", "#3D5A99", "#4F78B8",
            "#F49AC1", "#F2C14E", "#F7F3EA", "#9B6BD6", "#F7F3EA",
            "#FFFFFF", "#1E3A8A", "#F9A8D4", "#FACC15"
        };
        public static readonly string[] TopAccent =
        {
            "#FFF7EA", "#FFF7EA", "#3E8A36", "#FFFFFF", "#FFF7EA",
            "#FFFFFF", "#FFF7EA", "#E07A5F", "#FFFFFF", "#7FB8E8",
            "#F472B6", "#FACC15", "#E11D48", "#1F2937"
        };

        public static readonly string[] BottomNames = { "ขาสั้นน้ำตาล", "ยีนส์ขายาว", "กระโปรงชมพู", "ขาสั้นเขียว", "ขายาวดำ", "กระโปรงฟ้า", "ขาสั้นแดง", "ขายาวครีม", "กระโปรงเหลือง", "ขาสั้นม่วง" };
        public static readonly int[] BottomStyle = { 0, 1, 2, 0, 1, 2, 0, 1, 2, 0 };
        public static readonly string[] BottomHex = { "#5B4636", "#3F6CB0", "#F49AC1", "#4E8F3E", "#2E2B2A", "#7FB8E8", "#D9483B", "#EADBC0", "#F2C14E", "#8A63C9" };

        public static readonly string[] ShoeNames = { "บูทน้ำตาล", "ผ้าใบแดง", "ผ้าใบขาว", "บูทยางเหลือง", "รองเท้าแตะ", "บูทดำ", "ผ้าใบฟ้า", "รองเท้าชมพู", "บูทเขียว", "ผ้าใบม่วง" };
        public static readonly int[] ShoeStyle = { 0, 1, 1, 0, 2, 0, 1, 1, 0, 1 };
        public static readonly string[] ShoeHex = { "#6E4528", "#E5534B", "#F5F5F5", "#F2C14E", "#C68B59", "#2E2B2A", "#5B8DEF", "#F49AC1", "#4E8F3E", "#9B6BD6" };

        // สีผนังบ้านและหลังคาบ้านของเรา (ตกแต่งได้ฟรีที่เมนูแต่งบ้าน)
        public static readonly string[] HouseWallNames = { "ครีมอบอุ่น", "ชมพูซากุระ", "ฟ้าพาสเทล", "เขียวมัทฉะ", "เหลืองวานิลลา", "ม่วงลาเวนเดอร์" };
        public static readonly string[] HouseWallHex = { "#FFF3DC", "#FCE7F3", "#E0F2FE", "#DCFCE7", "#FEF9C3", "#F3E8FF" };
        public static readonly string[] HouseRoofNames = { "ส้มอิฐคลาสสิก", "แดงเบอร์กันดี", "ฟ้าคราม", "เขียวสน", "ชมพูพีช", "น้ำตาลไม้โอ๊ค" };
        public static readonly string[] HouseRoofHex = { "#D96B3B", "#BE123C", "#2563EB", "#15803D", "#EC4899", "#6D4C3D" };

        public static int OptionCount(int cat)
        {
            if (cat == 0) return 2;
            if (cat == 5) return HatNames.Length;
            if (cat == 6) return TopNames.Length;
            return 10;
        }

        public static string GetFashionUnlockKey(int cat, int idx)
        {
            if (cat == 5 && idx >= 10) return "hat_" + idx;
            if (cat == 6 && idx >= 10) return "top_" + idx;
            return null;
        }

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
                case 5: return CozyModelFactory.Hex(new[] { "#E5E7EB", "#FFFFFF", "#E9C46A", "#E5534B", "#F49AC1", "#FFFFFF", "#6CC24A", "#FFFFFF", "#6A412A", "#5B8DEF", "#FACC15", "#7E22CE", "#1E293B", "#F59E0B" }[i]);
                case 6: return CozyModelFactory.Hex(TopMain[i]);
                case 7: return CozyModelFactory.Hex(BottomHex[i]);
                default: return CozyModelFactory.Hex(ShoeHex[i]);
            }
        }

        public static CozyAppearance Random()
        {
            CozyAppearance a = new CozyAppearance();
            for (int c = 0; c < Categories.Length; c++)
            {
                int max = (c == 5 || c == 6) ? 10 : OptionCount(c);
                a.Set(c, UnityEngine.Random.Range(0, max));
            }
            return a;
        }
    }

    // ====================================================================
    // การตั้งค่า (เสียง / การบังคับ)
    // ====================================================================
    public enum CozyControlMode { Tap = 0, Joystick = 1, Both = 2 }

    public static class CozySettings
    {
        public static float Volume = 0.8f;
        public static bool Muted;
        public static CozyControlMode ControlMode = CozyControlMode.Both;
        public static int JoystickSize = 1;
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
