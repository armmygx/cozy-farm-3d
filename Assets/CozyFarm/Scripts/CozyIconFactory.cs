using System.Collections.Generic;
using UnityEngine;

namespace CozyFarm
{
    /// <summary>
    /// วาดไอคอน 2D น่ารักๆ สำหรับปุ่ม UI, อุปกรณ์เงิน/ทอง, วัสดุคราฟ, เฟอร์นิเจอร์ 10 ชนิด,
    /// และสร้างแผนที่ Minimap 2D แสดงทั้งฟาร์ม บ้าน คอกไก่/วัว แม่น้ำ สะพาน ทะเล และหมู่บ้าน
    /// </summary>
    public static class CozyIconFactory
    {
        private static readonly Dictionary<string, Sprite> _cache = new Dictionary<string, Sprite>();
        private static Font _thaiFont;
        private static Font _thaiRegularFont;

        // ขอบเขตพิกัดโลกจริงที่ใช้แสดงบน Minimap (ครอบคลุมฟาร์มปศุสัตว์ซ้ายสุด ถึงหมู่บ้านขวาสุด และทะเลด้านล่าง)
        public const float MapMinX = -20f;
        public const float MapMaxX = 31f;
        public const float MapMinZ = -14.5f;
        public const float MapMaxZ = 8.5f;

        public static Font GetThaiFont(bool bold = true)
        {
            if (bold && _thaiFont != null) return _thaiFont;
            if (!bold && _thaiRegularFont != null) return _thaiRegularFont;

            Font loaded = Resources.Load<Font>(bold ? "Fonts/Kanit-SemiBold" : "Fonts/Kanit-Regular");
            if (loaded == null) loaded = Resources.Load<Font>("Fonts/Kanit-SemiBold");
            if (loaded == null) loaded = Resources.Load<Font>("Fonts/Kanit-Regular");
            if (loaded == null) loaded = Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");
            if (loaded == null) loaded = Resources.GetBuiltinResource<Font>("Arial.ttf");

            if (bold) _thaiFont = loaded;
            else _thaiRegularFont = loaded;
            return loaded;
        }

        // ====================================================================
        // แผนที่พื้นหลัง Minimap (วาดภูมิประเทศจริง: ฟาร์ม บ้าน เล้าไก่ โรงนา บ่อน้ำ แม่น้ำ 2 สะพาน ทะเล หมู่บ้าน)
        // ====================================================================
        public static Sprite GetMinimapTerrainSprite()
        {
            if (_cache.TryGetValue("minimap_terrain_v3", out Sprite sp) && sp != null) return sp;

            int w = 256, h = 128;
            Texture2D t = NewTex(w, h);
            Color grass = Hex("#9CD38A");
            Color highGrass = Hex("#82BE72");
            Color sandRoad = Hex("#F3E3A2");
            Color beach = Hex("#FDE68A");
            Color ocean = Hex("#0284C7");
            Color river = Hex("#38BDF8");
            Color bridge = Hex("#B47B46");
            Color soil = Hex("#C29B6B");

            for (int py = 0; py < h; py++)
            {
                float wz = Mathf.Lerp(MapMinZ, MapMaxZ, (py + 0.5f) / h);
                for (int px = 0; px < w; px++)
                {
                    float wx = Mathf.Lerp(MapMinX, MapMaxX, (px + 0.5f) / w);
                    Color c = grass;

                    if (wz > 4.2f) c = highGrass;
                    // ชายหาดและทะเลด้านล่าง
                    if (wz < -7.1f) c = beach;
                    if (wz < -9.8f) c = ocean;

                    // แม่น้ำคั่นฟาร์มกับหมู่บ้าน (x ~ 11.0)
                    if (wx >= 9.7f && wx <= 12.3f && wz >= -9.8f)
                        c = river;

                    // สะพานไม้หลัก (z: -1.75..1.75) & สะพานไม้ริมหาด (z: -8.9..-7.4)
                    if (wx >= 9.3f && wx <= 12.7f && ((wz >= -1.75f && wz <= 1.75f) || (wz >= -8.9f && wz <= -7.4f)))
                        c = bridge;

                    // ท่าเรือทะเล
                    if (wx >= 10.1f && wx <= 11.9f && wz >= -12.0f && wz <= -9.5f)
                        c = bridge;

                    // ถนนหลักเชื่อมฟาร์ม -> สะพาน -> หมู่บ้าน
                    if ((wz >= -0.9f && wz <= 0.9f && wx >= -11f && wx <= 28.5f) ||
                        (wz >= 1.2f && wz <= 2.4f && wx >= -8f && wx <= 9.5f))
                        if (c == grass) c = sandRoad;

                    // บ่อน้ำเป็ดน้อย
                    float pdx = (wx + 1.35f) / 2.55f, pdz = (wz - 0.35f) / 1.35f;
                    if (pdx * pdx + pdz * pdz <= 1f) c = river;

                    // แปลงผักหลัก
                    if (wx >= -4.6f && wx <= 5.4f && wz >= -5.8f && wz <= -1.7f)
                        c = soil;

                    // โซนปศุสัตว์ (เล้าไก่ & โรงนาวัวฝั่งซ้าย)
                    if (wx >= -18.5f && wx <= -10.0f && wz >= -6.4f && wz <= 0.2f)
                        c = Hex("#B9DF90");

                    t.SetPixel(px, py, c);
                }
            }

            // วาดหลังคาบ้านและอาคารหมู่บ้านลงบนแผนที่ให้เห็นตำแหน่งชัดเจน
            PaintMapBuilding(t, -12.8f, 3.6f, 5.2f, 4.0f, Hex("#E07A5F")); // บ้านของเรา
            PaintMapBuilding(t, -15.6f, -1.6f, 3.2f, 2.4f, Hex("#EF4444")); // เล้าไก่
            PaintMapBuilding(t, -15.6f, -4.8f, 3.8f, 2.8f, Hex("#B91C1C")); // โรงนาวัว
            PaintMapBuilding(t, 4.55f, 3.15f, 4.0f, 2.6f, Hex("#C96B3B"));  // ร้านอาหาร Text Restaurant

            // 5 อาคารในหมู่บ้านฝั่งขวา
            PaintMapBuilding(t, 16.5f, 4.3f, 3.6f, 2.5f, Hex("#3B82F6"));   // โรงเรียน
            PaintMapBuilding(t, 21.5f, 4.3f, 3.6f, 2.5f, Hex("#10B981"));   // โรงพยาบาล
            PaintMapBuilding(t, 26.5f, 4.3f, 3.6f, 2.5f, Hex("#1E3A8A"));   // สถานีตำรวจ
            PaintMapBuilding(t, 16.5f, -4.3f, 3.6f, 2.5f, Hex("#EC4899"));  // ร้านค้าหมู่บ้าน
            PaintMapBuilding(t, 22.5f, -4.3f, 3.6f, 2.5f, Hex("#65A30D"));  // ร้านเกษตร

            t.Apply();
            sp = MakeSprite(t);
            _cache["minimap_terrain_v3"] = sp;
            return sp;
        }

        private static void PaintMapBuilding(Texture2D t, float wx, float wz, float sx, float sz, Color col)
        {
            int x0 = Mathf.Clamp(Mathf.RoundToInt(((wx - sx * 0.5f - MapMinX) / (MapMaxX - MapMinX)) * t.width), 1, t.width - 2);
            int x1 = Mathf.Clamp(Mathf.RoundToInt(((wx + sx * 0.5f - MapMinX) / (MapMaxX - MapMinX)) * t.width), 1, t.width - 2);
            int y0 = Mathf.Clamp(Mathf.RoundToInt(((wz - sz * 0.5f - MapMinZ) / (MapMaxZ - MapMinZ)) * t.height), 1, t.height - 2);
            int y1 = Mathf.Clamp(Mathf.RoundToInt(((wz + sz * 0.5f - MapMinZ) / (MapMaxZ - MapMinZ)) * t.height), 1, t.height - 2);
            Color border = Hex("#2A1B12");
            for (int y = y0; y <= y1; y++)
                for (int x = x0; x <= x1; x++)
                    t.SetPixel(x, y, (x == x0 || x == x1 || y == y0 || y == y1) ? border : col);
        }

        // ====================================================================
        // กรอบ UI 9-Slice โค้งมน & ช่อง Hotbar สไตล์ Minecraft
        // ====================================================================
        public static Sprite GetCozyButtonSprite(Color fill, Color border, int radius = 14, int borderPx = 3)
        {
            string key = $"btn_{ColorUtility.ToHtmlStringRGBA(fill)}_{ColorUtility.ToHtmlStringRGBA(border)}_{radius}_{borderPx}";
            if (_cache.TryGetValue(key, out Sprite sp) && sp != null) return sp;

            int size = 64;
            Texture2D tex = NewTex(size, size);
            Color highlight = Color.Lerp(fill, Color.white, 0.25f);
            Color bottomShade = Color.Lerp(fill, border, 0.28f);

            for (int y = 0; y < size; y++)
            {
                for (int x = 0; x < size; x++)
                {
                    float d = SdfRoundRect(x + 0.5f, y + 0.5f, size * 0.5f, size * 0.5f, size * 0.5f - 1.5f, size * 0.5f - 1.5f, radius);
                    if (d > 0.8f) { tex.SetPixel(x, y, Color.clear); continue; }
                    float alpha = Mathf.Clamp01(0.8f - d);
                    Color c = d > -borderPx ? border : (y >= size - borderPx - 3 ? highlight : (y <= borderPx + 3 ? bottomShade : fill));
                    c.a *= alpha;
                    tex.SetPixel(x, y, c);
                }
            }
            tex.Apply();
            int b = Mathf.Clamp(radius + borderPx + 2, 8, 24);
            sp = Sprite.Create(tex, new Rect(0, 0, size, size), new Vector2(0.5f, 0.5f), 100f, 0, SpriteMeshType.FullRect, new Vector4(b, b, b, b));
            _cache[key] = sp;
            return sp;
        }

        public static Sprite GetMinecraftSlotSprite(bool selected)
        {
            string key = selected ? "mc_slot_sel" : "mc_slot_norm";
            if (_cache.TryGetValue(key, out Sprite sp) && sp != null) return sp;

            int s = 64;
            Texture2D tex = NewTex(s, s);
            Color outerFrame = selected ? Hex("#FFF7D6") : Hex("#3B2D23", 0.92f);
            Color midFrame = selected ? Hex("#F59E0B") : Hex("#6B5341", 0.92f);
            Color wellBg = selected ? Hex("#6D5745", 0.94f) : Hex("#4A3A2E", 0.88f);
            Color shadowEdge = Hex("#261C15", 0.95f);
            Color lightEdge = Hex("#9C826B", 0.92f);

            for (int y = 0; y < s; y++)
            {
                for (int x = 0; x < s; x++)
                {
                    if ((x < 2 && y < 2) || (x < 2 && y >= s - 2) || (x >= s - 2 && y < 2) || (x >= s - 2 && y >= s - 2))
                    {
                        tex.SetPixel(x, y, Color.clear);
                        continue;
                    }
                    int borderW = selected ? 4 : 3;
                    if (x < borderW || x >= s - borderW || y < borderW || y >= s - borderW)
                        tex.SetPixel(x, y, outerFrame);
                    else if (selected && (x < 7 || x >= s - 7 || y < 7 || y >= s - 7))
                        tex.SetPixel(x, y, midFrame);
                    else
                    {
                        int inset = selected ? 7 : 3;
                        if (y >= s - inset - 3 || x < inset + 3) tex.SetPixel(x, y, shadowEdge);
                        else if (y < inset + 3 || x >= s - inset - 3) tex.SetPixel(x, y, lightEdge);
                        else tex.SetPixel(x, y, wellBg);
                    }
                }
            }
            tex.Apply();
            sp = Sprite.Create(tex, new Rect(0, 0, s, s), new Vector2(0.5f, 0.5f), 100f, 0, SpriteMeshType.FullRect, new Vector4(12, 12, 12, 12));
            _cache[key] = sp;
            return sp;
        }

        public static Sprite GetJoystickRingSprite()
        {
            if (_cache.TryGetValue("joy_ring", out Sprite sp) && sp != null) return sp;
            int s = 96;
            Texture2D tex = NewTex(s, s);
            float cx = s * 0.5f, cy = s * 0.5f;
            for (int y = 0; y < s; y++)
                for (int x = 0; x < s; x++)
                {
                    float r = Vector2.Distance(new Vector2(x + 0.5f, y + 0.5f), new Vector2(cx, cy));
                    float outerAlpha = Mathf.Clamp01(45f - r);
                    if (outerAlpha <= 0f) { tex.SetPixel(x, y, Color.clear); continue; }
                    float ring = Mathf.Clamp01(1f - Mathf.Abs(r - 42.5f) * 0.7f);
                    Color c = Color.Lerp(new Color(1f, 0.98f, 0.94f, 0.35f), new Color(1f, 0.98f, 0.92f, 0.95f), ring);
                    c.a *= outerAlpha;
                    tex.SetPixel(x, y, c);
                }
            tex.Apply();
            sp = MakeSprite(tex);
            _cache["joy_ring"] = sp;
            return sp;
        }

        public static Sprite GetJoystickKnobSprite()
        {
            if (_cache.TryGetValue("joy_knob", out Sprite sp) && sp != null) return sp;
            int s = 64;
            Texture2D tex = NewTex(s, s);
            float cx = s * 0.5f, cy = s * 0.5f;
            for (int y = 0; y < s; y++)
                for (int x = 0; x < s; x++)
                {
                    float r = Vector2.Distance(new Vector2(x + 0.5f, y + 0.5f), new Vector2(cx, cy));
                    float a = Mathf.Clamp01(28.5f - r);
                    if (a <= 0f) { tex.SetPixel(x, y, Color.clear); continue; }
                    float hi = Mathf.Clamp01(1f - Vector2.Distance(new Vector2(x, y), new Vector2(cx - 6f, cy + 7f)) / 18f);
                    Color c = Color.Lerp(new Color(0.98f, 0.95f, 0.88f, 0.85f), new Color(1f, 1f, 1f, 1f), hi * 0.5f);
                    c.a *= a;
                    tex.SetPixel(x, y, c);
                }
            tex.Apply();
            sp = MakeSprite(tex);
            _cache["joy_knob"] = sp;
            return sp;
        }

        // ====================================================================
        // ไอคอนปุ่มเมนู UI 2D น่ารักๆ (กระเป๋า / ตั้งค่า / แต่งตัว / บ้าน / สกิล / คราฟ / เหรียญ)
        // ====================================================================
        public static Sprite GetBrownBagIcon()
        {
            if (_cache.TryGetValue("ui_bag", out Sprite sp) && sp != null) return sp;
            Texture2D t = NewTex(64, 64);
            Color outline = Hex("#3A2112"), body = Hex("#A96E3E"), bodyDark = Hex("#87532A"), flap = Hex("#C28450"), pocket = Hex("#925B31"), gold = Hex("#FACC15");

            DrawRing(t, 32, 49, 8.5f, 3.2f, outline);
            DrawRing(t, 32, 49, 8.5f, 1.8f, bodyDark);
            DrawRoundRect(t, 32, 26, 20, 19, 9, outline);
            DrawRoundRect(t, 32, 26, 17.5f, 16.5f, 7.5f, body);
            DrawRoundRect(t, 32, 18, 17f, 8.5f, 6f, bodyDark);
            DrawRoundRect(t, 32, 19, 12.5f, 7.5f, 4f, outline);
            DrawRoundRect(t, 32, 19, 10.7f, 5.8f, 3f, pocket);
            DrawRoundRect(t, 32, 36, 18.5f, 8.5f, 6f, outline);
            DrawRoundRect(t, 32, 36.5f, 16.5f, 6.7f, 5f, flap);
            DrawRoundRect(t, 32, 31, 4.5f, 8.5f, 2f, outline);
            DrawRoundRect(t, 32, 31, 3.0f, 7.0f, 1.5f, bodyDark);
            DrawRoundRect(t, 32, 29, 5.6f, 4.6f, 2f, outline);
            DrawRoundRect(t, 32, 29, 4.0f, 3.1f, 1.2f, gold);
            DrawCircle(t, 30.8f, 30.2f, 1.1f, Hex("#FEF9C3"));
            DrawCircle(t, 21f, 38.5f, 2.2f, Hex("#DFAA78"));

            t.Apply();
            sp = MakeSprite(t);
            _cache["ui_bag"] = sp;
            return sp;
        }

        public static Sprite GetHouseIcon()
        {
            if (_cache.TryGetValue("ui_house", out Sprite sp) && sp != null) return sp;
            Texture2D t = NewTex(64, 64);
            Color outline = Hex("#3A2112");
            DrawRoundRect(t, 32, 22, 18f, 14f, 4f, outline);
            DrawRoundRect(t, 32, 22, 15.8f, 11.8f, 3f, Hex("#FFF3DC"));
            DrawRoundRect(t, 32, 17, 5.5f, 8.5f, 2f, outline);
            DrawRoundRect(t, 32, 17, 4.0f, 7.2f, 1.5f, Hex("#B47B46"));
            DrawSegment(t, 11, 34, 32, 51, 5.5f, outline);
            DrawSegment(t, 53, 34, 32, 51, 5.5f, outline);
            DrawSegment(t, 12, 34.5f, 32, 50.5f, 3.6f, Hex("#E07A5F"));
            DrawSegment(t, 52, 34.5f, 32, 50.5f, 3.6f, Hex("#E07A5F"));
            DrawRoundRect(t, 32, 38, 12f, 5.5f, 2f, Hex("#E07A5F"));
            t.Apply();
            sp = MakeSprite(t);
            _cache["ui_house"] = sp;
            return sp;
        }

        public static Sprite GetSkillStarIcon()
        {
            if (_cache.TryGetValue("ui_skill", out Sprite sp) && sp != null) return sp;
            Texture2D t = NewTex(64, 64);
            Color outline = Hex("#422006"), gold = Hex("#FACC15");
            for (int i = 0; i < 5; i++)
            {
                float a = (i * 72f + 90f) * Mathf.Deg2Rad;
                DrawSegment(t, 32, 32, 32 + Mathf.Cos(a) * 20f, 32 + Mathf.Sin(a) * 20f, 6.2f, outline);
            }
            for (int i = 0; i < 5; i++)
            {
                float a = (i * 72f + 90f) * Mathf.Deg2Rad;
                DrawSegment(t, 32, 32, 32 + Mathf.Cos(a) * 18.5f, 32 + Mathf.Sin(a) * 18.5f, 4.2f, gold);
            }
            DrawCircle(t, 32, 32, 10.5f, Hex("#FEF08A"));
            DrawCircle(t, 29, 36, 3.0f, Color.white);
            t.Apply();
            sp = MakeSprite(t);
            _cache["ui_skill"] = sp;
            return sp;
        }

        public static Sprite GetCraftHammerIcon()
        {
            if (_cache.TryGetValue("ui_craft", out Sprite sp) && sp != null) return sp;
            Texture2D t = NewTex(64, 64);
            Color outline = Hex("#3A2112");
            DrawSegment(t, 14, 14, 42, 42, 4.6f, outline);
            DrawSegment(t, 14, 14, 42, 42, 2.8f, Hex("#B47B46"));
            DrawSegment(t, 33, 49, 49, 33, 7.6f, outline);
            DrawSegment(t, 33, 49, 49, 33, 5.4f, Hex("#94A3B8"));
            DrawCircle(t, 39, 45, 3.0f, Hex("#E2E8F0"));
            t.Apply();
            sp = MakeSprite(t);
            _cache["ui_craft"] = sp;
            return sp;
        }

        public static Sprite GetSettingsGearIcon()
        {
            if (_cache.TryGetValue("ui_gear", out Sprite sp) && sp != null) return sp;
            Texture2D t = NewTex(64, 64);
            Color outline = Hex("#3D281A"), gear = Hex("#E7C697"), gearInner = Hex("#C89D68");
            for (int i = 0; i < 8; i++)
            {
                float a = i * Mathf.PI * 0.25f;
                DrawCircle(t, 32f + Mathf.Cos(a) * 18.5f, 32f + Mathf.Sin(a) * 18.5f, 6.4f, outline);
            }
            DrawCircle(t, 32, 32, 19.5f, outline);
            for (int i = 0; i < 8; i++)
            {
                float a = i * Mathf.PI * 0.25f;
                DrawCircle(t, 32f + Mathf.Cos(a) * 18.2f, 32f + Mathf.Sin(a) * 18.2f, 4.4f, gear);
            }
            DrawCircle(t, 32, 32, 17.0f, gear);
            DrawCircle(t, 32, 32, 11.2f, gearInner);
            DrawCircle(t, 32, 32, 7.6f, outline);
            DrawCircle(t, 32, 32, 5.4f, Hex("#5A3E2B"));
            DrawCircle(t, 26, 39, 2.3f, Hex("#FFF6E5"));
            t.Apply();
            sp = MakeSprite(t);
            _cache["ui_gear"] = sp;
            return sp;
        }

        public static Sprite GetWardrobeIcon()
        {
            if (_cache.TryGetValue("ui_wardrobe", out Sprite sp) && sp != null) return sp;
            Texture2D t = NewTex(64, 64);
            Color outline = Hex("#3A2316"), shirt = Hex("#6FA3E3"), shirtLight = Hex("#97C1F4"), collar = Hex("#FFF7EA");
            DrawSegment(t, 22, 42, 12, 33, 6.8f, outline);
            DrawSegment(t, 42, 42, 52, 33, 6.8f, outline);
            DrawRoundRect(t, 32, 27, 15, 17.5f, 5f, outline);
            DrawSegment(t, 22, 42, 12.5f, 33.5f, 4.8f, shirt);
            DrawSegment(t, 42, 42, 51.5f, 33.5f, 4.8f, shirt);
            DrawRoundRect(t, 32, 27, 13, 15.5f, 4f, shirt);
            DrawCircle(t, 32, 42.5f, 6.2f, collar);
            DrawCircle(t, 32, 44.2f, 4.0f, outline);
            DrawCircle(t, 32, 31f, 1.8f, collar);
            DrawCircle(t, 32, 24f, 1.8f, collar);
            DrawCircle(t, 25f, 34f, 2.2f, shirtLight);
            t.Apply();
            sp = MakeSprite(t);
            _cache["ui_wardrobe"] = sp;
            return sp;
        }

        public static Sprite GetCoinIcon()
        {
            if (_cache.TryGetValue("ui_coin", out Sprite sp) && sp != null) return sp;
            Texture2D t = NewTex(64, 64);
            DrawCircle(t, 32, 32, 22f, Hex("#5C3A14"));
            DrawCircle(t, 32, 32, 19.2f, Hex("#F59E0B"));
            DrawCircle(t, 32, 32, 14.8f, Hex("#FACC15"));
            DrawRoundRect(t, 32, 32, 3.2f, 8.5f, 1.5f, Hex("#B45309"));
            DrawCircle(t, 24, 40, 3.0f, Hex("#FEF9C3"));
            t.Apply();
            sp = MakeSprite(t);
            _cache["ui_coin"] = sp;
            return sp;
        }

        // ====================================================================
        // ไอคอนไอเท็มทั้งหมดในกระเป๋า & ร้านคราฟ & Hotbar
        // ====================================================================
        public static Sprite GetItemIcon(string itemKey)
        {
            if (string.IsNullOrEmpty(itemKey)) return null;
            string key = "item_" + itemKey;
            if (_cache.TryGetValue(key, out Sprite sp) && sp != null) return sp;

            Texture2D t = NewTex(64, 64);
            Color outline = Hex("#352115");

            if (CozyItemDB.IsWateringCan(itemKey))
            {
                Color bodyC = itemKey == CozyItemDB.WateringCanGold ? Hex("#F59E0B") :
                              itemKey == CozyItemDB.WateringCanSilver ? Hex("#94A3B8") : Hex("#3B82F6");
                Color rimC = itemKey == CozyItemDB.WateringCanGold ? Hex("#FEF08A") :
                             itemKey == CozyItemDB.WateringCanSilver ? Hex("#E2E8F0") : Hex("#93C5FD");
                DrawRing(t, 22, 33, 9.5f, 3.8f, outline);
                DrawRing(t, 22, 33, 9.5f, 2.1f, rimC);
                DrawSegment(t, 38, 28, 52, 40, 4.6f, outline);
                DrawSegment(t, 38, 28, 52, 40, 2.7f, rimC);
                DrawCircle(t, 53, 41, 4.6f, outline);
                DrawCircle(t, 53, 41, 3.0f, Hex("#FDE047"));
                DrawRoundRect(t, 31, 25, 13.5f, 11.5f, 5f, outline);
                DrawRoundRect(t, 31, 25, 11.5f, 9.6f, 4f, bodyC);
                DrawRoundRect(t, 31, 33, 9f, 3.2f, 1.5f, rimC);
            }
            else if (CozyItemDB.IsHoe(itemKey))
            {
                Color headC = itemKey == CozyItemDB.HoeGold ? Hex("#FACC15") :
                              itemKey == CozyItemDB.HoeSilver ? Hex("#E2E8F0") : Hex("#94A3B8");
                DrawSegment(t, 14, 14, 46, 46, 4.2f, outline);
                DrawSegment(t, 14, 14, 46, 46, 2.5f, Hex("#B47B46"));
                DrawSegment(t, 38, 50, 52, 34, 5.4f, outline);
                DrawSegment(t, 38, 50, 52, 34, 3.6f, headC);
            }
            else if (CozyItemDB.IsFishingRod(itemKey))
            {
                Color rodC = itemKey == CozyItemDB.FishingRodGold ? Hex("#FACC15") :
                             itemKey == CozyItemDB.FishingRodSilver ? Hex("#38BDF8") : Hex("#D97706");
                DrawSegment(t, 14, 14, 46, 50, 3.8f, outline);
                DrawSegment(t, 14, 14, 46, 50, 2.2f, rodC);
                DrawSegment(t, 46, 50, 48, 26, 1.2f, Hex("#E2E8F0"));
                DrawCircle(t, 48, 23, 5.2f, outline);
                DrawCircle(t, 48, 24, 3.5f, Hex("#EF4444"));
                DrawCircle(t, 48, 21, 3.0f, Color.white);
            }
            else if (itemKey == CozyItemDB.MatWood)
            {
                DrawRoundRect(t, 32, 26, 18f, 8f, 4f, outline);
                DrawRoundRect(t, 32, 26, 16f, 6.2f, 3f, Hex("#A16207"));
                DrawRoundRect(t, 32, 36, 16f, 7.5f, 4f, outline);
                DrawRoundRect(t, 32, 36, 14f, 5.6f, 3f, Hex("#CA8A04"));
                DrawCircle(t, 44, 36, 4.5f, Hex("#FDE68A"));
            }
            else if (itemKey == CozyItemDB.MatStone || itemKey == CozyItemDB.MatIron)
            {
                bool iron = itemKey == CozyItemDB.MatIron;
                DrawCircle(t, 32, 29, 17f, outline);
                DrawCircle(t, 32, 29, 14.8f, iron ? Hex("#94A3B8") : Hex("#78716C"));
                DrawCircle(t, 27, 34, 6.5f, iron ? Hex("#E2E8F0") : Hex("#A8A29E"));
                if (iron) DrawCircle(t, 38, 27, 3.5f, Hex("#FEF08A"));
            }
            else if (itemKey == CozyItemDB.MatCloth)
            {
                DrawRoundRect(t, 32, 31, 17f, 14f, 5f, outline);
                DrawRoundRect(t, 32, 31, 15f, 12f, 4f, Hex("#FBCFE8"));
                DrawCircle(t, 22, 31, 6f, Hex("#F472B6"));
            }
            else if (itemKey == CozyItemDB.MatPearl)
            {
                DrawCircle(t, 32, 32, 16.5f, outline);
                DrawCircle(t, 32, 32, 14.4f, Hex("#F0F9FF"));
                DrawCircle(t, 34, 30, 10f, Hex("#BAE6FD"));
                DrawCircle(t, 27, 38, 4.2f, Color.white);
            }
            else if (itemKey == CozyItemDB.AnimalFeed)
            {
                DrawRoundRect(t, 32, 29, 16f, 18f, 5f, outline);
                DrawRoundRect(t, 32, 29, 14f, 16f, 4f, Hex("#F59E0B"));
                DrawCircle(t, 32, 29, 7.5f, Hex("#FEF3C7"));
            }
            else if (itemKey.StartsWith("dec_"))
            {
                DrawDecorIcon(t, itemKey, outline);
            }
            else if (itemKey.StartsWith("seed_"))
            {
                string crop = itemKey.Substring(5);
                DrawRoundRect(t, 32, 31, 18.5f, 22.5f, 5f, outline);
                DrawRoundRect(t, 32, 31, 16.5f, 20.5f, 4f, Hex("#E6C497"));
                DrawRoundRect(t, 32, 46.5f, 16.5f, 4.2f, 2f, Hex("#C79B67"));
                DrawCircle(t, 32, 28, 11.2f, Hex("#FFF9ED"));
                DrawCropMotif(t, crop, 32f, 27.5f, 0.56f);
            }
            else if (itemKey == CozyItemDB.DuckEgg || itemKey == CozyItemDB.ChickenEgg)
            {
                bool isDuck = itemKey == CozyItemDB.DuckEgg;
                DrawEllipse(t, 32, 30, 15.5f, 19.5f, outline);
                DrawEllipse(t, 32, 30, 13.3f, 17.3f, isDuck ? Hex("#FDE047") : Hex("#FFFBEB"));
                DrawEllipse(t, 30, 33, 9.5f, 12.5f, isDuck ? Hex("#FEF08A") : Color.white);
                DrawCircle(t, 26, 39, 3.2f, Color.white);
            }
            else if (itemKey == CozyItemDB.Milk)
            {
                DrawRoundRect(t, 32, 25, 13f, 17f, 5f, outline);
                DrawRoundRect(t, 32, 25, 11f, 15f, 4f, Color.white);
                DrawRoundRect(t, 32, 45, 7f, 5f, 2f, outline);
                DrawRoundRect(t, 32, 45, 5.2f, 3.4f, 1.5f, Hex("#60A5FA"));
                DrawRoundRect(t, 32, 24, 10.5f, 5f, 2f, Hex("#93C5FD"));
            }
            else if (CozyItemDB.IsFish(itemKey))
            {
                Color fishCol = itemKey == "clownfish" ? Hex("#F97316") :
                                itemKey == "squid" ? Hex("#F472B6") :
                                itemKey == "carp" ? Hex("#EF4444") :
                                itemKey == "mackerel" ? Hex("#38BDF8") :
                                itemKey == "seabass" ? Hex("#94A3B8") :
                                itemKey == "catfish" ? Hex("#64748B") : Hex("#3B82F6");
                DrawSegment(t, 14, 24, 24, 32, 5.5f, outline);
                DrawSegment(t, 14, 40, 24, 32, 5.5f, outline);
                DrawEllipse(t, 35, 32, 16f, 11f, outline);
                DrawSegment(t, 15, 25, 24, 32, 3.5f, fishCol);
                DrawSegment(t, 15, 39, 24, 32, 3.5f, fishCol);
                DrawEllipse(t, 35, 32, 14f, 9f, fishCol);
                DrawCircle(t, 42, 34, 2.5f, Color.white);
                DrawCircle(t, 43, 34, 1.3f, outline);
            }
            else
            {
                DrawCropMotif(t, itemKey, 32f, 31f, 1.0f);
            }

            t.Apply();
            sp = MakeSprite(t);
            _cache[key] = sp;
            return sp;
        }

        private static void DrawDecorIcon(Texture2D t, string key, Color outline)
        {
            if (key == "dec_lamp")
            {
                DrawSegment(t, 32, 12, 32, 42, 3.5f, outline);
                DrawCircle(t, 32, 45, 11f, outline);
                DrawCircle(t, 32, 45, 8.8f, Hex("#FEF08A"));
            }
            else if (key == "dec_flowerpot")
            {
                DrawRoundRect(t, 32, 20, 12f, 9f, 3f, outline);
                DrawRoundRect(t, 32, 20, 10f, 7.2f, 2f, Hex("#C2410C"));
                DrawCircle(t, 32, 38, 12f, Hex("#4ADE80"));
                DrawCircle(t, 28, 42, 4.5f, Hex("#F472B6"));
                DrawCircle(t, 37, 39, 4.5f, Hex("#FACC15"));
            }
            else if (key == "dec_fountain")
            {
                DrawEllipse(t, 32, 22, 20f, 9f, outline);
                DrawEllipse(t, 32, 22, 18f, 7f, Hex("#7DD3FC"));
                DrawRoundRect(t, 32, 34, 6f, 12f, 2f, Hex("#E2E8F0"));
                DrawCircle(t, 32, 47, 6.5f, Hex("#38BDF8"));
            }
            else if (key == "dec_windmill")
            {
                DrawRoundRect(t, 32, 25, 11f, 15f, 3f, outline);
                DrawRoundRect(t, 32, 25, 9f, 13f, 2f, Hex("#D97706"));
                DrawSegment(t, 16, 26, 48, 52, 3.5f, Hex("#FEF3C7"));
                DrawSegment(t, 16, 52, 48, 26, 3.5f, Hex("#FEF3C7"));
            }
            else if (key == "dec_duckstatue")
            {
                DrawCircle(t, 32, 27, 14f, outline);
                DrawCircle(t, 32, 27, 12f, Hex("#FACC15"));
                DrawCircle(t, 36, 41, 9f, Hex("#FDE047"));
                DrawCircle(t, 44, 40, 3.5f, Hex("#F97316"));
            }
            else if (key == "dec_bed")
            {
                DrawRoundRect(t, 32, 28, 20f, 12f, 4f, outline);
                DrawRoundRect(t, 32, 28, 18f, 10f, 3f, Hex("#F472B6"));
                DrawRoundRect(t, 21, 31, 6f, 6f, 2f, Color.white);
            }
            else if (key == "dec_arch")
            {
                DrawRing(t, 32, 28, 16f, 5f, Hex("#4ADE80"));
                DrawCircle(t, 20, 38, 4.5f, Hex("#FB7185"));
                DrawCircle(t, 32, 44, 4.5f, Hex("#F43F5E"));
                DrawCircle(t, 44, 38, 4.5f, Hex("#FB7185"));
            }
            else
            {
                DrawRoundRect(t, 32, 30, 18f, 13f, 4f, outline);
                DrawRoundRect(t, 32, 30, 16f, 11f, 3f, Hex("#D97706"));
                DrawRoundRect(t, 32, 34, 12f, 5f, 2f, Hex("#FEF3C7"));
            }
        }

        private static void DrawCropMotif(Texture2D t, string crop, float cx, float cy, float sc)
        {
            Color outline = Hex("#332015");
            if (crop == "herb")
            {
                for (int i = 0; i < 6; i++)
                {
                    float a = i * Mathf.PI / 3f;
                    DrawCircle(t, cx + Mathf.Cos(a) * 10f * sc, cy + Mathf.Sin(a) * 8.5f * sc, 9.5f * sc, outline);
                }
                for (int i = 0; i < 6; i++)
                {
                    float a = i * Mathf.PI / 3f;
                    DrawCircle(t, cx + Mathf.Cos(a) * 9.5f * sc, cy + Mathf.Sin(a) * 8f * sc, 7.6f * sc, Hex("#4EA83E"));
                }
                DrawCircle(t, cx, cy + 1.5f * sc, 9.5f * sc, Hex("#86EF72"));
                DrawCircle(t, cx - 3f * sc, cy + 4f * sc, 3.2f * sc, Hex("#D9F99D"));
            }
            else if (crop == "carrot")
            {
                DrawSegment(t, cx + 6f * sc, cy + 10f * sc, cx + 13f * sc, cy + 18f * sc, 4.2f * sc, Hex("#4EA83E"));
                DrawSegment(t, cx + 6f * sc, cy + 10f * sc, cx + 5f * sc, cy + 19f * sc, 4.0f * sc, Hex("#65C850"));
                DrawSegment(t, cx - 10f * sc, cy - 11f * sc, cx + 7f * sc, cy + 8f * sc, 9.6f * sc, outline);
                DrawSegment(t, cx - 10f * sc, cy - 11f * sc, cx + 7f * sc, cy + 8f * sc, 7.5f * sc, Hex("#F97316"));
                DrawCircle(t, cx + 4f * sc, cy + 6f * sc, 3.2f * sc, Hex("#FDBA74"));
            }
            else if (crop == "corn")
            {
                DrawEllipse(t, cx, cy + 2f * sc, 11.5f * sc, 18.5f * sc, outline);
                DrawEllipse(t, cx, cy + 3f * sc, 9.2f * sc, 16.2f * sc, Hex("#FACC15"));
                DrawCircle(t, cx - 2.5f * sc, cy + 8f * sc, 3f * sc, Hex("#FEF08A"));
                DrawSegment(t, cx - 8f * sc, cy - 12f * sc, cx - 11f * sc, cy + 3f * sc, 4.8f * sc, Hex("#4EA83E"));
                DrawSegment(t, cx + 8f * sc, cy - 12f * sc, cx + 11f * sc, cy + 3f * sc, 4.8f * sc, Hex("#4EA83E"));
                DrawRoundRect(t, cx, cy - 11f * sc, 8f * sc, 5f * sc, 3f * sc, Hex("#65C850"));
            }
            else if (crop == "tomato")
            {
                DrawCircle(t, cx, cy - 2f * sc, 17.5f * sc, outline);
                DrawCircle(t, cx, cy - 2f * sc, 15.2f * sc, Hex("#EF4444"));
                DrawCircle(t, cx - 5f * sc, cy + 3f * sc, 3.8f * sc, Hex("#FCA5A5"));
                DrawSegment(t, cx - 6f * sc, cy + 12f * sc, cx + 6f * sc, cy + 12f * sc, 3.4f * sc, Hex("#4EA83E"));
                DrawSegment(t, cx, cy + 9f * sc, cx, cy + 17f * sc, 3.2f * sc, Hex("#4EA83E"));
            }
            else if (crop == "pumpkin")
            {
                DrawSegment(t, cx, cy + 12f * sc, cx + 3f * sc, cy + 19f * sc, 3.6f * sc, Hex("#784B2A"));
                DrawEllipse(t, cx - 7f * sc, cy - 2f * sc, 11f * sc, 14.5f * sc, outline);
                DrawEllipse(t, cx + 7f * sc, cy - 2f * sc, 11f * sc, 14.5f * sc, outline);
                DrawEllipse(t, cx, cy - 2f * sc, 12f * sc, 15.5f * sc, outline);
                DrawEllipse(t, cx - 7f * sc, cy - 2f * sc, 9f * sc, 12.5f * sc, Hex("#EA580C"));
                DrawEllipse(t, cx + 7f * sc, cy - 2f * sc, 9f * sc, 12.5f * sc, Hex("#EA580C"));
                DrawEllipse(t, cx, cy - 2f * sc, 9.5f * sc, 13.5f * sc, Hex("#FB923C"));
                DrawCircle(t, cx - 3f * sc, cy + 4f * sc, 3.0f * sc, Hex("#FED7AA"));
            }
            else
            {
                DrawCircle(t, cx, cy + 1f * sc, 15.5f * sc, outline);
                DrawCircle(t, cx, cy - 7f * sc, 11.2f * sc, outline);
                DrawCircle(t, cx, cy + 1f * sc, 13.3f * sc, Hex("#E11D48"));
                DrawCircle(t, cx, cy - 7f * sc, 9.2f * sc, Hex("#E11D48"));
                DrawSegment(t, cx - 8f * sc, cy + 12f * sc, cx + 8f * sc, cy + 12f * sc, 3.8f * sc, Hex("#4EA83E"));
                DrawCircle(t, cx - 4f * sc, cy + 2f * sc, 1.5f * sc, Hex("#FDE047"));
                DrawCircle(t, cx + 4f * sc, cy + 3f * sc, 1.5f * sc, Hex("#FDE047"));
                DrawCircle(t, cx, cy - 5f * sc, 1.5f * sc, Hex("#FDE047"));
            }
        }

        private static Texture2D NewTex(int w, int h)
        {
            Texture2D t = new Texture2D(w, h, TextureFormat.RGBA32, false)
            {
                filterMode = FilterMode.Bilinear,
                wrapMode = TextureWrapMode.Clamp
            };
            t.SetPixels(new Color[w * h]);
            return t;
        }

        private static Sprite MakeSprite(Texture2D t) => Sprite.Create(t, new Rect(0, 0, t.width, t.height), new Vector2(0.5f, 0.5f), 100f);
        private static Color Hex(string h, float a = 1f) => CozyModelFactory.Hex(h, a);

        private static float SdfRoundRect(float px, float py, float cx, float cy, float hx, float hy, float r)
        {
            float dx = Mathf.Abs(px - cx) - (hx - r);
            float dy = Mathf.Abs(py - cy) - (hy - r);
            float outDist = new Vector2(Mathf.Max(dx, 0f), Mathf.Max(dy, 0f)).magnitude;
            float inDist = Mathf.Min(Mathf.Max(dx, dy), 0f);
            return outDist + inDist - r;
        }

        private static void BlendPixel(Texture2D t, int x, int y, Color src, float cov)
        {
            if (cov <= 0f || x < 0 || y < 0 || x >= t.width || y >= t.height) return;
            float a = src.a * Mathf.Clamp01(cov);
            Color dst = t.GetPixel(x, y);
            float outA = a + dst.a * (1f - a);
            if (outA <= 0.0001f) return;
            Color rgb = (src * a + dst * (dst.a * (1f - a))) / outA;
            rgb.a = outA;
            t.SetPixel(x, y, rgb);
        }

        private static void DrawCircle(Texture2D t, float cx, float cy, float r, Color col)
        {
            int x0 = Mathf.FloorToInt(cx - r - 2), x1 = Mathf.CeilToInt(cx + r + 2);
            int y0 = Mathf.FloorToInt(cy - r - 2), y1 = Mathf.CeilToInt(cy + r + 2);
            for (int y = y0; y <= y1; y++)
                for (int x = x0; x <= x1; x++)
                    BlendPixel(t, x, y, col, 0.7f - (Vector2.Distance(new Vector2(x + 0.5f, y + 0.5f), new Vector2(cx, cy)) - r));
        }

        private static void DrawEllipse(Texture2D t, float cx, float cy, float rx, float ry, Color col)
        {
            int x0 = Mathf.FloorToInt(cx - rx - 2), x1 = Mathf.CeilToInt(cx + rx + 2);
            int y0 = Mathf.FloorToInt(cy - ry - 2), y1 = Mathf.CeilToInt(cy + ry + 2);
            for (int y = y0; y <= y1; y++)
                for (int x = x0; x <= x1; x++)
                {
                    float nx = (x + 0.5f - cx) / Mathf.Max(0.5f, rx);
                    float ny = (y + 0.5f - cy) / Mathf.Max(0.5f, ry);
                    float d = (Mathf.Sqrt(nx * nx + ny * ny) - 1f) * Mathf.Min(rx, ry);
                    BlendPixel(t, x, y, col, 0.7f - d);
                }
        }

        private static void DrawRing(Texture2D t, float cx, float cy, float r, float halfThick, Color col)
        {
            int x0 = Mathf.FloorToInt(cx - r - halfThick - 2), x1 = Mathf.CeilToInt(cx + r + halfThick + 2);
            int y0 = Mathf.FloorToInt(cy - r - halfThick - 2), y1 = Mathf.CeilToInt(cy + r + halfThick + 2);
            for (int y = y0; y <= y1; y++)
                for (int x = x0; x <= x1; x++)
                    BlendPixel(t, x, y, col, 0.7f - (Mathf.Abs(Vector2.Distance(new Vector2(x + 0.5f, y + 0.5f), new Vector2(cx, cy)) - r) - halfThick));
        }

        private static void DrawRoundRect(Texture2D t, float cx, float cy, float hx, float hy, float r, Color col)
        {
            int x0 = Mathf.FloorToInt(cx - hx - 2), x1 = Mathf.CeilToInt(cx + hx + 2);
            int y0 = Mathf.FloorToInt(cy - hy - 2), y1 = Mathf.CeilToInt(cy + hy + 2);
            for (int y = y0; y <= y1; y++)
                for (int x = x0; x <= x1; x++)
                    BlendPixel(t, x, y, col, 0.7f - SdfRoundRect(x + 0.5f, y + 0.5f, cx, cy, hx, hy, Mathf.Min(r, Mathf.Min(hx, hy))));
        }

        private static void DrawSegment(Texture2D t, float x1, float y1, float x2, float y2, float radius, Color col)
        {
            Vector2 a = new Vector2(x1, y1), b = new Vector2(x2, y2), ab = b - a;
            float ab2 = Mathf.Max(0.0001f, Vector2.Dot(ab, ab));
            int minX = Mathf.FloorToInt(Mathf.Min(x1, x2) - radius - 2), maxX = Mathf.CeilToInt(Mathf.Max(x1, x2) + radius + 2);
            int minY = Mathf.FloorToInt(Mathf.Min(y1, y2) - radius - 2), maxY = Mathf.CeilToInt(Mathf.Max(y1, y2) + radius + 2);
            for (int y = minY; y <= maxY; y++)
                for (int x = minX; x <= maxX; x++)
                {
                    Vector2 p = new Vector2(x + 0.5f, y + 0.5f);
                    float h = Mathf.Clamp01(Vector2.Dot(p - a, ab) / ab2);
                    BlendPixel(t, x, y, col, 0.7f - (Vector2.Distance(p, a + ab * h) - radius));
                }
        }
    }
}
