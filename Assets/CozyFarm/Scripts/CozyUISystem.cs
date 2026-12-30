using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

namespace CozyFarm
{
    /// <summary>
    /// ช่องเก็บไอเท็ม 1 ช่อง (ใช้ร่วมกันทั้ง 5 ช่อง Hotbar สไตล์ Minecraft ด้านล่างกลางจอ และ 20 ช่องในกระเป๋า)
    /// รองรับทั้งการลากวาง (Drag & Drop) และการแตะย้ายของบนหน้าจอมือถือ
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
                if (iconImage != null)
                {
                    iconImage.enabled = false;
                    iconImage.sprite = null;
                }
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

        public void OnBeginDrag(PointerEventData eventData)
        {
            owner?.BeginSlotDrag(slotIndex, eventData);
        }

        public void OnDrag(PointerEventData eventData)
        {
            owner?.UpdateSlotDrag(eventData);
        }

        public void OnEndDrag(PointerEventData eventData)
        {
            owner?.EndSlotDrag();
        }

        public void OnDrop(PointerEventData eventData)
        {
            owner?.DropOnSlot(slotIndex);
        }
    }

    /// <summary>
    /// ระบบสร้างและควบคุมหน้าต่าง UI ทั้งหมดของเกม (Hotbar 5 ช่องสไตล์ Minecraft, กระเป๋าสีน้ำตาลมุมขวา,
    /// หน้าต่างตั้งค่าเสียง/การบังคับ, หน้าต่างแต่งตัวละคร 3D สด 10 แบบต่อหมวด และร้านค้าเมล็ดพันธุ์/ขายผลผลิต)
    /// </summary>
    public class CozyUISystem : MonoBehaviour
    {
        private CozyFarmGame _game;
        private CozyInventory _inv;
        private Canvas _canvas;
        private RectTransform _safeRoot;

        // HUD หลัก
        public Text coinText;
        public Text toastText;
        public Text actionBtnText;
        public Button actionButton;
        public Button quickShopButton;
        public Text quickShopText;
        public CozyVirtualJoystick floatingJoystick;
        public CozyViewportTouchCatcher touchCatcher;

        // Hotbar 5 ช่องกลางจอด้านล่าง + ป้ายชื่อไอเท็มที่ถือ
        private RectTransform _hotbarContainer;
        private Text _heldBannerText;
        private CanvasGroup _heldBannerGroup;
        private float _heldBannerTimer;
        private readonly CozySlotUI[] _allSlotUIs = new CozySlotUI[CozyInventory.Total];

        // หน้าต่างป๊อปอัป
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

        // ไอคอนลอยตามนิ้วเวลาลากไอเท็ม
        private RectTransform _dragGhostRect;
        private Image _dragGhostIcon;
        private Text _dragGhostCount;
        private int _dragSourceSlot = -1;

        public bool IsAnyModalOpen =>
            (_bagModal != null && _bagModal.activeSelf) ||
            (_settingsModal != null && _settingsModal.activeSelf) ||
            (_wardrobeModal != null && _wardrobeModal.activeSelf) ||
            (_shopModal != null && _shopModal.activeSelf) ||
            (_fishermanModal != null && _fishermanModal.activeSelf);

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
        }

        // ====================================================================
        // 1. สร้าง HUD หลักบนจอแนวนอน (1920x1080) ดีไซน์อบอุ่นเข้ากับเกม
        // ====================================================================
        private void BuildCleanHUD()
        {
            // ล้าง UI เก่าใน Canvas แล้วสร้างเลเยอร์เรียงลำดับ Raycast ที่ถูกต้อง 100%
            for (int i = _canvas.transform.childCount - 1; i >= 0; i--)
                Destroy(_canvas.transform.GetChild(i).gameObject);

            // เลเยอร์ 1: แผ่นรับจิ้มพื้น/แปลงผักเต็มจอ (อยู่ล่างสุด)
            GameObject touchGo = CreatePanel("ViewportTouchCatcher", _canvas.transform, Vector2.zero, Vector2.one, Vector2.zero, Vector2.zero, Color.clear);
            touchCatcher = touchGo.AddComponent<CozyViewportTouchCatcher>();

            // เลเยอร์ 2: Safe Area Container
            GameObject safeGo = CreatePanel("SafeAreaContainer", _canvas.transform, Vector2.zero, Vector2.one, Vector2.zero, Vector2.zero, Color.clear);
            safeGo.GetComponent<Image>().raycastTarget = false;
            safeGo.AddComponent<CozySafeAreaPanel>();
            _safeRoot = safeGo.GetComponent<RectTransform>();

            // เลเยอร์ 3: โซนจอยสติ๊กโปร่งใสขนาดเล็ก ขยับตามนิ้ว (ซ้ายล่าง ไม่ทับแถบด้านบนและไม่ทับ Hotbar)
            GameObject joyZoneGo = CreatePanel("FloatingJoystickZone", _safeRoot, new Vector2(0f, 0f), new Vector2(0.38f, 0.72f), Vector2.zero, Vector2.zero, Color.clear);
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

            // --- มุมซ้ายบน: การ์ดแสดงเหรียญทอง + ปุ่มลัดไปร้านค้า ---
            GameObject coinCard = CreateCozyCard("TopLeft_CoinCard", _safeRoot, new Vector2(0f, 1f), new Vector2(24f, -20f), new Vector2(250f, 68f), Hex("#FFF6E3"), Hex("#7A5234"));
            coinCard.GetComponent<RectTransform>().pivot = new Vector2(0f, 1f);
            CreateIcon("CoinIcon", coinCard.transform, CozyIconFactory.GetCoinIcon(), new Vector2(-84f, 0f), new Vector2(44f, 44f));
            coinText = CreateText("CoinText", coinCard.transform, "60", 28, TextAnchor.MiddleLeft, new Vector2(24f, 0f), new Vector2(160f, 56f), Hex("#4A2E19"));

            quickShopButton = CreateCozyButton("QuickShopBtn", _safeRoot, "ร้านค้า / ขายผัก", new Vector2(288f, -20f), new Vector2(200f, 68f), Hex("#FDE047"), Hex("#854D0E"), Hex("#422006"), 22);
            RectTransform qsRt = quickShopButton.GetComponent<RectTransform>();
            qsRt.anchorMin = new Vector2(0f, 1f);
            qsRt.anchorMax = new Vector2(0f, 1f);
            qsRt.pivot = new Vector2(0f, 1f);
            quickShopText = quickShopButton.GetComponentInChildren<Text>();
            quickShopButton.onClick.AddListener(() => _game.WalkToRestaurantOrOpenShop());

            // --- ด้านบนกลางจอ: ป้ายข้อความแจ้งเตือนอบอุ่น ---
            GameObject toastCard = CreateCozyCard("TopCenter_Toast", _safeRoot, new Vector2(0.5f, 1f), new Vector2(0f, -20f), new Vector2(650f, 58f), Hex("#3E2B1E", 0.86f), Hex("#8D6849"));
            toastCard.GetComponent<RectTransform>().pivot = new Vector2(0.5f, 1f);
            toastText = CreateText("ToastText", toastCard.transform, "ยินดีต้อนรับสู่ฟาร์มดุ๊กดิ๊ก!", 21, TextAnchor.MiddleCenter, Vector2.zero, new Vector2(620f, 50f), Hex("#FFF9ED"));

            // --- มุมขวาบน: ปุ่มหมุนมุมกล้อง + ปุ่มแต่งตัวละคร + ปุ่มตั้งค่า (แทนปุ่มเสียงเดิม) ---
            Button camL = CreateTopRightMiniBtn("CamLeftBtn", new Vector2(-416f, -20f), new Vector2(74f, 66f), "< 3D", () => _game.RotateCamera(-36f));
            Button camC = CreateTopRightMiniBtn("CamResetBtn", new Vector2(-334f, -20f), new Vector2(86f, 66f), "มุมหลัก", () => _game.ResetCamera());
            Button camR = CreateTopRightMiniBtn("CamRightBtn", new Vector2(-240f, -20f), new Vector2(74f, 66f), "3D >", () => _game.RotateCamera(36f));

            // ปุ่มแต่งตัวละคร
            Button wardrobeBtn = CreateCozyIconButton("WardrobeBtn", _safeRoot, new Vector2(1f, 1f), new Vector2(-132f, -20f), new Vector2(98f, 68f),
                CozyIconFactory.GetWardrobeIcon(), "แต่งตัว", Hex("#FCE7F3"), Hex("#831843"), Hex("#500724"));
            wardrobeBtn.GetComponent<RectTransform>().pivot = new Vector2(1f, 1f);
            wardrobeBtn.onClick.AddListener(ToggleWardrobeModal);

            // ปุ่มตั้งค่า (ดีไซน์ปุ่มไม้สีครีม+ฟันเฟือง เข้ากับเกม แทนปุ่มปิดเปิดเสียงเดิม)
            Button settingsBtn = CreateCozyIconButton("SettingsBtn", _safeRoot, new Vector2(1f, 1f), new Vector2(-24f, -20f), new Vector2(98f, 68f),
                CozyIconFactory.GetSettingsGearIcon(), "ตั้งค่า", Hex("#FEF3C7"), Hex("#78350F"), Hex("#451A03"));
            settingsBtn.GetComponent<RectTransform>().pivot = new Vector2(1f, 1f);
            settingsBtn.onClick.AddListener(ToggleSettingsModal);

            // --- มุมขวา: ปุ่มกระเป๋าไอคอนรูปกระเป๋าสีน้ำตาล 2D น่ารักๆ ---
            Button bagBtn = CreateCozyBagButton("BrownBagBtn", _safeRoot, new Vector2(-24f, -104f), new Vector2(104f, 108f));
            bagBtn.onClick.AddListener(ToggleBagModal);

            // --- มุมขวาล่าง: ปุ่มแอ็กชันหลักทรงมนขนาดพอเหมาะ ---
            actionButton = CreateCozyButton("MainActionBtn", _safeRoot, "ทำฟาร์ม", new Vector2(-28f, 28f), new Vector2(154f, 154f), Hex("#65B741"), Hex("#2D5A1E"), Color.white, 25, 36);
            RectTransform actRt = actionButton.GetComponent<RectTransform>();
            actRt.anchorMin = new Vector2(1f, 0f);
            actRt.anchorMax = new Vector2(1f, 0f);
            actRt.pivot = new Vector2(1f, 0f);
            actionBtnText = actionButton.GetComponentInChildren<Text>();
            actionButton.onClick.AddListener(() => _game.TriggerNearestContextAction());

            // --- ด้านล่างกลางจอ: ช่องไอเท็ม 5 ช่องสไตล์ Minecraft (Hotbar) ---
            GameObject hbGo = CreateCozyCard("MinecraftHotbar_5Slots", _safeRoot, new Vector2(0.5f, 0f), new Vector2(0f, 18f), new Vector2(476f, 102f), Hex("#2A1F18", 0.90f), Hex("#6E543F"), 10);
            _hotbarContainer = hbGo.GetComponent<RectTransform>();
            _hotbarContainer.pivot = new Vector2(0.5f, 0f);

            for (int i = 0; i < CozyInventory.HotbarSize; i++)
            {
                float x = (i - 2) * 90f;
                _allSlotUIs[i] = CreateSlotWidget($"HotbarSlot_{i + 1}", _hotbarContainer, new Vector2(x, 0f), new Vector2(84f, 84f), i, true);
            }

            // ป้ายชื่อไอเท็มลอยเหนือช่อง Hotbar เวลาเลือกของ
            GameObject bannerGo = CreateCozyCard("HeldItemBanner", _hotbarContainer, new Vector2(0.5f, 1f), new Vector2(0f, 12f), new Vector2(360f, 42f), Hex("#291E17", 0.88f), Hex("#8A6A4F"), 10);
            bannerGo.GetComponent<RectTransform>().pivot = new Vector2(0.5f, 0f);
            _heldBannerGroup = bannerGo.AddComponent<CanvasGroup>();
            _heldBannerGroup.alpha = 0f;
            _heldBannerGroup.blocksRaycasts = false;
            _heldBannerText = CreateText("HeldBannerTxt", bannerGo.transform, "", 20, TextAnchor.MiddleCenter, Vector2.zero, new Vector2(340f, 36f), Hex("#FEF08A"));
        }

        // ====================================================================
        // 2. สร้างหน้าต่างป๊อปอัป (กระเป๋า / ตั้งค่า / แต่งตัวละคร 3D / ร้านค้า)
        // ====================================================================
        private void BuildModals()
        {
            BuildBagModal();
            BuildSettingsModal();
            BuildWardrobeModal();
            BuildShopModal();
            BuildFishermanModal();
        }

        private void BuildBagModal()
        {
            _bagModal = CreateModalBackdrop("BagModal_Overlay", out RectTransform card, new Vector2(640f, 520f), new Vector2(0f, 52f), ToggleBagModal);

            CreateIcon("BagHeaderIcon", card, CozyIconFactory.GetBrownBagIcon(), new Vector2(-260f, 214f), new Vector2(54f, 54f));
            CreateText("BagTitle", card, "กระเป๋าเก็บของ", 28, TextAnchor.MiddleLeft, new Vector2(-60f, 214f), new Vector2(340f, 50f), Hex("#4A2E19"));
            CreateCloseButton(card, new Vector2(276f, 214f), ToggleBagModal);

            // ตารางช่องเก็บของในกระเป๋า 5x4 = 20 ช่อง (index 5..24)
            for (int r = 0; r < 4; r++)
            {
                for (int c = 0; c < 5; c++)
                {
                    int slotIdx = CozyInventory.HotbarSize + r * 5 + c;
                    float x = (c - 2) * 96f;
                    float y = 112f - r * 92f;
                    _allSlotUIs[slotIdx] = CreateSlotWidget($"BagSlot_{slotIdx}", card, new Vector2(x, y), new Vector2(86f, 86f), slotIdx, false);
                }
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

            // 1. ปรับระดับเสียง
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
            _muteBtn.onClick.AddListener(() =>
            {
                CozySettings.Muted = !CozySettings.Muted;
                CozySettings.Save();
                CozySoundSynth.Instance?.PlayPop();
            });

            // 2. ตัวเลือกการบังคับตัวละคร
            CreateText("CtrlLabel", card, "รูปแบบการบังคับตัวละคร", 23, TextAnchor.MiddleLeft, new Vector2(-135f, 4f), new Vector2(340f, 40f), Hex("#5C3A20"));
            string[] modeLabels = { "จิ้มเดิน (Tap)", "ปุ่มจอย (Joystick)", "ทั้งสองแบบ (แนะนำ)" };
            for (int i = 0; i < 3; i++)
            {
                int idx = i;
                _modeBtns[i] = CreateCozyButton($"ModeBtn_{i}", card, modeLabels[i], new Vector2((i - 1) * 204f, -52f), new Vector2(192f, 58f), Hex("#EAD7B7"), Hex("#8A6240"), Hex("#4A2E19"), 19);
                _modeBtns[i].onClick.AddListener(() =>
                {
                    CozySettings.ControlMode = (CozyControlMode)idx;
                    CozySettings.Save();
                    CozySoundSynth.Instance?.PlayPop();
                });
            }

            // 3. ขนาดปุ่มจอยสติ๊ก
            CreateText("JoySizeLabel", card, "ขนาดปุ่มจอยสติ๊ก:", 21, TextAnchor.MiddleLeft, new Vector2(-190f, -132f), new Vector2(230f, 40f), Hex("#5C3A20"));
            string[] sizeLabels = { "เล็ก (แนะนำ)", "กลาง", "ใหญ่" };
            for (int i = 0; i < 3; i++)
            {
                int idx = i;
                _joySizeBtns[i] = CreateCozyButton($"JoySize_{i}", card, sizeLabels[i], new Vector2(-10f + i * 145f, -132f), new Vector2(132f, 48f), Hex("#EAD7B7"), Hex("#8A6240"), Hex("#4A2E19"), 18);
                _joySizeBtns[i].onClick.AddListener(() =>
                {
                    CozySettings.JoystickSize = idx;
                    CozySettings.Save();
                    CozySoundSynth.Instance?.PlayPop();
                });
            }

            Button doneBtn = CreateCozyButton("SettingsDoneBtn", card, "บันทึกและกลับเข้าเกม", new Vector2(0f, -200f), new Vector2(270f, 54f), Hex("#65B741"), Hex("#2D5A1E"), Color.white, 21);
            doneBtn.onClick.AddListener(ToggleSettingsModal);

            _settingsModal.SetActive(false);
        }

        private void BuildWardrobeModal()
        {
            _wardrobeModal = CreateModalBackdrop("WardrobeModal_Overlay", out RectTransform card, new Vector2(1020f, 620f), Vector2.zero, ToggleWardrobeModal);

            CreateIcon("WardrobeHeaderIcon", card, CozyIconFactory.GetWardrobeIcon(), new Vector2(-455f, 264f), new Vector2(48f, 48f));
            CreateText("WardrobeTitle", card, "ห้องแต่งตัวละคร (Character Customization)", 27, TextAnchor.MiddleLeft, new Vector2(-175f, 264f), new Vector2(500f, 48f), Hex("#4A2E19"));
            CreateCloseButton(card, new Vector2(468f, 264f), ToggleWardrobeModal);

            // คอลัมน์ซ้าย: จอพรีวิวตัวละคร 3D แบบเห็นหน้าตาและชุดชัดๆ หมุนดูได้รอบตัว
            GameObject previewFrame = CreateCozyCard("CharPreviewCard", card, new Vector2(0.5f, 0.5f), new Vector2(-315f, -10f), new Vector2(310f, 470f), Hex("#D9F2D0"), Hex("#7D9D6A"), 16);
            SetupCharacterPreviewStudio(previewFrame.transform);

            Button rotL = CreateCozyButton("RotLeft", previewFrame.transform, "< หมุน", new Vector2(-84f, -196f), new Vector2(114f, 46f), Hex("#FFF6E3"), Hex("#7A5234"), Hex("#4A2E19"), 19);
            rotL.onClick.AddListener(() => { _previewYaw += 36f; UpdatePreviewCharacterRotation(); CozySoundSynth.Instance?.PlayPop(); });

            Button rotR = CreateCozyButton("RotRight", previewFrame.transform, "หมุน >", new Vector2(84f, -196f), new Vector2(114f, 46f), Hex("#FFF6E3"), Hex("#7A5234"), Hex("#4A2E19"), 19);
            rotR.onClick.AddListener(() => { _previewYaw -= 36f; UpdatePreviewCharacterRotation(); CozySoundSynth.Instance?.PlayPop(); });

            // คอลัมน์ขวา: แถบหมวดหมู่ 9 หมวด + ตัวเลือก 10 แบบต่อหมวด
            for (int c = 0; c < CozyAppearanceOptions.Categories.Length; c++)
            {
                int catIdx = c;
                int row = c / 5;
                int col = c % 5;
                float x = -80f + col * 124f;
                float y = 192f - row * 56f;
                Button tab = CreateCozyButton($"CatTab_{c}", card, CozyAppearanceOptions.Categories[c], new Vector2(x, y), new Vector2(116f, 48f), Hex("#EAD7B7"), Hex("#8A6240"), Hex("#4A2E19"), 19);
                tab.onClick.AddListener(() =>
                {
                    _activeWardrobeCat = catIdx;
                    CozySoundSynth.Instance?.PlayPop();
                    RebuildWardrobeOptions();
                });
                _catTabBtns.Add(tab);
            }

            _wardrobeCatTitle = CreateText("ActiveCatTitle", card, "เลือกแบบที่ชอบ (10 สไตล์)", 22, TextAnchor.MiddleLeft, new Vector2(65f, 82f), new Vector2(460f, 38f), Hex("#5C3A20"));

            GameObject gridGo = new GameObject("OptionGrid");
            gridGo.transform.SetParent(card, false);
            _optionGridRoot = gridGo.AddComponent<RectTransform>();
            _optionGridRoot.anchoredPosition = new Vector2(165f, -52f);
            _optionGridRoot.sizeDelta = new Vector2(620f, 230f);

            Button randBtn = CreateCozyButton("RandomOutfitBtn", card, "สุ่มชุดน่ารัก", new Vector2(30f, -242f), new Vector2(210f, 54f), Hex("#FDE047"), Hex("#854D0E"), Hex("#422006"), 21);
            randBtn.onClick.AddListener(() =>
            {
                _game.SetAppearance(CozyAppearanceOptions.Random());
                CozySoundSynth.Instance?.PlayHarvest();
                RefreshPreviewCharacterModel();
                RebuildWardrobeOptions();
            });

            Button saveBtn = CreateCozyButton("SaveOutfitBtn", card, "บันทึกชุดนี้!", new Vector2(280f, -242f), new Vector2(230f, 54f), Hex("#65B741"), Hex("#2D5A1E"), Color.white, 22);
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
            rt.sizeDelta = new Vector2(286f, 380f);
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
                _catTabBtns[i].GetComponent<Image>().sprite = CozyIconFactory.GetCozyButtonSprite(
                    active ? Hex("#65B741") : Hex("#EAD7B7"),
                    active ? Hex("#2D5A1E") : Hex("#8A6240"));
                _catTabBtns[i].GetComponentInChildren<Text>().color = active ? Color.white : Hex("#4A2E19");
            }

            string catName = CozyAppearanceOptions.Categories[_activeWardrobeCat];
            int count = CozyAppearanceOptions.OptionCount(_activeWardrobeCat);
            int curVal = _game.CurrentAppearance.Get(_activeWardrobeCat);
            _wardrobeCatTitle.text = $"หมวด: {catName} — กำลังเลือก \"{CozyAppearanceOptions.OptionName(_activeWardrobeCat, Mathf.Clamp(curVal, 0, count - 1))}\"";

            for (int i = _optionGridRoot.childCount - 1; i >= 0; i--)
                Destroy(_optionGridRoot.GetChild(i).gameObject);

            for (int i = 0; i < count; i++)
            {
                int optIdx = i;
                int row = i / 5;
                int col = i % 5;
                float x = (col - 2) * 124f;
                float y = 52f - row * 104f;
                bool sel = curVal == optIdx;

                Button optBtn = CreateCozyButton($"Opt_{i}", _optionGridRoot, "", new Vector2(x, y), new Vector2(114f, 92f),
                    sel ? Hex("#FEF08A") : Hex("#FFF9ED"),
                    sel ? Hex("#CA8A04") : Hex("#A47E5B"),
                    Hex("#4A2E19"), 16);

                // แถบตัวอย่างสี
                GameObject swatch = CreateCozyCard("Swatch", optBtn.transform, new Vector2(0.5f, 0.5f), new Vector2(0f, 16f), new Vector2(58f, 32f),
                    CozyAppearanceOptions.Swatch(_activeWardrobeCat, optIdx), Hex("#4A2E19"), 8);
                swatch.GetComponent<Image>().raycastTarget = false;

                CreateText("OptName", optBtn.transform, CozyAppearanceOptions.OptionName(_activeWardrobeCat, optIdx), 16, TextAnchor.MiddleCenter, new Vector2(0f, -24f), new Vector2(106f, 34f), Hex("#4A2E19"));

                optBtn.onClick.AddListener(() =>
                {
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
            CreateText("ShopTitle", card, "ร้าน Text Restaurant — รับซื้อผลผลิต & ขายเมล็ดพันธุ์", 26, TextAnchor.MiddleLeft, new Vector2(-45f, 242f), new Vector2(620f, 48f), Hex("#4A2E19"));
            CreateCloseButton(card, new Vector2(396f, 242f), ToggleShopModal);

            // แถบขายผลผลิตทั้งหมดในกระเป๋า
            GameObject sellCard = CreateCozyCard("SellProduceBox", card, new Vector2(0.5f, 0.5f), new Vector2(0f, 156f), new Vector2(800f, 84f), Hex("#FEF9C3"), Hex("#CA8A04"), 14);
            _shopSellSummaryText = CreateText("SellSumTxt", sellCard.transform, "ผลผลิตในกระเป๋าพร้อมขาย: 0 ชิ้น", 21, TextAnchor.MiddleLeft, new Vector2(-120f, 0f), new Vector2(510f, 64f), Hex("#422006"));
            _shopSellAllBtn = CreateCozyButton("SellAllBtn", sellCard.transform, "ขายผลผลิตทั้งหมด!", new Vector2(260f, 0f), new Vector2(235f, 58f), Hex("#65B741"), Hex("#2D5A1E"), Color.white, 21);
            _shopSellAllBtn.onClick.AddListener(() =>
            {
                _game.SellAllProduceFromInventory();
                RefreshShopSummary();
            });

            CreateText("SeedShopSub", card, "เลือกซื้อซองเมล็ดพันธุ์เข้ากระเป๋า (ไล่ระดับเวลาโต 2 - 10 นาที):", 21, TextAnchor.MiddleLeft, new Vector2(-130f, 82f), new Vector2(540f, 36f), Hex("#5C3A20"));

            // รายการเมล็ดพันธุ์ 6 ชนิด (3x2 การ์ด)
            for (int i = 0; i < CozyItemDB.CropOrder.Count; i++)
            {
                string cropKey = CozyItemDB.CropOrder[i];
                CozyItemDef seedDef = CozyItemDB.Get("seed_" + cropKey);
                CozyItemDef cropDef = CozyItemDB.Get(cropKey);

                int row = i / 3;
                int col = i % 3;
                float x = (col - 1) * 268f;
                float y = -6f - row * 142f;

                GameObject itemCard = CreateCozyCard($"SeedShop_{cropKey}", card, new Vector2(0.5f, 0.5f), new Vector2(x, y), new Vector2(252f, 128f), Hex("#FFF9ED"), Hex("#B8926A"), 12);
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
        // 3. การเปิด/ปิดหน้าต่าง & ระบบลากวางไอเท็ม (Drag & Drop + Tap-to-Move)
        // ====================================================================
        public void ToggleBagModal()
        {
            bool open = !_bagModal.activeSelf;
            CloseAllModals();
            _bagModal.SetActive(open);
            _tapPickedSlot = -1;
            if (open)
            {
                // ยก Hotbar 5 ช่องขึ้นมาอยู่เหนือฉากมืดของกระเป๋า เพื่อให้ลากของลงช่อง 1-5 ได้ทันที!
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
            _tapPickedSlot = -1;
            EndSlotDrag();
        }

        private void BuildFishermanModal()
        {
            _fishermanModal = CreateModalBackdrop("FishermanModal_Overlay", out RectTransform card, new Vector2(820f, 520f), Vector2.zero, CloseAllModals);
            CreateText("FishTitle", card, "ลุงชาวประมง — รับซื้อปลา & แลกไอเทมหายาก", 26, TextAnchor.MiddleLeft, new Vector2(-50f, 214f), new Vector2(620f, 48f), Hex("#4A2E19"));
            CreateCloseButton(card, new Vector2(366f, 214f), CloseAllModals);

            GameObject sellCard = CreateCozyCard("FishSellBox", card, new Vector2(0.5f, 0.5f), new Vector2(0f, 128f), new Vector2(740f, 80f), Hex("#E0F2FE"), Hex("#0284C7"), 14);
            _fishermanSellText = CreateText("FishSellTxt", sellCard.transform, "ปลาและผลผลิตในกระเป๋า: 0 ชิ้น", 21, TextAnchor.MiddleLeft, new Vector2(-110f, 0f), new Vector2(460f, 60f), Hex("#0C4A6E"));
            _fishermanSellBtn = CreateCozyButton("FishSellBtn", sellCard.transform, "ขายทั้งหมด!", new Vector2(238f, 0f), new Vector2(215f, 54f), Hex("#0284C7"), Hex("#0369A1"), Color.white, 21);
            _fishermanSellBtn.onClick.AddListener(() =>
            {
                _game.SellAllProduceFromInventory();
                RefreshFishermanSummary();
            });

            CreateText("TradeSub", card, "แลกปลากับไอเทมพิเศษ:", 21, TextAnchor.MiddleLeft, new Vector2(-180f, 56f), new Vector2(380f, 36f), Hex("#5C3A20"));

            // 3 รายการแลกไอเทมกับชาวประมง
            AddTradeRow(card, 0f, "แลกเมล็ดฟักทอง x2", "ใช้ ปลานิล x2", "tilapia", 2, "seed_pumpkin", 2);
            AddTradeRow(card, -82f, "แลกเมล็ดสตรอว์เบอร์รี x2", "ใช้ ปลาทู x2", "mackerel", 2, "seed_strawberry", 2);
            AddTradeRow(card, -164f, "แลกเมล็ดสตรอว์เบอร์รี x5", "ใช้ ปลาการ์ตูน x1", "clownfish", 1, "seed_strawberry", 5);

            _fishermanModal.SetActive(false);
        }

        private void AddTradeRow(RectTransform card, float y, string rewardTitle, string costLabel, string fishKey, int fishCost, string rewardKey, int rewardCount)
        {
            GameObject row = CreateCozyCard("Trade_" + fishKey + "_" + rewardKey, card, new Vector2(0.5f, 0.5f), new Vector2(0f, y), new Vector2(740f, 68f), Hex("#FFF9ED"), Hex("#B8926A"), 12);
            CreateIcon("FishIcon", row.transform, CozyIconFactory.GetItemIcon(fishKey), new Vector2(-318f, 0f), new Vector2(48f, 48f));
            CreateText("CostTxt", row.transform, costLabel, 20, TextAnchor.MiddleLeft, new Vector2(-150f, 0f), new Vector2(240f, 44f), Hex("#4A2E19"));
            CreateIcon("RewardIcon", row.transform, CozyIconFactory.GetItemIcon(rewardKey), new Vector2(18f, 0f), new Vector2(48f, 48f));
            CreateText("RewardTxt", row.transform, rewardTitle, 20, TextAnchor.MiddleLeft, new Vector2(148f, 0f), new Vector2(220f, 44f), Hex("#15803D"));
            Button btn = CreateCozyButton("TradeBtn", row.transform, "แลกเลย", new Vector2(292f, 0f), new Vector2(124f, 46f), Hex("#F59E0B"), Hex("#78350F"), Color.white, 19);
            btn.onClick.AddListener(() =>
            {
                _game.TradeFishForItem(fishKey, fishCost, rewardKey, rewardCount);
                RefreshFishermanSummary();
            });
        }

        public void RefreshFishermanSummary()
        {
            if (_fishermanSellText == null || _game == null) return;
            int count = _game.CountSellableProduce(out int totalCoins);
            _fishermanSellText.text = count > 0
                ? $"ของพร้อมขายในกระเป๋า: {count} ชิ้น (+{totalCoins} เหรียญ)"
                : "ยังไม่มีปลาหรือผลผลิตในกระเป๋าเลยจ้า";
            if (_fishermanSellBtn != null) _fishermanSellBtn.interactable = count > 0;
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

            // ตอนเปิดกระเป๋า: รองรับการแตะเลือกของแล้วแตะช่องปลายทาง (ใช้งานง่ายบนมือถือควบคู่กับการลากวาง)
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
                    if (slotIndex < CozyInventory.HotbarSize)
                        _game.SelectHotbarSlot(slotIndex);
                    else
                        _game.RefreshHeldItemVisual();
                    CozySoundSynth.Instance?.PlayEquip();
                }
                _tapPickedSlot = -1;
                UpdateBagHint("ย้ายไอเท็มเรียบร้อย! ลากหรือแตะย้ายชิ้นต่อไปได้เลย");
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

            if (targetSlot < CozyInventory.HotbarSize)
                _game.SelectHotbarSlot(targetSlot);
            else
                _game.RefreshHeldItemVisual();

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
                ? $"ผลผลิตในกระเป๋าพร้อมขาย: {count} ชิ้น (รับรวม +{totalCoins} เหรียญ)"
                : "ยังไม่มีผลผลิตในกระเป๋า (เก็บผักหรือไข่เป็ดมาขายได้เลย!)";
            if (_shopSellAllBtn != null) _shopSellAllBtn.interactable = count > 0;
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
                _modeBtns[i].GetComponent<Image>().sprite = CozyIconFactory.GetCozyButtonSprite(
                    active ? Hex("#65B741") : Hex("#EAD7B7"),
                    active ? Hex("#2D5A1E") : Hex("#8A6240"));
                _modeBtns[i].GetComponentInChildren<Text>().color = active ? Color.white : Hex("#4A2E19");
            }

            for (int i = 0; i < _joySizeBtns.Length; i++)
            {
                if (_joySizeBtns[i] == null) continue;
                bool active = CozySettings.JoystickSize == i;
                _joySizeBtns[i].GetComponent<Image>().sprite = CozyIconFactory.GetCozyButtonSprite(
                    active ? Hex("#65B741") : Hex("#EAD7B7"),
                    active ? Hex("#2D5A1E") : Hex("#8A6240"));
                _joySizeBtns[i].GetComponentInChildren<Text>().color = active ? Color.white : Hex("#4A2E19");
            }
        }

        // ====================================================================
        // 4. UI Widget Builders (ใช้ฟอนต์ภาษาไทย Kanit และกรอบ 9-Slice สไตล์ Cozy)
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
            Button b = CreateCozyButton(name, _safeRoot, label, pos, size, Hex("#FFF6E3"), Hex("#7A5234"), Hex("#4A2E19"), 19, 12);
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
            CreateIcon("Icon", go.transform, icon, new Vector2(0f, 10f), new Vector2(36f, 36f));
            CreateText("Label", go.transform, label, 16, TextAnchor.MiddleCenter, new Vector2(0f, -20f), new Vector2(size.x - 6f, 24f), textCol);
            return btn;
        }

        private static Button CreateCozyBagButton(string name, Transform parent, Vector2 pos, Vector2 size)
        {
            GameObject go = CreateCozyCard(name, parent, new Vector2(1f, 1f), pos, size, Hex("#FDE8C8"), Hex("#6E4223"), 18);
            RectTransform rt = go.GetComponent<RectTransform>();
            rt.pivot = new Vector2(1f, 1f);
            Button btn = go.AddComponent<Button>();
            btn.targetGraphic = go.GetComponent<Image>();
            CreateIcon("BrownBag2D", go.transform, CozyIconFactory.GetBrownBagIcon(), new Vector2(0f, 12f), new Vector2(64f, 64f));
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
            // บล็อกการคลิกทะลุการ์ดไปโดนพื้นหลังปิดหน้าต่าง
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

            GameObject bg = CreateCozyCard("Background", root.transform, new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(size.x, 22f), Hex("#D6C1A3"), Hex("#7A5234"), 10);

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
