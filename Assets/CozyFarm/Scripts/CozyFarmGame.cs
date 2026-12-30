using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;
#if ENABLE_INPUT_SYSTEM
using UnityEngine.InputSystem;
#endif

namespace CozyFarm
{
    public class RuntimePlot
    {
        public int id;
        public Vector3 worldPos;
        public bool isCustomDug;
        public MeshRenderer soilRenderer;
        public Transform cropSocket;
        public GameObject activeVisual;
        public GameObject waterBadge;
        public GameObject readySparkle;
        public string cropKey;
        public float growth;
        public bool watered;
        public float springScale = 1f;
        public float springVel;
    }

    public class RuntimeDuckling
    {
        public Transform root;
        public float angle;
        public float speed;
        public float bobOffset;
        public float happyTimer;
        public float scaleBounce = 1f;
    }

    public class RuntimeFish
    {
        public Transform root;
        public float angle;
        public float speed;
        public float jumpT;
    }

    public class FloatingParticle3D
    {
        public Transform transform;
        public Vector3 velocity;
        public float life;
        public bool affectedByGravity;
    }

    /// <summary>
    /// ระบบหลักของเกม 3D Cozy Farm & Village สำหรับ Web (WebGL), Android และ iOS
    /// - แก้สะพานข้ามแม่น้ำเดินลื่น 100% พร้อมระบบนำทางข้ามสะพานอัตโนมัติ (Auto-Bridge Waypoint Routing)
    /// - ฟาร์มเล้าไก่ 3D & โรงนาวัว 3D ซื้อสัตว์เพิ่มตามเลเวลสกิลสัตวบาล
    /// - บ้านของเราสไตล์ Dollhouse เปลี่ยนสีหลังคา/ผนัง และวางเฟอร์นิเจอร์/สิ่งปลูกสร้าง 3D ได้อิสระ
    /// - Minimap สดเห็นทั้งหมู่บ้าน NPC บ้าน และตัวเรา + จิ้มบนแผนที่เพื่อเดินไปได้ทันที
    /// - ระบบเลเวล & สกิล 4 สาย (โค้ง XP เล่นได้ยาวๆ) + คราฟอุปกรณ์เงิน/ทอง เฟอร์นิเจอร์ และชุดแฟชั่น
    /// - หมู่บ้านใช้งานได้ทุกอาคาร NPC ครบทั้ง 7 บทบาทประจำตัว
    /// </summary>
    public class CozyFarmGame : MonoBehaviour
    {
        [Header("Camera & World Root")]
        public Camera mainCamera;
        public Transform worldContainer;
        public Canvas hudCanvas;

        // คงตัวแปรเดิมไว้เผื่อ Scene เก่าอ้างอิง
        [HideInInspector] public Text coinText, basketText, toastText, actionBtnText, quickSellText, soundToggleText;
        [HideInInspector] public Button actionButton, quickSellButton, seedHerbBtn, seedCarrotBtn, seedTomatoBtn;
        [HideInInspector] public Button camLeftBtn, camResetBtn, camRightBtn, soundToggleBtn;
        [HideInInspector] public CozyVirtualJoystick joystick;
        [HideInInspector] public CozyViewportTouchCatcher touchCatcher;

        // สถานะผู้เล่น สกิล บ้าน และกระเป๋า
        private int _coins = 80;
        private int _selectedHotbarSlot = 3;
        private readonly CozyInventory _inventory = new CozyInventory();
        private CozyAppearance _appearance = new CozyAppearance();
        private CozySkillProgression _skills = new CozySkillProgression();
        private readonly HashSet<string> _unlockedFashions = new HashSet<string>();
        private CozyUISystem _ui;

        public int Coins => _coins;
        public int SelectedHotbarSlot => _selectedHotbarSlot;
        public CozyAppearance CurrentAppearance => _appearance;
        public CozySkillProgression Skills => _skills;
        public Vector3 PlayerPosition => _twigRoot != null ? _twigRoot.position : Vector3.zero;
        public Vector3 HomePosition => _playerHousePos;

        // บ้านของเรา & ของตกแต่งสิ่งปลูกสร้าง 3D
        private readonly Vector3 _playerHousePos = new Vector3(-12.8f, 0f, 3.6f);
        private GameObject _playerHouseObj;
        private int _houseWallTheme;
        private int _houseRoofTheme;
        private bool _removeDecorMode;
        private float _nextDecorRotY;

        private class RuntimePlacedDecor
        {
            public string itemKey;
            public Vector3 pos;
            public float rotY;
            public GameObject visual;
            public Transform windmillBlades;
        }
        private readonly List<RuntimePlacedDecor> _placedDecors = new List<RuntimePlacedDecor>();

        public int HouseWallTheme => _houseWallTheme;
        public int HouseRoofTheme => _houseRoofTheme;
        public int PlacedDecorCount => _placedDecors.Count;
        public int HomeBeautyScore
        {
            get
            {
                int sum = 10; // คะแนนพื้นฐานของบ้าน
                foreach (RuntimePlacedDecor d in _placedDecors)
                {
                    CozyItemDef def = CozyItemDB.Get(d.itemKey);
                    if (def != null) sum += def.beautyScore;
                }
                return sum;
            }
        }

        // ตัวละคร Twig + ระบบเดินข้ามสะพานอัตโนมัติ
        private Transform _twigRoot;
        private Transform _twigVisual;
        private Transform _twigArmL, _twigArmR, _twigFootL, _twigFootR;
        private Transform _twigHeldSocket;
        private GameObject _heldItem3DObj;
        private string _currentHeldKey;
        private float _holdPopScale = 1f;
        private float _holdPopVel;
        private float _armRaiseBlend;

        private float _walkPhase;
        private float _twigSpring;
        private float _twigSpringVel;
        private readonly Queue<Vector3> _moveWaypoints = new Queue<Vector3>();
        private Vector3? _moveTarget;
        private Action _pendingArrivalAction;
        private int _lastSwipedPlotId = -1;

        // สัตว์เลี้ยงในเล้าไก่ & โรงนาวัว
        private class RuntimeAnimal
        {
            public Transform root;
            public bool isCow;
            public Vector3 homePos;
            public float timer;
            public bool ready;
            public GameObject readyBadge;
            public float angle;
        }

        // NPC ประจำอาคารหมู่บ้าน
        private class RuntimeNPC
        {
            public Transform root;
            public string role;
            public string title;
            public string greeting;
            public Vector3 pos;
            public Vector3 buildingPos;
        }

        // จุดเก็บไม้ & ขุดแร่สำหรับคราฟของ
        private class RuntimeResourceNode
        {
            public Transform root;
            public Vector3 pos;
            public bool isOre;
            public bool ready = true;
            public float respawnTimer;
        }

        private readonly List<RuntimePlot> _plots = new List<RuntimePlot>();
        private readonly List<RuntimeDuckling> _ducklings = new List<RuntimeDuckling>();
        private readonly List<RuntimeFish> _fishes = new List<RuntimeFish>();
        private readonly List<RuntimeAnimal> _animals = new List<RuntimeAnimal>();
        private readonly List<RuntimeNPC> _npcs = new List<RuntimeNPC>();
        private readonly List<RuntimeResourceNode> _resourceNodes = new List<RuntimeResourceNode>();
        private readonly List<Transform> _swayingTrees = new List<Transform>();
        private readonly List<FloatingParticle3D> _particles = new List<FloatingParticle3D>();

        private readonly Vector3 _chickenCoopCenter = new Vector3(-14.6f, 0f, -1.5f);
        private readonly Vector3 _cowBarnCenter = new Vector3(-14.6f, 0f, -5.4f);

        private Transform _restaurantRoot;
        private float _restaurantBounce = 1f;
        private float _chimneyTimer;

        private readonly Vector3 _pondCenter = new Vector3(-1.35f, 0f, 0.35f);
        private const float PondRx = 2.55f;
        private const float PondRz = 1.35f;
        private readonly Vector3 _pierPos = new Vector3(-3.75f, 0.05f, 0.25f);
        private readonly Vector3 _restaurantPos = new Vector3(4.55f, 0f, 3.15f);
        private readonly Vector3 _restaurantDoorPos = new Vector3(3.60f, 0f, 1.55f);

        private Transform _goldenEggObj;
        private bool _pondEggReady = true;
        private float _eggRespawnTimer;
        private float _feedCooldown;

        // ระบบตกปลา
        private bool _isFishing;
        private bool _fishingSea;
        private int _fishingRodTier;
        private float _fishingTimer;
        private GameObject _fishingBobber;

        // เควสต์หมู่บ้าน & บัฟคุณหมอ
        private int _schoolQuestStep;
        private int _policeBountyStep;
        private string _chefSpecialKey = "carrot";
        private float _speedBuffTimer;
        private float _civicRewardCooldown;

        public float SpeedBuffRemaining => _speedBuffTimer;
        public string ChefSpecialItemKey => _chefSpecialKey;
        public int ChickenCount
        {
            get { int c = 0; foreach (var a in _animals) if (!a.isCow) c++; return c; }
        }
        public int CowCount
        {
            get { int c = 0; foreach (var a in _animals) if (a.isCow) c++; return c; }
        }

        private float _camYaw;
        private float _targetCamYaw;
        private Vector3 _camPivot = new Vector3(0f, 0.2f, -0.35f);

        private Material _drySoilMat;
        private Material _wetSoilMat;
        private float _autoSaveTimer = 10f;

        private void Awake()
        {
            Application.targetFrameRate = 60;
            CozySettings.Load();
#if UNITY_ANDROID || UNITY_IOS
            Screen.orientation = ScreenOrientation.AutoRotation;
            Screen.autorotateToLandscapeLeft = true;
            Screen.autorotateToLandscapeRight = true;
            Screen.autorotateToPortrait = false;
            Screen.autorotateToPortraitUpsideDown = false;
#endif
        }

        private void Start()
        {
            if (mainCamera == null) mainCamera = Camera.main;
            EnsureEventSystem();

            if (worldContainer == null)
            {
                GameObject existing = GameObject.Find("CozyFarm_3DWorld");
                if (existing != null) Destroy(existing);
                worldContainer = new GameObject("CozyFarm_3DWorld").transform;
            }
            else
            {
                for (int i = worldContainer.childCount - 1; i >= 0; i--)
                    Destroy(worldContainer.GetChild(i).gameObject);
            }

            SetupStarterInventory();
            BuildRuntime3DWorld();
            SetupStarterHomeFurniture();
            SetupCozyUI();
            LoadOfflineProgress();

            RebuildPlayerHouseVisual();
            RebuildTwigModel();
            RefreshHeldItemVisual(false);
            RefreshHUD();
            ShowToast("ยินดีต้อนรับ! ข้ามสะพานไปเที่ยวหมู่บ้าน ตกแต่งบ้าน เลี้ยงไก่/วัว และคราฟของได้เลย!");
        }

        private static void EnsureEventSystem()
        {
            if (FindAnyObjectByType<EventSystem>() != null) return;
            GameObject esGo = new GameObject("EventSystem");
            esGo.AddComponent<EventSystem>();
            Type newInputModule = Type.GetType("UnityEngine.InputSystem.UI.InputSystemUIInputModule, Unity.InputSystem");
            if (newInputModule != null) esGo.AddComponent(newInputModule);
            else esGo.AddComponent<StandaloneInputModule>();
        }

        private void SetupStarterInventory()
        {
            _inventory.ClearAll();
            _inventory.slots[0].key = CozyItemDB.WateringCan; _inventory.slots[0].count = 1;
            _inventory.slots[1].key = CozyItemDB.Hoe;         _inventory.slots[1].count = 1;
            _inventory.slots[2].key = CozyItemDB.FishingRod;  _inventory.slots[2].count = 1;
            _inventory.slots[3].key = "seed_herb";            _inventory.slots[3].count = 8;
            _inventory.slots[4].key = "seed_carrot";          _inventory.slots[4].count = 4;

            _inventory.slots[5].key = "seed_corn";            _inventory.slots[5].count = 3;
            _inventory.slots[6].key = "seed_tomato";          _inventory.slots[6].count = 2;
            _inventory.slots[7].key = CozyItemDB.MatWood;     _inventory.slots[7].count = 4;
            _inventory.slots[8].key = CozyItemDB.MatStone;    _inventory.slots[8].count = 2;
            _inventory.slots[9].key = "dec_lamp";             _inventory.slots[9].count = 1;
            _selectedHotbarSlot = 3;
        }

        private void SetupStarterHomeFurniture()
        {
            // เฟอร์นิเจอร์เริ่มต้นในบ้าน Dollhouse ของเรา (ย้ายหรือเก็บเข้ากระเป๋าได้ตลอดเวลา)
            PlaceDecorObject("dec_bed", _playerHousePos + new Vector3(-1.65f, 0.12f, 0.75f), 0f);
            PlaceDecorObject("dec_table", _playerHousePos + new Vector3(1.25f, 0.12f, 0.55f), 0f);
        }

        private void SetupCozyUI()
        {
            if (hudCanvas == null)
            {
                GameObject found = GameObject.Find("CozyLandscapeHUD_Canvas");
                if (found != null) hudCanvas = found.GetComponent<Canvas>();
            }
            if (hudCanvas == null)
            {
                GameObject cGo = new GameObject("CozyLandscapeHUD_Canvas");
                hudCanvas = cGo.AddComponent<Canvas>();
                hudCanvas.renderMode = RenderMode.ScreenSpaceOverlay;
                CanvasScaler scaler = cGo.AddComponent<CanvasScaler>();
                scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
                scaler.referenceResolution = new Vector2(1920f, 1080f);
                scaler.matchWidthOrHeight = 0.5f;
                cGo.AddComponent<GraphicRaycaster>();
            }

            _ui = hudCanvas.GetComponent<CozyUISystem>();
            if (_ui == null) _ui = hudCanvas.gameObject.AddComponent<CozyUISystem>();
            _ui.Initialize(this, _inventory, hudCanvas);

            joystick = _ui.floatingJoystick;
            touchCatcher = _ui.touchCatcher;

            if (touchCatcher != null)
                touchCatcher.onScreenTouch = HandleScreenTouch;
            if (joystick != null)
                joystick.onQuickTapPassthrough = pos => HandleScreenTouch(pos, false);

            _inventory.OnChanged += OnInventoryUpdated;
        }

        private void OnDestroy()
        {
            _inventory.OnChanged -= OnInventoryUpdated;
        }

        private void OnInventoryUpdated()
        {
            RefreshHeldItemVisual(false);
            RefreshHUD();
        }

        public List<Vector3> GetNpcPositions()
        {
            List<Vector3> pts = new List<Vector3>(_npcs.Count);
            foreach (RuntimeNPC n in _npcs) pts.Add(n.pos);
            return pts;
        }

        // ====================================================================
        // สร้างฉากโลกกว้าง 3D: บ้านของเรา, เล้าไก่, โรงนาวัว, ฟาร์มผัก, สะพานไม้กว้าง 2 แห่ง, ทะเล และหมู่บ้าน 5 อาคาร
        // ====================================================================
        private void BuildRuntime3DWorld()
        {
            _drySoilMat = CozyModelFactory.GetToonMaterial(CozyModelFactory.Hex("#C4A374"), 0f);
            _wetSoilMat = CozyModelFactory.GetToonMaterial(CozyModelFactory.Hex("#785032"), 0f);

            // พื้นหญ้ากว้างครอบคลุมทั้งฟาร์มปศุสัตว์ฝั่งซ้าย (x=-20) ถึงหมู่บ้านฝั่งขวา (x=31)
            CozyModelFactory.CreatePart("MeadowGround", worldContainer, PrimitiveType.Cube, new Vector3(5.5f, -0.35f, 0f), new Vector3(54f, 0.7f, 21f), CozyModelFactory.Hex("#A4D892"), Vector3.zero, 0f);

            // ถนนทรายสีครีมเชื่อม บ้าน -> เล้าไก่/โรงนา -> ฟาร์ม -> สะพานข้ามแม่น้ำ -> หมู่บ้าน!
            CozyModelFactory.CreatePart("MainBridgeRoad", worldContainer, PrimitiveType.Cube, new Vector3(9.0f, 0.02f, 0f), new Vector3(40f, 0.05f, 1.85f), CozyModelFactory.Hex("#F6E99C"), Vector3.zero, 0f, true);
            CozyModelFactory.CreatePart("FarmUpperPath", worldContainer, PrimitiveType.Cube, new Vector3(-3.0f, 0.02f, 1.85f), new Vector3(18f, 0.05f, 1.25f), CozyModelFactory.Hex("#F6E99C"), Vector3.zero, 0f, true);
            CozyModelFactory.CreatePart("RanchSidePath", worldContainer, PrimitiveType.Cube, new Vector3(-9.6f, 0.02f, -2.5f), new Vector3(1.45f, 0.05f, 9.5f), CozyModelFactory.Hex("#F6E99C"), Vector3.zero, 0f, true);

            // เนินหินด้านหลัง
            CozyModelFactory.CreatePart("UpperTerraceWall", worldContainer, PrimitiveType.Cube, new Vector3(5.5f, 0.55f, 6.9f), new Vector3(52f, 1.15f, 2.2f), CozyModelFactory.Hex("#6C7A7E"), Vector3.zero, 0.015f, true);
            CozyModelFactory.CreatePart("UpperTerraceGrass", worldContainer, PrimitiveType.Cube, new Vector3(5.5f, 1.14f, 7.05f), new Vector3(52f, 0.12f, 2.1f), CozyModelFactory.Hex("#88C478"), Vector3.zero, 0f, true);

            // 1. บ้านแสนสุขของเรา (Dollhouse Cozy Farmhouse) + โต๊ะคราฟของ
            RebuildPlayerHouseVisual();

            // 2. โซนฟาร์มปศุสัตว์เต็มรูปแบบ: เล้าไก่ 3D & โรงนาวัว 3D
            CozyModelFactory.BuildChickenCoopCompound(worldContainer, _chickenCoopCenter);
            CozyModelFactory.BuildCowBarnCompound(worldContainer, _cowBarnCenter);
            SyncAnimalPopulation(2, 1);

            // 3. บ่อน้ำเป็ดน้อยกลางฟาร์ม
            CozyModelFactory.CreatePart("PondBankRim", worldContainer, PrimitiveType.Cylinder, new Vector3(_pondCenter.x, 0.03f, _pondCenter.z), new Vector3(PondRx * 2.18f, 0.08f, PondRz * 2.22f), CozyModelFactory.Hex("#735135"), Vector3.zero, 0.014f);
            CozyModelFactory.CreatePart("PondDeepBed", worldContainer, PrimitiveType.Cylinder, new Vector3(_pondCenter.x, 0.05f, _pondCenter.z), new Vector3(PondRx * 1.98f, 0.08f, PondRz * 1.98f), CozyModelFactory.Hex("#4B8AC4"), Vector3.zero, 0f);

            GameObject waterSurf = GameObject.CreatePrimitive(PrimitiveType.Cylinder);
            waterSurf.name = "PondTranslucentWater";
            Destroy(waterSurf.GetComponent<Collider>());
            waterSurf.transform.SetParent(worldContainer, false);
            waterSurf.transform.localPosition = new Vector3(_pondCenter.x, 0.11f, _pondCenter.z);
            waterSurf.transform.localScale = new Vector3(PondRx * 1.95f, 0.03f, PondRz * 1.95f);
            waterSurf.GetComponent<MeshRenderer>().sharedMaterial = CozyModelFactory.GetToonMaterial(CozyModelFactory.Hex("#8AC7FA", 0.72f), 0f, true);

            CozyModelFactory.CreatePart("WoodenPier", worldContainer, PrimitiveType.Cube, _pierPos + new Vector3(0f, 0.14f, 0f), new Vector3(0.85f, 0.22f, 1.25f), CozyModelFactory.Hex("#BA8C57"), Vector3.zero, 0.014f, true);
            _goldenEggObj = CozyModelFactory.CreatePart("GoldenDuckEgg", worldContainer, PrimitiveType.Sphere, _pierPos + new Vector3(0f, 0.42f, 0f), new Vector3(0.30f, 0.38f, 0.30f), CozyModelFactory.Hex("#FFF2A6"), Vector3.zero, 0.014f).transform;

            Vector3[] duckOffsets = { new Vector3(-0.35f, 0.12f, 0.1f), new Vector3(0.7f, 0.12f, -0.1f), new Vector3(-0.9f, 0.12f, -0.2f) };
            for (int i = 0; i < duckOffsets.Length; i++)
            {
                GameObject dObj = CozyModelFactory.BuildDuckling(worldContainer, _pondCenter + duckOffsets[i]);
                _ducklings.Add(new RuntimeDuckling { root = dObj.transform, angle = i * 2.1f, speed = 0.65f + i * 0.06f, bobOffset = i * 1.9f });
            }

            for (int i = 0; i < 5; i++)
            {
                Vector3 fp = _pondCenter + new Vector3((i - 2) * 0.55f, 0.09f, (i % 2 == 0 ? 0.25f : -0.25f));
                GameObject fObj = CozyModelFactory.BuildFish3D(worldContainer, fp);
                _fishes.Add(new RuntimeFish { root = fObj.transform, angle = i * 1.3f, speed = 0.95f + (i % 3) * 0.12f });
            }

            // 4. แปลงเกษตรเริ่มต้น 8x3 = 24 ช่อง
            CozyModelFactory.CreatePart("GardenBorderFrame", worldContainer, PrimitiveType.Cube, new Vector3(0.38f, 0.05f, -3.75f), new Vector3(10.1f, 0.14f, 4.15f), CozyModelFactory.Hex("#DFC99B"), Vector3.zero, 0f, true);
            CozyModelFactory.CreatePart("GardenInnerBed", worldContainer, PrimitiveType.Cube, new Vector3(0.38f, 0.09f, -3.75f), new Vector3(9.65f, 0.10f, 3.75f), CozyModelFactory.Hex("#CBB082"), Vector3.zero, 0f, true);

            for (int r = 0; r < 3; r++)
            {
                for (int c = 0; c < 8; c++)
                {
                    int id = r * 8 + c;
                    Vector3 pPos = new Vector3(-3.75f + c * 1.18f, 0.16f, -2.55f - r * 1.18f);
                    RuntimePlot rp = CreateSoilPlotObject(id, pPos, false);

                    if ((r == 0 && (c == 0 || c == 2)) || (r == 2 && c == 7))
                        SetPlotCrop(rp, "herb", 1f, true);
                    else if (r == 1 && (c == 1 || c == 4))
                        SetPlotCrop(rp, "carrot", 0.45f, true);

                    _plots.Add(rp);
                }
            }

            // 5. ร้านอาหาร Text Restaurant + เชฟมาร์ค
            _restaurantRoot = CozyModelFactory.BuildRestaurant(worldContainer, _restaurantPos).transform;

            // 6. จุดเก็บไม้และขุดแร่ธรรมชาติสำหรับระบบคราฟ (เกิดใหม่ทุก 2 นาที)
            SpawnResourceNode(new Vector3(-7.6f, 0f, 2.4f), false);
            SpawnResourceNode(new Vector3(-18.2f, 0f, 2.2f), false);
            SpawnResourceNode(new Vector3(1.2f, 0f, 4.6f), true);
            SpawnResourceNode(new Vector3(8.2f, 0f, 4.5f), true);

            // ต้นไม้ประดับ (ไม่ขวางทางขึ้นสะพาน!)
            _swayingTrees.Add(CozyModelFactory.BuildCozyTree(worldContainer, new Vector3(-6.8f, 0f, 4.8f), "pear", 1.05f).transform);
            _swayingTrees.Add(CozyModelFactory.BuildCozyTree(worldContainer, new Vector3(-18.0f, 0f, 4.8f), "apple", 1.08f).transform);
            _swayingTrees.Add(CozyModelFactory.BuildCozyTree(worldContainer, new Vector3(7.6f, 0f, 5.2f), "pine", 1.05f).transform);
            _swayingTrees.Add(CozyModelFactory.BuildCozyTree(worldContainer, new Vector3(29.2f, 0f, 4.6f), "pear", 1.05f).transform);
            _swayingTrees.Add(CozyModelFactory.BuildCozyTree(worldContainer, new Vector3(28.5f, 0f, -3.8f), "apple", 1.05f).transform);

            // 7. แม่น้ำน้ำจืด + สะพานไม้กว้างพิเศษ 2 จุด (เดินข้ามลื่น 100% ทั้งถนนหลักและชายหาด!)
            CozyModelFactory.CreatePart("FreshwaterRiver", worldContainer, PrimitiveType.Cube, new Vector3(11.0f, 0.02f, -1.2f), new Vector3(2.4f, 0.07f, 17.5f), CozyModelFactory.Hex("#38BDF8"), Vector3.zero, 0f);

            // สะพานหลักเชื่อมฟาร์มกับถนนหมู่บ้าน (กว้าง 3.5 เมตร: z = -1.75 ถึง +1.75)
            CozyModelFactory.CreatePart("MainRiverBridge", worldContainer, PrimitiveType.Cube, new Vector3(11.0f, 0.14f, 0f), new Vector3(3.8f, 0.14f, 3.5f), CozyModelFactory.Hex("#BA8C57"), Vector3.zero, 0.013f, true);
            CozyModelFactory.CreatePart("BridgeRailN", worldContainer, PrimitiveType.Cube, new Vector3(11.0f, 0.42f, 1.68f), new Vector3(3.7f, 0.16f, 0.14f), CozyModelFactory.Hex("#8C5D38"), Vector3.zero, 0.01f, true);
            CozyModelFactory.CreatePart("BridgeRailS", worldContainer, PrimitiveType.Cube, new Vector3(11.0f, 0.42f, -1.68f), new Vector3(3.7f, 0.16f, 0.14f), CozyModelFactory.Hex("#8C5D38"), Vector3.zero, 0.01f, true);

            // สะพานไม้ริมหาดทราย (z = -8.15 กว้าง 2.1 เมตร)
            CozyModelFactory.CreatePart("BeachFootBridge", worldContainer, PrimitiveType.Cube, new Vector3(11.0f, 0.12f, -8.15f), new Vector3(3.6f, 0.12f, 2.1f), CozyModelFactory.Hex("#C89B67"), Vector3.zero, 0.012f, true);

            // 8. ชายหาดทรายทอง & ทะเล + ท่าเรือตกปลาทะเล
            CozyModelFactory.CreatePart("BeachSand", worldContainer, PrimitiveType.Cube, new Vector3(5.5f, -0.05f, -8.4f), new Vector3(54f, 0.25f, 3.4f), CozyModelFactory.Hex("#FDE68A"), Vector3.zero, 0f);
            CozyModelFactory.CreatePart("OceanSea", worldContainer, PrimitiveType.Cube, new Vector3(5.5f, -0.15f, -14.5f), new Vector3(56f, 0.20f, 9.0f), CozyModelFactory.Hex("#0284C7"), Vector3.zero, 0f);
            CozyModelFactory.CreatePart("SeaPier", worldContainer, PrimitiveType.Cube, new Vector3(11.0f, 0.14f, -10.5f), new Vector3(2.1f, 0.18f, 3.4f), CozyModelFactory.Hex("#BA8C57"), Vector3.zero, 0.014f, true);

            // 9. หมู่บ้านฝั่งขวาครบทั้ง 5 อาคาร + NPC ทุกตัวมีบทบาทใช้งานได้จริง!
            CozyModelFactory.BuildVillageBuilding(worldContainer, new Vector3(16.5f, 0f, 4.3f), "school");
            CozyModelFactory.BuildVillageBuilding(worldContainer, new Vector3(21.5f, 0f, 4.3f), "hospital");
            CozyModelFactory.BuildVillageBuilding(worldContainer, new Vector3(26.5f, 0f, 4.3f), "police");
            CozyModelFactory.BuildVillageBuilding(worldContainer, new Vector3(16.5f, 0f, -4.3f), "shop");
            CozyModelFactory.BuildVillageBuilding(worldContainer, new Vector3(22.5f, 0f, -4.3f), "agri");

            SpawnNPC("chef",      "เชฟมาร์ค (ร้านอาหาร Text Restaurant)", "วันนี้เชฟมีเมนูพิเศษรับซื้อวัตถุดิบในราคา 2 เท่าและให้ XP สองเท่าด้วยนะ!", new Vector3(3.45f, 0f, 1.45f), _restaurantPos);
            SpawnNPC("teacher",   "คุณครูแอนนา (โรงเรียนหมู่บ้าน)",      "สวัสดีจ้า! นำผลผลิตธรรมชาติมาเป็นสื่อการสอนให้เด็กๆ เพื่อรับ XP สกิลก้อนโตได้เลยนะ", new Vector3(16.5f, 0f, 2.2f), new Vector3(16.5f, 0f, 4.3f));
            SpawnNPC("doctor",    "คุณหมอมีนา (โรงพยาบาลหมู่บ้าน)",      "ดูแลสุขภาพด้วยนะจ๊ะ! รับวิตามินวิ่งไว หรือบริจาคนมวัวช่วยผู้ป่วยเพื่อรับ XP ได้เลย", new Vector3(21.5f, 0f, 2.2f), new Vector3(21.5f, 0f, 4.3f));
            SpawnNPC("police",    "สารวัตรป้อม (สถานีตำรวจหมู่บ้าน)",    "หมู่บ้านปลอดภัย 100%! มาช่วยส่งเสบียงคำร้องชาวบ้าน หรือรับเบี้ยรางวัลบ้านน่าอยู่ได้ครับ", new Vector3(26.5f, 0f, 2.2f), new Vector3(26.5f, 0f, 4.3f));
            SpawnNPC("shop",      "แม่ค้าพลอย (ร้านค้าทั่วไปหมู่บ้าน)",   "ยินดีต้อนรับจ้า! ร้านเรามีไม้ หิน แร่เหล็ก ผ้าฝ้าย และของแต่งบ้านสำหรับเอาไปคราฟครบเลย!", new Vector3(16.5f, 0f, -2.2f), new Vector3(16.5f, 0f, -4.3f));
            SpawnNPC("agri",      "ลุงสมชาย (ร้านเกษตร & ปศุสัตว์)",      "อยากซื้อเมล็ดพันธุ์ ซื้อลูกไก่-ลูกวัวเข้าฟาร์ม หรือซื้อหัวอาหารสัตว์ บอกลุงได้เลย!", new Vector3(22.5f, 0f, -2.2f), new Vector3(22.5f, 0f, -4.3f));
            SpawnNPC("fisherman", "ลุงชาวประมง (ท่าเรือชายหาด)",          "ตกปลาน้ำจืดหรือปลาทะเลมาขายลุงได้ราคาโบนัส +15% หรือแลกไข่มุกทะเลไปคราฟของทองได้เลย!", new Vector3(8.9f, 0f, -8.3f), new Vector3(8.9f, 0f, -8.3f));

            // ตัวละครผู้เล่น Twig
            GameObject holder = new GameObject("Twig_CharacterAnchor");
            holder.transform.SetParent(worldContainer, false);
            _twigRoot = holder.transform;
            _twigRoot.position = new Vector3(2.5f, 0f, -0.2f);
            _twigRoot.eulerAngles = new Vector3(0f, 180f, 0f);
        }

        private RuntimePlot CreateSoilPlotObject(int id, Vector3 pPos, bool customDug)
        {
            GameObject mound = CozyModelFactory.CreatePart($"SoilPlot_{id}", worldContainer, PrimitiveType.Cube, pPos, new Vector3(0.96f, 0.14f, 0.96f), CozyModelFactory.Hex("#C4A374"), Vector3.zero, 0f, true);
            BoxCollider plotCol = mound.AddComponent<BoxCollider>();
            plotCol.size = new Vector3(1.1f, 0.5f, 1.1f);

            GameObject socket = new GameObject("CropSocket");
            socket.transform.SetParent(mound.transform, false);
            socket.transform.localPosition = new Vector3(0f, 0.35f, 0f);

            GameObject waterDrop = CozyModelFactory.CreatePart("WaterIndicator", mound.transform, PrimitiveType.Sphere, new Vector3(0.34f, 0.85f, -0.25f), new Vector3(0.16f, 0.22f, 0.16f), CozyModelFactory.Hex("#60A5FA"), Vector3.zero, 0.008f);
            waterDrop.SetActive(false);

            GameObject sparkle = CozyModelFactory.CreatePart("ReadyIndicator", mound.transform, PrimitiveType.Sphere, new Vector3(0f, 1.25f, 0f), new Vector3(0.20f, 0.20f, 0.20f), CozyModelFactory.Hex("#FDE047"), Vector3.zero, 0.010f);
            sparkle.SetActive(false);

            return new RuntimePlot
            {
                id = id,
                worldPos = pPos,
                isCustomDug = customDug,
                soilRenderer = mound.GetComponent<MeshRenderer>(),
                cropSocket = socket.transform,
                waterBadge = waterDrop,
                readySparkle = sparkle
            };
        }

        private void SpawnResourceNode(Vector3 pos, bool isOre)
        {
            GameObject go = CozyModelFactory.BuildResourceNode3D(worldContainer, pos, isOre);
            _resourceNodes.Add(new RuntimeResourceNode { root = go.transform, pos = pos, isOre = isOre, ready = true });
        }

        private void SyncAnimalPopulation(int targetChickens, int targetCows)
        {
            while (ChickenCount < targetChickens)
            {
                int idx = ChickenCount;
                Vector3 offset = new Vector3(-0.3f + (idx % 4) * 0.9f, 0f, -0.7f + (idx / 4) * 0.85f);
                SpawnFarmAnimal(false, _chickenCoopCenter + offset);
            }
            while (CowCount < targetCows)
            {
                int idx = CowCount;
                Vector3 offset = new Vector3(-0.2f + (idx % 3) * 1.3f, 0f, -0.7f + (idx / 3) * 1.0f);
                SpawnFarmAnimal(true, _cowBarnCenter + offset);
            }
        }

        private void SpawnFarmAnimal(bool isCow, Vector3 pos)
        {
            GameObject go = isCow
                ? CozyModelFactory.BuildCow3D(worldContainer, pos)
                : CozyModelFactory.BuildChicken3D(worldContainer, pos);
            GameObject badge = CozyModelFactory.CreatePart("AnimalReadyBadge", go.transform, PrimitiveType.Sphere, new Vector3(0f, isCow ? 1.45f : 0.95f, 0f), Vector3.one * 0.22f, CozyModelFactory.Hex("#FDE047"), Vector3.zero, 0.01f);
            _animals.Add(new RuntimeAnimal
            {
                root = go.transform,
                isCow = isCow,
                homePos = pos,
                timer = 0f,
                ready = true,
                readyBadge = badge,
                angle = UnityEngine.Random.Range(0f, 6.28f)
            });
        }

        private void SpawnNPC(string role, string title, string greeting, Vector3 pos, Vector3 buildingPos)
        {
            GameObject go = CozyModelFactory.BuildNPCCharacter(worldContainer, pos, role);
            _npcs.Add(new RuntimeNPC { root = go.transform, role = role, title = title, greeting = greeting, pos = pos, buildingPos = buildingPos });
        }

        // ====================================================================
        // ระบบบ้านของเรา & วาง/ย้ายเฟอร์นิเจอร์และสิ่งปลูกสร้าง 3D
        // ====================================================================
        public void SetHouseColors(int wallIdx, int roofIdx)
        {
            _houseWallTheme = Mathf.Clamp(wallIdx, 0, CozyAppearanceOptions.HouseWallHex.Length - 1);
            _houseRoofTheme = Mathf.Clamp(roofIdx, 0, CozyAppearanceOptions.HouseRoofHex.Length - 1);
            RebuildPlayerHouseVisual();
            CozySoundSynth.Instance?.PlayHarvest();
            ShowToast("ทาสีบ้านใหม่สวยงามสดใสแล้ว!");
            SaveOfflineProgress();
        }

        private void RebuildPlayerHouseVisual()
        {
            if (worldContainer == null) return;
            if (_playerHouseObj != null) Destroy(_playerHouseObj);
            _playerHouseObj = CozyModelFactory.BuildPlayerHouse3D(worldContainer, _playerHousePos, _houseWallTheme, _houseRoofTheme);
        }

        public void ToggleRemoveDecorMode()
        {
            _removeDecorMode = !_removeDecorMode;
            CozySoundSynth.Instance?.PlayPop();
            if (_ui != null && _ui.removeDecorModeText != null)
            {
                _ui.removeDecorModeText.text = _removeDecorMode ? "เก็บเฟอร์ฯ: เปิด" : "ย้ายเฟอร์ฯ: ปิด";
                _ui.removeDecorModeBtn.GetComponent<Image>().sprite = CozyIconFactory.GetCozyButtonSprite(
                    _removeDecorMode ? CozyModelFactory.Hex("#EF4444") : CozyModelFactory.Hex("#FFF6E3"),
                    _removeDecorMode ? CozyModelFactory.Hex("#7F1D1D") : CozyModelFactory.Hex("#7A5234"), 12);
                _ui.removeDecorModeText.color = _removeDecorMode ? Color.white : CozyModelFactory.Hex("#4A2E19");
            }
            ShowToast(_removeDecorMode ? "โหมดเก็บเฟอร์นิเจอร์เปิดอยู่: จิ้มเฟอร์นิเจอร์ที่วางไว้เพื่อเก็บเข้ากระเป๋าได้เลย!" : "ปิดโหมดเก็บเฟอร์นิเจอร์แล้ว");
        }

        private void PlaceDecorObject(string itemKey, Vector3 pos, float rotY)
        {
            GameObject vis = CozyModelFactory.BuildPlacedDecor3D(worldContainer, itemKey);
            vis.transform.localPosition = pos;
            vis.transform.localEulerAngles = new Vector3(0f, rotY, 0f);
            Transform blades = vis.transform.Find("WindmillBlades");
            _placedDecors.Add(new RuntimePlacedDecor
            {
                itemKey = itemKey,
                pos = pos,
                rotY = rotY,
                visual = vis,
                windmillBlades = blades
            });
        }

        private bool TryPlaceHeldDecorAt(Vector3 hitPoint)
        {
            CozyItemStack held = _inventory.Get(_selectedHotbarSlot);
            if (held == null || held.IsEmpty) return false;
            CozyItemDef def = CozyItemDB.Get(held.key);
            if (def == null || def.kind != CozyItemKind.Decor) return false;

            if (_placedDecors.Count >= _skills.MaxDecorStructures)
            {
                ShowToast($"วางสิ่งปลูกสร้างเต็มโควตา ({_skills.MaxDecorStructures} ชิ้น) แล้ว! อัป 'สกิลสถาปนิก' เพื่อวางเพิ่มนะ");
                return true;
            }

            // เช็กว่าอยู่ในห้องบ้านของเราหรือไม่ เพื่อปรับระดับความสูงพื้นไม้ในบ้าน
            bool insideHouseFloor = Mathf.Abs(hitPoint.x - _playerHousePos.x) < 2.55f &&
                                    hitPoint.z > _playerHousePos.z - 1.75f &&
                                    hitPoint.z < _playerHousePos.z + 1.75f;

            if (!insideHouseFloor && IsPositionBlocked(hitPoint))
            {
                ShowToast("วางตรงน้ำหรือสิ่งกีดขวางไม่ได้ เลือกจุดบนพื้นหญ้าหรือในห้องบ้านนะ!");
                return true;
            }

            Vector3 placePos = new Vector3(hitPoint.x, insideHouseFloor ? 0.12f : 0.02f, hitPoint.z);
            _inventory.RemoveAt(_selectedHotbarSlot, 1);
            PlaceDecorObject(def.key, placePos, _nextDecorRotY);
            _nextDecorRotY = (_nextDecorRotY + 90f) % 360f;

            CozySoundSynth.Instance?.PlayHarvest();
            Spawn3DBurst(placePos + Vector3.up * 0.5f, CozyModelFactory.Hex("#F472B6"), 10);
            ShowToast($"วาง \"{def.thaiName}\" เรียบร้อย! (ความสวยงามบ้านรวม +{HomeBeautyScore})");
            RefreshHUD();
            SaveOfflineProgress();
            return true;
        }

        private bool TryPickupDecorNear(Vector3 hitPoint)
        {
            RuntimePlacedDecor best = null;
            float bestD = 1.15f;
            foreach (RuntimePlacedDecor d in _placedDecors)
            {
                float dist = Vector2.Distance(new Vector2(hitPoint.x, hitPoint.z), new Vector2(d.pos.x, d.pos.z));
                if (dist < bestD) { bestD = dist; best = d; }
            }
            if (best == null) return false;

            if (_inventory.Add(best.itemKey, 1) > 0)
            {
                ShowToast("กระเป๋าเต็ม! เคลียร์ช่องกระเป๋าก่อนเก็บเฟอร์นิเจอร์นะ");
                return true;
            }

            if (best.visual != null) Destroy(best.visual);
            _placedDecors.Remove(best);
            CozySoundSynth.Instance?.PlayPop();
            CozyItemDef def = CozyItemDB.Get(best.itemKey);
            ShowToast($"เก็บ \"{def?.thaiName}\" กลับเข้ากระเป๋าแล้ว!");
            RefreshHUD();
            SaveOfflineProgress();
            return true;
        }

        // ====================================================================
        // ระบบสกิล เลเวล & การคราฟอุปกรณ์/แฟชั่น/เฟอร์นิเจอร์
        // ====================================================================
        private void GrantPlayerXp(int amount)
        {
            if (amount <= 0) return;
            bool lvUp = _skills.AddXp(amount);
            if (lvUp)
            {
                CozySoundSynth.Instance?.PlayCoin();
                Spawn3DBurst(PlayerPosition + Vector3.up * 1.2f, CozyModelFactory.Hex("#FACC15"), 16);
                ShowToast($"เลเวลอัปเป็น Lv.{_skills.level}! ได้รับ +1 แต้มสกิล กดปุ่ม 'สกิล' มุมขวาบนเพื่ออัปเกรดได้เลย!");
            }
            RefreshHUD();
        }

        public void UpgradeSkill(int skillIdx)
        {
            if (_skills.TryUpgradeSkill(skillIdx))
            {
                CozySoundSynth.Instance?.PlayHarvest();
                ShowToast("อัปเกรดสกิลสำเร็จ! ความสามารถของฟาร์มเพิ่มขึ้นแล้ว");
                RefreshHUD();
                SaveOfflineProgress();
            }
        }

        public bool IsFashionUnlocked(string unlockKey) => _unlockedFashions.Contains(unlockKey);

        public void CraftRecipe(CozyCraftRecipe rec)
        {
            if (rec == null) return;

            // หากเป็นแฟชั่นที่เคยคราฟปลดล็อกไปแล้ว ให้สวมใส่ให้ทันทีฟรี!
            if (!string.IsNullOrEmpty(rec.fashionUnlockId) && _unlockedFashions.Contains(rec.fashionUnlockId))
            {
                CozyAppearance app = _appearance.Clone();
                app.Set(rec.fashionCat, rec.fashionOptionIdx);
                SetAppearance(app);
                CozySoundSynth.Instance?.PlayEquip();
                ShowToast($"สวมใส่ \"{rec.title}\" เรียบร้อย!");
                return;
            }

            if (_coins < rec.coinCost)
            {
                CozySoundSynth.Instance?.PlayPop();
                ShowToast($"เหรียญไม่พอคราฟ! ต้องใช้ {rec.coinCost} เหรียญ");
                return;
            }

            foreach (CozyCraftIngredient ing in rec.ingredients)
            {
                if (_inventory.CountOf(ing.itemKey) < ing.count)
                {
                    CozySoundSynth.Instance?.PlayPop();
                    CozyItemDef d = CozyItemDB.Get(ing.itemKey);
                    ShowToast($"วัตถุดิบไม่พอ: ขาด \"{d?.thaiName}\" (หาได้จากกองไม้/โขดหิน ร้านค้าหมู่บ้าน หรือตกปลา)");
                    return;
                }
            }

            if (!string.IsNullOrEmpty(rec.resultItemKey))
            {
                // เช็กช่องกระเป๋าก่อนหักของ
                bool hasSpace = false;
                foreach (CozyItemStack s in _inventory.slots)
                    if (s.IsEmpty || (s.key == rec.resultItemKey && s.count < (CozyItemDB.Get(rec.resultItemKey)?.maxStack ?? 99))) { hasSpace = true; break; }
                if (!hasSpace)
                {
                    ShowToast("กระเป๋าเต็ม! เคลียร์ช่องว่างก่อนคราฟนะ");
                    return;
                }
            }

            _coins -= rec.coinCost;
            foreach (CozyCraftIngredient ing in rec.ingredients)
                _inventory.ConsumeKey(ing.itemKey, ing.count);

            if (!string.IsNullOrEmpty(rec.fashionUnlockId))
            {
                _unlockedFashions.Add(rec.fashionUnlockId);
                CozyAppearance app = _appearance.Clone();
                app.Set(rec.fashionCat, rec.fashionOptionIdx);
                SetAppearance(app);
                ShowToast($"คราฟและสวมใส่แฟชั่นแรร์ \"{rec.title}\" สำเร็จ!");
            }
            else if (!string.IsNullOrEmpty(rec.resultItemKey))
            {
                _inventory.Add(rec.resultItemKey, rec.resultCount);
                ShowToast($"คราฟ \"{rec.title}\" สำเร็จ! ไอเท็มอยู่ในกระเป๋าแล้ว");
            }

            GrantPlayerXp(35);
            CozySoundSynth.Instance?.PlayHarvest();
            Spawn3DBurst(PlayerPosition + Vector3.up * 0.9f, CozyModelFactory.Hex("#38BDF8"), 12);
            RefreshHUD();
            SaveOfflineProgress();
        }

        // ====================================================================
        // ระบบบทบาทและบริการประจำอาคารหมู่บ้านทั้ง 7 แห่ง
        // ====================================================================
        public string GetSchoolQuestItemKey(out int count)
        {
            string[] items = { "herb", "carrot", "tilapia", CozyItemDB.ChickenEgg, "corn", "tomato", "carp", "strawberry" };
            string key = items[_schoolQuestStep % items.Length];
            count = (_schoolQuestStep % 2 == 0) ? 2 : 1;
            return key;
        }

        public void CompleteSchoolQuest()
        {
            string reqKey = GetSchoolQuestItemKey(out int reqCount);
            if (!_inventory.ConsumeKey(reqKey, reqCount))
            {
                CozySoundSynth.Instance?.PlayPop();
                ShowToast($"คุณครูแอนนา: ยังขาด {CozyItemDB.Get(reqKey)?.thaiName} ให้ครบ {reqCount} ชิ้นจ้า");
                return;
            }
            _schoolQuestStep++;
            _coins += 75;
            GrantPlayerXp(160);
            CozySoundSynth.Instance?.PlayHarvest();
            ShowToast("ส่งสื่อการสอนสำเร็จ! เด็กๆ ดีใจมาก ได้รับ +160 XP และ +75 เหรียญ!");
            SaveOfflineProgress();
        }

        public void TakeSchoolCourse()
        {
            if (_coins < 120)
            {
                CozySoundSynth.Instance?.PlayPop();
                ShowToast("เหรียญไม่พอค่าลงทะเบียนเรียน (120 เหรียญ)");
                return;
            }
            _coins -= 120;
            GrantPlayerXp(110);
            CozySoundSynth.Instance?.PlayHarvest();
            ShowToast("เข้าเรียนคอร์สเกษตรก้าวหน้าสำเร็จ! ได้รับความรู้ +110 XP");
            SaveOfflineProgress();
        }

        public void BuyDoctorVitamin()
        {
            if (_coins < 45)
            {
                CozySoundSynth.Instance?.PlayPop();
                ShowToast("เหรียญไม่พอค่ายาวิตามิน (45 เหรียญ)");
                return;
            }
            _coins -= 45;
            _speedBuffTimer = 300f; // 5 นาที
            CozySoundSynth.Instance?.PlayHarvest();
            Spawn3DBurst(PlayerPosition + Vector3.up * 0.8f, CozyModelFactory.Hex("#4ADE80"), 10);
            ShowToast("ดื่มวิตามินคุณหมอมีนาสดชื่นสุดๆ! วิ่งเร็วขึ้น +35% นาน 5 นาที!");
            RefreshHUD();
        }

        public void DonateMilkToHospital()
        {
            if (!_inventory.ConsumeKey(CozyItemDB.Milk, 1))
            {
                CozySoundSynth.Instance?.PlayPop();
                ShowToast("คุณหมอมีนา: รีดนมวัวอุ่นๆ จากโรงนามาฝากผู้ป่วย 1 ขวดนะจ๊ะ");
                return;
            }
            _coins += 70;
            GrantPlayerXp(130);
            CozySoundSynth.Instance?.PlayHarvest();
            ShowToast("บริจาคนมวัวช่วยผู้ป่วยสำเร็จ! ได้รับ +130 XP และเงินสนับสนุน +70 เหรียญ");
            SaveOfflineProgress();
        }

        public string GetPoliceBountyItemKey(out int count)
        {
            string[] pool = { "corn", "mackerel", "tomato", CozyItemDB.Milk, "pumpkin", "seabass", "strawberry" };
            string key = pool[_policeBountyStep % pool.Length];
            count = 2;
            return key;
        }

        public void CompletePoliceBounty()
        {
            string reqKey = GetPoliceBountyItemKey(out int reqCount);
            if (!_inventory.ConsumeKey(reqKey, reqCount))
            {
                CozySoundSynth.Instance?.PlayPop();
                ShowToast($"สารวัตรป้อม: ใบคำร้องนี้ต้องใช้ {CozyItemDB.Get(reqKey)?.thaiName} x{reqCount} ครับ");
                return;
            }
            _policeBountyStep++;
            _coins += 130;
            GrantPlayerXp(190);
            CozySoundSynth.Instance?.PlayCoin();
            ShowToast("ส่งเสบียงช่วยชาวบ้านสำเร็จ! สารวัตรป้อมมอบรางวัล +190 XP และ +130 เหรียญ!");
            SaveOfflineProgress();
        }

        public void ClaimCivicBeautyReward()
        {
            if (_civicRewardCooldown > 0f)
            {
                CozySoundSynth.Instance?.PlayPop();
                ShowToast($"รับเบี้ยรางวัลไปแล้ว รออีก {CozyItemDB.FormatTime(_civicRewardCooldown)} นาทีมารับใหม่ได้ครับ");
                return;
            }
            int rewardCoins = Mathf.Max(20, HomeBeautyScore);
            int rewardXp = Mathf.Max(25, HomeBeautyScore / 2);
            _civicRewardCooldown = 180f;
            _coins += rewardCoins;
            GrantPlayerXp(rewardXp);
            CozySoundSynth.Instance?.PlayCoin();
            ShowToast($"สารวัตรป้อมมอบรางวัลบ้านน่าอยู่: รับ +{rewardCoins} เหรียญ และ +{rewardXp} XP!");
        }

        public void BuyGeneralStoreItem(string itemKey, int count)
        {
            CozyItemDef def = CozyItemDB.Get(itemKey);
            if (def == null) return;
            int cost = def.buyPrice * count;
            if (_coins < cost)
            {
                CozySoundSynth.Instance?.PlayPop();
                ShowToast($"เหรียญไม่พอซื้อ {def.thaiName} (ต้องใช้ {cost} เหรียญ)");
                return;
            }
            if (_inventory.Add(itemKey, count) > 0)
            {
                ShowToast("กระเป๋าเต็มแล้วจ้า!");
                return;
            }
            _coins -= cost;
            CozySoundSynth.Instance?.PlayCoin();
            ShowToast($"ซื้อ {def.thaiName} x{count} จากร้านแม่ค้าพลอยแล้ว!");
            RefreshHUD();
            SaveOfflineProgress();
        }

        public void BuyFarmAnimal(bool isCow)
        {
            int cur = isCow ? CowCount : ChickenCount;
            int max = isCow ? _skills.MaxCows : _skills.MaxChickens;
            if (cur >= max)
            {
                CozySoundSynth.Instance?.PlayPop();
                ShowToast($"คอกเต็มแล้ว ({cur}/{max} ตัว)! อัป 'สกิลสัตวบาล' เพื่อขยายจำนวนสัตว์เลี้ยงในฟาร์มนะ");
                return;
            }
            int price = isCow ? 220 : 90;
            if (_coins < price)
            {
                CozySoundSynth.Instance?.PlayPop();
                ShowToast($"เหรียญไม่พอซื้อ{(isCow ? "ลูกวัวนม" : "ลูกไก่")} (ราคา {price} เหรียญ)");
                return;
            }
            _coins -= price;
            SyncAnimalPopulation(isCow ? ChickenCount : ChickenCount + 1, isCow ? CowCount + 1 : CowCount);
            GrantPlayerXp(isCow ? 45 : 25);
            CozySoundSynth.Instance?.PlayHarvest();
            ShowToast($"รับ{(isCow ? "แม่วัวนมตัวใหม่เข้าโรงนา" : "แม่ไก่ตัวใหม่เข้าเล้าไก่")}เรียบร้อยแล้ว!");
            RefreshHUD();
            SaveOfflineProgress();
        }

        public void BuyFarmAnimalOrFeed()
        {
            if (CowCount < _skills.MaxCows && _coins >= 220)
            {
                BuyFarmAnimal(true);
            }
            else
            {
                BuyGeneralStoreItem(CozyItemDB.AnimalFeed, 2);
            }
        }

        public void DeliverChefSpecial()
        {
            CozyItemDef def = CozyItemDB.Get(_chefSpecialKey);
            if (def == null) return;
            if (!_inventory.ConsumeKey(_chefSpecialKey, 1))
            {
                CozySoundSynth.Instance?.PlayPop();
                ShowToast($"เชฟมาร์คกำลังรอ \"{def.thaiName}\" มาทำเมนูพิเศษอยู่นะ!");
                return;
            }
            int bonusCoins = Mathf.RoundToInt(def.sellPrice * 2f * _skills.GetSellPriceMultiplier(HomeBeautyScore));
            _coins += bonusCoins;
            GrantPlayerXp(Mathf.Max(30, def.sellPrice));

            // สุ่มเมนูพิเศษจานถัดไป
            string[] specials = { "herb", "carrot", "corn", "tomato", "pumpkin", "strawberry", CozyItemDB.ChickenEgg, CozyItemDB.Milk, "seabass" };
            _chefSpecialKey = specials[UnityEngine.Random.Range(0, specials.Length)];

            CozySoundSynth.Instance?.PlayCoin();
            ShowToast($"ส่งเมนูพิเศษให้เชฟมาร์คสำเร็จ! ได้รับโบนัส +{bonusCoins} เหรียญ และ XP x2!");
            RefreshHUD();
            SaveOfflineProgress();
        }

        // ====================================================================
        // ระบบนำทางข้ามสะพานอัตโนมัติ (แก้บั๊กสะพานข้ามไม่ได้ 100%)
        // ====================================================================
        public void WalkToWorldPointFromMinimap(float wx, float wz)
        {
            Vector3 clamped = new Vector3(Mathf.Clamp(wx, -18.5f, 29.0f), 0f, Mathf.Clamp(wz, -11.2f, 5.2f));
            if (IsPositionBlocked(clamped))
            {
                // ถ้าจิ้มโดนน้ำบนแผนที่ ให้เดินไปที่สะพานแทน
                clamped = new Vector3(11.0f, 0f, 0f);
            }
            SetDestinationWithBridgeRouting(clamped, null);
            CozySoundSynth.Instance?.PlayPop();
            ShowToast("กำลังเดินไปยังจุดที่เลือกบนแผนที่!");
        }

        private void SetDestinationWithBridgeRouting(Vector3 finalTarget, Action onArrive)
        {
            _moveWaypoints.Clear();
            _pendingArrivalAction = onArrive;

            Vector3 cur = _twigRoot != null ? _twigRoot.position : Vector3.zero;
            bool startLeft = cur.x < 9.5f;
            bool startRight = cur.x > 12.5f;
            bool destLeft = finalTarget.x < 9.5f;
            bool destRight = finalTarget.x > 12.5f;

            // หากต้องเดินข้ามฝั่งแม่น้ำ (x ~ 11.0) ให้ปักหมุดผ่านสะพานที่ใกล้ที่สุดอัตโนมัติ!
            if ((startLeft && destRight) || (startRight && destLeft))
            {
                float avgZ = (cur.z + finalTarget.z) * 0.5f;
                float bridgeZ = avgZ < -5.2f ? -8.15f : 0f; // เลือกสะพานหลัก (z=0) หรือสะพานชายหาด (z=-8.15)
                float entryX = startLeft ? 9.1f : 12.9f;
                float exitX = startLeft ? 12.9f : 9.1f;

                _moveWaypoints.Enqueue(new Vector3(entryX, 0f, bridgeZ));
                _moveWaypoints.Enqueue(new Vector3(exitX, 0f, bridgeZ));
            }

            _moveWaypoints.Enqueue(finalTarget);
            _moveTarget = _moveWaypoints.Dequeue();
        }

        // ====================================================================
        // ตัวละคร การถือของเหนือหัว และการทำฟาร์ม/ประมง
        // ====================================================================
        public void SetAppearance(CozyAppearance newApp)
        {
            if (newApp == null) return;
            _appearance = newApp;
            RebuildTwigModel();
            _currentHeldKey = null;
            RefreshHeldItemVisual(false);
            _twigSpringVel = 5.5f;
            SaveOfflineProgress();
        }

        private void RebuildTwigModel()
        {
            if (_twigRoot == null) return;
            for (int i = _twigRoot.childCount - 1; i >= 0; i--)
                Destroy(_twigRoot.GetChild(i).gameObject);

            GameObject built = CozyModelFactory.BuildTwigCharacter(
                _twigRoot, _appearance,
                out _twigVisual, out _twigArmL, out _twigArmR,
                out _twigFootL, out _twigFootR, out _twigHeldSocket);
            built.transform.localPosition = Vector3.zero;
            built.transform.localRotation = Quaternion.identity;
        }

        public void SelectHotbarSlot(int index)
        {
            index = Mathf.Clamp(index, 0, CozyInventory.HotbarSize - 1);
            _selectedHotbarSlot = index;
            CozySoundSynth.Instance?.PlayEquip();
            RefreshHeldItemVisual(true);
            _ui?.RefreshAllSlots();

            CozyItemStack st = _inventory.Get(_selectedHotbarSlot);
            if (st != null && !st.IsEmpty)
            {
                CozyItemDef def = CozyItemDB.Get(st.key);
                _ui?.ShowHeldBanner(def != null ? $"{def.thaiName} — {def.desc}" : st.key);
            }
            else
            {
                _ui?.ShowHeldBanner("มือเปล่า (เก็บผัก / คุยกับ NPC / เก็บไม้และแร่)");
            }
        }

        public void RefreshHeldItemVisual(bool animateBounce = false)
        {
            if (_twigHeldSocket == null) return;
            CozyItemStack st = _inventory.Get(_selectedHotbarSlot);
            string nextKey = (st != null && !st.IsEmpty) ? st.key : "";

            if (nextKey != _currentHeldKey)
            {
                _currentHeldKey = nextKey;
                if (_heldItem3DObj != null)
                {
                    Destroy(_heldItem3DObj);
                    _heldItem3DObj = null;
                }
                if (!string.IsNullOrEmpty(nextKey))
                {
                    _heldItem3DObj = CozyModelFactory.BuildHeldItem3D(_twigHeldSocket, nextKey);
                    animateBounce = true;
                }
            }

            if (animateBounce && !string.IsNullOrEmpty(nextKey))
            {
                _holdPopScale = 0.2f;
                _holdPopVel = 12f;
                _twigSpringVel = 5.5f;
            }
        }

        private void SetPlotCrop(RuntimePlot plot, string cropKey, float growth, bool watered)
        {
            if (plot.activeVisual != null)
            {
                Destroy(plot.activeVisual);
                plot.activeVisual = null;
            }

            plot.cropKey = cropKey;
            plot.growth = growth;
            plot.watered = watered;
            plot.soilRenderer.sharedMaterial = watered ? _wetSoilMat : _drySoilMat;

            if (!string.IsNullOrEmpty(cropKey))
            {
                plot.activeVisual = CozyModelFactory.BuildCropVisual(plot.cropSocket, cropKey);
                plot.cropSocket.localScale = new Vector3(1f / 0.96f, 1f / 0.14f, 1f / 0.96f);
                UpdatePlotVisualScale(plot);
            }
            else
            {
                plot.waterBadge.SetActive(false);
                plot.readySparkle.SetActive(false);
            }
        }

        private void UpdatePlotVisualScale(RuntimePlot plot)
        {
            if (plot.activeVisual == null) return;
            float gScale = Mathf.Lerp(0.32f, 1.0f, Mathf.Clamp01(plot.growth));
            float readyPulse = plot.growth >= 1f ? (1f + Mathf.Sin(Time.time * 5.5f + plot.id) * 0.08f) : 1f;
            plot.activeVisual.transform.localScale = Vector3.one * (gScale * plot.springScale * readyPulse);

            plot.waterBadge.SetActive(!plot.watered && plot.growth < 1f);
            plot.readySparkle.SetActive(plot.growth >= 1f);
            if (plot.readySparkle.activeSelf)
                plot.readySparkle.transform.localPosition = new Vector3(0f, 4.8f + Mathf.Sin(Time.time * 6f + plot.id) * 0.45f, 0f);
        }

        public void RotateCamera(float deltaYaw)
        {
            CozySoundSynth.Instance?.PlayPop();
            _targetCamYaw += deltaYaw;
        }

        public void ResetCamera()
        {
            CozySoundSynth.Instance?.PlayPop();
            _targetCamYaw = 0f;
        }

        private void HandleScreenTouch(Vector2 screenPos, bool isDrag)
        {
            if (mainCamera == null || (_ui != null && _ui.IsAnyModalOpen)) return;
            if (!isDrag) _lastSwipedPlotId = -1;

            Ray ray = mainCamera.ScreenPointToRay(screenPos);
            Plane groundPlane = new Plane(Vector3.up, Vector3.zero);
            if (!groundPlane.Raycast(ray, out float enter)) return;

            Vector3 hitPoint = ray.GetPoint(enter);

            // 0. หากเปิดโหมดเก็บ/ย้ายเฟอร์นิเจอร์ -> จิ้มเพื่อเก็บเฟอร์นิเจอร์เข้ากระเป๋า
            if (!isDrag && _removeDecorMode && TryPickupDecorNear(hitPoint))
                return;

            // 1. เช็กจิ้มป้ายแต่งบ้าน หรือ โต๊ะคราฟของข้างบ้านของเรา
            if (!isDrag)
            {
                Vector3 homeSignPos = _playerHousePos + new Vector3(-3.35f, 0f, -1.6f);
                Vector3 craftBenchPos = _playerHousePos + new Vector3(3.65f, 0f, -1.1f);
                if (Vector3.Distance(hitPoint, homeSignPos) < 1.35f)
                {
                    _ui?.ToggleHomeModal();
                    return;
                }
                if (Vector3.Distance(hitPoint, craftBenchPos) < 1.45f)
                {
                    _ui?.ToggleCraftModal();
                    return;
                }
            }

            // 2. เช็กจิ้ม NPC หรือ อาคารทุกหลังในหมู่บ้าน & ร้านอาหาร (เดินข้ามสะพานไปหาอัตโนมัติ!)
            if (!isDrag)
            {
                foreach (RuntimeNPC npc in _npcs)
                {
                    bool hitNpc = Vector3.Distance(hitPoint, npc.pos) < 1.35f;
                    bool hitBuilding = Vector3.Distance(hitPoint, npc.buildingPos) < 2.15f;
                    if (hitNpc || hitBuilding)
                    {
                        RuntimeNPC targetNpc = npc;
                        Vector3 talkSpot = targetNpc.pos + new Vector3(0f, 0f, -0.95f);
                        if (Vector3.Distance(_twigRoot.position, targetNpc.pos) < 2.5f)
                            InteractWithNPC(targetNpc);
                        else
                            SetDestinationWithBridgeRouting(talkSpot, () => InteractWithNPC(targetNpc));
                        return;
                    }
                }
            }

            // 3. เช็กจิ้มบ่อน้ำเป็ดน้อย
            Vector2 pondRel = new Vector2((hitPoint.x - _pondCenter.x) / (PondRx + 0.5f), (hitPoint.z - _pondCenter.z) / (PondRz + 0.5f));
            if (!isDrag && pondRel.magnitude <= 1.05f)
            {
                Vector3 standSpot = _pierPos + new Vector3(-0.55f, 0f, 0f);
                if (Vector3.Distance(_twigRoot.position, standSpot) < 2.1f) InteractWithPond();
                else SetDestinationWithBridgeRouting(standSpot, InteractWithPond);
                return;
            }

            // 4. เช็กจิ้มสัตว์เลี้ยงในเล้าไก่ & โรงนาวัว
            if (!isDrag)
            {
                foreach (RuntimeAnimal an in _animals)
                {
                    if (Vector3.Distance(hitPoint, an.root.position) < 1.25f)
                    {
                        RuntimeAnimal targetAn = an;
                        if (Vector3.Distance(_twigRoot.position, an.root.position) < 2.4f) InteractWithAnimal(targetAn);
                        else SetDestinationWithBridgeRouting(an.root.position + new Vector3(0.8f, 0f, -0.6f), () => InteractWithAnimal(targetAn));
                        return;
                    }
                }

                // 4.5 เช็กจิ้มกองไม้ & โขดหินแร่เพื่อเก็บวัสดุคราฟ
                foreach (RuntimeResourceNode node in _resourceNodes)
                {
                    if (node.ready && Vector3.Distance(hitPoint, node.pos) < 1.3f)
                    {
                        RuntimeResourceNode targetNode = node;
                        if (Vector3.Distance(_twigRoot.position, node.pos) < 2.3f) HarvestResourceNode(targetNode);
                        else SetDestinationWithBridgeRouting(node.pos + new Vector3(0f, 0f, -0.9f), () => HarvestResourceNode(targetNode));
                        return;
                    }
                }
            }

            // 5. เช็กจิ้มหรือปาดแปลงผัก
            RuntimePlot hitPlot = null;
            float bestD = 0.78f;
            foreach (RuntimePlot pl in _plots)
            {
                float d = Vector2.Distance(new Vector2(hitPoint.x, hitPoint.z), new Vector2(pl.worldPos.x, pl.worldPos.z));
                if (d < bestD) { bestD = d; hitPlot = pl; }
            }

            if (hitPlot != null)
            {
                if (isDrag && hitPlot.id == _lastSwipedPlotId) return;
                _lastSwipedPlotId = hitPlot.id;

                if (Vector3.Distance(_twigRoot.position, hitPlot.worldPos) < 2.25f || isDrag)
                {
                    SetDestinationWithBridgeRouting(new Vector3(hitPlot.worldPos.x, 0f, hitPlot.worldPos.z + 0.45f), null);
                    InteractWithPlot(hitPlot, isDrag);
                }
                else
                {
                    RuntimePlot targetPlot = hitPlot;
                    SetDestinationWithBridgeRouting(new Vector3(targetPlot.worldPos.x, 0f, targetPlot.worldPos.z + 0.45f), () => InteractWithPlot(targetPlot, false));
                }
                return;
            }

            CozyItemStack held = _inventory.Get(_selectedHotbarSlot);
            string heldKey = (held != null && !held.IsEmpty) ? held.key : "";

            // 6. ถ้าถือเฟอร์นิเจอร์/สิ่งปลูกสร้าง -> วางตรงจุดที่จิ้ม!
            if (!isDrag && !string.IsNullOrEmpty(heldKey) && CozyItemDB.Get(heldKey)?.kind == CozyItemKind.Decor)
            {
                if (TryPlaceHeldDecorAt(hitPoint)) return;
            }

            // 7. ถ้าถือเบ็ดตกปลาและจิ้มผิวน้ำแม่น้ำหรือทะเล (ยกเว้นตัวสะพานไม้และท่าเรือ!)
            if (!isDrag && CozyItemDB.IsFishingRod(heldKey))
            {
                bool onBridge = IsOnAnyBridge(hitPoint) || IsOnSeaPier(hitPoint);
                bool tappedRiver = !onBridge && hitPoint.x >= 9.5f && hitPoint.x <= 12.5f && hitPoint.z > -7.2f;
                bool tappedSea = !onBridge && hitPoint.z <= -9.8f;
                if (tappedRiver || tappedSea)
                {
                    int rodTier = CozyItemDB.Get(heldKey)?.toolTier ?? 0;
                    Vector3 fishSpot = tappedSea
                        ? new Vector3(Mathf.Clamp(hitPoint.x, -8f, 28f), 0f, -9.3f)
                        : new Vector3(_twigRoot.position.x <= 11f ? 9.3f : 12.7f, 0f, Mathf.Clamp(hitPoint.z, -6.8f, 4.2f));
                    SetDestinationWithBridgeRouting(fishSpot, () => StartFishing(tappedSea, rodTier));
                    return;
                }
            }

            // 8. ถ้าถือจอบและจิ้มพื้นหญ้าในเขตฟาร์ม -> ขุดแปลงผักเพิ่ม
            if (!isDrag && CozyItemDB.IsHoe(heldKey) && hitPoint.x >= -9.0f && hitPoint.x <= 8.8f && hitPoint.z >= -6.6f && hitPoint.z <= 1.2f && !IsPositionBlocked(hitPoint))
            {
                int hoeTier = CozyItemDB.Get(heldKey)?.toolTier ?? 0;
                Vector3 digPos = new Vector3(hitPoint.x, 0.16f, hitPoint.z);
                SetDestinationWithBridgeRouting(new Vector3(digPos.x, 0f, digPos.z + 0.5f), () => TryDigNewPlot(digPos, hoeTier));
                return;
            }

            // 9. จิ้มพื้นหญ้า/ถนน/ในบ้าน/สะพาน/หมู่บ้าน เพื่อเดินไป (ข้ามสะพานอัตโนมัติ!)
            if (!isDrag && !IsPositionBlocked(hitPoint))
            {
                Vector3 dest = new Vector3(Mathf.Clamp(hitPoint.x, -19.0f, 29.5f), 0f, Mathf.Clamp(hitPoint.z, -11.8f, 5.4f));
                SetDestinationWithBridgeRouting(dest, null);
            }
        }

        public void TriggerNearestContextAction()
        {
            if (_twigRoot == null) return;

            // เช็ก NPC ที่อยู่ใกล้ที่สุดก่อน
            RuntimeNPC nearNpc = null;
            float bestNpcD = 2.4f;
            foreach (RuntimeNPC npc in _npcs)
            {
                float d = Vector3.Distance(_twigRoot.position, npc.pos);
                if (d < bestNpcD) { bestNpcD = d; nearNpc = npc; }
            }
            if (nearNpc != null) { InteractWithNPC(nearNpc); return; }

            // เช็กสัตว์เลี้ยงใกล้ตัว
            foreach (RuntimeAnimal an in _animals)
            {
                if (Vector3.Distance(_twigRoot.position, an.root.position) < 2.2f)
                {
                    InteractWithAnimal(an);
                    return;
                }
            }

            // เช็กกองไม้/แร่ใกล้ตัว
            foreach (RuntimeResourceNode node in _resourceNodes)
            {
                if (node.ready && Vector3.Distance(_twigRoot.position, node.pos) < 2.2f)
                {
                    HarvestResourceNode(node);
                    return;
                }
            }

            // เช็กบ่อน้ำ & แปลงผัก
            RuntimePlot nearestPlot = null;
            float minD = 1.95f;
            foreach (RuntimePlot pl in _plots)
            {
                float d = Vector3.Distance(_twigRoot.position, pl.worldPos);
                if (d < minD) { minD = d; nearestPlot = pl; }
            }

            float dPond = Vector3.Distance(_twigRoot.position, _pierPos);
            if (dPond < minD && dPond < 2.2f) InteractWithPond();
            else if (nearestPlot != null) InteractWithPlot(nearestPlot, false);
            else
            {
                // ถ้าถือเบ็ดอยู่ใกล้แม่น้ำหรือทะเล ให้เหวี่ยงเบ็ดตกปลาได้เลย
                CozyItemStack held = _inventory.Get(_selectedHotbarSlot);
                if (held != null && CozyItemDB.IsFishingRod(held.key))
                {
                    int rodTier = CozyItemDB.Get(held.key)?.toolTier ?? 0;
                    if (_twigRoot.position.z < -8.6f) { StartFishing(true, rodTier); return; }
                    if (Mathf.Abs(_twigRoot.position.x - 11.0f) < 3.0f) { StartFishing(false, rodTier); return; }
                }
                if (_plots.Count > 0)
                {
                    RuntimePlot first = _plots[0];
                    SetDestinationWithBridgeRouting(new Vector3(first.worldPos.x, 0f, first.worldPos.z + 0.45f), () => InteractWithPlot(first, false));
                }
            }
        }

        private void InteractWithPlot(RuntimePlot pl, bool fromSwipe)
        {
            _twigSpringVel = 6.2f;
            CozyItemStack held = _inventory.Get(_selectedHotbarSlot);
            CozyItemDef heldDef = (held != null && !held.IsEmpty) ? CozyItemDB.Get(held.key) : null;

            // 1. ผักโตเต็มที่แล้ว -> เก็บเข้ากระเป๋า + ลุ้นผลผลิต x2 จากสกิลเกษตรกรมือทอง + รับ XP!
            if (!string.IsNullOrEmpty(pl.cropKey) && pl.growth >= 1f)
            {
                CozyItemDef cropDef = CozyItemDB.Crop(pl.cropKey);
                int yieldCount = (UnityEngine.Random.value < _skills.DoubleHarvestChance) ? 2 : 1;
                if (_inventory.Add(pl.cropKey, yieldCount) > 0)
                {
                    ShowToast("กระเป๋าเต็มแล้ว! นำผลผลิตไปขายที่ร้านค้าหรือร้านอาหารก่อนนะ");
                    return;
                }
                SetPlotCrop(pl, null, 0f, false);
                int xpGain = Mathf.Max(4, (cropDef != null ? cropDef.sellPrice / 4 : 4)) * yieldCount;
                GrantPlayerXp(xpGain);
                CozySoundSynth.Instance?.PlayHarvest();
                Spawn3DBurst(pl.worldPos + Vector3.up * 0.4f, CozyModelFactory.Hex("#86EFAC"), 9);
                ShowToast(yieldCount > 1
                    ? $"สกิลมือทองทำงาน! เก็บ \"{cropDef?.thaiName}\" ได้ x2 ชิ้น (+{xpGain} XP)!"
                    : $"เก็บ \"{cropDef?.thaiName}\" เข้ากระเป๋าแล้ว (+{xpGain} XP)!");
                RefreshHUD();
                return;
            }

            // 2. แปลงว่าง -> ปลูกซองเมล็ดที่กำลังถือ
            if (string.IsNullOrEmpty(pl.cropKey))
            {
                if (heldDef != null && heldDef.kind == CozyItemKind.Seed)
                {
                    _inventory.RemoveAt(_selectedHotbarSlot, 1);
                    SetPlotCrop(pl, heldDef.cropKey, 0.04f, false);
                    pl.springScale = 0.4f;
                    pl.springVel = 9.5f;
                    CozySoundSynth.Instance?.PlayPop();
                    Spawn3DBurst(pl.worldPos + Vector3.up * 0.25f, CozyModelFactory.Hex("#B88B5A"), 6);
                    CozyItemDef cDef = CozyItemDB.Crop(heldDef.cropKey);
                    ShowToast($"ปลูก{cDef?.thaiName}แล้ว! รดน้ำเพื่อให้โตใน {CozyItemDB.FormatTime(cDef != null ? cDef.growSeconds : 120f)} นาที");
                }
                else if (!fromSwipe)
                {
                    ShowToast("เลือกซองเมล็ดในช่อง 1-5 ด้านล่างเพื่อปลูกผักนะ!");
                }
                return;
            }

            // 3. รดน้ำ (รองรับบัวรดน้ำสีเงิน 3x3 และบัวรดน้ำทองคำ 5x5 + เร่งโต 15%!)
            if (!pl.watered)
            {
                int canTier = (heldDef != null && CozyItemDB.IsWateringCan(heldDef.key)) ? heldDef.toolTier : 0;
                float radius = canTier == 2 ? 2.7f : (canTier == 1 ? 1.5f : 0.3f);
                int wateredCnt = 0;

                foreach (RuntimePlot other in _plots)
                {
                    if (!string.IsNullOrEmpty(other.cropKey) && other.growth < 1f &&
                        Vector2.Distance(new Vector2(pl.worldPos.x, pl.worldPos.z), new Vector2(other.worldPos.x, other.worldPos.z)) <= radius)
                    {
                        if (!other.watered)
                        {
                            other.watered = true;
                            other.soilRenderer.sharedMaterial = _wetSoilMat;
                            other.springScale = 1.32f;
                            other.springVel = 6.5f;
                            wateredCnt++;
                        }
                        if (canTier == 2)
                            other.growth = Mathf.Min(1f, other.growth + 0.15f);
                        UpdatePlotVisualScale(other);
                    }
                }

                CozySoundSynth.Instance?.PlayWater();
                Spawn3DBurst(pl.worldPos + Vector3.up * 0.4f, CozyModelFactory.Hex("#7DD3FC"), 8 + canTier * 4);
                ShowToast(wateredCnt > 1
                    ? $"รดน้ำชุ่มฉ่ำรวดเดียว {wateredCnt} แปลงด้วย{heldDef?.thaiName}!"
                    : $"รดน้ำชุ่มฉ่ำ! เหลืออีก {CozyItemDB.FormatTime(GetPlotRemainingSeconds(pl))} นาทีจะเก็บได้");
                return;
            }

            if (!fromSwipe)
            {
                float rem = GetPlotRemainingSeconds(pl);
                CozyItemDef cDef = CozyItemDB.Crop(pl.cropKey);
                ShowToast($"{cDef?.thaiName} กำลังโต ({Mathf.FloorToInt(pl.growth * 100f)}%) — อีก {CozyItemDB.FormatTime(rem)} นาที");
            }
        }

        private static float GetPlotRemainingSeconds(RuntimePlot pl)
        {
            if (string.IsNullOrEmpty(pl.cropKey) || pl.growth >= 1f) return 0f;
            CozyItemDef def = CozyItemDB.Crop(pl.cropKey);
            if (def == null) return 0f;
            float speedMul = pl.watered ? 1.0f : CozyItemDB.UnwateredSpeed;
            return ((1f - pl.growth) * def.growSeconds) / speedMul;
        }

        private void HarvestResourceNode(RuntimeResourceNode node)
        {
            if (!node.ready) return;
            string mainDrop = node.isOre ? CozyItemDB.MatStone : CozyItemDB.MatWood;
            if (_inventory.Add(mainDrop, 2) > 0)
            {
                ShowToast("กระเป๋าเต็ม! เคลียร์ช่องก่อนเก็บวัสดุนนะ");
                return;
            }
            bool gotIron = node.isOre && UnityEngine.Random.value < 0.55f;
            if (gotIron) _inventory.Add(CozyItemDB.MatIron, 1);

            node.ready = false;
            node.respawnTimer = 110f;
            if (node.root != null) node.root.gameObject.SetActive(false);

            GrantPlayerXp(node.isOre ? 9 : 7);
            CozySoundSynth.Instance?.PlayHarvest();
            Spawn3DBurst(node.pos + Vector3.up * 0.4f, CozyModelFactory.Hex(node.isOre ? "#94A3B8" : "#CA8A04"), 8);
            ShowToast(node.isOre
                ? (gotIron ? "สกัดหินแร่ x2 และได้ แร่เหล็กเงิน x1!" : "สกัดหินแร่ธรรมชาติ x2 เข้ากระเป๋าแล้ว!")
                : "เก็บไม้เนื้อดี x2 เข้ากระเป๋าแล้ว! นำไปคราฟของได้เลย");
            RefreshHUD();
        }

        private void InteractWithPond()
        {
            _twigSpringVel = 6.5f;
            if (_pondEggReady)
            {
                if (_inventory.Add(CozyItemDB.DuckEgg, 1) > 0)
                {
                    ShowToast("กระเป๋าเต็ม! ขายของก่อนมาเก็บไข่เป็ดนะ");
                    return;
                }
                _pondEggReady = false;
                _eggRespawnTimer = CozyItemDB.DuckEggSeconds / _skills.AnimalSpeedMultiplier;
                if (_goldenEggObj != null) _goldenEggObj.gameObject.SetActive(false);
                GrantPlayerXp(10);
                CozySoundSynth.Instance?.PlayHarvest();
                Spawn3DBurst(_pierPos + Vector3.up * 0.4f, CozyModelFactory.Hex("#FDE047"), 8);
                ShowToast("เก็บไข่เป็ดทองคำเข้ากระเป๋าแล้ว (+10 XP)!");
                RefreshHUD();
            }
            else
            {
                CozySoundSynth.Instance?.PlayQuack();
                foreach (RuntimeDuckling d in _ducklings)
                {
                    d.happyTimer = 3.2f;
                    d.scaleBounce = 1.38f;
                    Spawn3DBurst(d.root.position + Vector3.up * 0.35f, CozyModelFactory.Hex("#FDA4AF"), 4);
                }
                for (int i = 0; i < Mathf.Min(3, _fishes.Count); i++) _fishes[i].jumpT = 0.01f;

                if (_feedCooldown <= 0f && _eggRespawnTimer > 15f)
                {
                    _eggRespawnTimer = Mathf.Max(5f, _eggRespawnTimer - 15f);
                    _feedCooldown = 25f;
                    ShowToast($"เป็ดน้อยดีใจ! เร่งเวลาออกไข่ (เหลืออีก {CozyItemDB.FormatTime(_eggRespawnTimer)} นาที)");
                }
                else
                {
                    ShowToast($"อีก {CozyItemDB.FormatTime(_eggRespawnTimer)} นาทีเป็ดน้อยจะออกไข่ทองคำ");
                }
            }
        }

        private void InteractWithAnimal(RuntimeAnimal an)
        {
            _twigSpringVel = 6.0f;
            if (an.ready)
            {
                string itemKey = an.isCow ? CozyItemDB.Milk : CozyItemDB.ChickenEgg;
                int qty = (UnityEngine.Random.value < _skills.DoubleHarvestChance) ? 2 : 1;
                if (_inventory.Add(itemKey, qty) > 0)
                {
                    ShowToast("กระเป๋าเต็ม! ขายของก่อนมาเก็บผลผลิตสัตว์นะ");
                    return;
                }
                an.ready = false;
                float baseSec = an.isCow ? CozyItemDB.MilkSeconds : CozyItemDB.ChickenEggSeconds;
                an.timer = baseSec / _skills.AnimalSpeedMultiplier;
                if (an.readyBadge != null) an.readyBadge.SetActive(false);

                int xp = (an.isCow ? 14 : 8) * qty;
                GrantPlayerXp(xp);
                CozySoundSynth.Instance?.PlayHarvest();
                Spawn3DBurst(an.root.position + Vector3.up * 0.6f, CozyModelFactory.Hex("#FDE047"), 8);
                ShowToast(an.isCow ? $"รีดนมวัวอุ่นๆ x{qty} ใส่กระเป๋าแล้ว (+{xp} XP)!" : $"เก็บไข่ไก่สด x{qty} ใส่กระเป๋าแล้ว (+{xp} XP)!");
                RefreshHUD();
            }
            else
            {
                CozyItemStack held = _inventory.Get(_selectedHotbarSlot);
                if (held != null && held.key == CozyItemDB.AnimalFeed)
                {
                    _inventory.RemoveAt(_selectedHotbarSlot, 1);
                    an.timer = Mathf.Max(2f, an.timer - 65f);
                    GrantPlayerXp(5);
                    CozySoundSynth.Instance?.PlayHarvest();
                    Spawn3DBurst(an.root.position + Vector3.up * 0.6f, CozyModelFactory.Hex("#FACC15"), 8);
                    ShowToast($"ให้อาหารสัตว์พรีเมียม! เร่งผลผลิตเร็วขึ้น 1 นาที (เหลือ {CozyItemDB.FormatTime(an.timer)})");
                }
                else
                {
                    an.timer = Mathf.Max(5f, an.timer - 10f);
                    CozySoundSynth.Instance?.PlayPop();
                    Spawn3DBurst(an.root.position + Vector3.up * 0.6f, CozyModelFactory.Hex("#FDA4AF"), 5);
                    ShowToast($"ลูบหัว{(an.isCow ? "แม่วัว" : "แม่ไก่")}อารมณ์ดี! (เหลืออีก {CozyItemDB.FormatTime(an.timer)} นาที)");
                }
            }
        }

        private void InteractWithNPC(RuntimeNPC npc)
        {
            _twigSpringVel = 5.5f;
            if (npc.role == "chef")
            {
                _restaurantBounce = 1.15f;
                if (_coins < 2 && CountAnySeeds() == 0 && CountSellableProduce(out _) == 0)
                    _inventory.Add("seed_herb", 3);
            }

            if (npc.role == "fisherman")
                _ui?.OpenFishermanModal();
            else
                _ui?.OpenNpcServiceModal(npc.role, npc.title, npc.greeting);
        }

        private void TryDigNewPlot(Vector3 pos, int hoeTier)
        {
            if (_plots.Count >= _skills.MaxTotalPlots)
            {
                ShowToast($"ขุดแปลงผักเต็มโควตา ({_skills.MaxTotalPlots} แปลง) แล้ว! อัป 'สกิลเกษตรกรมือทอง' เพื่อขุดเพิ่มนะ");
                return;
            }

            foreach (RuntimePlot pl in _plots)
            {
                if (Vector2.Distance(new Vector2(pos.x, pos.z), new Vector2(pl.worldPos.x, pl.worldPos.z)) < 1.05f)
                {
                    ShowToast("ตรงนี้มีแปลงผักอยู่แล้ว ขุดห่างออกไปอีกนิดนะ!");
                    return;
                }
            }

            RuntimePlot rp = CreateSoilPlotObject(_plots.Count, pos, true);
            rp.springScale = 0.5f;
            rp.springVel = 9f;
            if (hoeTier >= 2)
            {
                rp.watered = true;
                rp.soilRenderer.sharedMaterial = _wetSoilMat;
            }
            _plots.Add(rp);

            string bonusMsg = "";
            if (hoeTier >= 1 && UnityEngine.Random.value < 0.45f)
            {
                string ore = (hoeTier >= 2 && UnityEngine.Random.value < 0.5f) ? CozyItemDB.MatIron : CozyItemDB.MatStone;
                _inventory.Add(ore, 1);
                bonusMsg = $" + ขุดเจอ {CozyItemDB.Get(ore)?.thaiName}!";
            }

            GrantPlayerXp(4);
            _twigSpringVel = 6.5f;
            CozySoundSynth.Instance?.PlayPop();
            Spawn3DBurst(pos + Vector3.up * 0.2f, CozyModelFactory.Hex("#B88B5A"), 8);
            ShowToast($"ขุดแปลงผักใหม่สำเร็จ ({_plots.Count}/{_skills.MaxTotalPlots}){bonusMsg}");
            SaveOfflineProgress();
        }

        private void StartFishing(bool isSea, int rodTier)
        {
            if (_isFishing) return;
            _isFishing = true;
            _fishingSea = isSea;
            _fishingRodTier = rodTier;
            _fishingTimer = rodTier == 2 ? 1.0f : (rodTier == 1 ? 1.4f : 2.1f);
            CozySoundSynth.Instance?.PlayWater();

            Vector3 bobPos = _twigRoot.position + (isSea ? Vector3.back * 1.45f : (_twigRoot.position.x < 11f ? Vector3.right : Vector3.left) * 1.45f);
            bobPos.y = 0.14f;
            if (_fishingBobber != null) Destroy(_fishingBobber);
            _fishingBobber = CozyModelFactory.CreatePart("FishingBobber", worldContainer, PrimitiveType.Sphere, bobPos, Vector3.one * 0.22f, CozyModelFactory.Hex("#EF4444"), Vector3.zero, 0.01f);
            ShowToast(isSea ? "เหวี่ยงเบ็ดตกปลาทะเล... รอปลากินเบ็ด!" : "เหวี่ยงเบ็ดตกปลาน้ำจืดที่แม่น้ำ... รอปลากินเบ็ด!");
        }

        private int CountAnySeeds()
        {
            int total = 0;
            foreach (CozyItemStack s in _inventory.slots)
            {
                if (s.IsEmpty) continue;
                CozyItemDef d = CozyItemDB.Get(s.key);
                if (d != null && d.kind == CozyItemKind.Seed) total += s.count;
            }
            return total;
        }

        public int CountSellableProduce(out int totalValue, bool fishermanBonus = false)
        {
            int count = 0;
            float sum = 0f;
            float mult = _skills.GetSellPriceMultiplier(HomeBeautyScore);
            foreach (CozyItemStack s in _inventory.slots)
            {
                if (s.IsEmpty) continue;
                CozyItemDef d = CozyItemDB.Get(s.key);
                if (d != null && d.kind == CozyItemKind.Produce)
                {
                    count += s.count;
                    float fishExtra = (fishermanBonus && CozyItemDB.IsFish(s.key)) ? 1.15f : 1.0f;
                    sum += s.count * d.sellPrice * mult * fishExtra;
                }
            }
            totalValue = Mathf.RoundToInt(sum);
            return count;
        }

        public void SellAllProduceFromInventory(bool fishermanBonus = false)
        {
            int soldCount = CountSellableProduce(out int earned, fishermanBonus);
            if (soldCount <= 0)
            {
                CozySoundSynth.Instance?.PlayPop();
                ShowToast("ยังไม่มีผลผลิตหรือปลาในกระเป๋าให้ขายเลยจ้า");
                return;
            }

            for (int i = 0; i < CozyInventory.Total; i++)
            {
                CozyItemStack s = _inventory.slots[i];
                if (s.IsEmpty) continue;
                CozyItemDef d = CozyItemDB.Get(s.key);
                if (d != null && d.kind == CozyItemKind.Produce)
                    s.Clear();
            }

            _coins += earned;
            int xpEarned = Mathf.Max(5, earned / 5); // ขายของได้ XP ตามมูลค่าการค้า
            GrantPlayerXp(xpEarned);
            _inventory.NotifyChanged();
            _restaurantBounce = 1.18f;
            CozySoundSynth.Instance?.PlayCoin();
            Spawn3DBurst(PlayerPosition + Vector3.up * 0.8f, CozyModelFactory.Hex("#FBBF24"), 14);
            ShowToast($"ขายผลผลิต {soldCount} ชิ้น รับ +{earned} เหรียญ และ +{xpEarned} XP!");
            RefreshHUD();
            SaveOfflineProgress();
        }

        public void BuySeed(string cropKey, int amount)
        {
            CozyItemDef seedDef = CozyItemDB.Get("seed_" + cropKey);
            if (seedDef == null || amount <= 0) return;

            int cost = seedDef.buyPrice * amount;
            if (_coins < cost)
            {
                CozySoundSynth.Instance?.PlayPop();
                ShowToast($"เหรียญไม่พอ! ต้องใช้ {cost} เหรียญ");
                return;
            }

            int leftover = _inventory.Add(seedDef.key, amount);
            int bought = amount - leftover;
            if (bought <= 0)
            {
                ShowToast("กระเป๋าเต็ม! จัดระเบียบกระเป๋าก่อนซื้อเพิ่มนะ");
                return;
            }

            _coins -= bought * seedDef.buyPrice;
            CozySoundSynth.Instance?.PlayCoin();
            ShowToast($"ซื้อ {seedDef.thaiName} x{bought} ใส่กระเป๋าเรียบร้อย!");
            RefreshHUD();
            SaveOfflineProgress();
        }

        public void TradeFishForItem(string fishKey, int fishCost, string rewardKey, int rewardCount)
        {
            if (!_inventory.ConsumeKey(fishKey, fishCost))
            {
                CozySoundSynth.Instance?.PlayPop();
                ShowToast($"ปลาไม่พอแลก! ต้องใช้ {CozyItemDB.Get(fishKey)?.thaiName} x{fishCost}");
                return;
            }
            _inventory.Add(rewardKey, rewardCount);
            GrantPlayerXp(22);
            CozySoundSynth.Instance?.PlayHarvest();
            ShowToast($"แลกสำเร็จ! ได้รับ {CozyItemDB.Get(rewardKey)?.thaiName} x{rewardCount} (+22 XP)");
            RefreshHUD();
            SaveOfflineProgress();
        }

        // ====================================================================
        // ลูปอัปเดตเฟรมต่อเฟรม
        // ====================================================================
        private void Update()
        {
            float dt = Mathf.Min(0.05f, Time.deltaTime);
            if (_feedCooldown > 0f) _feedCooldown -= dt;
            if (_speedBuffTimer > 0f) _speedBuffTimer -= dt;
            if (_civicRewardCooldown > 0f) _civicRewardCooldown -= dt;

            UpdateCamera3D(dt);
            HandleKeyboardShortcuts(out Vector2 kbMove, out bool spaceAction);
            if (spaceAction && (_ui == null || !_ui.IsAnyModalOpen))
                TriggerNearestContextAction();

            UpdatePlayerMovementAndAnimation(dt, kbMove);
            UpdateCrops(dt);
            UpdatePondLife(dt);
            UpdateAnimalsFishingAndResources(dt);
            UpdateEnvironmentAndParticles(dt);
            UpdateActionButtonLabel();

            _autoSaveTimer -= dt;
            if (_autoSaveTimer <= 0f)
            {
                _autoSaveTimer = 10f;
                SaveOfflineProgress();
            }
        }

        private void UpdateCamera3D(float dt)
        {
            if (mainCamera == null) return;
            if (_twigRoot != null)
            {
                Vector3 targetPivot = new Vector3(_twigRoot.position.x, 0.2f, _twigRoot.position.z - 0.35f);
                _camPivot = Vector3.Lerp(_camPivot, targetPivot, Mathf.Clamp01(dt * 5.0f));
            }
            _camYaw = Mathf.Lerp(_camYaw, _targetCamYaw, Mathf.Clamp01(dt * 8f));
            Quaternion rot = Quaternion.Euler(46f, _camYaw, 0f);
            Vector3 offset = rot * new Vector3(0f, 0f, -15.4f);
            mainCamera.transform.position = _camPivot + offset;
            mainCamera.transform.LookAt(_camPivot);
        }

        private void UpdateAnimalsFishingAndResources(float dt)
        {
            foreach (RuntimeAnimal an in _animals)
            {
                if (!an.ready && an.timer > 0f)
                {
                    an.timer -= dt;
                    if (an.timer <= 0f)
                    {
                        an.timer = 0f;
                        an.ready = true;
                        if (an.readyBadge != null) an.readyBadge.SetActive(true);
                    }
                }
                if (an.readyBadge != null && an.ready)
                    an.readyBadge.transform.localPosition = new Vector3(0f, (an.isCow ? 1.45f : 0.95f) + Mathf.Sin(Time.time * 5f) * 0.08f, 0f);

                an.angle += dt * (an.isCow ? 0.35f : 0.85f);
                Vector3 offset = new Vector3(Mathf.Cos(an.angle) * 0.32f, 0f, Mathf.Sin(an.angle) * 0.22f);
                if (an.root != null)
                {
                    an.root.localPosition = an.homePos + offset;
                    an.root.localEulerAngles = new Vector3(0f, -an.angle * Mathf.Rad2Deg, 0f);
                }
            }

            foreach (RuntimeResourceNode node in _resourceNodes)
            {
                if (!node.ready)
                {
                    node.respawnTimer -= dt;
                    if (node.respawnTimer <= 0f)
                    {
                        node.ready = true;
                        if (node.root != null) node.root.gameObject.SetActive(true);
                    }
                }
            }

            foreach (RuntimePlacedDecor d in _placedDecors)
            {
                if (d.windmillBlades != null)
                    d.windmillBlades.Rotate(0f, 0f, 65f * dt);
            }

            if (_isFishing)
            {
                _fishingTimer -= dt;
                if (_fishingBobber != null)
                {
                    Vector3 p = _fishingBobber.transform.position;
                    p.y = 0.14f + Mathf.Sin(Time.time * 8f) * 0.05f;
                    _fishingBobber.transform.position = p;
                }
                if (_fishingTimer <= 0f)
                {
                    _isFishing = false;
                    if (_fishingBobber != null) { Destroy(_fishingBobber); _fishingBobber = null; }
                    List<string> pool = _fishingSea ? CozyItemDB.SeaFishOrder : CozyItemDB.FreshFishOrder;

                    // สกิลนักตกปลา & เบ็ดเงิน/ทองเพิ่มโอกาสได้ปลาตัวท้ายๆ ที่ราคาแพง
                    int minIdx = (_fishingRodTier >= 1 || _skills.merchantLv >= 3) ? UnityEngine.Random.Range(0, 2) : 0;
                    string caughtKey = pool[UnityEngine.Random.Range(minIdx, pool.Count)];
                    int fishQty = (_fishingRodTier == 2 && UnityEngine.Random.value < 0.40f) ? 2 : 1;

                    if (_inventory.Add(caughtKey, fishQty) > 0)
                    {
                        ShowToast("กระเป๋าเต็ม! ขายปลาก่อนมาตกเพิ่มนะ");
                    }
                    else
                    {
                        bool bonusPearl = _fishingSea && (_fishingRodTier >= 2 || UnityEngine.Random.value < 0.16f + _skills.merchantLv * 0.02f);
                        if (bonusPearl) _inventory.Add(CozyItemDB.MatPearl, 1);

                        CozyItemDef fishDef = CozyItemDB.Get(caughtKey);
                        int xp = (12 + (fishDef != null ? fishDef.sellPrice / 5 : 5)) * fishQty;
                        GrantPlayerXp(xp);
                        CozySoundSynth.Instance?.PlayHarvest();
                        ShowToast(bonusPearl
                            ? $"สุดยอด! ตกได้ \"{fishDef?.thaiName}\" x{fishQty} แถมงมเจอ \"ไข่มุกทะเล\" (+{xp} XP)!"
                            : $"เย้! ตกได้ \"{fishDef?.thaiName}\" x{fishQty} ({(_fishingSea ? "ปลาทะเล" : "ปลาน้ำจืด")}) (+{xp} XP)");
                        RefreshHUD();
                    }
                }
            }
        }

        private void HandleKeyboardShortcuts(out Vector2 kbMove, out bool spacePressed)
        {
            kbMove = Vector2.zero;
            spacePressed = false;

#if ENABLE_INPUT_SYSTEM
            Keyboard kb = Keyboard.current;
            if (kb != null)
            {
                if (kb.wKey.isPressed || kb.upArrowKey.isPressed) kbMove.y += 1f;
                if (kb.sKey.isPressed || kb.downArrowKey.isPressed) kbMove.y -= 1f;
                if (kb.aKey.isPressed || kb.leftArrowKey.isPressed) kbMove.x -= 1f;
                if (kb.dKey.isPressed || kb.rightArrowKey.isPressed) kbMove.x += 1f;
                spacePressed = kb.spaceKey.wasPressedThisFrame;

                if (kb.digit1Key.wasPressedThisFrame) SelectHotbarSlot(0);
                if (kb.digit2Key.wasPressedThisFrame) SelectHotbarSlot(1);
                if (kb.digit3Key.wasPressedThisFrame) SelectHotbarSlot(2);
                if (kb.digit4Key.wasPressedThisFrame) SelectHotbarSlot(3);
                if (kb.digit5Key.wasPressedThisFrame) SelectHotbarSlot(4);
                if (kb.bKey.wasPressedThisFrame || kb.eKey.wasPressedThisFrame) _ui?.ToggleBagModal();
            }
#elif ENABLE_LEGACY_INPUT_MANAGER
            if (Input.GetKey(KeyCode.W) || Input.GetKey(KeyCode.UpArrow)) kbMove.y += 1f;
            if (Input.GetKey(KeyCode.S) || Input.GetKey(KeyCode.DownArrow)) kbMove.y -= 1f;
            if (Input.GetKey(KeyCode.A) || Input.GetKey(KeyCode.LeftArrow)) kbMove.x -= 1f;
            if (Input.GetKey(KeyCode.D) || Input.GetKey(KeyCode.RightArrow)) kbMove.x += 1f;
            spacePressed = Input.GetKeyDown(KeyCode.Space);

            if (Input.GetKeyDown(KeyCode.Alpha1)) SelectHotbarSlot(0);
            if (Input.GetKeyDown(KeyCode.Alpha2)) SelectHotbarSlot(1);
            if (Input.GetKeyDown(KeyCode.Alpha3)) SelectHotbarSlot(2);
            if (Input.GetKeyDown(KeyCode.Alpha4)) SelectHotbarSlot(3);
            if (Input.GetKeyDown(KeyCode.Alpha5)) SelectHotbarSlot(4);
            if (Input.GetKeyDown(KeyCode.B) || Input.GetKeyDown(KeyCode.E)) _ui?.ToggleBagModal();
#endif
            kbMove = Vector2.ClampMagnitude(kbMove, 1f);
        }

        private void UpdatePlayerMovementAndAnimation(float dt, Vector2 kbIn)
        {
            if (_twigRoot == null) return;

            bool modalOpen = _ui != null && _ui.IsAnyModalOpen;
            bool joyAllowed = CozySettings.ControlMode != CozyControlMode.Tap;
            Vector2 joyIn = (!modalOpen && joyAllowed && joystick != null && joystick.IsDragging) ? joystick.InputVector : Vector2.zero;
            if (joyIn.sqrMagnitude <= 0.001f && !modalOpen)
                joyIn = kbIn;

            float speed = _speedBuffTimer > 0f ? 5.8f : 4.35f;
            bool isMoving = false;

            if (joyIn.sqrMagnitude > 0.01f)
            {
                _moveTarget = null;
                _moveWaypoints.Clear();
                _pendingArrivalAction = null;

                Quaternion camRotY = Quaternion.Euler(0f, _camYaw, 0f);
                Vector3 moveDir = camRotY * new Vector3(joyIn.x, 0f, joyIn.y);

                Vector3 nextX = _twigRoot.position + new Vector3(moveDir.x * speed * dt, 0f, 0f);
                if (!IsPositionBlocked(nextX))
                {
                    _twigRoot.position = new Vector3(Mathf.Clamp(nextX.x, -19.2f, 29.8f), 0f, _twigRoot.position.z);
                }
                else if (Mathf.Abs(nextX.x - 11.0f) < 1.8f && Mathf.Abs(_twigRoot.position.z) < 4.2f)
                {
                    // ระบบช่วยสไลด์เข้าปากสะพานอัตโนมัติเวลาดันจอยเฉียงใกล้สะพาน
                    float slideZ = Mathf.MoveTowards(_twigRoot.position.z, 0f, speed * dt);
                    _twigRoot.position = new Vector3(_twigRoot.position.x, 0f, slideZ);
                }

                Vector3 nextZ = _twigRoot.position + new Vector3(0f, 0f, moveDir.z * speed * dt);
                if (!IsPositionBlocked(nextZ))
                    _twigRoot.position = new Vector3(_twigRoot.position.x, 0f, Mathf.Clamp(nextZ.z, -11.9f, 5.5f));

                // ยกความสูงเท้าเล็กน้อยเมื่อเดินอยู่บนพื้นไม้ของสะพานหรือในบ้าน
                float floorY = IsOnAnyBridge(_twigRoot.position) ? 0.18f : 0f;
                _twigRoot.position = new Vector3(_twigRoot.position.x, floorY, _twigRoot.position.z);

                if (moveDir.sqrMagnitude > 0.001f)
                    _twigRoot.rotation = Quaternion.Slerp(_twigRoot.rotation, Quaternion.LookRotation(moveDir.normalized), dt * 14f);

                _walkPhase += dt * 14f * Mathf.Clamp01(joyIn.magnitude);
                isMoving = true;
            }
            else if (!modalOpen && _moveTarget.HasValue)
            {
                Vector3 target = _moveTarget.Value;
                Vector3 diff = new Vector3(target.x - _twigRoot.position.x, 0f, target.z - _twigRoot.position.z);
                float dist = diff.magnitude;
                if (dist < 0.24f)
                {
                    if (_moveWaypoints.Count > 0)
                    {
                        _moveTarget = _moveWaypoints.Dequeue();
                    }
                    else
                    {
                        _moveTarget = null;
                        Action act = _pendingArrivalAction;
                        _pendingArrivalAction = null;
                        act?.Invoke();
                    }
                }
                else
                {
                    Vector3 dir = diff / dist;
                    Vector3 candidate = _twigRoot.position + dir * (speed * dt);
                    if (!IsPositionBlocked(candidate))
                    {
                        float floorY = IsOnAnyBridge(candidate) ? 0.18f : 0f;
                        _twigRoot.position = new Vector3(candidate.x, floorY, candidate.z);
                    }
                    else
                    {
                        // หากติดขอบสิ่งกีดขวาง ให้ลองเลื่อนแยกแกน X / Z ก่อนหยุด
                        Vector3 tryX = new Vector3(candidate.x, _twigRoot.position.y, _twigRoot.position.z);
                        Vector3 tryZ = new Vector3(_twigRoot.position.x, _twigRoot.position.y, candidate.z);
                        if (!IsPositionBlocked(tryX) && Mathf.Abs(dir.x) > 0.15f) _twigRoot.position = tryX;
                        else if (!IsPositionBlocked(tryZ) && Mathf.Abs(dir.z) > 0.15f) _twigRoot.position = tryZ;
                        else
                        {
                            _moveWaypoints.Clear();
                            _moveTarget = null;
                            Action act = _pendingArrivalAction;
                            _pendingArrivalAction = null;
                            if (dist < 2.5f) act?.Invoke();
                        }
                    }
                    _twigRoot.rotation = Quaternion.Slerp(_twigRoot.rotation, Quaternion.LookRotation(dir), dt * 14f);
                    _walkPhase += dt * 14f;
                    isMoving = true;
                }
            }
            else
            {
                _walkPhase = Mathf.Lerp(_walkPhase, 0f, dt * 8f);
            }

            _twigSpring += _twigSpringVel * dt;
            _twigSpringVel -= _twigSpring * 40f * dt;
            _twigSpringVel *= Mathf.Pow(0.08f, dt);

            if (_twigVisual != null)
            {
                float walkBob = isMoving ? Mathf.Abs(Mathf.Sin(_walkPhase)) * 0.14f : 0f;
                float sy = 1f + _twigSpring * 0.22f;
                float sxz = 1f - _twigSpring * 0.12f;
                _twigVisual.localPosition = new Vector3(0f, walkBob, 0f);
                _twigVisual.localScale = new Vector3(sxz, sy, sxz);
            }

            bool holdingItem = _heldItem3DObj != null;
            _armRaiseBlend = Mathf.MoveTowards(_armRaiseBlend, holdingItem ? 1f : 0f, dt * 7.5f);

            float swing = isMoving ? Mathf.Sin(_walkPhase) * 34f : 0f;
            float holdWiggle = isMoving ? Mathf.Sin(_walkPhase) * 8f : Mathf.Sin(Time.time * 3.6f) * 3.5f;

            Quaternion walkRotL = Quaternion.Euler(swing, 0f, 0f);
            Quaternion walkRotR = Quaternion.Euler(-swing, 0f, 0f);
            Quaternion holdRotL = Quaternion.Euler(-154f + holdWiggle, 0f, 16f);
            Quaternion holdRotR = Quaternion.Euler(-154f - holdWiggle, 0f, -16f);

            if (_twigArmL != null) _twigArmL.localRotation = Quaternion.Slerp(walkRotL, holdRotL, _armRaiseBlend);
            if (_twigArmR != null) _twigArmR.localRotation = Quaternion.Slerp(walkRotR, holdRotR, _armRaiseBlend);

            if (_twigFootL != null) _twigFootL.localPosition = new Vector3(-0.15f, 0.14f + Mathf.Max(0f, Mathf.Sin(_walkPhase) * 0.08f), Mathf.Sin(_walkPhase) * 0.10f);
            if (_twigFootR != null) _twigFootR.localPosition = new Vector3(0.15f, 0.14f + Mathf.Max(0f, -Mathf.Sin(_walkPhase) * 0.08f), -Mathf.Sin(_walkPhase) * 0.10f);

            if (_heldItem3DObj != null && _twigHeldSocket != null)
            {
                _holdPopScale += _holdPopVel * dt;
                _holdPopVel += (1f - _holdPopScale) * 52f * dt;
                _holdPopVel *= Mathf.Pow(0.05f, dt);

                float floatY = 1.66f + Mathf.Sin(Time.time * 4.2f) * 0.055f;
                _twigHeldSocket.localPosition = new Vector3(0f, floatY, 0.06f);
                _heldItem3DObj.transform.localScale = Vector3.one * Mathf.Max(0.05f, _holdPopScale);
                _heldItem3DObj.transform.localEulerAngles = new Vector3(0f, Time.time * 52f, Mathf.Sin(Time.time * 3.2f) * 6f);
            }
        }

        private void UpdateCrops(float dt)
        {
            foreach (RuntimePlot pl in _plots)
            {
                if (!string.IsNullOrEmpty(pl.cropKey) && pl.growth < 1f)
                {
                    CozyItemDef def = CozyItemDB.Crop(pl.cropKey);
                    float growSec = def != null ? def.growSeconds : 120f;
                    float speedMul = pl.watered ? 1.0f : CozyItemDB.UnwateredSpeed;
                    float prev = pl.growth;
                    pl.growth = Mathf.Min(1f, pl.growth + (speedMul / growSec) * dt);
                    if (prev < 1f && pl.growth >= 1f)
                    {
                        pl.springScale = 1.45f;
                        pl.springVel = 7.5f;
                        CozySoundSynth.Instance?.PlayPop();
                    }
                }

                pl.springScale += pl.springVel * dt;
                pl.springVel += (1f - pl.springScale) * 42f * dt;
                pl.springVel *= Mathf.Pow(0.06f, dt);

                if (pl.activeVisual != null)
                    UpdatePlotVisualScale(pl);
            }
        }

        private void UpdatePondLife(float dt)
        {
            if (!_pondEggReady && _eggRespawnTimer > 0f)
            {
                _eggRespawnTimer -= dt;
                if (_eggRespawnTimer <= 0f)
                {
                    _eggRespawnTimer = 0f;
                    _pondEggReady = true;
                    if (_goldenEggObj != null) _goldenEggObj.gameObject.SetActive(true);
                    CozySoundSynth.Instance?.PlayPop();
                    ShowToast("เป็ดน้อยออกไข่ทองคำฟองใหม่บนสะพานไม้แล้ว!");
                }
            }

            if (_goldenEggObj != null && _pondEggReady)
                _goldenEggObj.position = _pierPos + new Vector3(0f, 0.44f + Mathf.Abs(Mathf.Sin(Time.time * 5f)) * 0.14f, 0f);

            foreach (RuntimeDuckling d in _ducklings)
            {
                if (d.happyTimer > 0f) d.happyTimer -= dt;
                d.scaleBounce = Mathf.Lerp(d.scaleBounce, 1f, dt * 8f);
                float sp = d.happyTimer > 0f ? d.speed * 1.8f : d.speed;
                Vector3 dir = new Vector3(Mathf.Cos(d.angle), 0f, Mathf.Sin(d.angle));
                Vector3 next = d.root.position + dir * (sp * dt);

                Vector2 ell = new Vector2((next.x - _pondCenter.x) / (PondRx * 0.72f), (next.z - _pondCenter.z) / (PondRz * 0.68f));
                if (ell.magnitude > 1f)
                    d.angle = Mathf.Atan2(_pondCenter.z - d.root.position.z, _pondCenter.x - d.root.position.x) + UnityEngine.Random.Range(-0.4f, 0.4f);
                else
                {
                    float bob = 0.12f + Mathf.Sin(Time.time * 4.2f + d.bobOffset) * 0.04f + (d.happyTimer > 0f ? Mathf.Abs(Mathf.Sin(Time.time * 14f)) * 0.2f : 0f);
                    d.root.position = new Vector3(next.x, bob, next.z);
                    d.angle += UnityEngine.Random.Range(-0.8f, 0.8f) * dt;
                }

                d.root.rotation = Quaternion.Slerp(d.root.rotation, Quaternion.LookRotation(new Vector3(Mathf.Cos(d.angle), 0f, Mathf.Sin(d.angle))), dt * 8f);
                d.root.localScale = Vector3.one * d.scaleBounce;
            }

            foreach (RuntimeFish f in _fishes)
            {
                float yPos = 0.07f;
                if (f.jumpT > 0f)
                {
                    f.jumpT += dt * 1.85f;
                    if (f.jumpT >= 1f) f.jumpT = 0f;
                    else yPos = 0.07f + Mathf.Sin(f.jumpT * Mathf.PI) * 0.85f;
                }

                Vector3 dir = new Vector3(Mathf.Cos(f.angle), 0f, Mathf.Sin(f.angle));
                Vector3 next = f.root.position + dir * (f.speed * dt);
                Vector2 ell = new Vector2((next.x - _pondCenter.x) / (PondRx * 0.76f), (next.z - _pondCenter.z) / (PondRz * 0.72f));
                if (ell.magnitude > 1f)
                    f.angle = Mathf.Atan2(_pondCenter.z - f.root.position.z, _pondCenter.x - f.root.position.x) + UnityEngine.Random.Range(-0.35f, 0.35f);
                else
                {
                    f.root.position = new Vector3(next.x, yPos, next.z);
                    f.angle += Mathf.Sin(Time.time * 2f + f.speed * 4f) * 0.8f * dt;
                }
                f.root.rotation = Quaternion.LookRotation(new Vector3(Mathf.Cos(f.angle), f.jumpT > 0f ? Mathf.Cos(f.jumpT * Mathf.PI) * 0.6f : 0f, Mathf.Sin(f.angle)));
            }
        }

        private void UpdateEnvironmentAndParticles(float dt)
        {
            if (_restaurantRoot != null)
            {
                _restaurantBounce = Mathf.Lerp(_restaurantBounce, 1f, dt * 10f);
                _restaurantRoot.localScale = new Vector3(1f, _restaurantBounce, 1f);

                _chimneyTimer -= dt;
                if (_chimneyTimer <= 0f)
                {
                    _chimneyTimer = 0.85f;
                    Spawn3DBurst(_restaurantPos + new Vector3(-1.35f, 3.7f, -0.45f), Color.white, 1, false, 0.24f, 1.5f);
                }
            }

            for (int i = 0; i < _swayingTrees.Count; i++)
            {
                Transform tr = _swayingTrees[i];
                if (tr != null)
                    tr.localEulerAngles = new Vector3(Mathf.Sin(Time.time * 1.6f + i) * 1.8f, 0f, Mathf.Cos(Time.time * 1.4f + i) * 1.8f);
            }

            for (int i = _particles.Count - 1; i >= 0; i--)
            {
                FloatingParticle3D p = _particles[i];
                p.life -= dt;
                if (p.life <= 0f || p.transform == null)
                {
                    if (p.transform != null) Destroy(p.transform.gameObject);
                    _particles.RemoveAt(i);
                    continue;
                }
                p.transform.position += p.velocity * dt;
                if (p.affectedByGravity)
                {
                    p.velocity += Vector3.down * (7.5f * dt);
                    if (p.transform.position.y < 0.08f)
                    {
                        p.transform.position = new Vector3(p.transform.position.x, 0.08f, p.transform.position.z);
                        p.velocity = new Vector3(p.velocity.x * 0.6f, -p.velocity.y * 0.35f, p.velocity.z * 0.6f);
                    }
                }
                else
                {
                    p.transform.localScale += Vector3.one * (0.18f * dt);
                }
            }
        }

        private void Spawn3DBurst(Vector3 origin, Color color, int count, bool gravity = true, float radius = 0.14f, float life = 0.65f)
        {
            for (int i = 0; i < count; i++)
            {
                float ang = (i / (float)count) * Mathf.PI * 2f + UnityEngine.Random.Range(-0.3f, 0.3f);
                float sp = UnityEngine.Random.Range(0.9f, 2.1f);
                Vector3 vel = gravity
                    ? new Vector3(Mathf.Cos(ang) * sp, UnityEngine.Random.Range(1.8f, 3.2f), Mathf.Sin(ang) * sp)
                    : new Vector3(UnityEngine.Random.Range(-0.15f, 0.25f), 0.75f, UnityEngine.Random.Range(-0.15f, 0.15f));

                GameObject ball = CozyModelFactory.CreatePart("Burst3D", worldContainer, PrimitiveType.Sphere, origin, Vector3.one * radius, color, Vector3.zero, gravity ? 0.008f : 0f);
                _particles.Add(new FloatingParticle3D { transform = ball.transform, velocity = vel, life = life, affectedByGravity = gravity });
            }
        }

        private static bool IsOnAnyBridge(Vector3 pos)
        {
            if (pos.x >= 9.3f && pos.x <= 12.7f)
            {
                if (pos.z >= -1.72f && pos.z <= 1.72f) return true;   // สะพานหลักหมู่บ้าน
                if (pos.z >= -9.15f && pos.z <= -7.15f) return true;  // สะพานไม้ริมหาด
            }
            return false;
        }

        private static bool IsOnSeaPier(Vector3 pos)
        {
            return pos.x >= 10.0f && pos.x <= 12.0f && pos.z >= -12.1f && pos.z <= -9.5f;
        }

        private bool IsPositionBlocked(Vector3 pos)
        {
            // สะพานไม้และท่าเรือเดินผ่านได้ 100%!
            if (IsOnAnyBridge(pos) || IsOnSeaPier(pos)) return false;

            // บ่อน้ำเป็ดน้อย
            Vector2 pondNorm = new Vector2((pos.x - _pondCenter.x) / (PondRx * 0.92f), (pos.z - _pondCenter.z) / (PondRz * 0.92f));
            if (pondNorm.magnitude < 1f) return true;

            // ตัวตึกร้านอาหาร Text Restaurant
            if (pos.x > 2.55f && pos.x < 6.55f && pos.z > 1.95f && pos.z < 4.45f) return true;

            // ผนังด้านหลังของบ้านเรา (แต่เดินเข้าพื้นไม้ในห้องบ้าน z: 1.7..5.3 ได้อิสระ!)
            if (pos.x > -15.8f && pos.x < -9.8f && pos.z > 5.35f) return true;

            // กำแพงภูเขาหินด้านบนสุด
            if (pos.z > 5.65f) return true;

            // แม่น้ำน้ำจืด (x: 9.75..12.25) — ถ้าไม่ได้อยู่บนสะพานจะเดินลุยน้ำไม่ได้
            if (pos.x > 9.75f && pos.x < 12.25f && pos.z > -9.8f)
                return true;

            // น้ำทะเลลึก (z < -9.95) — ถ้าไม่ได้อยู่บนท่าเรือไม้
            if (pos.z < -9.95f)
                return true;

            return false;
        }

        private void UpdateActionButtonLabel()
        {
            Text label = _ui != null ? _ui.actionBtnText : actionBtnText;
            if (label == null || _twigRoot == null) return;

            foreach (RuntimeNPC npc in _npcs)
            {
                if (Vector3.Distance(_twigRoot.position, npc.pos) < 2.35f)
                {
                    label.text = "พูดคุย";
                    return;
                }
            }

            foreach (RuntimeAnimal an in _animals)
            {
                if (Vector3.Distance(_twigRoot.position, an.root.position) < 2.15f)
                {
                    label.text = an.ready ? (an.isCow ? "รีดนมวัว!" : "เก็บไข่ไก่!") : "ดูแลสัตว์";
                    return;
                }
            }

            float dPond = Vector3.Distance(_twigRoot.position, _pierPos);
            RuntimePlot nearestPlot = null;
            float bestPlotD = 1.95f;
            foreach (RuntimePlot pl in _plots)
            {
                float d = Vector3.Distance(_twigRoot.position, pl.worldPos);
                if (d < bestPlotD) { bestPlotD = d; nearestPlot = pl; }
            }

            if (dPond < bestPlotD && dPond < 2.15f)
                label.text = _pondEggReady ? "เก็บไข่เป็ด" : $"ไข่ {CozyItemDB.FormatTime(_eggRespawnTimer)}";
            else if (nearestPlot != null)
            {
                if (string.IsNullOrEmpty(nearestPlot.cropKey)) label.text = "ปลูกผัก";
                else if (nearestPlot.growth >= 1f) label.text = "เก็บเกี่ยว!";
                else if (!nearestPlot.watered) label.text = "รดน้ำ";
                else label.text = CozyItemDB.FormatTime(GetPlotRemainingSeconds(nearestPlot));
            }
            else
            {
                CozyItemStack held = _inventory.Get(_selectedHotbarSlot);
                if (held != null && CozyItemDB.IsFishingRod(held.key) && (_twigRoot.position.z < -8.6f || Mathf.Abs(_twigRoot.position.x - 11.0f) < 3.0f))
                    label.text = "ตกปลา!";
                else
                    label.text = "ทำฟาร์ม";
            }
        }

        private void RefreshHUD()
        {
            if (_ui != null)
            {
                if (_ui.coinText != null) _ui.coinText.text = _coins.ToString("N0");
                if (_ui.beautyHudText != null) _ui.beautyHudText.text = $"บ้านสวย +{HomeBeautyScore}";

                int nextXp = CozySkillProgression.XpForNextLevel(_skills.level);
                if (_ui.levelXpText != null) _ui.levelXpText.text = $"Lv.{_skills.level} ({_skills.xp} / {nextXp} XP)";
                if (_ui.xpFillImage != null) _ui.xpFillImage.fillAmount = Mathf.Clamp01((float)_skills.xp / Mathf.Max(1, nextXp));
                if (_ui.skillBadgeText != null) _ui.skillBadgeText.text = _skills.skillPoints > 0 ? $"+{_skills.skillPoints}" : "";

                _ui.RefreshAllSlots();
            }
        }

        public void ShowToast(string msg)
        {
            if (_ui != null && _ui.toastText != null) _ui.toastText.text = msg;
            else if (toastText != null) toastText.text = msg;
        }

        // ====================================================================
        // ระบบเซฟและโหลดข้อมูลออฟไลน์ครบวงจร (v3)
        // ====================================================================
        private void SaveOfflineProgress()
        {
            CozyFarmSaveData data = new CozyFarmSaveData
            {
                coins = _coins,
                selectedHotbarSlot = _selectedHotbarSlot,
                pondEggReady = _pondEggReady,
                eggRemainingSeconds = _eggRespawnTimer,
                skills = _skills,
                chickenCount = ChickenCount,
                cowCount = CowCount,
                houseWallTheme = _houseWallTheme,
                houseRoofTheme = _houseRoofTheme,
                unlockedFashions = new List<string>(_unlockedFashions),
                schoolQuestStep = _schoolQuestStep,
                policeBountyStep = _policeBountyStep,
                chefSpecialKey = _chefSpecialKey,
                appearance = _appearance != null ? _appearance.Clone() : new CozyAppearance(),
                inventorySlots = _inventory.ToList()
            };

            foreach (RuntimeAnimal an in _animals)
            {
                if (an.isCow) data.cowTimers.Add(an.ready ? 0f : an.timer);
                else data.chickenTimers.Add(an.ready ? 0f : an.timer);
            }

            foreach (RuntimePlacedDecor d in _placedDecors)
            {
                data.placedDecors.Add(new SavedPlacedDecor { itemKey = d.itemKey, x = d.pos.x, z = d.pos.z, rotY = d.rotY });
            }

            foreach (RuntimePlot pl in _plots)
            {
                data.plots.Add(new SavedPlotData
                {
                    id = pl.id,
                    x = pl.worldPos.x,
                    z = pl.worldPos.z,
                    isCustomDug = pl.isCustomDug,
                    cropKey = pl.cropKey,
                    growth = pl.growth,
                    watered = pl.watered
                });
            }

            CozyFarmSaveSystem.Save(data);
        }

        private void LoadOfflineProgress()
        {
            CozyFarmSaveData data = CozyFarmSaveSystem.Load();
            if (data == null) return;

            _coins = Mathf.Max(0, data.coins);
            _selectedHotbarSlot = Mathf.Clamp(data.selectedHotbarSlot, 0, CozyInventory.HotbarSize - 1);
            if (data.appearance != null) _appearance = data.appearance;
            if (data.skills != null && data.skills.level >= 1) _skills = data.skills;

            _houseWallTheme = data.houseWallTheme;
            _houseRoofTheme = data.houseRoofTheme;
            _schoolQuestStep = data.schoolQuestStep;
            _policeBountyStep = data.policeBountyStep;
            if (!string.IsNullOrEmpty(data.chefSpecialKey)) _chefSpecialKey = data.chefSpecialKey;

            _unlockedFashions.Clear();
            if (data.unlockedFashions != null)
                foreach (string fk in data.unlockedFashions) _unlockedFashions.Add(fk);

            if (data.inventorySlots != null && data.inventorySlots.Count > 0)
            {
                _inventory.FromList(data.inventorySlots);
                EnsurePlayerHasCoreTools();
            }

            long nowSec = DateTimeOffset.UtcNow.ToUnixTimeSeconds();
            float elapsedOffline = data.lastSavedUnixSeconds > 0 ? Mathf.Max(0f, nowSec - data.lastSavedUnixSeconds) : 0f;

            // โหลดจำนวนไก่และวัว + คำนวณเวลาออกไข่/นมย้อนหลัง
            int targetChicks = Mathf.Clamp(data.chickenCount > 0 ? data.chickenCount : 2, 2, 12);
            int targetCows = Mathf.Clamp(data.cowCount > 0 ? data.cowCount : 1, 1, 10);
            SyncAnimalPopulation(targetChicks, targetCows);

            int cIdx = 0, wIdx = 0;
            foreach (RuntimeAnimal an in _animals)
            {
                List<float> list = an.isCow ? data.cowTimers : data.chickenTimers;
                int idx = an.isCow ? wIdx++ : cIdx++;
                if (list != null && idx < list.Count)
                {
                    float rem = Mathf.Max(0f, list[idx] - elapsedOffline);
                    an.timer = rem;
                    an.ready = rem <= 0.01f;
                    if (an.readyBadge != null) an.readyBadge.SetActive(an.ready);
                }
            }

            // โหลดเฟอร์นิเจอร์แต่งบ้านที่วางไว้
            if (data.saveVersion >= 3 && data.placedDecors != null)
            {
                foreach (RuntimePlacedDecor old in _placedDecors)
                    if (old.visual != null) Destroy(old.visual);
                _placedDecors.Clear();

                foreach (SavedPlacedDecor sd in data.placedDecors)
                {
                    if (CozyItemDB.Get(sd.itemKey) == null) continue;
                    bool inside = Mathf.Abs(sd.x - _playerHousePos.x) < 2.55f && sd.z > _playerHousePos.z - 1.75f && sd.z < _playerHousePos.z + 1.75f;
                    PlaceDecorObject(sd.itemKey, new Vector3(sd.x, inside ? 0.12f : 0.02f, sd.z), sd.rotY);
                }
            }

            _pondEggReady = data.pondEggReady;
            _eggRespawnTimer = data.eggRemainingSeconds > 0f ? data.eggRemainingSeconds : (_pondEggReady ? 0f : CozyItemDB.DuckEggSeconds);
            if (!_pondEggReady)
            {
                _eggRespawnTimer -= elapsedOffline;
                if (_eggRespawnTimer <= 0f) { _eggRespawnTimer = 0f; _pondEggReady = true; }
            }
            if (_goldenEggObj != null) _goldenEggObj.gameObject.SetActive(_pondEggReady);

            // โหลดแปลงผักเริ่มต้น 24 แปลง + แปลงที่ผู้เล่นใช้จอบขุดเพิ่มเอง
            if (data.plots != null)
            {
                for (int i = 0; i < data.plots.Count; i++)
                {
                    SavedPlotData sp = data.plots[i];
                    RuntimePlot rp;
                    if (i < 24 && i < _plots.Count)
                    {
                        rp = _plots[i];
                    }
                    else if (sp.isCustomDug)
                    {
                        rp = CreateSoilPlotObject(_plots.Count, new Vector3(sp.x, 0.16f, sp.z), true);
                        _plots.Add(rp);
                    }
                    else continue;

                    float g = sp.growth;
                    if (!string.IsNullOrEmpty(sp.cropKey))
                    {
                        CozyItemDef def = CozyItemDB.Crop(sp.cropKey);
                        if (def != null)
                        {
                            float speedMul = sp.watered ? 1.0f : CozyItemDB.UnwateredSpeed;
                            g = Mathf.Min(1f, g + (speedMul / def.growSeconds) * elapsedOffline);
                        }
                        else { sp.cropKey = null; g = 0f; }
                    }
                    SetPlotCrop(rp, sp.cropKey, g, sp.watered);
                }
            }
        }

        private void EnsurePlayerHasCoreTools()
        {
            bool hasCan = false, hasHoe = false, hasRod = false;
            foreach (CozyItemStack s in _inventory.slots)
            {
                if (s.IsEmpty) continue;
                if (CozyItemDB.IsWateringCan(s.key)) hasCan = true;
                if (CozyItemDB.IsHoe(s.key)) hasHoe = true;
                if (CozyItemDB.IsFishingRod(s.key)) hasRod = true;
            }
            if (!hasCan) _inventory.Add(CozyItemDB.WateringCan, 1);
            if (!hasHoe) _inventory.Add(CozyItemDB.Hoe, 1);
            if (!hasRod) _inventory.Add(CozyItemDB.FishingRod, 1);
        }

        private void OnApplicationPause(bool pauseStatus)
        {
            if (pauseStatus) SaveOfflineProgress();
        }

        private void OnApplicationQuit()
        {
            SaveOfflineProgress();
        }
    }
}
