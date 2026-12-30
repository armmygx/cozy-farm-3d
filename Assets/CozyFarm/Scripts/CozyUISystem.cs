using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

namespace CozyFarm
{
    /// <summary>
    /// ช่องเก็บไอเท็ม 1 ช่อง (Hotbar 5 ช่องสไตล์ Minecraft + กระเป๋า 20 ช่อง)
    /// </summary>
    public class CozySlotUI : MonoBehaviour, IPointerClickHandler, IBeginDragHandler, IDragHandler, IEndDragHandler, IDropHandler
    {
        public int slotIndex;
        public bool isHotbar;
        public CozyUISystem owner;
        public Image bgImage;
        public Image iconImage;
        public Text countText;
        public Text keyNumText;

        public void Refresh(CozyItemStack stack, bool highlighted)
        {
            if (bgImage != null)
                bgImage.sprite = CozyIconFactory.GetMinecraftSlotSprite(highlighted);

            if (stack == null || stack.IsEmpty)
            {
                if (iconImage != null) { iconImage.enabled = false; iconImage.sprite = null; }
                if (countText != null) countText.text = "";
            }
            else
            {
                if (iconImage != null)
                {
                    iconImage.sprite = CozyIconFactory.GetItemIcon(stack.key);
                    iconImage.enabled = iconImage.sprite != null;
                }
                if (countText != null)
                    countText.text = stack.count > 1 ? stack.count.ToString() : "";
            }
        }

        public void OnPointerClick(PointerEventData eventData)
        {
            if (eventData.dragging) return;
            owner?.HandleSlotClick(slotIndex);
        }

        public void OnBeginDrag(PointerEventData eventData) => owner?.BeginSlotDrag(slotIndex, eventData);
        public void OnDrag(PointerEventData eventData) => owner?.UpdateSlotDrag(eventData);
        public void OnEndDrag(PointerEventData eventData) => owner?.EndSlotDrag();
        public void OnDrop(PointerEventData eventData) => owner?.DropOnSlot(slotIndex);
    }

    /// <summary>
    /// คลิกบน Minimap เพื่อให้ตัวละครเดินข้ามสะพานไปยังจุดที่จิ้มบนแผนที่ได้อัตโนมัติ
    /// </summary>
    public class CozyMinimapClickHandler : MonoBehaviour, IPointerClickHandler
    {
        public RectTransform mapRect;
        public Action<float, float> onMapWorldClick;

        public void OnPointerClick(PointerEventData eventData)
        {
            if (mapRect == null) return;
            if (RectTransformUtility.ScreenPointToLocalPointInRectangle(mapRect, eventData.position, eventData.pressEventCamera, out Vector2 local))
            {
                Rect r = mapRect.rect;
                float u = Mathf.Clamp01((local.x - r.xMin) / Mathf.Max(1f, r.width));
                float v = Mathf.Clamp01((local.y - r.yMin) / Mathf.Max(1f, r.height));
                float wx = Mathf.Lerp(CozyIconFactory.MapMinX, CozyIconFactory.MapMaxX, u);
                float wz = Mathf.Lerp(CozyIconFactory.MapMinZ, CozyIconFactory.MapMaxZ, v);
                onMapWorldClick?.Invoke(wx, wz);
            }
        }
    }

    /// <summary>
    /// ระบบ UI ทั้งหมด: Minimap สดเห็นทั้งหมู่บ้าน/NPC/บ้าน/ตัวเรา, สกิลทรี 4 สาย, โต๊ะคราฟ 3 หมวด,
    /// เมนูแต่งบ้าน & เฟอร์นิเจอร์, หน้าต่างบทบาท NPC ทุกบ้านในหมู่บ้าน, กระเป๋า, แต่งตัว และตั้งค่า
    /// </summary>
    public class CozyUISystem : MonoBehaviour
    {
        private CozyFarmGame _game;
        private CozyInventory _inv;
        private Canvas _canvas;
        private RectTransform _safeRoot;

        // HUD หลัก
        public Text coinText;
        public Text levelXpText;
        public Image xpFillImage;
        public Text beautyHudText;
        public Text skillBadgeText;
        public Text toastText;
        public Text actionBtnText;
        public Button actionButton;
        public Button removeDecorModeBtn;
        public Text removeDecorModeText;
        public CozyVirtualJoystick floatingJoystick;
        public CozyViewportTouchCatcher touchCatcher;

        // Minimap สดมุมซ้ายบน
        private RectTransform _minimapInner;
        private RectTransform _playerMapDot;
        private RectTransform _homeMapDot;
        private readonly List<RectTransform> _npcMapDots = new List<RectTransform>();

        // Hotbar 5 ช่องกลางจอด้านล่าง
        private RectTransform _hotbarContainer;
        private Text _heldBannerText;
        private CanvasGroup _heldBannerGroup;
        private float _heldBannerTimer;
        private readonly CozySlotUI[] _allSlotUIs = new CozySlotUI[CozyInventory.Total];

        // หน้าต่างป๊อปอัปทั้งหมด
        private GameObject _bagModal;
        private Text _bagHintText;
        private int _tapPickedSlot = -1;

        private GameObject _settingsModal;
        private Slider _volumeSlider;
        private Text _volumeValueText;
        private Button _muteBtn;
        private Text _muteBtnText;
        private readonly Button[] _modeBtns = new Button[3];
        private readonly Button[] _joySizeBtns = new Button[3];

        private GameObject _wardrobeModal;
        private int _activeWardrobeCat;
        private readonly List<Button> _catTabBtns = new List<Button>();
        private RectTransform _optionGridRoot;
        private Text _wardrobeCatTitle;
        private GameObject _previewRigRoot;
        private Camera _previewCam;
        private RenderTexture _previewRT;
        private GameObject _previewCharObj;
        private float _previewYaw = 180f;

        private GameObject _shopModal;
        private Text _shopSellSummaryText;
        private Button _shopSellAllBtn;

        private GameObject _fishermanModal;
        private Text _fishermanSellText;
        private Button _fishermanSellBtn;

        // หน้าต่างใหม่: สกิล / คราฟของ / แต่งบ้าน / คุยกับ NPC ประจำอาคารหมู่บ้าน
        private GameObject _skillModal;
        private Text _skillHeaderText;
        private RectTransform _skillListRoot;

        private GameObject _craftModal;
        private int _activeCraftTab;
        private readonly Button[] _craftTabBtns = new Button[3];
        private RectTransform _craftGridRoot;
        private Text _craftCoinText;

        private GameObject _homeModal;
        private Text _homeSummaryText;
        private RectTransform _homeOptionsRoot;

        private GameObject _npcModal;
        private Text _npcTitleText;
        private Text _npcDialogText;
        private RectTransform _npcActionRoot;
        private string _activeNpcRole;

        // Drag Ghost
        private RectTransform _dragGhostRect;
        private Image _dragGhostIcon;
        private Text _dragGhostCount;
        private int _dragSourceSlot = -1;

        public bool IsAnyModalOpen =>
            (_bagModal != null && _bagModal.activeSelf) ||
            (_settingsModal != null && _settingsModal.activeSelf) ||
            (_wardrobeModal != null && _wardrobeModal.activeSelf) ||
            (_shopModal != null && _shopModal.activeSelf) ||
            (_fishermanModal != null && _fishermanModal.activeSelf) ||
            (_skillModal != null && _skillModal.activeSelf) ||
            (_craftModal != null && _craftModal.activeSelf) ||
            (_homeModal != null && _homeModal.activeSelf) ||
            (_npcModal != null && _npcModal.activeSelf);

        public void Initialize(CozyFarmGame game, CozyInventory inventory, Canvas canvas)
        {
            _game = game;
            _inv = inventory;
            _canvas = canvas;

            BuildCleanHUD();
            BuildModals();
            BuildDragGhost();

            _inv.OnChanged += RefreshAllSlots;
            CozySettings.OnChanged += RefreshSettingsVisuals;
            RefreshSettingsVisuals();
            RefreshAllSlots();
        }

        private void OnDestroy()
        {
            if (_inv != null) _inv.OnChanged -= RefreshAllSlots;
            CozySettings.OnChanged -= RefreshSettingsVisuals;
            if (_previewRT != null) _previewRT.Release();
            if (_previewRigRoot != null) Destroy(_previewRigRoot);
        }

        private void Update()
        {
            if (_heldBannerGroup != null && _heldBannerTimer > 0f)
            {
                _heldBannerTimer -= Time.deltaTime;
                _heldBannerGroup.alpha = Mathf.Clamp01(_heldBannerTimer * 1.4f);
            }
            UpdateMinimapMarkers();
        }

        // ====================================================================
        // 1. สร้าง HUD หลัก + Minimap เห็นทั้งหมู่บ้าน NPC บ้าน และตัวเรา
        // ====================================================================
        private void BuildCleanHUD()
        {
            for (int i = _canvas.transform.childCount - 1; i >= 0; i--)
                Destroy(_canvas.transform.GetChild(i).gameObject);

            GameObject touchGo = CreatePanel("ViewportTouchCatcher", _canvas.transform, Vector2.zero, Vector2.one, Vector2.zero, Vector2.zero, Color.clear);
            touchCatcher = touchGo.AddComponent<CozyViewportTouchCatcher>();

            GameObject safeGo = CreatePanel("SafeAreaContainer", _canvas.transform, Vector2.zero, Vector2.one, Vector2.zero, Vector2.zero, Color.clear);
            safeGo.GetComponent<Image>().raycastTarget = false;
            safeGo.AddComponent<CozySafeAreaPanel>();
            _safeRoot = safeGo.GetComponent<RectTransform>();

            // โซนจอยสติ๊กโปร่งใสซ้ายล่าง (ไม่ทับ Minimap ซ้ายบน)
            GameObject joyZoneGo = CreatePanel("FloatingJoystickZone", _safeRoot, new Vector2(0f, 0f), new Vector2(0.36f, 0.62f), Vector2.zero, Vector2.zero, Color.clear);
            RectTransform joyZoneRt = joyZoneGo.GetComponent<RectTransform>();
            joyZoneRt.offsetMin = Vector2.zero;
            joyZoneRt.offsetMax = Vector2.zero;

            GameObject joyBaseGo = new GameObject("JoystickBase");
            joyBaseGo.transform.SetParent(joyZoneGo.transform, false);
            RectTransform joyBaseRt = joyBaseGo.AddComponent<RectTransform>();
            joyBaseRt.anchorMin = new Vector2(0.5f, 0.5f);
            joyBaseRt.anchorMax = new Vector2(0.5f, 0.5f);
            joyBaseRt.pivot = new Vector2(0.5f, 0.5f);
            joyBaseRt.sizeDelta = new Vector2(110f, 110f);
            Image joyBaseImg = joyBaseGo.AddComponent<Image>();
            joyBaseImg.sprite = CozyIconFactory.GetJoystickRingSprite();
            joyBaseImg.raycastTarget = false;
            CanvasGroup joyCg = joyBaseGo.AddComponent<CanvasGroup>();
            joyCg.alpha = 0.22f;
            joyCg.blocksRaycasts = false;

            GameObject joyKnobGo = new GameObject("JoystickKnob");
            joyKnobGo.transform.SetParent(joyBaseGo.transform, false);
            RectTransform joyKnobRt = joyKnobGo.AddComponent<RectTransform>();
            joyKnobRt.anchorMin = new Vector2(0.5f, 0.5f);
            joyKnobRt.anchorMax = new Vector2(0.5f, 0.5f);
            joyKnobRt.pivot = new Vector2(0.5f, 0.5f);
            joyKnobRt.sizeDelta = new Vector2(46f, 46f);
            Image joyKnobImg = joyKnobGo.AddComponent<Image>();
            joyKnobImg.sprite = CozyIconFactory.GetJoystickKnobSprite();
            joyKnobImg.raycastTarget = false;

            floatingJoystick = joyZoneGo.AddComponent<CozyVirtualJoystick>();
            floatingJoystick.zoneRect = joyZoneRt;
            floatingJoystick.baseRect = joyBaseRt;
            floatingJoystick.handleRect = joyKnobRt;
            floatingJoystick.visualGroup = joyCg;

            // --- มุมซ้ายบน: การ์ดเหรียญ + เลเวล/แถบ XP + คะแนนบ้านสวย ---
            GameObject statsCard = CreateCozyCard("TopLeft_StatsCard", _safeRoot, new Vector2(0f, 1f), new Vector2(20f, -16f), new Vector2(316f, 92f), Hex("#FFF6E3"), Hex("#7A5234"));
            statsCard.GetComponent<RectTransform>().pivot = new Vector2(0f, 1f);
            CreateIcon("CoinIcon", statsCard.transform, CozyIconFactory.GetCoinIcon(), new Vector2(-122f, 18f), new Vector2(38f, 38f));
            coinText = CreateText("CoinText", statsCard.transform, "80", 25, TextAnchor.MiddleLeft, new Vector2(-18f, 18f), new Vector2(155f, 40f), Hex("#4A2E19"));
            beautyHudText = CreateText("BeautyTxt", statsCard.transform, "บ้าน +0", 17, TextAnchor.MiddleRight, new Vector2(82f, 18f), new Vector2(130f, 36f), Hex("#BE185D"));

            // แถบ XP ด้านล่างของการ์ด
            GameObject xpBg = CreateCozyCard("XpBarBg", statsCard.transform, new Vector2(0.5f, 0.5f), new Vector2(0f, -22f), new Vector2(284f, 24f), Hex("#E2D1B5"), Hex("#8A6240"), 8);
            GameObject xpFill = CreatePanel("XpFill", xpBg.transform, new Vector2(0f, 0f), new Vector2(1f, 1f), Vector2.zero, new Vector2(-6f, -6f), Hex("#65B741"));
            xpFillImage = xpFill.GetComponent<Image>();
            xpFillImage.type = Image.Type.Filled;
            xpFillImage.fillMethod = Image.FillMethod.Horizontal;
            xpFillImage.fillAmount = 0f;
            levelXpText = CreateText("LvXpTxt", xpBg.transform, "Lv.1 (0 / 260 XP)", 15, TextAnchor.MiddleCenter, Vector2.zero, new Vector2(276f, 24f), Hex("#291A0D"));

            // --- Minimap สด ใต้การ์ดเหรียญ (เห็นทั้งฟาร์ม บ้าน คอกสัตว์ แม่น้ำ สะพาน ทะเล หมู่บ้าน และ NPC ทุกตัว!) ---
            GameObject mapFrame = CreateCozyCard("TopLeft_Minimap", _safeRoot, new Vector2(0f, 1f), new Vector2(20f, -114f), new Vector2(316f, 178f), Hex("#3E2B1E", 0.94f), Hex("#8D6849"), 14);
            mapFrame.GetComponent<RectTransform>().pivot = new Vector2(0f, 1f);
            CreateText("MapCaption", mapFrame.transform, "แผนที่โลก (จิ้มเพื่อเดินไปได้) | เขียว=เรา ส้ม=บ้าน เหลือง=NPC", 12, TextAnchor.MiddleCenter, new Vector2(0f, 74f), new Vector2(304f, 20f), Hex("#FEF3C7"));

            GameObject mapImgGo = new GameObject("MinimapTerrain");
            mapImgGo.transform.SetParent(mapFrame.transform, false);
            _minimapInner = mapImgGo.AddComponent<RectTransform>();
            _minimapInner.anchoredPosition = new Vector2(0f, -8f);
            _minimapInner.sizeDelta = new Vector2(298f, 146f);
            Image mapTerrainImg = mapImgGo.AddComponent<Image>();
            mapTerrainImg.sprite = CozyIconFactory.GetMinimapTerrainSprite();

            CozyMinimapClickHandler mapClick = mapImgGo.AddComponent<CozyMinimapClickHandler>();
            mapClick.mapRect = _minimapInner;
            mapClick.onMapWorldClick = (wx, wz) => _game.WalkToWorldPointFromMinimap(wx, wz);

            // หมุดบ้านของเราบน Minimap
            _homeMapDot = CreateMapDot("HomeMarker", _minimapInner, new Vector2(14f, 14f), Hex("#F97316"), Color.white);
            // หมุดตัวผู้เล่นบน Minimap
            _playerMapDot = CreateMapDot("PlayerMarker", _minimapInner, new Vector2(13f, 13f), Hex("#22C55E"), Color.white);

            // --- ด้านบนกลางจอ: ป้ายแจ้งเตือน ---
            GameObject toastCard = CreateCozyCard("TopCenter_Toast", _safeRoot, new Vector2(0.5f, 1f), new Vector2(-40f, -16f), new Vector2(560f, 56f), Hex("#3E2B1E", 0.88f), Hex("#8D6849"));
            toastCard.GetComponent<RectTransform>().pivot = new Vector2(0.5f, 1f);
            toastText = CreateText("ToastText", toastCard.transform, "ยินดีต้อนรับสู่ฟาร์มและหมู่บ้านดุ๊กดิ๊ก!", 19, TextAnchor.MiddleCenter, Vector2.zero, new Vector2(536f, 48f), Hex("#FFF9ED"));

            // --- มุมขวาบน: แถบปุ่มเมนูครบครัน (มุมกล้อง / สกิล / คราฟ / แต่งบ้าน / แต่งตัว / ตั้งค่า) ---
            CreateTopRightMiniBtn("CamLeftBtn", new Vector2(-606f, -16f), new Vector2(64f, 64f), "<3D", () => _game.RotateCamera(-36f));
            CreateTopRightMiniBtn("CamResetBtn", new Vector2(-536f, -16f), new Vector2(72f, 64f), "กล้อง", () => _game.ResetCamera());
            CreateTopRightMiniBtn("CamRightBtn", new Vector2(-458f, -16f), new Vector2(64f, 64f), "3D>", () => _game.RotateCamera(36f));

            Button skillBtn = CreateCozyIconButton("SkillBtn", _safeRoot, new Vector2(1f, 1f), new Vector2(-362f, -16f), new Vector2(86f, 66f),
                CozyIconFactory.GetSkillStarIcon(), "สกิล", Hex("#FEF9C3"), Hex("#A16207"), Hex("#422006"));
            skillBtn.GetComponent<RectTransform>().pivot = new Vector2(1f, 1f);
            skillBtn.onClick.AddListener(ToggleSkillModal);
            skillBadgeText = CreateText("SkillPtBadge", skillBtn.transform, "", 15, TextAnchor.UpperRight, new Vector2(-4f, -2f), new Vector2(78f, 30f), Hex("#DC2626"));

            Button craftBtn = CreateCozyIconButton("CraftBtn", _safeRoot, new Vector2(1f, 1f), new Vector2(-270f, -16f), new Vector2(86f, 66f),
                CozyIconFactory.GetCraftHammerIcon(), "คราฟ", Hex("#E0F2FE"), Hex("#0369A1"), Hex("#0C4A6E"));
            craftBtn.GetComponent<RectTransform>().pivot = new Vector2(1f, 1f);
            craftBtn.onClick.AddListener(ToggleCraftModal);

            Button homeBtn = CreateCozyIconButton("HomeBtn", _safeRoot, new Vector2(1f, 1f), new Vector2(-178f, -16f), new Vector2(86f, 66f),
                CozyIconFactory.GetHouseIcon(), "แต่งบ้าน", Hex("#FFEDD5"), Hex("#9A3412"), Hex("#431407"));
            homeBtn.GetComponent<RectTransform>().pivot = new Vector2(1f, 1f);
            homeBtn.onClick.AddListener(ToggleHomeModal);

            Button wardrobeBtn = CreateCozyIconButton("WardrobeBtn", _safeRoot, new Vector2(1f, 1f), new Vector2(-86f, -16f), new Vector2(80f, 66f),
                CozyIconFactory.GetWardrobeIcon(), "แต่งตัว", Hex("#FCE7F3"), Hex("#831843"), Hex("#500724"));
            wardrobeBtn.GetComponent<RectTransform>().pivot = new Vector2(1f, 1f);
            wardrobeBtn.onClick.AddListener(ToggleWardrobeModal);

            Button settingsBtn = CreateCozyIconButton("SettingsBtn", _safeRoot, new Vector2(1f, 1f), new Vector2(-16f, -16f), new Vector2(64f, 66f),
                CozyIconFactory.GetSettingsGearIcon(), "ตั้งค่า", Hex("#FEF3C7"), Hex("#78350F"), Hex("#451A03"));
            settingsBtn.GetComponent<RectTransform>().pivot = new Vector2(1f, 1f);
            settingsBtn.onClick.AddListener(ToggleSettingsModal);

            // --- มุมขวา: ปุ่มกระเป๋าสีน้ำตาล 2D น่ารักๆ + ปุ่มโหมดเก็บ/ย้ายของแต่งบ้าน ---
            Button bagBtn = CreateCozyBagButton("BrownBagBtn", _safeRoot, new Vector2(-20f, -94f), new Vector2(102f, 106f));
            bagBtn.onClick.AddListener(ToggleBagModal);

            removeDecorModeBtn = CreateCozyButton("RemoveDecorToggle", _safeRoot, "ย้ายเฟอร์ฯ: ปิด", new Vector2(-20f, -210f), new Vector2(142f, 44f), Hex("#FFF6E3"), Hex("#7A5234"), Hex("#4A2E19"), 16, 12);
            RectTransform rdRt = removeDecorModeBtn.GetComponent<RectTransform>();
            rdRt.anchorMin = new Vector2(1f, 1f);
            rdRt.anchorMax = new Vector2(1f, 1f);
            rdRt.pivot = new Vector2(1f, 1f);
            removeDecorModeText = removeDecorModeBtn.GetComponentInChildren<Text>();
            removeDecorModeBtn.onClick.AddListener(() => _game.ToggleRemoveDecorMode());

            // --- มุมขวาล่าง: ปุ่มแอ็กชันหลัก ---
            actionButton = CreateCozyButton("MainActionBtn", _safeRoot, "ทำฟาร์ม", new Vector2(-24f, 24f), new Vector2(150f, 150f), Hex("#65B741"), Hex("#2D5A1E"), Color.white, 24, 36);
            RectTransform actRt = actionButton.GetComponent<RectTransform>();
            actRt.anchorMin = new Vector2(1f, 0f);
            actRt.anchorMax = new Vector2(1f, 0f);
            actRt.pivot = new Vector2(1f, 0f);
            actionBtnText = actionButton.GetComponentInChildren<Text>();
            actionButton.onClick.AddListener(() => _game.TriggerNearestContextAction());

            // --- ด้านล่างกลางจอ: ช่องไอเท็ม 5 ช่องสไตล์ Minecraft ---
            GameObject hbGo = CreateCozyCard("MinecraftHotbar_5Slots", _safeRoot, new Vector2(0.5f, 0f), new Vector2(0f, 18f), new Vector2(476f, 102f), Hex("#2A1F18", 0.90f), Hex("#6E543F"), 10);
            _hotbarContainer = hbGo.GetComponent<RectTransform>();
            _hotbarContainer.pivot = new Vector2(0.5f, 0f);

            for (int i = 0; i < CozyInventory.HotbarSize; i++)
            {
                float x = (i - 2) * 90f;
                _allSlotUIs[i] = CreateSlotWidget($"HotbarSlot_{i + 1}", _hotbarContainer, new Vector2(x, 0f), new Vector2(84f, 84f), i, true);
            }

            GameObject bannerGo = CreateCozyCard("HeldItemBanner", _hotbarContainer, new Vector2(0.5f, 1f), new Vector2(0f, 12f), new Vector2(430f, 42f), Hex("#291E17", 0.88f), Hex("#8A6A4F"), 10);
            bannerGo.GetComponent<RectTransform>().pivot = new Vector2(0.5f, 0f);
            _heldBannerGroup = bannerGo.AddComponent<CanvasGroup>();
            _heldBannerGroup.alpha = 0f;
            _heldBannerGroup.blocksRaycasts = false;
            _heldBannerText = CreateText("HeldBannerTxt", bannerGo.transform, "", 19, TextAnchor.MiddleCenter, Vector2.zero, new Vector2(410f, 36f), Hex("#FEF08A"));
        }

        private static RectTransform CreateMapDot(string name, Transform parent, Vector2 size, Color fill, Color border)
        {
            GameObject go = CreateCozyCard(name, parent, new Vector2(0f, 0f), Vector2.zero, size, fill, border, 6);
            RectTransform rt = go.GetComponent<RectTransform>();
            rt.pivot = new Vector2(0.5f, 0.5f);
            go.GetComponent<Image>().raycastTarget = false;
            return rt;
        }

        private static Vector2 WorldToMinimapPos(Vector3 worldPos, Vector2 mapSize)
        {
            float u = Mathf.InverseLerp(CozyIconFactory.MapMinX, CozyIconFactory.MapMaxX, worldPos.x);
            float v = Mathf.InverseLerp(CozyIconFactory.MapMinZ, CozyIconFactory.MapMaxZ, worldPos.z);
            return new Vector2(u * mapSize.x, v * mapSize.y);
        }

        private void UpdateMinimapMarkers()
        {
            if (_minimapInner == null || _game == null) return;
            Vector2 sz = _minimapInner.sizeDelta;

            if (_homeMapDot != null)
                _homeMapDot.anchoredPosition = WorldToMinimapPos(_game.HomePosition, sz);

            List<Vector3> npcPositions = _game.GetNpcPositions();
            while (_npcMapDots.Count < npcPositions.Count)
                _npcMapDots.Add(CreateMapDot("NpcDot_" + _npcMapDots.Count, _minimapInner, new Vector2(9f, 9f), Hex("#FACC15"), Hex("#422006")));

            for (int i = 0; i < _npcMapDots.Count; i++)
            {
                bool active = i < npcPositions.Count;
                if (_npcMapDots[i].gameObject.activeSelf != active)
                    _npcMapDots[i].gameObject.SetActive(active);
                if (active)
                    _npcMapDots[i].anchoredPosition = WorldToMinimapPos(npcPositions[i], sz);
            }

            if (_playerMapDot != null)
            {
                _playerMapDot.SetAsLastSibling();
                _playerMapDot.anchoredPosition = WorldToMinimapPos(_game.PlayerPosition, sz);
                float pulse = 1f + Mathf.Sin(Time.time * 6f) * 0.14f;
                _playerMapDot.localScale = Vector3.one * pulse;
            }
        }

        // ====================================================================
        // 2. หน้าต่างป๊อปอัปทั้งหมด
        // ====================================================================
        private void BuildModals()
        {
            BuildBagModal();
            BuildSettingsModal();
            BuildWardrobeModal();
            BuildShopModal();
            BuildFishermanModal();
            BuildSkillModal();
            BuildCraftModal();
            BuildHomeModal();
            BuildNpcServiceModal();
        }

        // --- หน้าต่างสกิล (Skill Tree 4 สาย) ---
        private void BuildSkillModal()
        {
            _skillModal = CreateModalBackdrop("SkillModal_Overlay", out RectTransform card, new Vector2(880f, 580f), Vector2.zero, ToggleSkillModal);
            CreateIcon("SkillIcon", card, CozyIconFactory.GetSkillStarIcon(), new Vector2(-384f, 242f), new Vector2(48f, 48f));
            CreateText("SkillTitle", card, "ทักษะและสกิลฟาร์ม (เก็บผลผลิต & ขายของเพื่อสะสม XP)", 25, TextAnchor.MiddleLeft, new Vector2(-50f, 242f), new Vector2(620f, 48f), Hex("#4A2E19"));
            CreateCloseButton(card, new Vector2(396f, 242f), ToggleSkillModal);

            _skillHeaderText = CreateText("SkillSummary", card, "", 20, TextAnchor.MiddleCenter, new Vector2(0f, 184f), new Vector2(800f, 42f), Hex("#15803D"));

            GameObject listGo = new GameObject("SkillList");
            listGo.transform.SetParent(card, false);
            _skillListRoot = listGo.AddComponent<RectTransform>();
            _skillListRoot.sizeDelta = new Vector2(820f, 400f);
            _skillListRoot.anchoredPosition = new Vector2(0f, -35f);

            _skillModal.SetActive(false);
        }

        public void RebuildSkillModalUI()
        {
            if (_skillListRoot == null || _game == null) return;
            CozySkillProgression sk = _game.Skills;
            int nextXp = CozySkillProgression.XpForNextLevel(sk.level);
            _skillHeaderText.text = $"เลเวลปัจจุบัน: Lv.{sk.level}   |   ค่าประสบการณ์: {sk.xp} / {nextXp} XP   |   แต้มสกิลคงเหลือ: {sk.skillPoints} แต้ม";

            for (int i = _skillListRoot.childCount - 1; i >= 0; i--)
                Destroy(_skillListRoot.GetChild(i).gameObject);

            string[] names =
            {
                "1. สกิลสัตวบาล (เพิ่มไก่ & วัวในฟาร์ม)",
                "2. สกิลสถาปนิก (สร้างสิ่งปลูกสร้าง & แต่งบ้านได้มากขึ้น)",
                "3. สกิลเกษตรกรมือทอง (เก็บเกี่ยวผลผลิต x2 & ขุดแปลงเพิ่ม)",
                "4. สกิลนักตกปลา & การค้า (ขายของแพงขึ้น & ปลาหายาก)"
            };
            string[] details =
            {
                $"เลี้ยงไก่ได้สูงสุด {sk.MaxChickens} ตัว, วัว {sk.MaxCows} ตัว | สัตว์ออกผลผลิตไวขึ้น +{sk.ranchLv * 7}%",
                $"วางสิ่งปลูกสร้างและเฟอร์นิเจอร์ได้สูงสุด {sk.MaxDecorStructures} ชิ้น (ตอนนี้วางแล้ว {_game.PlacedDecorCount} ชิ้น)",
                $"โอกาสเก็บผลผลิตได้ 2 ชิ้นทันที {Mathf.RoundToInt(sk.DoubleHarvestChance * 100f)}% | ขุดแปลงผักรวมได้สูงสุด {sk.MaxTotalPlots} แปลง",
                $"ราคาขายผลผลิตและปลาเพิ่มขึ้น +{sk.merchantLv * 7}% (รวมโบนัสบ้านสวยเป็น x{sk.GetSellPriceMultiplier(_game.HomeBeautyScore):0.00})"
            };

            for (int i = 0; i < 4; i++)
            {
                int idx = i;
                int lv = sk.GetSkillLevel(i);
                float y = 132f - i * 94f;
                GameObject row = CreateCozyCard($"SkillRow_{i}", _skillListRoot, new Vector2(0.5f, 0.5f), new Vector2(0f, y), new Vector2(800f, 82f), Hex("#FFF9ED"), Hex("#B8926A"), 14);
                CreateText("SName", row.transform, $"{names[i]}   [ Lv.{lv} / {CozySkillProgression.MaxSkillLv} ]", 21, TextAnchor.MiddleLeft, new Vector2(-100f, 15f), new Vector2(560f, 32f), Hex("#4A2E19"));
                CreateText("SDesc", row.transform, details[i], 17, TextAnchor.MiddleLeft, new Vector2(-100f, -16f), new Vector2(560f, 28f), Hex("#6B4F35"));

                bool canUp = sk.skillPoints > 0 && lv < CozySkillProgression.MaxSkillLv;
                string btnLabel = lv >= CozySkillProgression.MaxSkillLv ? "เต็มแล้ว" : "อัปสกิล (+1)";
                Button upBtn = CreateCozyButton("UpBtn", row.transform, btnLabel, new Vector2(288f, 0f), new Vector2(175f, 54f),
                    canUp ? Hex("#65B741") : Hex("#D6C7B2"), canUp ? Hex("#2D5A1E") : Hex("#8A7968"), canUp ? Color.white : Hex("#5C4D3C"), 19);
                upBtn.interactable = canUp;
                upBtn.onClick.AddListener(() =>
                {
                    _game.UpgradeSkill(idx);
                    RebuildSkillModalUI();
                });
            }
        }

        // --- หน้าต่างโต๊ะคราฟของ (Crafting Workshop 3 หมวด) ---
        private void BuildCraftModal()
        {
            _craftModal = CreateModalBackdrop("CraftModal_Overlay", out RectTransform card, new Vector2(980f, 620f), Vector2.zero, ToggleCraftModal);
            CreateIcon("CraftIcon", card, CozyIconFactory.GetCraftHammerIcon(), new Vector2(-432f, 262f), new Vector2(48f, 48f));
            CreateText("CraftTitle", card, "เวิร์กช็อปคราฟอุปกรณ์ เฟอร์นิเจอร์ & ชุดแฟชั่นพิเศษ", 25, TextAnchor.MiddleLeft, new Vector2(-110f, 262f), new Vector2(580f, 48f), Hex("#4A2E19"));
            _craftCoinText = CreateText("CraftCoins", card, "", 20, TextAnchor.MiddleRight, new Vector2(290f, 262f), new Vector2(220f, 44f), Hex("#B45309"));
            CreateCloseButton(card, new Vector2(444f, 262f), ToggleCraftModal);

            string[] tabs = { "อัปเกรดอุปกรณ์ (6)", "เฟอร์นิเจอร์ & สิ่งปลูกสร้าง (9)", "ชุดแฟชั่นตัวละคร (8)" };
            for (int i = 0; i < 3; i++)
            {
                int tabIdx = i;
                _craftTabBtns[i] = CreateCozyButton($"CraftTab_{i}", card, tabs[i], new Vector2((i - 1) * 295f, 196f), new Vector2(280f, 50f), Hex("#EAD7B7"), Hex("#8A6240"), Hex("#4A2E19"), 19);
                _craftTabBtns[i].onClick.AddListener(() =>
                {
                    _activeCraftTab = tabIdx;
                    CozySoundSynth.Instance?.PlayPop();
                    RebuildCraftModalUI();
                });
            }

            GameObject gridGo = new GameObject("CraftGrid");
            gridGo.transform.SetParent(card, false);
            _craftGridRoot = gridGo.AddComponent<RectTransform>();
            _craftGridRoot.anchoredPosition = new Vector2(0f, -45f);
            _craftGridRoot.sizeDelta = new Vector2(920f, 420f);

            _craftModal.SetActive(false);
        }

        public void RebuildCraftModalUI()
        {
            if (_craftGridRoot == null || _game == null) return;
            _craftCoinText.text = $"เหรียญที่มี: {_game.Coins:N0}";

            for (int i = 0; i < 3; i++)
            {
                bool act = i == _activeCraftTab;
                _craftTabBtns[i].GetComponent<Image>().sprite = CozyIconFactory.GetCozyButtonSprite(act ? Hex("#0284C7") : Hex("#EAD7B7"), act ? Hex("#075985") : Hex("#8A6240"));
                _craftTabBtns[i].GetComponentInChildren<Text>().color = act ? Color.white : Hex("#4A2E19");
            }

            for (int i = _craftGridRoot.childCount - 1; i >= 0; i--)
                Destroy(_craftGridRoot.GetChild(i).gameObject);

            List<CozyCraftRecipe> list = new List<CozyCraftRecipe>();
            foreach (CozyCraftRecipe r in CozyCraftingDB.Recipes)
                if (r.category == _activeCraftTab) list.Add(r);

            for (int i = 0; i < Mathf.Min(9, list.Count); i++)
            {
                CozyCraftRecipe rec = list[i];
                int row = i / 3;
                int col = i % 3;
                float x = (col - 1) * 304f;
                float y = 136f - row * 138f;

                GameObject cCard = CreateCozyCard("Rec_" + rec.id, _craftGridRoot, new Vector2(0.5f, 0.5f), new Vector2(x, y), new Vector2(292f, 128f), Hex("#FFF9ED"), Hex("#B8926A"), 12);

                Sprite iconSp = !string.IsNullOrEmpty(rec.resultItemKey)
                    ? CozyIconFactory.GetItemIcon(rec.resultItemKey)
                    : CozyIconFactory.GetWardrobeIcon();
                CreateIcon("RIcon", cCard.transform, iconSp, new Vector2(-106f, 24f), new Vector2(54f, 54f));
                CreateText("RTitle", cCard.transform, rec.title, 17, TextAnchor.MiddleLeft, new Vector2(22f, 40f), new Vector2(192f, 26f), Hex("#4A2E19"));

                // รายการวัตถุดิบ
                List<string> reqParts = new List<string>();
                bool enough = _game.Coins >= rec.coinCost;
                foreach (CozyCraftIngredient ing in rec.ingredients)
                {
                    int have = _inv.CountOf(ing.itemKey);
                    if (have < ing.count) enough = false;
                    string shortName = CozyItemDB.Get(ing.itemKey)?.thaiName ?? ing.itemKey;
                    reqParts.Add($"{shortName} {have}/{ing.count}");
                }
                string ingLine = string.Join(" | ", reqParts);
                CreateText("RIngs", cCard.transform, ingLine, 14, TextAnchor.MiddleLeft, new Vector2(22f, 10f), new Vector2(196f, 34f), enough ? Hex("#15803D") : Hex("#B91C1C"));

                bool alreadyUnlocked = !string.IsNullOrEmpty(rec.fashionUnlockId) && _game.IsFashionUnlocked(rec.fashionUnlockId);
                string btnTxt = alreadyUnlocked ? "ปลดล็อกแล้ว (ใส่เลย)" : $"คราฟ ({rec.coinCost} เหรียญ)";
                Button cBtn = CreateCozyButton("CraftBtn", cCard.transform, btnTxt, new Vector2(0f, -38f), new Vector2(262f, 38f),
                    alreadyUnlocked ? Hex("#F59E0B") : (enough ? Hex("#65B741") : Hex("#D6C7B2")),
                    alreadyUnlocked ? Hex("#78350F") : (enough ? Hex("#2D5A1E") : Hex("#8A7968")),
                    (alreadyUnlocked || enough) ? Color.white : Hex("#5C4D3C"), 16, 10);

                cBtn.onClick.AddListener(() =>
                {
                    _game.CraftRecipe(rec);
                    RebuildCraftModalUI();
                });
            }
        }

        // --- หน้าต่างแต่งบ้าน & จัดการสิ่งปลูกสร้าง ---
        private void BuildHomeModal()
        {
            _homeModal = CreateModalBackdrop("HomeModal_Overlay", out RectTransform card, new Vector2(860f, 540f), Vector2.zero, ToggleHomeModal);
            CreateIcon("HomeIcon", card, CozyIconFactory.GetHouseIcon(), new Vector2(-372f, 222f), new Vector2(48f, 48f));
            CreateText("HomeTitle", card, "บ้านแสนสุขของเรา — ตกแต่งสีบ้าน & จัดวางเฟอร์นิเจอร์ 3D", 25, TextAnchor.MiddleLeft, new Vector2(-40f, 222f), new Vector2(620f, 48f), Hex("#4A2E19"));
            CreateCloseButton(card, new Vector2(386f, 222f), ToggleHomeModal);

            _homeSummaryText = CreateText("HomeSum", card, "", 20, TextAnchor.MiddleCenter, new Vector2(0f, 162f), new Vector2(780f, 44f), Hex("#BE185D"));

            GameObject optGo = new GameObject("HomeOptions");
            optGo.transform.SetParent(card, false);
            _homeOptionsRoot = optGo.AddComponent<RectTransform>();
            _homeOptionsRoot.sizeDelta = new Vector2(800f, 360f);
            _homeOptionsRoot.anchoredPosition = new Vector2(0f, -36f);

            _homeModal.SetActive(false);
        }

        public void RebuildHomeModalUI()
        {
            if (_homeOptionsRoot == null || _game == null) return;
            float bonusPct = (_game.Skills.GetSellPriceMultiplier(_game.HomeBeautyScore) - 1f) * 100f;
            _homeSummaryText.text = $"คะแนนความสวยงามบ้าน: +{_game.HomeBeautyScore} คะแนน  |  วางเฟอร์นิเจอร์แล้ว: {_game.PlacedDecorCount} / {_game.Skills.MaxDecorStructures} ชิ้น  |  โบนัสราคาขายรวม: +{bonusPct:0}%";

            for (int i = _homeOptionsRoot.childCount - 1; i >= 0; i--)
                Destroy(_homeOptionsRoot.GetChild(i).gameObject);

            CreateText("WallLbl", _homeOptionsRoot, "เลือกสีผนังบ้าน (เปลี่ยนฟรี):", 20, TextAnchor.MiddleLeft, new Vector2(-240f, 136f), new Vector2(300f, 32f), Hex("#4A2E19"));
            for (int i = 0; i < CozyAppearanceOptions.HouseWallNames.Length; i++)
            {
                int idx = i;
                bool sel = _game.HouseWallTheme == idx;
                Button b = CreateCozyButton("Wall_" + i, _homeOptionsRoot, CozyAppearanceOptions.HouseWallNames[i], new Vector2((i - 2.5f) * 130f, 88f), new Vector2(122f, 48f),
                    Hex(CozyAppearanceOptions.HouseWallHex[i]), sel ? Hex("#CA8A04") : Hex("#7A5234"), Hex("#3A2112"), 16, 10);
                b.onClick.AddListener(() => { _game.SetHouseColors(idx, _game.HouseRoofTheme); RebuildHomeModalUI(); });
            }

            CreateText("RoofLbl", _homeOptionsRoot, "เลือกสีหลังคาบ้าน (เปลี่ยนฟรี):", 20, TextAnchor.MiddleLeft, new Vector2(-240f, 26f), new Vector2(300f, 32f), Hex("#4A2E19"));
            for (int i = 0; i < CozyAppearanceOptions.HouseRoofNames.Length; i++)
            {
                int idx = i;
                bool sel = _game.HouseRoofTheme == idx;
                Button b = CreateCozyButton("Roof_" + i, _homeOptionsRoot, CozyAppearanceOptions.HouseRoofNames[i], new Vector2((i - 2.5f) * 130f, -22f), new Vector2(122f, 48f),
                    Hex(CozyAppearanceOptions.HouseRoofHex[i]), sel ? Hex("#FACC15") : Hex("#3A2112"), Color.white, 16, 10);
                b.onClick.AddListener(() => { _game.SetHouseColors(_game.HouseWallTheme, idx); RebuildHomeModalUI(); });
            }

            CreateText("DecorGuide", _homeOptionsRoot, "วิธีวางของแต่งบ้าน: คราฟหรือซื้อเฟอร์นิเจอร์ -> เลือกในช่อง 1-5 ด้านล่าง -> จิ้มพื้นไม้ในบ้านหรือลานสวนเพื่อวางได้เลย!", 18, TextAnchor.MiddleCenter, new Vector2(0f, -92f), new Vector2(780f, 40f), Hex("#5C3A20"));

            Button goHomeBtn = CreateCozyButton("WalkHomeBtn", _homeOptionsRoot, "เดินกลับไปหน้าบ้าน", new Vector2(-150f, -152f), new Vector2(240f, 52f), Hex("#65B741"), Hex("#2D5A1E"), Color.white, 20);
            goHomeBtn.onClick.AddListener(() => { CloseAllModals(); _game.WalkToWorldPointFromMinimap(_game.HomePosition.x, _game.HomePosition.z - 2.4f); });

            Button openCraftBtn = CreateCozyButton("GoCraftDecorBtn", _homeOptionsRoot, "ไปหน้าคราฟเฟอร์นิเจอร์", new Vector2(150f, -152f), new Vector2(260f, 52f), Hex("#0284C7"), Hex("#075985"), Color.white, 20);
            openCraftBtn.onClick.AddListener(() => { _activeCraftTab = 1; CloseAllModals(); ToggleCraftModal(); });
        }

        // --- หน้าต่างคุยและใช้บริการอาคารหมู่บ้าน & NPC ทุกตัว ---
        private void BuildNpcServiceModal()
        {
            _npcModal = CreateModalBackdrop("NpcServiceModal_Overlay", out RectTransform card, new Vector2(840f, 520f), Vector2.zero, CloseAllModals);
            _npcTitleText = CreateText("NpcHeader", card, "", 27, TextAnchor.MiddleLeft, new Vector2(-40f, 212f), new Vector2(660f, 48f), Hex("#4A2E19"));
            CreateCloseButton(card, new Vector2(374f, 212f), CloseAllModals);

            GameObject dialogBox = CreateCozyCard("NpcSpeechBox", card, new Vector2(0.5f, 0.5f), new Vector2(0f, 122f), new Vector2(760f, 96f), Hex("#FFFDF7"), Hex("#B8926A"), 14);
            _npcDialogText = CreateText("NpcDialogTxt", dialogBox.transform, "", 20, TextAnchor.MiddleCenter, Vector2.zero, new Vector2(724f, 82f), Hex("#3E2723"));

            GameObject actGo = new GameObject("NpcActions");
            actGo.transform.SetParent(card, false);
            _npcActionRoot = actGo.AddComponent<RectTransform>();
            _npcActionRoot.anchoredPosition = new Vector2(0f, -72f);
            _npcActionRoot.sizeDelta = new Vector2(760f, 260f);

            _npcModal.SetActive(false);
        }

        public void OpenNpcServiceModal(string role, string title, string greeting)
        {
            CloseAllModals();
            _activeNpcRole = role;
            _npcModal.SetActive(true);
            _npcTitleText.text = title;
            _npcDialogText.text = $"\"{greeting}\"";
            RebuildNpcActions();
            CozySoundSynth.Instance?.PlayPop();
        }

        public void RebuildNpcActions()
        {
            if (_npcActionRoot == null || _game == null) return;
            for (int i = _npcActionRoot.childCount - 1; i >= 0; i--)
                Destroy(_npcActionRoot.GetChild(i).gameObject);

            if (_activeNpcRole == "teacher") // โรงเรียนหมู่บ้าน
            {
                string qItem = _game.GetSchoolQuestItemKey(out int qCount);
                string qName = CozyItemDB.Get(qItem)?.thaiName ?? qItem;
                int have = _inv.CountOf(qItem);
                AddNpcServiceButton(0, $"ส่งสื่อการสอนธรรมชาติ: {qName} ({have}/{qCount}) -> รับ +160 XP & +75 เหรียญ", Hex("#3B82F6"), () =>
                {
                    _game.CompleteSchoolQuest();
                    RebuildNpcActions();
                });
                AddNpcServiceButton(1, "เข้าเรียนคอร์สเกษตรศาสตร์ก้าวหน้า (จ่าย 120 เหรียญ -> รับ +110 XP)", Hex("#65B741"), () =>
                {
                    _game.TakeSchoolCourse();
                    RebuildNpcActions();
                });
            }
            else if (_activeNpcRole == "doctor") // โรงพยาบาลหมู่บ้าน
            {
                string buffStatus = _game.SpeedBuffRemaining > 0f ? $" (บัฟวิ่งไวเหลือ {CozyItemDB.FormatTime(_game.SpeedBuffRemaining)})" : "";
                AddNpcServiceButton(0, $"ดื่มวิตามินชูกำลังคุณหมอ (45 เหรียญ -> วิ่งไวขึ้น +35% นาน 5 นาที){buffStatus}", Hex("#10B981"), () =>
                {
                    _game.BuyDoctorVitamin();
                    RebuildNpcActions();
                });
                int milkHave = _inv.CountOf(CozyItemDB.Milk);
                AddNpcServiceButton(1, $"บริจาคนมวัวอุ่นๆ บำรุงผู้ป่วย ({milkHave}/1 ขวด) -> รับ +130 XP & +70 เหรียญ", Hex("#0284C7"), () =>
                {
                    _game.DonateMilkToHospital();
                    RebuildNpcActions();
                });
            }
            else if (_activeNpcRole == "police") // สถานีตำรวจหมู่บ้าน
            {
                string bItem = _game.GetPoliceBountyItemKey(out int bCount);
                string bName = CozyItemDB.Get(bItem)?.thaiName ?? bItem;
                int have = _inv.CountOf(bItem);
                AddNpcServiceButton(0, $"ส่งเสบียงคำร้องช่วยชาวบ้าน: {bName} ({have}/{bCount}) -> รับ +190 XP & +130 เหรียญ", Hex("#1E3A8A"), () =>
                {
                    _game.CompletePoliceBounty();
                    RebuildNpcActions();
                });
                AddNpcServiceButton(1, $"รับเบี้ยรางวัลบ้านสวยงามประจำหมู่บ้าน (ความสวยงามปัจจุบัน +{_game.HomeBeautyScore})", Hex("#F59E0B"), () =>
                {
                    _game.ClaimCivicBeautyReward();
                    RebuildNpcActions();
                });
            }
            else if (_activeNpcRole == "shop") // ร้านค้าทั่วไปหมู่บ้าน (ขายวัสดุคราฟ & เฟอร์นิเจอร์)
            {
                int sellCnt = _game.CountSellableProduce(out int sellVal);
                AddNpcServiceButton(0, $"ขายผลผลิตทั้งหมดในกระเป๋า ({sellCnt} ชิ้น -> รับ +{sellVal} เหรียญ & XP)", Hex("#65B741"), () =>
                {
                    _game.SellAllProduceFromInventory();
                    RebuildNpcActions();
                });

                // ปุ่มซื้อวัสดุคราฟ 6 ชนิดแบบรวดเร็ว
                for (int i = 0; i < CozyItemDB.MaterialShopOrder.Count; i++)
                {
                    string mKey = CozyItemDB.MaterialShopOrder[i];
                    CozyItemDef mDef = CozyItemDB.Get(mKey);
                    int r = i / 3;
                    int c = i % 3;
                    Button mb = CreateCozyButton("BuyMat_" + mKey, _npcActionRoot, $"{mDef.thaiName} ({mDef.buyPrice})",
                        new Vector2((c - 1) * 248f, -15f - r * 72f), new Vector2(236f, 58f), Hex("#FCE7F3"), Hex("#9D174D"), Hex("#500724"), 17);
                    CreateIcon("MIcon", mb.transform, CozyIconFactory.GetItemIcon(mKey), new Vector2(-92f, 0f), new Vector2(38f, 38f));
                    mb.onClick.AddListener(() => { _game.BuyGeneralStoreItem(mKey, 1); RebuildNpcActions(); });
                }
            }
            else if (_activeNpcRole == "agri") // ร้านเกษตรกรรม & ฟาร์มปศุสัตว์
            {
                AddNpcServiceButton(0, "เปิดแคตตาล็อกซื้อเมล็ดพันธุ์ผักทั้ง 6 ชนิด", Hex("#65B741"), () => OpenShopModal());
                AddNpcServiceButton(1, $"ซื้อลูกไก่เข้าฟาร์มเล้าไก่ (90 เหรียญ) — ตอนนี้มี {_game.ChickenCount} / {_game.Skills.MaxChickens} ตัว", Hex("#F59E0B"), () =>
                {
                    _game.BuyFarmAnimal(false);
                    RebuildNpcActions();
                });
                AddNpcServiceButton(2, $"ซื้อลูกวัวนมเข้าโรงนา (220 เหรียญ) — ตอนนี้มี {_game.CowCount} / {_game.Skills.MaxCows} ตัว | ซื้ออาหารสัตว์ (15)", Hex("#0284C7"), () =>
                {
                    _game.BuyFarmAnimalOrFeed();
                    RebuildNpcActions();
                });
            }
            else if (_activeNpcRole == "chef") // เชฟมาร์ค ร้านอาหาร Text Restaurant
            {
                string spKey = _game.ChefSpecialItemKey;
                CozyItemDef spDef = CozyItemDB.Get(spKey);
                int have = _inv.CountOf(spKey);
                int bonusPrice = spDef != null ? spDef.sellPrice * 2 : 50;
                AddNpcServiceButton(0, $"เมนูพิเศษวันนี้! ส่ง \"{spDef?.thaiName}\" ({have}/1) -> รับราคา x2 (+{bonusPrice} เหรียญ & XP x2!)", Hex("#EA580C"), () =>
                {
                    _game.DeliverChefSpecial();
                    RebuildNpcActions();
                });
                AddNpcServiceButton(1, "เปิดตลาดขายผลผลิตทั้งหมด & ซื้อซองเมล็ดพันธุ์", Hex("#65B741"), () => OpenShopModal());
            }
        }

        private void AddNpcServiceButton(int rowIdx, string text, Color fill, Action onClick)
        {
            float y = 78f - rowIdx * 78f;
            Button b = CreateCozyButton("NpcAct_" + rowIdx, _npcActionRoot, text, new Vector2(0f, y), new Vector2(740f, 64f), fill, Hex("#291A0D"), Color.white, 19);
            b.onClick.AddListener(() => onClick?.Invoke());
        }

        // --- กระเป๋า / ตั้งค่า / แต่งตัว / ร้านเมล็ด / ลุงประมง ---
        private void BuildBagModal()
        {
            _bagModal = CreateModalBackdrop("BagModal_Overlay", out RectTransform card, new Vector2(640f, 520f), new Vector2(0f, 52f), ToggleBagModal);
            CreateIcon("BagHeaderIcon", card, CozyIconFactory.GetBrownBagIcon(), new Vector2(-260f, 214f), new Vector2(54f, 54f));
            CreateText("BagTitle", card, "กระเป๋าเก็บของ", 28, TextAnchor.MiddleLeft, new Vector2(-60f, 214f), new Vector2(340f, 50f), Hex("#4A2E19"));
            CreateCloseButton(card, new Vector2(276f, 214f), ToggleBagModal);

            for (int r = 0; r < 4; r++)
                for (int c = 0; c < 5; c++)
                {
                    int slotIdx = CozyInventory.HotbarSize + r * 5 + c;
                    _allSlotUIs[slotIdx] = CreateSlotWidget($"BagSlot_{slotIdx}", card, new Vector2((c - 2) * 96f, 112f - r * 92f), new Vector2(86f, 86f), slotIdx, false);
                }

            GameObject hintBar = CreateCozyCard("BagHintBar", card, new Vector2(0.5f, 0f), new Vector2(0f, 18f), new Vector2(580f, 54f), Hex("#F3E3C6"), Hex("#B68F66"), 10);
            hintBar.GetComponent<RectTransform>().pivot = new Vector2(0.5f, 0f);
            _bagHintText = CreateText("BagHintTxt", hintBar.transform, "ลากไอเท็มลงช่อง 1-5 ด้านล่างกลางจอ หรือแตะที่ของแล้วแตะช่องปลายทางได้เลย!", 18, TextAnchor.MiddleCenter, Vector2.zero, new Vector2(560f, 46f), Hex("#5C3A20"));
            _bagModal.SetActive(false);
        }

        private void BuildSettingsModal()
        {
            _settingsModal = CreateModalBackdrop("SettingsModal_Overlay", out RectTransform card, new Vector2(680f, 490f), Vector2.zero, ToggleSettingsModal);
            CreateIcon("GearHeaderIcon", card, CozyIconFactory.GetSettingsGearIcon(), new Vector2(-276f, 198f), new Vector2(48f, 48f));
            CreateText("SettingsTitle", card, "ตั้งค่าเกม (Settings)", 28, TextAnchor.MiddleLeft, new Vector2(-60f, 198f), new Vector2(380f, 50f), Hex("#4A2E19"));
            CreateCloseButton(card, new Vector2(296f, 198f), ToggleSettingsModal);

            CreateText("VolLabel", card, "ระดับเสียงประกอบเกม", 23, TextAnchor.MiddleLeft, new Vector2(-165f, 122f), new Vector2(280f, 40f), Hex("#5C3A20"));
            _volumeValueText = CreateText("VolVal", card, "80%", 23, TextAnchor.MiddleRight, new Vector2(140f, 122f), new Vector2(120f, 40f), Hex("#3F7D20"));

            _volumeSlider = CreateCozySlider("VolumeSlider", card, new Vector2(-60f, 74f), new Vector2(410f, 38f));
            _volumeSlider.value = CozySettings.Volume;
            _volumeSlider.onValueChanged.AddListener(v =>
            {
                CozySettings.Volume = v;
                if (v > 0.02f && CozySettings.Muted) CozySettings.Muted = false;
                CozySettings.Save();
            });

            _muteBtn = CreateCozyButton("MuteToggleBtn", card, "เสียง: เปิด", new Vector2(220f, 74f), new Vector2(130f, 50f), Hex("#65B741"), Hex("#2D5A1E"), Color.white, 20);
            _muteBtnText = _muteBtn.GetComponentInChildren<Text>();
            _muteBtn.onClick.AddListener(() => { CozySettings.Muted = !CozySettings.Muted; CozySettings.Save(); CozySoundSynth.Instance?.PlayPop(); });

            CreateText("CtrlLabel", card, "รูปแบบการบังคับตัวละคร", 23, TextAnchor.MiddleLeft, new Vector2(-135f, 4f), new Vector2(340f, 40f), Hex("#5C3A20"));
            string[] modeLabels = { "จิ้มเดิน (Tap)", "ปุ่มจอย (Joystick)", "ทั้งสองแบบ (แนะนำ)" };
            for (int i = 0; i < 3; i++)
            {
                int idx = i;
                _modeBtns[i] = CreateCozyButton($"ModeBtn_{i}", card, modeLabels[i], new Vector2((i - 1) * 204f, -52f), new Vector2(192f, 58f), Hex("#EAD7B7"), Hex("#8A6240"), Hex("#4A2E19"), 19);
                _modeBtns[i].onClick.AddListener(() => { CozySettings.ControlMode = (CozyControlMode)idx; CozySettings.Save(); CozySoundSynth.Instance?.PlayPop(); });
            }

            CreateText("JoySizeLabel", card, "ขนาดปุ่มจอยสติ๊ก:", 21, TextAnchor.MiddleLeft, new Vector2(-190f, -132f), new Vector2(230f, 40f), Hex("#5C3A20"));
            string[] sizeLabels = { "เล็ก (แนะนำ)", "กลาง", "ใหญ่" };
            for (int i = 0; i < 3; i++)
            {
                int idx = i;
                _joySizeBtns[i] = CreateCozyButton($"JoySize_{i}", card, sizeLabels[i], new Vector2(-10f + i * 145f, -132f), new Vector2(132f, 48f), Hex("#EAD7B7"), Hex("#8A6240"), Hex("#4A2E19"), 18);
                _joySizeBtns[i].onClick.AddListener(() => { CozySettings.JoystickSize = idx; CozySettings.Save(); CozySoundSynth.Instance?.PlayPop(); });
            }

            Button doneBtn = CreateCozyButton("SettingsDoneBtn", card, "บันทึกและกลับเข้าเกม", new Vector2(0f, -200f), new Vector2(270f, 54f), Hex("#65B741"), Hex("#2D5A1E"), Color.white, 21);
            doneBtn.onClick.AddListener(ToggleSettingsModal);
            _settingsModal.SetActive(false);
        }

        private void BuildWardrobeModal()
        {
            _wardrobeModal = CreateModalBackdrop("WardrobeModal_Overlay", out RectTransform card, new Vector2(1040f, 640f), Vector2.zero, ToggleWardrobeModal);
            CreateIcon("WardrobeHeaderIcon", card, CozyIconFactory.GetWardrobeIcon(), new Vector2(-465f, 272f), new Vector2(48f, 48f));
            CreateText("WardrobeTitle", card, "ห้องแต่งตัวละคร (รวมชุดแฟชั่นพิเศษจากการคราฟ!)", 26, TextAnchor.MiddleLeft, new Vector2(-150f, 272f), new Vector2(560f, 48f), Hex("#4A2E19"));
            CreateCloseButton(card, new Vector2(476f, 272f), ToggleWardrobeModal);

            GameObject previewFrame = CreateCozyCard("CharPreviewCard", card, new Vector2(0.5f, 0.5f), new Vector2(-325f, -10f), new Vector2(306f, 475f), Hex("#D9F2D0"), Hex("#7D9D6A"), 16);
            SetupCharacterPreviewStudio(previewFrame.transform);

            Button rotL = CreateCozyButton("RotLeft", previewFrame.transform, "< หมุน", new Vector2(-82f, -198f), new Vector2(114f, 46f), Hex("#FFF6E3"), Hex("#7A5234"), Hex("#4A2E19"), 19);
            rotL.onClick.AddListener(() => { _previewYaw += 36f; UpdatePreviewCharacterRotation(); CozySoundSynth.Instance?.PlayPop(); });

            Button rotR = CreateCozyButton("RotRight", previewFrame.transform, "หมุน >", new Vector2(82f, -198f), new Vector2(114f, 46f), Hex("#FFF6E3"), Hex("#7A5234"), Hex("#4A2E19"), 19);
            rotR.onClick.AddListener(() => { _previewYaw -= 36f; UpdatePreviewCharacterRotation(); CozySoundSynth.Instance?.PlayPop(); });

            for (int c = 0; c < CozyAppearanceOptions.Categories.Length; c++)
            {
                int catIdx = c;
                int row = c / 5;
                int col = c % 5;
                Button tab = CreateCozyButton($"CatTab_{c}", card, CozyAppearanceOptions.Categories[c], new Vector2(-80f + col * 124f, 202f - row * 54f), new Vector2(116f, 46f), Hex("#EAD7B7"), Hex("#8A6240"), Hex("#4A2E19"), 19);
                tab.onClick.AddListener(() => { _activeWardrobeCat = catIdx; CozySoundSynth.Instance?.PlayPop(); RebuildWardrobeOptions(); });
                _catTabBtns.Add(tab);
            }

            _wardrobeCatTitle = CreateText("ActiveCatTitle", card, "", 21, TextAnchor.MiddleLeft, new Vector2(85f, 96f), new Vector2(520f, 36f), Hex("#5C3A20"));

            GameObject gridGo = new GameObject("OptionGrid");
            gridGo.transform.SetParent(card, false);
            _optionGridRoot = gridGo.AddComponent<RectTransform>();
            _optionGridRoot.anchoredPosition = new Vector2(165f, -56f);
            _optionGridRoot.sizeDelta = new Vector2(640f, 260f);

            Button randBtn = CreateCozyButton("RandomOutfitBtn", card, "สุ่มชุดน่ารัก", new Vector2(30f, -256f), new Vector2(210f, 52f), Hex("#FDE047"), Hex("#854D0E"), Hex("#422006"), 21);
            randBtn.onClick.AddListener(() =>
            {
                _game.SetAppearance(CozyAppearanceOptions.Random());
                CozySoundSynth.Instance?.PlayHarvest();
                RefreshPreviewCharacterModel();
                RebuildWardrobeOptions();
            });

            Button saveBtn = CreateCozyButton("SaveOutfitBtn", card, "บันทึกชุดนี้!", new Vector2(280f, -256f), new Vector2(230f, 52f), Hex("#65B741"), Hex("#2D5A1E"), Color.white, 22);
            saveBtn.onClick.AddListener(ToggleWardrobeModal);
            _wardrobeModal.SetActive(false);
        }

        private void SetupCharacterPreviewStudio(Transform previewCard)
        {
            _previewRT = new RenderTexture(512, 512, 16, RenderTextureFormat.ARGB32);
            _previewRT.Create();

            GameObject rawGo = new GameObject("PreviewRawImage");
            rawGo.transform.SetParent(previewCard, false);
            RectTransform rt = rawGo.AddComponent<RectTransform>();
            rt.anchoredPosition = new Vector2(0f, 22f);
            rt.sizeDelta = new Vector2(284f, 380f);
            RawImage raw = rawGo.AddComponent<RawImage>();
            raw.texture = _previewRT;
            raw.raycastTarget = false;

            _previewRigRoot = new GameObject("CozyWardrobe_3DPreviewStudio");
            _previewRigRoot.transform.position = new Vector3(0f, -120f, 0f);

            GameObject camGo = new GameObject("WardrobePreviewCam");
            camGo.transform.SetParent(_previewRigRoot.transform, false);
            camGo.transform.localPosition = new Vector3(0f, 0.92f, 2.55f);
            camGo.transform.localEulerAngles = new Vector3(6f, 180f, 0f);
            _previewCam = camGo.AddComponent<Camera>();
            _previewCam.clearFlags = CameraClearFlags.SolidColor;
            _previewCam.backgroundColor = Hex("#CBEAC0");
            _previewCam.fieldOfView = 34f;
            _previewCam.nearClipPlane = 0.2f;
            _previewCam.farClipPlane = 10f;
            _previewCam.targetTexture = _previewRT;
            _previewRigRoot.SetActive(false);
        }

        public void RefreshPreviewCharacterModel()
        {
            if (_previewRigRoot == null || _game == null) return;
            if (_previewCharObj != null) Destroy(_previewCharObj);
            _previewCharObj = CozyModelFactory.BuildTwigCharacter(_previewRigRoot.transform, _game.CurrentAppearance, out _, out _, out _, out _, out _, out _);
            _previewCharObj.transform.localPosition = Vector3.zero;
            UpdatePreviewCharacterRotation();
        }

        private void UpdatePreviewCharacterRotation()
        {
            if (_previewCharObj != null)
                _previewCharObj.transform.localEulerAngles = new Vector3(0f, _previewYaw - 180f, 0f);
        }

        private void RebuildWardrobeOptions()
        {
            if (_optionGridRoot == null || _game == null) return;

            for (int i = 0; i < _catTabBtns.Count; i++)
            {
                bool active = i == _activeWardrobeCat;
                _catTabBtns[i].GetComponent<Image>().sprite = CozyIconFactory.GetCozyButtonSprite(active ? Hex("#65B741") : Hex("#EAD7B7"), active ? Hex("#2D5A1E") : Hex("#8A6240"));
                _catTabBtns[i].GetComponentInChildren<Text>().color = active ? Color.white : Hex("#4A2E19");
            }

            string catName = CozyAppearanceOptions.Categories[_activeWardrobeCat];
            int count = CozyAppearanceOptions.OptionCount(_activeWardrobeCat);
            int curVal = _game.CurrentAppearance.Get(_activeWardrobeCat);
            _wardrobeCatTitle.text = $"หมวด: {catName} — กำลังเลือก \"{CozyAppearanceOptions.OptionName(_activeWardrobeCat, Mathf.Clamp(curVal, 0, count - 1))}\"";

            for (int i = _optionGridRoot.childCount - 1; i >= 0; i--)
                Destroy(_optionGridRoot.GetChild(i).gameObject);

            int cols = count > 10 ? 5 : 5;
            float cellH = count > 10 ? 84f : 100f;
            float startY = count > 10 ? 84f : 50f;

            for (int i = 0; i < count; i++)
            {
                int optIdx = i;
                int row = i / cols;
                int col = i % cols;
                float x = (col - 2) * 124f;
                float y = startY - row * (cellH + 6f);
                bool sel = curVal == optIdx;

                string lockKey = CozyAppearanceOptions.GetFashionUnlockKey(_activeWardrobeCat, optIdx);
                bool locked = !string.IsNullOrEmpty(lockKey) && !_game.IsFashionUnlocked(lockKey);

                Button optBtn = CreateCozyButton($"Opt_{i}", _optionGridRoot, "", new Vector2(x, y), new Vector2(116f, cellH),
                    locked ? Hex("#E5E0D8") : (sel ? Hex("#FEF08A") : Hex("#FFF9ED")),
                    sel ? Hex("#CA8A04") : Hex("#A47E5B"), Hex("#4A2E19"), 15);

                GameObject swatch = CreateCozyCard("Swatch", optBtn.transform, new Vector2(0.5f, 0.5f), new Vector2(0f, 14f), new Vector2(54f, 26f),
                    CozyAppearanceOptions.Swatch(_activeWardrobeCat, optIdx), Hex("#4A2E19"), 8);
                swatch.GetComponent<Image>().raycastTarget = false;

                string label = locked ? ("ล็อก: " + CozyAppearanceOptions.OptionName(_activeWardrobeCat, optIdx)) : CozyAppearanceOptions.OptionName(_activeWardrobeCat, optIdx);
                CreateText("OptName", optBtn.transform, label, 14, TextAnchor.MiddleCenter, new Vector2(0f, -20f), new Vector2(108f, 30f), locked ? Hex("#78716C") : Hex("#4A2E19"));

                optBtn.onClick.AddListener(() =>
                {
                    if (locked)
                    {
                        _game.ShowToast("ชุดแฟชั่นพิเศษ! คราฟปลดล็อกได้ที่เมนู 'คราฟ' -> หมวด 'ชุดแฟชั่นตัวละคร'");
                        CozySoundSynth.Instance?.PlayPop();
                        return;
                    }
                    CozyAppearance next = _game.CurrentAppearance.Clone();
                    next.Set(_activeWardrobeCat, optIdx);
                    _game.SetAppearance(next);
                    CozySoundSynth.Instance?.PlayPop();
                    RefreshPreviewCharacterModel();
                    RebuildWardrobeOptions();
                });
            }
        }

        private void BuildShopModal()
        {
            _shopModal = CreateModalBackdrop("ShopModal_Overlay", out RectTransform card, new Vector2(880f, 580f), Vector2.zero, ToggleShopModal);
            CreateIcon("ShopCoinIcon", card, CozyIconFactory.GetCoinIcon(), new Vector2(-380f, 242f), new Vector2(48f, 48f));
            CreateText("ShopTitle", card, "ตลาดผลผลิต & ร้านเมล็ดพันธุ์", 26, TextAnchor.MiddleLeft, new Vector2(-45f, 242f), new Vector2(620f, 48f), Hex("#4A2E19"));
            CreateCloseButton(card, new Vector2(396f, 242f), ToggleShopModal);

            GameObject sellCard = CreateCozyCard("SellProduceBox", card, new Vector2(0.5f, 0.5f), new Vector2(0f, 156f), new Vector2(800f, 84f), Hex("#FEF9C3"), Hex("#CA8A04"), 14);
            _shopSellSummaryText = CreateText("SellSumTxt", sellCard.transform, "", 20, TextAnchor.MiddleLeft, new Vector2(-120f, 0f), new Vector2(510f, 64f), Hex("#422006"));
            _shopSellAllBtn = CreateCozyButton("SellAllBtn", sellCard.transform, "ขายผลผลิตทั้งหมด!", new Vector2(260f, 0f), new Vector2(235f, 58f), Hex("#65B741"), Hex("#2D5A1E"), Color.white, 21);
            _shopSellAllBtn.onClick.AddListener(() => { _game.SellAllProduceFromInventory(); RefreshShopSummary(); });

            CreateText("SeedShopSub", card, "เลือกซื้อซองเมล็ดพันธุ์เข้ากระเป๋า (เวลาโต 2 - 10 นาที):", 21, TextAnchor.MiddleLeft, new Vector2(-130f, 82f), new Vector2(540f, 36f), Hex("#5C3A20"));

            for (int i = 0; i < CozyItemDB.CropOrder.Count; i++)
            {
                string cropKey = CozyItemDB.CropOrder[i];
                CozyItemDef seedDef = CozyItemDB.Get("seed_" + cropKey);
                CozyItemDef cropDef = CozyItemDB.Get(cropKey);
                int row = i / 3, col = i % 3;

                GameObject itemCard = CreateCozyCard($"SeedShop_{cropKey}", card, new Vector2(0.5f, 0.5f), new Vector2((col - 1) * 268f, -6f - row * 142f), new Vector2(252f, 128f), Hex("#FFF9ED"), Hex("#B8926A"), 12);
                CreateIcon("SeedIcon", itemCard.transform, CozyIconFactory.GetItemIcon(seedDef.key), new Vector2(-84f, 14f), new Vector2(62f, 62f));
                CreateText("SeedTitle", itemCard.transform, cropDef.thaiName, 21, TextAnchor.MiddleLeft, new Vector2(28f, 34f), new Vector2(152f, 30f), Hex("#4A2E19"));
                CreateText("SeedMeta", itemCard.transform, $"โต {CozyItemDB.FormatTime(cropDef.growSeconds)} | ขาย {cropDef.sellPrice}", 16, TextAnchor.MiddleLeft, new Vector2(28f, 4f), new Vector2(156f, 26f), Hex("#6B4F35"));

                Button buy1 = CreateCozyButton("Buy1", itemCard.transform, $"ซื้อ 1 ({seedDef.buyPrice})", new Vector2(-54f, -38f), new Vector2(118f, 40f), Hex("#65B741"), Hex("#2D5A1E"), Color.white, 17);
                buy1.onClick.AddListener(() => { _game.BuySeed(cropKey, 1); RefreshShopSummary(); });

                Button buy5 = CreateCozyButton("Buy5", itemCard.transform, $"ซื้อ 5 ({seedDef.buyPrice * 5})", new Vector2(68f, -38f), new Vector2(102f, 40f), Hex("#F59E0B"), Hex("#78350F"), Color.white, 17);
                buy5.onClick.AddListener(() => { _game.BuySeed(cropKey, 5); RefreshShopSummary(); });
            }
            _shopModal.SetActive(false);
        }

        private void BuildFishermanModal()
        {
            _fishermanModal = CreateModalBackdrop("FishermanModal_Overlay", out RectTransform card, new Vector2(840f, 540f), Vector2.zero, CloseAllModals);
            CreateText("FishTitle", card, "ลุงชาวประมง — รับซื้อปลาราคาพิเศษ (+15%) & แลกไข่มุก/เมล็ดแรร์", 24, TextAnchor.MiddleLeft, new Vector2(-35f, 222f), new Vector2(680f, 48f), Hex("#4A2E19"));
            CreateCloseButton(card, new Vector2(376f, 222f), CloseAllModals);

            GameObject sellCard = CreateCozyCard("FishSellBox", card, new Vector2(0.5f, 0.5f), new Vector2(0f, 138f), new Vector2(760f, 80f), Hex("#E0F2FE"), Hex("#0284C7"), 14);
            _fishermanSellText = CreateText("FishSellTxt", sellCard.transform, "", 20, TextAnchor.MiddleLeft, new Vector2(-115f, 0f), new Vector2(480f, 60f), Hex("#0C4A6E"));
            _fishermanSellBtn = CreateCozyButton("FishSellBtn", sellCard.transform, "ขายปลา & ของ (+โบนัส)", new Vector2(242f, 0f), new Vector2(230f, 54f), Hex("#0284C7"), Hex("#0369A1"), Color.white, 19);
            _fishermanSellBtn.onClick.AddListener(() => { _game.SellAllProduceFromInventory(true); RefreshFishermanSummary(); });

            CreateText("TradeSub", card, "แลกปลาที่ตกได้กับไอเทมพิเศษ:", 20, TextAnchor.MiddleLeft, new Vector2(-190f, 66f), new Vector2(380f, 34f), Hex("#5C3A20"));

            AddTradeRow(card, 12f,  "แลกเมล็ดฟักทอง x2",        "ใช้ ปลานิล x2",      "tilapia",   2, "seed_pumpkin",    2);
            AddTradeRow(card, -62f, "แลกเมล็ดสตรอว์เบอร์รี x2", "ใช้ ปลาทู x2",       "mackerel",  2, "seed_strawberry", 2);
            AddTradeRow(card, -136f,"แลกไข่มุกทะเล x1 (คราฟทอง)", "ใช้ ปลาหมึก x2",   "squid",     2, CozyItemDB.MatPearl, 1);
            AddTradeRow(card, -210f,"แลกไข่มุกทะเล x2",          "ใช้ ปลาการ์ตูน x1", "clownfish", 1, CozyItemDB.MatPearl, 2);

            _fishermanModal.SetActive(false);
        }

        private void AddTradeRow(RectTransform card, float y, string rewardTitle, string costLabel, string fishKey, int fishCost, string rewardKey, int rewardCount)
        {
            GameObject row = CreateCozyCard("Trade_" + fishKey + "_" + rewardKey, card, new Vector2(0.5f, 0.5f), new Vector2(0f, y), new Vector2(760f, 64f), Hex("#FFF9ED"), Hex("#B8926A"), 12);
            CreateIcon("FishIcon", row.transform, CozyIconFactory.GetItemIcon(fishKey), new Vector2(-328f, 0f), new Vector2(44f, 44f));
            CreateText("CostTxt", row.transform, costLabel, 19, TextAnchor.MiddleLeft, new Vector2(-160f, 0f), new Vector2(240f, 44f), Hex("#4A2E19"));
            CreateIcon("RewardIcon", row.transform, CozyIconFactory.GetItemIcon(rewardKey), new Vector2(8f, 0f), new Vector2(44f, 44f));
            CreateText("RewardTxt", row.transform, rewardTitle, 19, TextAnchor.MiddleLeft, new Vector2(152f, 0f), new Vector2(240f, 44f), Hex("#15803D"));
            Button btn = CreateCozyButton("TradeBtn", row.transform, "แลกเลย", new Vector2(304f, 0f), new Vector2(120f, 44f), Hex("#F59E0B"), Hex("#78350F"), Color.white, 18);
            btn.onClick.AddListener(() => { _game.TradeFishForItem(fishKey, fishCost, rewardKey, rewardCount); RefreshFishermanSummary(); });
        }

        private void BuildDragGhost()
        {
            GameObject go = new GameObject("DragItemGhost");
            go.transform.SetParent(_canvas.transform, false);
            _dragGhostRect = go.AddComponent<RectTransform>();
            _dragGhostRect.sizeDelta = new Vector2(76f, 76f);
            _dragGhostIcon = go.AddComponent<Image>();
            _dragGhostIcon.raycastTarget = false;
            _dragGhostCount = CreateText("GhostCount", go.transform, "", 20, TextAnchor.LowerRight, new Vector2(-4f, 4f), new Vector2(68f, 68f), Color.white);
            go.SetActive(false);
        }

        // ====================================================================
        // 3. การสลับหน้าต่าง & ระบบลากวางไอเท็ม
        // ====================================================================
        public void ToggleSkillModal()
        {
            bool open = !_skillModal.activeSelf;
            CloseAllModals();
            _skillModal.SetActive(open);
            if (open) RebuildSkillModalUI();
            CozySoundSynth.Instance?.PlayPop();
        }

        public void ToggleCraftModal()
        {
            bool open = !_craftModal.activeSelf;
            CloseAllModals();
            _craftModal.SetActive(open);
            if (open) RebuildCraftModalUI();
            CozySoundSynth.Instance?.PlayPop();
        }

        public void ToggleHomeModal()
        {
            bool open = !_homeModal.activeSelf;
            CloseAllModals();
            _homeModal.SetActive(open);
            if (open) RebuildHomeModalUI();
            CozySoundSynth.Instance?.PlayPop();
        }

        public void ToggleBagModal()
        {
            bool open = !_bagModal.activeSelf;
            CloseAllModals();
            _bagModal.SetActive(open);
            _tapPickedSlot = -1;
            if (open)
            {
                _hotbarContainer.SetAsLastSibling();
                _dragGhostRect.SetAsLastSibling();
                UpdateBagHint("ลากไอเท็มลงช่อง 1-5 ด้านล่างกลางจอ หรือแตะที่ของแล้วแตะช่องปลายทางได้เลย!");
            }
            CozySoundSynth.Instance?.PlayPop();
            RefreshAllSlots();
        }

        public void ToggleSettingsModal()
        {
            bool open = !_settingsModal.activeSelf;
            CloseAllModals();
            _settingsModal.SetActive(open);
            if (open) RefreshSettingsVisuals();
            CozySoundSynth.Instance?.PlayPop();
        }

        public void ToggleWardrobeModal()
        {
            bool open = !_wardrobeModal.activeSelf;
            CloseAllModals();
            _wardrobeModal.SetActive(open);
            if (_previewRigRoot != null) _previewRigRoot.SetActive(open);
            if (open)
            {
                RefreshPreviewCharacterModel();
                RebuildWardrobeOptions();
            }
            CozySoundSynth.Instance?.PlayPop();
        }

        public void OpenShopModal()
        {
            CloseAllModals();
            _shopModal.SetActive(true);
            RefreshShopSummary();
            CozySoundSynth.Instance?.PlayPop();
        }

        public void ToggleShopModal()
        {
            if (_shopModal.activeSelf) CloseAllModals();
            else OpenShopModal();
            CozySoundSynth.Instance?.PlayPop();
        }

        public void OpenFishermanModal()
        {
            CloseAllModals();
            if (_fishermanModal != null) _fishermanModal.SetActive(true);
            RefreshFishermanSummary();
            CozySoundSynth.Instance?.PlayPop();
        }

        public void CloseAllModals()
        {
            if (_bagModal != null) _bagModal.SetActive(false);
            if (_settingsModal != null) _settingsModal.SetActive(false);
            if (_wardrobeModal != null) _wardrobeModal.SetActive(false);
            if (_previewRigRoot != null) _previewRigRoot.SetActive(false);
            if (_shopModal != null) _shopModal.SetActive(false);
            if (_fishermanModal != null) _fishermanModal.SetActive(false);
            if (_skillModal != null) _skillModal.SetActive(false);
            if (_craftModal != null) _craftModal.SetActive(false);
            if (_homeModal != null) _homeModal.SetActive(false);
            if (_npcModal != null) _npcModal.SetActive(false);
            _tapPickedSlot = -1;
            EndSlotDrag();
        }

        public void HandleSlotClick(int slotIndex)
        {
            bool bagOpen = _bagModal != null && _bagModal.activeSelf;
            if (!bagOpen)
            {
                if (slotIndex >= 0 && slotIndex < CozyInventory.HotbarSize)
                    _game.SelectHotbarSlot(slotIndex);
                return;
            }

            CozyItemStack clicked = _inv.Get(slotIndex);
            if (_tapPickedSlot < 0)
            {
                if (clicked != null && !clicked.IsEmpty)
                {
                    _tapPickedSlot = slotIndex;
                    CozyItemDef def = CozyItemDB.Get(clicked.key);
                    UpdateBagHint($"เลือก \"{def?.thaiName}\" แล้ว — แตะช่อง 1-5 ด้านล่างหรือช่องอื่นเพื่อย้ายไปวางได้เลย");
                    CozySoundSynth.Instance?.PlayPop();
                    RefreshAllSlots();
                }
            }
            else
            {
                if (_tapPickedSlot != slotIndex)
                {
                    _inv.MoveOrSwap(_tapPickedSlot, slotIndex);
                    if (slotIndex < CozyInventory.HotbarSize) _game.SelectHotbarSlot(slotIndex);
                    else _game.RefreshHeldItemVisual();
                    CozySoundSynth.Instance?.PlayEquip();
                }
                _tapPickedSlot = -1;
                UpdateBagHint("ย้ายไอเท็มเรียบร้อย!");
                RefreshAllSlots();
            }
        }

        public void BeginSlotDrag(int slotIndex, PointerEventData eventData)
        {
            CozyItemStack s = _inv.Get(slotIndex);
            if (s == null || s.IsEmpty) return;
            _dragSourceSlot = slotIndex;
            _tapPickedSlot = -1;
            _dragGhostIcon.sprite = CozyIconFactory.GetItemIcon(s.key);
            _dragGhostCount.text = s.count > 1 ? s.count.ToString() : "";
            _dragGhostRect.gameObject.SetActive(true);
            _dragGhostRect.SetAsLastSibling();
            UpdateSlotDrag(eventData);
        }

        public void UpdateSlotDrag(PointerEventData eventData)
        {
            if (_dragSourceSlot < 0 || !_dragGhostRect.gameObject.activeSelf) return;
            if (RectTransformUtility.ScreenPointToLocalPointInRectangle(_canvas.GetComponent<RectTransform>(), eventData.position, eventData.pressEventCamera, out Vector2 pt))
                _dragGhostRect.anchoredPosition = pt;
        }

        public void DropOnSlot(int targetSlot)
        {
            if (_dragSourceSlot < 0 || _dragSourceSlot == targetSlot) return;
            _inv.MoveOrSwap(_dragSourceSlot, targetSlot);
            _dragSourceSlot = -1;
            _dragGhostRect.gameObject.SetActive(false);

            if (targetSlot < CozyInventory.HotbarSize) _game.SelectHotbarSlot(targetSlot);
            else _game.RefreshHeldItemVisual();

            CozySoundSynth.Instance?.PlayEquip();
            UpdateBagHint("วางไอเท็มลงช่องเรียบร้อยแล้ว!");
        }

        public void EndSlotDrag()
        {
            _dragSourceSlot = -1;
            if (_dragGhostRect != null) _dragGhostRect.gameObject.SetActive(false);
        }

        private void UpdateBagHint(string msg)
        {
            if (_bagHintText != null) _bagHintText.text = msg;
        }

        public void ShowHeldBanner(string text)
        {
            if (_heldBannerText == null || _heldBannerGroup == null) return;
            if (string.IsNullOrEmpty(text))
            {
                _heldBannerTimer = 0f;
                _heldBannerGroup.alpha = 0f;
                return;
            }
            _heldBannerText.text = text;
            _heldBannerTimer = 2.6f;
            _heldBannerGroup.alpha = 1f;
        }

        public void RefreshAllSlots()
        {
            if (_inv == null || _game == null) return;
            for (int i = 0; i < CozyInventory.Total; i++)
            {
                if (_allSlotUIs[i] == null) continue;
                bool sel = (i < CozyInventory.HotbarSize && i == _game.SelectedHotbarSlot) || (i == _tapPickedSlot);
                _allSlotUIs[i].Refresh(_inv.Get(i), sel);
            }
        }

        public void RefreshShopSummary()
        {
            if (_shopSellSummaryText == null || _game == null) return;
            int count = _game.CountSellableProduce(out int totalCoins);
            _shopSellSummaryText.text = count > 0
                ? $"ผลผลิตพร้อมขาย: {count} ชิ้น (รับรวม +{totalCoins} เหรียญ พร้อมโบนัสสกิล & บ้านสวย!)"
                : "ยังไม่มีผลผลิตในกระเป๋า (เก็บผัก ไข่ นมวัว หรือปลามาขายได้เลย!)";
            if (_shopSellAllBtn != null) _shopSellAllBtn.interactable = count > 0;
        }

        public void RefreshFishermanSummary()
        {
            if (_fishermanSellText == null || _game == null) return;
            int count = _game.CountSellableProduce(out int totalCoins, true);
            _fishermanSellText.text = count > 0
                ? $"ปลาและผลผลิตพร้อมขาย: {count} ชิ้น (รับรวม +{totalCoins} เหรียญ โบนัสประมง!)"
                : "ยังไม่มีปลาหรือผลผลิตในกระเป๋าเลยจ้า";
            if (_fishermanSellBtn != null) _fishermanSellBtn.interactable = count > 0;
        }

        private void RefreshSettingsVisuals()
        {
            if (floatingJoystick != null)
            {
                floatingJoystick.gameObject.SetActive(CozySettings.ControlMode != CozyControlMode.Tap);
                floatingJoystick.ApplySettingsScale();
            }

            if (_volumeValueText != null)
                _volumeValueText.text = CozySettings.Muted ? "ปิดเสียง" : $"{Mathf.RoundToInt(CozySettings.Volume * 100f)}%";
            if (_volumeSlider != null && !Mathf.Approximately(_volumeSlider.value, CozySettings.Volume))
                _volumeSlider.SetValueWithoutNotify(CozySettings.Volume);

            if (_muteBtn != null && _muteBtnText != null)
            {
                _muteBtnText.text = CozySettings.Muted ? "เสียง: ปิด" : "เสียง: เปิด";
                _muteBtn.GetComponent<Image>().sprite = CozyIconFactory.GetCozyButtonSprite(
                    CozySettings.Muted ? Hex("#EF4444") : Hex("#65B741"),
                    CozySettings.Muted ? Hex("#7F1D1D") : Hex("#2D5A1E"));
            }

            for (int i = 0; i < _modeBtns.Length; i++)
            {
                if (_modeBtns[i] == null) continue;
                bool active = (int)CozySettings.ControlMode == i;
                _modeBtns[i].GetComponent<Image>().sprite = CozyIconFactory.GetCozyButtonSprite(active ? Hex("#65B741") : Hex("#EAD7B7"), active ? Hex("#2D5A1E") : Hex("#8A6240"));
                _modeBtns[i].GetComponentInChildren<Text>().color = active ? Color.white : Hex("#4A2E19");
            }

            for (int i = 0; i < _joySizeBtns.Length; i++)
            {
                if (_joySizeBtns[i] == null) continue;
                bool active = CozySettings.JoystickSize == i;
                _joySizeBtns[i].GetComponent<Image>().sprite = CozyIconFactory.GetCozyButtonSprite(active ? Hex("#65B741") : Hex("#EAD7B7"), active ? Hex("#2D5A1E") : Hex("#8A6240"));
                _joySizeBtns[i].GetComponentInChildren<Text>().color = active ? Color.white : Hex("#4A2E19");
            }
        }

        // ====================================================================
        // 4. UI Builders
        // ====================================================================
        private static Color Hex(string h, float a = 1f) => CozyModelFactory.Hex(h, a);

        private static GameObject CreatePanel(string name, Transform parent, Vector2 aMin, Vector2 aMax, Vector2 pos, Vector2 size, Color col)
        {
            GameObject go = new GameObject(name);
            go.transform.SetParent(parent, false);
            RectTransform rt = go.AddComponent<RectTransform>();
            rt.anchorMin = aMin;
            rt.anchorMax = aMax;
            rt.anchoredPosition = pos;
            rt.sizeDelta = size;
            Image img = go.AddComponent<Image>();
            img.color = col;
            return go;
        }

        private static GameObject CreateCozyCard(string name, Transform parent, Vector2 anchor, Vector2 pos, Vector2 size, Color fill, Color border, int radius = 14)
        {
            GameObject go = new GameObject(name);
            go.transform.SetParent(parent, false);
            RectTransform rt = go.AddComponent<RectTransform>();
            rt.anchorMin = anchor;
            rt.anchorMax = anchor;
            rt.anchoredPosition = pos;
            rt.sizeDelta = size;
            Image img = go.AddComponent<Image>();
            img.sprite = CozyIconFactory.GetCozyButtonSprite(fill, border, radius, 3);
            img.type = Image.Type.Sliced;
            return go;
        }

        private static Image CreateIcon(string name, Transform parent, Sprite sp, Vector2 pos, Vector2 size)
        {
            GameObject go = new GameObject(name);
            go.transform.SetParent(parent, false);
            RectTransform rt = go.AddComponent<RectTransform>();
            rt.anchoredPosition = pos;
            rt.sizeDelta = size;
            Image img = go.AddComponent<Image>();
            img.sprite = sp;
            img.preserveAspect = true;
            img.raycastTarget = false;
            return img;
        }

        private static Text CreateText(string name, Transform parent, string content, int size, TextAnchor align, Vector2 pos, Vector2 box, Color col)
        {
            GameObject go = new GameObject(name);
            go.transform.SetParent(parent, false);
            RectTransform rt = go.AddComponent<RectTransform>();
            rt.anchoredPosition = pos;
            rt.sizeDelta = box;
            Text txt = go.AddComponent<Text>();
            txt.font = CozyIconFactory.GetThaiFont(true);
            txt.text = content;
            txt.fontSize = size;
            txt.alignment = align;
            txt.color = col;
            txt.horizontalOverflow = HorizontalWrapMode.Wrap;
            txt.verticalOverflow = VerticalWrapMode.Overflow;
            txt.raycastTarget = false;
            return txt;
        }

        private static Button CreateCozyButton(string name, Transform parent, string label, Vector2 pos, Vector2 size, Color fill, Color border, Color textCol, int fontSize = 20, int radius = 14)
        {
            GameObject go = CreateCozyCard(name, parent, new Vector2(0.5f, 0.5f), pos, size, fill, border, radius);
            Button btn = go.AddComponent<Button>();
            btn.targetGraphic = go.GetComponent<Image>();
            if (!string.IsNullOrEmpty(label))
                CreateText("Label", go.transform, label, fontSize, TextAnchor.MiddleCenter, Vector2.zero, size - new Vector2(12f, 8f), textCol);
            return btn;
        }

        private Button CreateTopRightMiniBtn(string name, Vector2 pos, Vector2 size, string label, Action onClick)
        {
            Button b = CreateCozyButton(name, _safeRoot, label, pos, size, Hex("#FFF6E3"), Hex("#7A5234"), Hex("#4A2E19"), 18, 12);
            RectTransform rt = b.GetComponent<RectTransform>();
            rt.anchorMin = new Vector2(1f, 1f);
            rt.anchorMax = new Vector2(1f, 1f);
            rt.pivot = new Vector2(1f, 1f);
            b.onClick.AddListener(() => onClick?.Invoke());
            return b;
        }

        private static Button CreateCozyIconButton(string name, Transform parent, Vector2 anchor, Vector2 pos, Vector2 size, Sprite icon, string label, Color fill, Color border, Color textCol)
        {
            GameObject go = CreateCozyCard(name, parent, anchor, pos, size, fill, border, 14);
            Button btn = go.AddComponent<Button>();
            btn.targetGraphic = go.GetComponent<Image>();
            CreateIcon("Icon", go.transform, icon, new Vector2(0f, 10f), new Vector2(34f, 34f));
            CreateText("Label", go.transform, label, 15, TextAnchor.MiddleCenter, new Vector2(0f, -19f), new Vector2(size.x - 4f, 22f), textCol);
            return btn;
        }

        private static Button CreateCozyBagButton(string name, Transform parent, Vector2 pos, Vector2 size)
        {
            GameObject go = CreateCozyCard(name, parent, new Vector2(1f, 1f), pos, size, Hex("#FDE8C8"), Hex("#6E4223"), 18);
            go.GetComponent<RectTransform>().pivot = new Vector2(1f, 1f);
            Button btn = go.AddComponent<Button>();
            btn.targetGraphic = go.GetComponent<Image>();
            CreateIcon("BrownBag2D", go.transform, CozyIconFactory.GetBrownBagIcon(), new Vector2(0f, 12f), new Vector2(62f, 62f));
            CreateText("Label", go.transform, "กระเป๋า", 18, TextAnchor.MiddleCenter, new Vector2(0f, -34f), new Vector2(96f, 26f), Hex("#4A2810"));
            return btn;
        }

        private CozySlotUI CreateSlotWidget(string name, Transform parent, Vector2 pos, Vector2 size, int slotIndex, bool isHotbar)
        {
            GameObject go = new GameObject(name);
            go.transform.SetParent(parent, false);
            RectTransform rt = go.AddComponent<RectTransform>();
            rt.anchoredPosition = pos;
            rt.sizeDelta = size;

            Image bg = go.AddComponent<Image>();
            bg.sprite = CozyIconFactory.GetMinecraftSlotSprite(false);
            bg.type = Image.Type.Sliced;

            Image icon = CreateIcon("ItemIcon", go.transform, null, Vector2.zero, size * 0.72f);
            icon.enabled = false;

            Text countTxt = CreateText("CountTxt", go.transform, "", 19, TextAnchor.LowerRight, new Vector2(-5f, 5f), size - new Vector2(12f, 10f), Color.white);
            Outline countOut = countTxt.gameObject.AddComponent<Outline>();
            countOut.effectColor = Hex("#1F150E");
            countOut.effectDistance = new Vector2(1.5f, -1.5f);

            Text keyTxt = null;
            if (isHotbar)
                keyTxt = CreateText("SlotNum", go.transform, (slotIndex + 1).ToString(), 15, TextAnchor.UpperLeft, new Vector2(6f, -4f), size - new Vector2(12f, 10f), Hex("#D6C3AE", 0.85f));

            CozySlotUI ui = go.AddComponent<CozySlotUI>();
            ui.slotIndex = slotIndex;
            ui.isHotbar = isHotbar;
            ui.owner = this;
            ui.bgImage = bg;
            ui.iconImage = icon;
            ui.countText = countTxt;
            ui.keyNumText = keyTxt;
            return ui;
        }

        private GameObject CreateModalBackdrop(string name, out RectTransform cardRect, Vector2 cardSize, Vector2 cardOffset, Action onClose)
        {
            GameObject overlay = CreatePanel(name, _safeRoot, Vector2.zero, Vector2.one, Vector2.zero, Vector2.zero, new Color(0.10f, 0.07f, 0.05f, 0.56f));
            Button bgClose = overlay.AddComponent<Button>();
            bgClose.transition = Selectable.Transition.None;
            bgClose.onClick.AddListener(() => onClose?.Invoke());

            GameObject cardGo = CreateCozyCard("ModalCard", overlay.transform, new Vector2(0.5f, 0.5f), cardOffset, cardSize, Hex("#FFF6E5"), Hex("#6E472B"), 20);
            Button blocker = cardGo.AddComponent<Button>();
            blocker.transition = Selectable.Transition.None;
            cardRect = cardGo.GetComponent<RectTransform>();
            return overlay;
        }

        private static void CreateCloseButton(Transform card, Vector2 pos, Action onClose)
        {
            Button xBtn = CreateCozyButton("CloseBtn", card, "X", pos, new Vector2(52f, 52f), Hex("#EF4444"), Hex("#7F1D1D"), Color.white, 22, 14);
            xBtn.onClick.AddListener(() => onClose?.Invoke());
        }

        private static Slider CreateCozySlider(string name, Transform parent, Vector2 pos, Vector2 size)
        {
            GameObject root = new GameObject(name);
            root.transform.SetParent(parent, false);
            RectTransform rt = root.AddComponent<RectTransform>();
            rt.anchoredPosition = pos;
            rt.sizeDelta = size;

            CreateCozyCard("Background", root.transform, new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(size.x, 22f), Hex("#D6C1A3"), Hex("#7A5234"), 10);

            GameObject fillArea = new GameObject("Fill Area");
            fillArea.transform.SetParent(root.transform, false);
            RectTransform faRt = fillArea.AddComponent<RectTransform>();
            faRt.anchorMin = new Vector2(0f, 0.5f);
            faRt.anchorMax = new Vector2(1f, 0.5f);
            faRt.sizeDelta = new Vector2(-12f, 18f);

            GameObject fill = CreateCozyCard("Fill", fillArea.transform, new Vector2(0f, 0f), Vector2.zero, Vector2.zero, Hex("#65B741"), Hex("#2D5A1E"), 8);
            RectTransform fillRt = fill.GetComponent<RectTransform>();
            fillRt.anchorMin = Vector2.zero;
            fillRt.anchorMax = Vector2.one;
            fillRt.sizeDelta = Vector2.zero;

            GameObject handleArea = new GameObject("Handle Slide Area");
            handleArea.transform.SetParent(root.transform, false);
            RectTransform haRt = handleArea.AddComponent<RectTransform>();
            haRt.anchorMin = Vector2.zero;
            haRt.anchorMax = Vector2.one;
            haRt.sizeDelta = new Vector2(-20f, 0f);

            GameObject handle = CreateCozyCard("Handle", handleArea.transform, new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(36f, 36f), Hex("#FFF9ED"), Hex("#6E472B"), 16);

            Slider slider = root.AddComponent<Slider>();
            slider.minValue = 0f;
            slider.maxValue = 1f;
            slider.fillRect = fillRt;
            slider.handleRect = handle.GetComponent<RectTransform>();
            slider.targetGraphic = handle.GetComponent<Image>();
            return slider;
        }
    }
}
