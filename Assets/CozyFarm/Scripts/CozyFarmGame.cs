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
    /// ระบบหลักของเกม 3D Cozy Farm สำหรับ Web (WebGL), Android และ iOS (Landscape)
    /// - ผัก 6 ชนิด เวลาโตเริ่มตั้งแต่ 2 นาที ถึง 10 นาที + เป็ดออกไข่ทุก 2 นาทีครึ่ง
    /// - จอยสติ๊กลอยตัวสีจางขนาดเล็กขยับตามนิ้ว + คีย์บอร์ด WASD (New Input System & Legacy)
    /// - ช่อง Hotbar 5 ช่องสไตล์ Minecraft พร้อมท่าชูไอเท็มไว้เหนือหัวน่ารักๆ
    /// - ระบบกระเป๋ามุมขวา ลากของลงช่องได้ + แต่งตัวละคร 10 แบบต่อหมวด + ตั้งค่าเสียง/การบังคับ
    /// </summary>
    public class CozyFarmGame : MonoBehaviour
    {
        [Header("Camera & World Root")]
        public Camera mainCamera;
        public Transform worldContainer;
        public Canvas hudCanvas;

        // คงตัวแปรเดิมไว้เผื่อ Scene เก่าอ้างอิงโดยไม่เกิด Error
        [HideInInspector] public Text coinText, basketText, toastText, actionBtnText, quickSellText, soundToggleText;
        [HideInInspector] public Button actionButton, quickSellButton, seedHerbBtn, seedCarrotBtn, seedTomatoBtn;
        [HideInInspector] public Button camLeftBtn, camResetBtn, camRightBtn, soundToggleBtn;
        [HideInInspector] public CozyVirtualJoystick joystick;
        [HideInInspector] public CozyViewportTouchCatcher touchCatcher;

        // สถานะผู้เล่น กระเป๋า และการแต่งตัว
        private int _coins = 60;
        private int _selectedHotbarSlot = 1;
        private readonly CozyInventory _inventory = new CozyInventory();
        private CozyAppearance _appearance = new CozyAppearance();
        private CozyUISystem _ui;

        public int SelectedHotbarSlot => _selectedHotbarSlot;
        public CozyAppearance CurrentAppearance => _appearance;

        // ตัวละคร Twig + ระบบถือไอเท็มโชว์เหนือหัวดุ๊กดิ๊ก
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
        private Vector3? _moveTarget;
        private Action _pendingArrivalAction;
        private int _lastSwipedPlotId = -1;

        // ฉากและออบเจกต์ 3D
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

        private class RuntimeNPC
        {
            public Transform root;
            public string role;
            public string title;
            public string greeting;
            public Vector3 pos;
        }

        private readonly List<RuntimePlot> _plots = new List<RuntimePlot>();
        private readonly List<RuntimeDuckling> _ducklings = new List<RuntimeDuckling>();
        private readonly List<RuntimeFish> _fishes = new List<RuntimeFish>();
        private readonly List<RuntimeAnimal> _animals = new List<RuntimeAnimal>();
        private readonly List<RuntimeNPC> _npcs = new List<RuntimeNPC>();
        private readonly List<Transform> _swayingTrees = new List<Transform>();
        private readonly List<FloatingParticle3D> _particles = new List<FloatingParticle3D>();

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

        // ระบบตกปลาน้ำจืด & ปลาทะเล
        private bool _isFishing;
        private bool _fishingSea;
        private float _fishingTimer;
        private GameObject _fishingBobber;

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
            SetupCozyUI();
            LoadOfflineProgress();

            RebuildTwigModel();
            RefreshHeldItemVisual(false);
            RefreshHUD();
            ShowToast("ยินดีต้อนรับ! เลือกของในช่อง 1-5 ด้านล่าง เปิดกระเป๋ามุมขวา หรือแต่งตัวละครด้านบนได้เลย");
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
            // ช่อง 1-5 บน Hotbar เริ่มต้น: บัวรดน้ำ, จอบขุดดิน, เบ็ดตกปลา, เมล็ดผักกาด, เมล็ดแครอท
            _inventory.slots[0].key = CozyItemDB.WateringCan;
            _inventory.slots[0].count = 1;
            _inventory.slots[1].key = CozyItemDB.Hoe;
            _inventory.slots[1].count = 1;
            _inventory.slots[2].key = CozyItemDB.FishingRod;
            _inventory.slots[2].count = 1;
            _inventory.slots[3].key = "seed_herb";
            _inventory.slots[3].count = 8;
            _inventory.slots[4].key = "seed_carrot";
            _inventory.slots[4].count = 4;

            // เมล็ดพันธุ์เพิ่มเติมในกระเป๋า
            _inventory.slots[5].key = "seed_corn";
            _inventory.slots[5].count = 3;
            _inventory.slots[6].key = "seed_tomato";
            _inventory.slots[6].count = 2;
            _inventory.slots[7].key = "seed_pumpkin";
            _inventory.slots[7].count = 1;
            _selectedHotbarSlot = 3;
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

        // ====================================================================
        // สร้างฉาก 3D (แก้แผ่นดินแบนให้ไร้เส้นขอบดำ 100%)
        // ====================================================================
        private void BuildRuntime3DWorld()
        {
            _drySoilMat = CozyModelFactory.GetToonMaterial(CozyModelFactory.Hex("#C4A374"), 0f);
            _wetSoilMat = CozyModelFactory.GetToonMaterial(CozyModelFactory.Hex("#785032"), 0f);

            CozyModelFactory.CreatePart("MeadowGround", worldContainer, PrimitiveType.Cube, new Vector3(10f, -0.35f, 0f), new Vector3(44f, 0.7f, 20f), CozyModelFactory.Hex("#A4D892"), Vector3.zero, 0f);

            // ทางเดินทรายสีครีม (outline = 0f ไม่ให้เกิดเส้นกากบาทดำบนแผ่นบาง)
            CozyModelFactory.CreatePart("TopPath", worldContainer, PrimitiveType.Cube, new Vector3(0f, 0.02f, 1.85f), new Vector3(20f, 0.06f, 1.35f), CozyModelFactory.Hex("#F6E99C"), Vector3.zero, 0f, true);
            CozyModelFactory.CreatePart("LeftPath", worldContainer, PrimitiveType.Cube, new Vector3(-5.45f, 0.02f, -1.2f), new Vector3(1.35f, 0.06f, 10.5f), CozyModelFactory.Hex("#F6E99C"), Vector3.zero, 0f, true);
            CozyModelFactory.CreatePart("RightPath", worldContainer, PrimitiveType.Cube, new Vector3(6.25f, 0.02f, -1.8f), new Vector3(1.35f, 0.06f, 8.2f), CozyModelFactory.Hex("#F6E99C"), new Vector3(0f, 6f, 0f), 0f, true);

            // กำแพงหินยกพื้นด้านหลัง + บันไดไม้ 4 ขั้น
            CozyModelFactory.CreatePart("UpperTerraceWall", worldContainer, PrimitiveType.Cube, new Vector3(0f, 0.55f, 4.9f), new Vector3(24f, 1.15f, 2.2f), CozyModelFactory.Hex("#6C7A7E"), Vector3.zero, 0.015f, true);
            CozyModelFactory.CreatePart("UpperTerraceGrass", worldContainer, PrimitiveType.Cube, new Vector3(0f, 1.14f, 5.05f), new Vector3(24f, 0.12f, 2.1f), CozyModelFactory.Hex("#88C478"), Vector3.zero, 0f, true);
            for (int st = 0; st < 4; st++)
                CozyModelFactory.CreatePart($"WoodStair_{st}", worldContainer, PrimitiveType.Cube, new Vector3(-5.35f, 0.16f + st * 0.24f, 3.65f + st * 0.34f), new Vector3(1.45f, 0.22f, 0.42f), CozyModelFactory.Hex("#C8B094"), Vector3.zero, 0.013f, true);

            // บ่อน้ำกลางฟาร์ม + สะพานไม้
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
            CozyModelFactory.CreatePart("WaterPipe", worldContainer, PrimitiveType.Cylinder, new Vector3(0.45f, 0.35f, 1.45f), new Vector3(0.24f, 0.35f, 0.24f), CozyModelFactory.Hex("#7D868D"), Vector3.zero, 0.014f);
            CozyModelFactory.CreatePart("StorageChest", worldContainer, PrimitiveType.Cube, new Vector3(1.68f, 0.34f, 0.05f), new Vector3(0.95f, 0.68f, 0.72f), CozyModelFactory.Hex("#C88B50"), Vector3.zero, 0.016f, true);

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

            // แปลงเกษตร 8x3 = 24 ช่อง (ไร้เส้นดำกวนใจ)
            CozyModelFactory.CreatePart("GardenBorderFrame", worldContainer, PrimitiveType.Cube, new Vector3(0.38f, 0.05f, -3.75f), new Vector3(10.1f, 0.14f, 4.15f), CozyModelFactory.Hex("#DFC99B"), Vector3.zero, 0f, true);
            CozyModelFactory.CreatePart("GardenInnerBed", worldContainer, PrimitiveType.Cube, new Vector3(0.38f, 0.09f, -3.75f), new Vector3(9.65f, 0.10f, 3.75f), CozyModelFactory.Hex("#CBB082"), Vector3.zero, 0f, true);

            for (int r = 0; r < 3; r++)
            {
                for (int c = 0; c < 8; c++)
                {
                    int id = r * 8 + c;
                    Vector3 pPos = new Vector3(-3.75f + c * 1.18f, 0.16f, -2.55f - r * 1.18f);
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

                    RuntimePlot rp = new RuntimePlot
                    {
                        id = id,
                        worldPos = pPos,
                        soilRenderer = mound.GetComponent<MeshRenderer>(),
                        cropSocket = socket.transform,
                        waterBadge = waterDrop,
                        readySparkle = sparkle
                    };

                    if ((r == 0 && (c == 0 || c == 2)) || (r == 2 && c == 7))
                        SetPlotCrop(rp, "herb", 1f, true);
                    else if (r == 1 && (c == 1 || c == 4))
                        SetPlotCrop(rp, "carrot", 0.45f, true);

                    _plots.Add(rp);
                }
            }

            _restaurantRoot = CozyModelFactory.BuildRestaurant(worldContainer, _restaurantPos).transform;

            _swayingTrees.Add(CozyModelFactory.BuildCozyTree(worldContainer, new Vector3(-5.4f, 0f, -1.1f), "pear", 1.05f).transform);
            _swayingTrees.Add(CozyModelFactory.BuildCozyTree(worldContainer, new Vector3(-2.7f, 1.15f, 4.6f), "pear", 1.05f).transform);
            _swayingTrees.Add(CozyModelFactory.BuildCozyTree(worldContainer, new Vector3(-0.3f, 1.15f, 4.7f), "apple", 1.08f).transform);
            _swayingTrees.Add(CozyModelFactory.BuildCozyTree(worldContainer, new Vector3(-7.6f, 0f, 0.9f), "pine", 1.15f).transform);
            _swayingTrees.Add(CozyModelFactory.BuildCozyTree(worldContainer, new Vector3(7.5f, 0f, 3.6f), "round", 1.05f).transform);
            _swayingTrees.Add(CozyModelFactory.BuildCozyTree(worldContainer, new Vector3(8.4f, 0f, 2.2f), "pine", 1.0f).transform);

            Vector3[] rockCoords = { new Vector3(-5.1f, 0.18f, 2.7f), new Vector3(0.95f, 0.18f, -1.05f), new Vector3(7.2f, 0.2f, 1.0f), new Vector3(-7.1f, 0.2f, -2.3f), new Vector3(-7.3f, 0.22f, -5.0f) };
            foreach (Vector3 rc in rockCoords)
                CozyModelFactory.CreatePart("CozyRock", worldContainer, PrimitiveType.Sphere, rc, new Vector3(0.95f, 0.62f, 0.82f), CozyModelFactory.Hex("#9AA4AC"), new Vector3(0f, rc.x * 25f, 0f), 0.015f);

            float[] fenceXs = { -4.0f, -3.62f, -3.24f, -2.35f, -1.97f };
            foreach (float fx in fenceXs)
                CozyModelFactory.CreatePart("FencePost", worldContainer, PrimitiveType.Cube, new Vector3(fx, 0.32f, -0.95f), new Vector3(0.16f, 0.64f, 0.14f), CozyModelFactory.Hex("#9B6A3D"), Vector3.zero, 0.013f, true);

            GameObject holder = new GameObject("Twig_CharacterAnchor");
            holder.transform.SetParent(worldContainer, false);
            _twigRoot = holder.transform;
            _twigRoot.position = new Vector3(2.5f, 0f, -0.2f);
            _twigRoot.eulerAngles = new Vector3(0f, 180f, 0f);

            // ====================================================================
            // 7. คอกสัตว์เลี้ยงในฟาร์ม: แม่ไก่ 2 ตัว & แม่วัว 2 ตัว
            // ====================================================================
            CozyModelFactory.CreatePart("PastureFence", worldContainer, PrimitiveType.Cube, new Vector3(-6.4f, 0.16f, -4.4f), new Vector3(3.4f, 0.25f, 0.14f), CozyModelFactory.Hex("#9B6A3D"), Vector3.zero, 0.012f, true);
            SpawnFarmAnimal(false, new Vector3(-6.8f, 0f, -3.5f));
            SpawnFarmAnimal(false, new Vector3(-5.6f, 0f, -3.8f));
            SpawnFarmAnimal(true, new Vector3(-6.8f, 0f, -5.4f));
            SpawnFarmAnimal(true, new Vector3(-5.3f, 0f, -5.6f));

            // ====================================================================
            // 8. แม่น้ำ (น้ำจืด) + สะพานไม้ข้ามแม่น้ำ + ชายหาด & ทะเล + ท่าเรือ
            // ====================================================================
            CozyModelFactory.CreatePart("FreshwaterRiver", worldContainer, PrimitiveType.Cube, new Vector3(11.0f, 0.03f, 1.0f), new Vector3(2.4f, 0.08f, 18f), CozyModelFactory.Hex("#4B9CD3"), Vector3.zero, 0f);
            CozyModelFactory.CreatePart("RiverBridge", worldContainer, PrimitiveType.Cube, new Vector3(11.0f, 0.18f, 0f), new Vector3(3.6f, 0.16f, 2.2f), CozyModelFactory.Hex("#BA8C57"), Vector3.zero, 0.014f, true);
            CozyModelFactory.CreatePart("BridgeRailN", worldContainer, PrimitiveType.Cube, new Vector3(11.0f, 0.45f, 1.02f), new Vector3(3.6f, 0.14f, 0.12f), CozyModelFactory.Hex("#8C5D38"), Vector3.zero, 0.01f, true);
            CozyModelFactory.CreatePart("BridgeRailS", worldContainer, PrimitiveType.Cube, new Vector3(11.0f, 0.45f, -1.02f), new Vector3(3.6f, 0.14f, 0.12f), CozyModelFactory.Hex("#8C5D38"), Vector3.zero, 0.01f, true);

            // ชายหาดทรายทอง & ทะเลสีฟ้าใส (ด้านล่างของแผนที่ z < -7.2)
            CozyModelFactory.CreatePart("BeachSand", worldContainer, PrimitiveType.Cube, new Vector3(10f, -0.05f, -8.5f), new Vector3(44f, 0.25f, 3.4f), CozyModelFactory.Hex("#FDE68A"), Vector3.zero, 0f);
            CozyModelFactory.CreatePart("OceanSea", worldContainer, PrimitiveType.Cube, new Vector3(10f, -0.15f, -14.5f), new Vector3(46f, 0.20f, 9.0f), CozyModelFactory.Hex("#0284C7"), Vector3.zero, 0f);
            CozyModelFactory.CreatePart("SeaPier", worldContainer, PrimitiveType.Cube, new Vector3(11.0f, 0.15f, -10.2f), new Vector3(1.8f, 0.18f, 3.2f), CozyModelFactory.Hex("#BA8C57"), Vector3.zero, 0.014f, true);

            // ====================================================================
            // 9. หมู่บ้านฝั่งขวาของสะพาน (โรงเรียน / โรงพยาบาล / สถานีตำรวจ / ร้านค้า / ร้านเกษตร) + NPC
            // ====================================================================
            CozyModelFactory.CreatePart("VillageRoadH", worldContainer, PrimitiveType.Cube, new Vector3(21.0f, 0.02f, 0f), new Vector3(16.0f, 0.06f, 1.8f), CozyModelFactory.Hex("#F6E99C"), Vector3.zero, 0f, true);

            CozyModelFactory.BuildVillageBuilding(worldContainer, new Vector3(16.5f, 0f, 4.2f), "school");
            CozyModelFactory.BuildVillageBuilding(worldContainer, new Vector3(21.5f, 0f, 4.2f), "hospital");
            CozyModelFactory.BuildVillageBuilding(worldContainer, new Vector3(26.5f, 0f, 4.2f), "police");
            CozyModelFactory.BuildVillageBuilding(worldContainer, new Vector3(16.5f, 0f, -4.2f), "shop");
            CozyModelFactory.BuildVillageBuilding(worldContainer, new Vector3(22.5f, 0f, -4.2f), "agri");

            SpawnNPC("teacher", "คุณครูแอนนา", "สวัสดีจ้า! เด็กๆ ในหมู่บ้านชอบกินผักสดๆ จากฟาร์มเธอมากเลย", new Vector3(16.5f, 0f, 2.2f));
            SpawnNPC("doctor", "คุณหมอมีนา", "สุขภาพแข็งแรงดีนะ! ดื่มนมวัวอุ่นๆ ทุกวันช่วยให้สดชื่นจ้า", new Vector3(21.5f, 0f, 2.2f));
            SpawnNPC("police", "สารวัตรป้อม", "หมู่บ้านสงบสุขดีครับ! ข้ามสะพานไปมาอย่างปลอดภัยได้เลย", new Vector3(26.5f, 0f, 2.2f));
            SpawnNPC("shop", "แม่ค้าพลอย", "ยินดีต้อนรับสู่ร้านค้าหมู่บ้าน! เอาผลผลิตมาขายได้นะ", new Vector3(16.5f, 0f, -2.2f));
            SpawnNPC("agri", "ลุงสมชาย (ร้านเกษตร)", "อยากได้เมล็ดพันธุ์เพิ่มบอกลุงได้เลยนะ!", new Vector3(22.5f, 0f, -2.2f));
            SpawnNPC("fisherman", "ลุงชาวประมง", "มาตกปลาทะเลหรือปลาน้ำจืดมาแลกของกับลุงได้เลย!", new Vector3(9.6f, 0f, -8.5f));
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

        private void SpawnNPC(string role, string title, string greeting, Vector3 pos)
        {
            GameObject go = CozyModelFactory.BuildNPCCharacter(worldContainer, pos, role);
            _npcs.Add(new RuntimeNPC { root = go.transform, role = role, title = title, greeting = greeting, pos = pos });
        }

        // ====================================================================
        // ระบบแต่งตัวละคร & ชูไอเท็มที่เลือกไว้เหนือหัวดุ๊กดิ๊ก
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
                string banner = def != null ? $"{def.thaiName} — {def.desc}" : st.key;
                _ui?.ShowHeldBanner(banner);
            }
            else
            {
                _ui?.ShowHeldBanner("มือเปล่า (เก็บผัก / รดน้ำได้)");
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

        // ====================================================================
        // ระบบทำฟาร์ม (ปลูกผักเวลาโต 2-10 นาที, รดน้ำ, เก็บเข้ากระเป๋า, เลี้ยงเป็ด, ร้านค้า)
        // ====================================================================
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

        public void WalkToRestaurantOrOpenShop()
        {
            CozySoundSynth.Instance?.PlayPop();
            if (Vector3.Distance(_twigRoot.position, _restaurantDoorPos) < 2.4f)
            {
                InteractWithRestaurant();
            }
            else
            {
                _moveTarget = _restaurantDoorPos;
                _pendingArrivalAction = InteractWithRestaurant;
                ShowToast("กำลังเดินไปร้าน Text Restaurant เพื่อขายผลผลิตและซื้อเมล็ดพันธุ์!");
            }
        }

        private void HandleScreenTouch(Vector2 screenPos, bool isDrag)
        {
            if (mainCamera == null || (_ui != null && _ui.IsAnyModalOpen)) return;
            if (!isDrag) _lastSwipedPlotId = -1;

            Ray ray = mainCamera.ScreenPointToRay(screenPos);
            Plane groundPlane = new Plane(Vector3.up, Vector3.zero);
            if (!groundPlane.Raycast(ray, out float enter)) return;

            Vector3 hitPoint = ray.GetPoint(enter);

            // 1. จิ้มร้านอาหาร
            if (!isDrag && Vector3.Distance(hitPoint, _restaurantPos) < 2.4f)
            {
                if (Vector3.Distance(_twigRoot.position, _restaurantDoorPos) < 2.1f)
                    InteractWithRestaurant();
                else
                {
                    _moveTarget = _restaurantDoorPos;
                    _pendingArrivalAction = InteractWithRestaurant;
                }
                return;
            }

            // 2. จิ้มบ่อน้ำ
            Vector2 pondRel = new Vector2((hitPoint.x - _pondCenter.x) / (PondRx + 0.5f), (hitPoint.z - _pondCenter.z) / (PondRz + 0.5f));
            if (!isDrag && pondRel.magnitude <= 1.05f)
            {
                Vector3 standSpot = _pierPos + new Vector3(-0.55f, 0f, 0f);
                if (Vector3.Distance(_twigRoot.position, standSpot) < 2.1f)
                    InteractWithPond();
                else
                {
                    _moveTarget = standSpot;
                    _pendingArrivalAction = InteractWithPond;
                }
                return;
            }

            // 2.5 เช็กจิ้มสัตว์เลี้ยง (ไก่ / วัว)
            if (!isDrag)
            {
                foreach (RuntimeAnimal an in _animals)
                {
                    if (Vector3.Distance(hitPoint, an.root.position) < 1.3f)
                    {
                        RuntimeAnimal targetAn = an;
                        if (Vector3.Distance(_twigRoot.position, an.root.position) < 2.2f)
                            InteractWithAnimal(targetAn);
                        else
                        {
                            _moveTarget = an.root.position + new Vector3(0f, 0f, 0.9f);
                            _pendingArrivalAction = () => InteractWithAnimal(targetAn);
                        }
                        return;
                    }
                }

                // 2.6 เช็กจิ้ม NPC ในหมู่บ้านและชาวประมง
                foreach (RuntimeNPC npc in _npcs)
                {
                    if (Vector3.Distance(hitPoint, npc.pos) < 1.4f)
                    {
                        RuntimeNPC targetNpc = npc;
                        if (Vector3.Distance(_twigRoot.position, npc.pos) < 2.3f)
                            InteractWithNPC(targetNpc);
                        else
                        {
                            _moveTarget = npc.pos + new Vector3(0f, 0f, 1.1f);
                            _pendingArrivalAction = () => InteractWithNPC(targetNpc);
                        }
                        return;
                    }
                }
            }

            // 3. จิ้มหรือปาดแปลงผัก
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
                    _moveTarget = new Vector3(hitPlot.worldPos.x, 0f, hitPlot.worldPos.z + 0.45f);
                    InteractWithPlot(hitPlot, isDrag);
                }
                else
                {
                    RuntimePlot targetPlot = hitPlot;
                    _moveTarget = new Vector3(targetPlot.worldPos.x, 0f, targetPlot.worldPos.z + 0.45f);
                    _pendingArrivalAction = () => InteractWithPlot(targetPlot, false);
                }
                return;
            }

            // 3.5 ถ้าถือเบ็ดตกปลาและจิ้มแม่น้ำหรือทะเล -> เดินไปริมน้ำแล้วตกปลา
            CozyItemStack held = _inventory.Get(_selectedHotbarSlot);
            if (!isDrag && held != null && held.key == CozyItemDB.FishingRod)
            {
                bool tappedRiver = hitPoint.x >= 9.2f && hitPoint.x <= 12.8f && hitPoint.z > -7.2f;
                bool tappedSea = hitPoint.z <= -7.2f;
                if (tappedRiver || tappedSea)
                {
                    Vector3 fishSpot = tappedSea
                        ? new Vector3(Mathf.Clamp(hitPoint.x, -8f, 28f), 0f, -9.2f)
                        : new Vector3(hitPoint.x < 11f ? 9.4f : 12.6f, 0f, Mathf.Clamp(hitPoint.z, -6.8f, 3.2f));
                    _moveTarget = fishSpot;
                    _pendingArrivalAction = () => StartFishing(tappedSea);
                    return;
                }
            }

            // 3.6 ถ้าถือจอบและจิ้มพื้นหญ้าในเขตฟาร์ม -> เดินไปขุดแปลงผักใหม่
            if (!isDrag && held != null && held.key == CozyItemDB.Hoe && hitPoint.x >= -8.5f && hitPoint.x <= 8.5f && hitPoint.z >= -6.5f && hitPoint.z <= 1.2f && !IsPositionBlocked(hitPoint))
            {
                Vector3 digPos = new Vector3(hitPoint.x, 0.16f, hitPoint.z);
                _moveTarget = new Vector3(digPos.x, 0f, digPos.z + 0.5f);
                _pendingArrivalAction = () => TryDigNewPlot(digPos);
                return;
            }

            // 4. จิ้มพื้นหญ้า/ถนน/สะพานเพื่อเดิน
            if (!isDrag && !IsPositionBlocked(hitPoint))
            {
                _moveTarget = new Vector3(Mathf.Clamp(hitPoint.x, -9.0f, 29.0f), 0f, Mathf.Clamp(hitPoint.z, -11.4f, 3.6f));
                _pendingArrivalAction = null;
            }
        }

        public void TriggerNearestContextAction()
        {
            if (_twigRoot == null) return;
            RuntimePlot nearestPlot = null;
            float minD = 1.95f;
            foreach (RuntimePlot pl in _plots)
            {
                float d = Vector3.Distance(_twigRoot.position, pl.worldPos);
                if (d < minD) { minD = d; nearestPlot = pl; }
            }

            float dPond = Vector3.Distance(_twigRoot.position, _pierPos);
            float dRest = Vector3.Distance(_twigRoot.position, _restaurantDoorPos);

            if (dRest < minD && dRest < dPond)
                InteractWithRestaurant();
            else if (dPond < minD)
                InteractWithPond();
            else if (nearestPlot != null)
                InteractWithPlot(nearestPlot, false);
            else if (_plots.Count > 0)
            {
                RuntimePlot first = _plots[0];
                _moveTarget = new Vector3(first.worldPos.x, 0f, first.worldPos.z + 0.45f);
                _pendingArrivalAction = () => InteractWithPlot(first, false);
            }
        }

        private void InteractWithPlot(RuntimePlot pl, bool fromSwipe)
        {
            _twigSpringVel = 6.2f;
            CozyItemStack held = _inventory.Get(_selectedHotbarSlot);
            CozyItemDef heldDef = (held != null && !held.IsEmpty) ? CozyItemDB.Get(held.key) : null;

            // 1. ผักโตเต็มที่แล้ว -> เก็บเข้ากระเป๋า!
            if (!string.IsNullOrEmpty(pl.cropKey) && pl.growth >= 1f)
            {
                CozyItemDef cropDef = CozyItemDB.Crop(pl.cropKey);
                int leftover = _inventory.Add(pl.cropKey, 1);
                if (leftover > 0)
                {
                    ShowToast("กระเป๋าเต็มแล้ว! นำผลผลิตไปขายที่ร้านอาหารก่อนนะ");
                    return;
                }
                SetPlotCrop(pl, null, 0f, false);
                CozySoundSynth.Instance?.PlayHarvest();
                Spawn3DBurst(pl.worldPos + Vector3.up * 0.4f, CozyModelFactory.Hex("#86EFAC"), 9);
                ShowToast($"เก็บ \"{cropDef?.thaiName}\" เข้ากระเป๋าแล้ว!");
                RefreshHUD();
                return;
            }

            // 2. แปลงว่าง -> ปลูกเมล็ดที่กำลังถืออยู่ในช่อง Hotbar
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
                    ShowToast("เลือกซองเมล็ดในช่อง 1-5 ด้านล่างเพื่อปลูกผัก (หรือเปิดกระเป๋าลากเมล็ดลงช่อง)");
                }
                return;
            }

            // 3. ผักกำลังโตแต่ยังไม่รดน้ำ -> รดน้ำ!
            if (!pl.watered)
            {
                pl.watered = true;
                pl.soilRenderer.sharedMaterial = _wetSoilMat;
                pl.springScale = 1.32f;
                pl.springVel = 6.5f;
                UpdatePlotVisualScale(pl);
                CozySoundSynth.Instance?.PlayWater();
                Spawn3DBurst(pl.worldPos + Vector3.up * 0.4f, CozyModelFactory.Hex("#7DD3FC"), 8);
                float rem = GetPlotRemainingSeconds(pl);
                CozyItemDef cDef = CozyItemDB.Crop(pl.cropKey);
                ShowToast($"รดน้ำชุ่มฉ่ำ! {cDef?.thaiName} จะโตเต็มที่ในอีก {CozyItemDB.FormatTime(rem)} นาที");
                return;
            }

            // 4. รดน้ำแล้วกำลังโต -> บอกเวลาที่เหลือ
            if (!fromSwipe)
            {
                float rem = GetPlotRemainingSeconds(pl);
                CozyItemDef cDef = CozyItemDB.Crop(pl.cropKey);
                ShowToast($"{cDef?.thaiName} กำลังโต ({Mathf.FloorToInt(pl.growth * 100f)}%) — เหลือเวลาอีก {CozyItemDB.FormatTime(rem)} นาที");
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
                _eggRespawnTimer = CozyItemDB.DuckEggSeconds; // 150 วินาที (2 นาทีครึ่ง)
                if (_goldenEggObj != null) _goldenEggObj.gameObject.SetActive(false);
                CozySoundSynth.Instance?.PlayHarvest();
                Spawn3DBurst(_pierPos + Vector3.up * 0.4f, CozyModelFactory.Hex("#FDE047"), 8);
                ShowToast($"เก็บไข่เป็ดทองคำเข้ากระเป๋าแล้ว! (เป็ดจะออกไข่ฟองถัดไปใน {CozyItemDB.FormatTime(_eggRespawnTimer)} นาที)");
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
                for (int i = 0; i < Mathf.Min(3, _fishes.Count); i++)
                    _fishes[i].jumpT = 0.01f;

                if (_feedCooldown <= 0f && _eggRespawnTimer > 15f)
                {
                    _eggRespawnTimer = Mathf.Max(5f, _eggRespawnTimer - 15f);
                    _feedCooldown = 25f;
                    ShowToast($"ให้อาหารเป็ดน้อยอารมณ์ดี! เร่งเวลาออกไข่เร็วขึ้น (เหลืออีก {CozyItemDB.FormatTime(_eggRespawnTimer)} นาที)");
                }
                else
                {
                    ShowToast($"เป็ดน้อยกำลังฟักไข่ดุ๊กดิ๊ก — อีก {CozyItemDB.FormatTime(_eggRespawnTimer)} นาทีจะมีไข่เป็ดที่สะพานไม้");
                }
            }
        }

        private void InteractWithRestaurant()
        {
            _twigSpringVel = 6.5f;
            _restaurantBounce = 1.15f;

            // หากผู้เล่นเหรียญหมดและไม่มีเมล็ดเหลือเลย เชฟใจดีแจกเมล็ดผักกาดหอมฟรี 3 เมล็ดไม่ให้เกมตัน
            if (_coins < 2 && CountAnySeeds() == 0 && CountSellableProduce(out _) == 0)
            {
                _inventory.Add("seed_herb", 3);
                ShowToast("เชฟใจดีแถมเมล็ดผักกาดหอมฟรีให้ 3 ซอง เอาไปปลูกตั้งตัวได้เลย!");
            }

            _ui?.OpenShopModal();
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

        public int CountSellableProduce(out int totalValue)
        {
            int count = 0;
            totalValue = 0;
            foreach (CozyItemStack s in _inventory.slots)
            {
                if (s.IsEmpty) continue;
                CozyItemDef d = CozyItemDB.Get(s.key);
                if (d != null && d.kind == CozyItemKind.Produce)
                {
                    count += s.count;
                    totalValue += s.count * d.sellPrice;
                }
            }
            return count;
        }

        public void SellAllProduceFromInventory()
        {
            int soldCount = CountSellableProduce(out int earned);
            if (soldCount <= 0)
            {
                CozySoundSynth.Instance?.PlayPop();
                ShowToast("ยังไม่มีผลผลิตในกระเป๋าให้ขายเลยจ้า");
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
            _inventory.NotifyChanged();
            _restaurantBounce = 1.18f;
            CozySoundSynth.Instance?.PlayCoin();
            Spawn3DBurst(_restaurantDoorPos + Vector3.up * 0.8f, CozyModelFactory.Hex("#FBBF24"), 14);
            ShowToast($"ขายผลผลิต {soldCount} ชิ้น รับเงิน +{earned} เหรียญ!");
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
                ShowToast($"เหรียญไม่พอ! ต้องใช้ {cost} เหรียญ (ตอนนี้มี {_coins})");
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
            if (_inventory.CountOf(fishKey) < fishCost)
            {
                CozySoundSynth.Instance?.PlayPop();
                CozyItemDef fDef = CozyItemDB.Get(fishKey);
                ShowToast($"ปลาไม่พอแลก! ต้องใช้ {fDef?.thaiName} x{fishCost}");
                return;
            }

            int need = fishCost;
            for (int i = 0; i < CozyInventory.Total && need > 0; i++)
            {
                CozyItemStack s = _inventory.slots[i];
                if (!s.IsEmpty && s.key == fishKey)
                {
                    int take = Mathf.Min(s.count, need);
                    _inventory.RemoveAt(i, take);
                    need -= take;
                }
            }

            _inventory.Add(rewardKey, rewardCount);
            CozySoundSynth.Instance?.PlayHarvest();
            CozyItemDef rDef = CozyItemDB.Get(rewardKey);
            ShowToast($"แลกสำเร็จ! ได้รับ {rDef?.thaiName} x{rewardCount} เข้ากระเป๋าแล้ว");
            RefreshHUD();
            SaveOfflineProgress();
        }

        private void InteractWithAnimal(RuntimeAnimal an)
        {
            _twigSpringVel = 6.0f;
            if (an.ready)
            {
                string itemKey = an.isCow ? CozyItemDB.Milk : CozyItemDB.ChickenEgg;
                if (_inventory.Add(itemKey, 1) > 0)
                {
                    ShowToast("กระเป๋าเต็ม! ขายของก่อนมาเก็บผลผลิตสัตว์นะ");
                    return;
                }
                an.ready = false;
                an.timer = an.isCow ? CozyItemDB.MilkSeconds : CozyItemDB.ChickenEggSeconds;
                if (an.readyBadge != null) an.readyBadge.SetActive(false);
                CozySoundSynth.Instance?.PlayHarvest();
                Spawn3DBurst(an.root.position + Vector3.up * 0.6f, CozyModelFactory.Hex("#FDE047"), 8);
                ShowToast(an.isCow ? "รีดนมวัวอุ่นๆ ใส่กระเป๋าแล้ว!" : "เก็บไข่ไก่สดใส่กระเป๋าแล้ว!");
                RefreshHUD();
            }
            else
            {
                an.timer = Mathf.Max(5f, an.timer - 15f);
                CozySoundSynth.Instance?.PlayPop();
                Spawn3DBurst(an.root.position + Vector3.up * 0.6f, CozyModelFactory.Hex("#FDA4AF"), 5);
                ShowToast($"{(an.isCow ? "แม่วัว" : "แม่ไก่")}อารมณ์ดี! (เหลืออีก {CozyItemDB.FormatTime(an.timer)} นาที)");
            }
        }

        private void InteractWithNPC(RuntimeNPC npc)
        {
            _twigSpringVel = 5.5f;
            CozySoundSynth.Instance?.PlayPop();
            if (npc.role == "shop" || npc.role == "agri")
            {
                ShowToast($"{npc.title}: {npc.greeting}");
                _ui?.OpenShopModal();
            }
            else if (npc.role == "fisherman")
            {
                ShowToast($"{npc.title}: {npc.greeting}");
                _ui?.OpenFishermanModal();
            }
            else
            {
                ShowToast($"{npc.title}: {npc.greeting}");
            }
        }

        private void TryDigNewPlot(Vector3 pos)
        {
            foreach (RuntimePlot pl in _plots)
            {
                if (Vector2.Distance(new Vector2(pos.x, pos.z), new Vector2(pl.worldPos.x, pl.worldPos.z)) < 1.05f)
                {
                    ShowToast("ตรงนี้มีแปลงผักอยู่แล้ว ขุดห่างออกไปอีกนิดนะ!");
                    return;
                }
            }

            int id = _plots.Count;
            GameObject mound = CozyModelFactory.CreatePart($"SoilPlot_{id}", worldContainer, PrimitiveType.Cube, pos, new Vector3(0.96f, 0.14f, 0.96f), CozyModelFactory.Hex("#C4A374"), Vector3.zero, 0f, true);
            BoxCollider plotCol = mound.AddComponent<BoxCollider>();
            plotCol.size = new Vector3(1.1f, 0.5f, 1.1f);

            GameObject socket = new GameObject("CropSocket");
            socket.transform.SetParent(mound.transform, false);
            socket.transform.localPosition = new Vector3(0f, 0.35f, 0f);

            GameObject waterDrop = CozyModelFactory.CreatePart("WaterIndicator", mound.transform, PrimitiveType.Sphere, new Vector3(0.34f, 0.85f, -0.25f), new Vector3(0.16f, 0.22f, 0.16f), CozyModelFactory.Hex("#60A5FA"), Vector3.zero, 0.008f);
            waterDrop.SetActive(false);

            GameObject sparkle = CozyModelFactory.CreatePart("ReadyIndicator", mound.transform, PrimitiveType.Sphere, new Vector3(0f, 1.25f, 0f), new Vector3(0.20f, 0.20f, 0.20f), CozyModelFactory.Hex("#FDE047"), Vector3.zero, 0.010f);
            sparkle.SetActive(false);

            _plots.Add(new RuntimePlot
            {
                id = id,
                worldPos = pos,
                soilRenderer = mound.GetComponent<MeshRenderer>(),
                cropSocket = socket.transform,
                waterBadge = waterDrop,
                readySparkle = sparkle,
                springScale = 0.5f,
                springVel = 9f
            });

            _twigSpringVel = 6.5f;
            CozySoundSynth.Instance?.PlayPop();
            Spawn3DBurst(pos + Vector3.up * 0.2f, CozyModelFactory.Hex("#B88B5A"), 8);
            ShowToast("ขุดแปลงผักใหม่สำเร็จ! เลือกเมล็ดพันธุ์มาปลูกได้เลย");
        }

        private void StartFishing(bool isSea)
        {
            if (_isFishing) return;
            _isFishing = true;
            _fishingSea = isSea;
            _fishingTimer = 2.0f;
            CozySoundSynth.Instance?.PlayWater();

            Vector3 bobPos = _twigRoot.position + _twigRoot.forward * 1.4f;
            bobPos.y = 0.15f;
            if (_fishingBobber != null) Destroy(_fishingBobber);
            _fishingBobber = CozyModelFactory.CreatePart("FishingBobber", worldContainer, PrimitiveType.Sphere, bobPos, Vector3.one * 0.22f, CozyModelFactory.Hex("#EF4444"), Vector3.zero, 0.01f);
            ShowToast(isSea ? "กำลังเหวี่ยงเบ็ดตกปลาทะเล... รอสักครู่!" : "กำลังเหวี่ยงเบ็ดตกปลาน้ำจืดที่แม่น้ำ... รอสักครู่!");
        }

        // ====================================================================
        // ระบบอัปเดตเฟรมต่อเฟรม (การเดิน / คีย์บอร์ด / แอนิเมชันถือของเหนือหัว / เวลาผักโต)
        // ====================================================================
        private void Update()
        {
            float dt = Mathf.Min(0.05f, Time.deltaTime);
            if (_feedCooldown > 0f) _feedCooldown -= dt;

            UpdateCamera3D(dt);
            HandleKeyboardShortcuts(out Vector2 kbMove, out bool spaceAction);
            if (spaceAction && (_ui == null || !_ui.IsAnyModalOpen))
                TriggerNearestContextAction();

            UpdatePlayerMovementAndAnimation(dt, kbMove);
            UpdateCrops(dt);
            UpdatePondLife(dt);
            UpdateAnimalsAndFishing(dt);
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
                _camPivot = Vector3.Lerp(_camPivot, targetPivot, Mathf.Clamp01(dt * 4.5f));
            }
            _camYaw = Mathf.Lerp(_camYaw, _targetCamYaw, Mathf.Clamp01(dt * 8f));
            Quaternion rot = Quaternion.Euler(46f, _camYaw, 0f);
            Vector3 offset = rot * new Vector3(0f, 0f, -15.2f);
            mainCamera.transform.position = _camPivot + offset;
            mainCamera.transform.LookAt(_camPivot);
        }

        private void UpdateAnimalsAndFishing(float dt)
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

                // เดินดุ๊กดิ๊กเบาๆ รอบคอก
                an.angle += dt * (an.isCow ? 0.35f : 0.85f);
                Vector3 offset = new Vector3(Mathf.Cos(an.angle) * 0.35f, 0f, Mathf.Sin(an.angle) * 0.25f);
                if (an.root != null)
                {
                    an.root.localPosition = an.homePos + offset;
                    an.root.localEulerAngles = new Vector3(0f, -an.angle * Mathf.Rad2Deg, 0f);
                }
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
                    string caughtKey = pool[UnityEngine.Random.Range(0, pool.Count)];
                    CozyItemDef fishDef = CozyItemDB.Get(caughtKey);
                    if (_inventory.Add(caughtKey, 1) > 0)
                        ShowToast("กระเป๋าเต็ม! ขายของก่อนมาตกปลานะ");
                    else
                    {
                        CozySoundSynth.Instance?.PlayHarvest();
                        ShowToast($"เย้! ตกได้ \"{fishDef?.thaiName}\" ({(_fishingSea ? "ปลาทะเล" : "ปลาน้ำจืด")}) ใส่กระเป๋าแล้ว!");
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

            float speed = 4.2f;
            bool isMoving = false;

            if (joyIn.sqrMagnitude > 0.01f)
            {
                _moveTarget = null;
                _pendingArrivalAction = null;
                Quaternion camRotY = Quaternion.Euler(0f, _camYaw, 0f);
                Vector3 moveDir = camRotY * new Vector3(joyIn.x, 0f, joyIn.y);

                Vector3 nextX = _twigRoot.position + new Vector3(moveDir.x * speed * dt, 0f, 0f);
                Vector3 nextZ = _twigRoot.position + new Vector3(0f, 0f, moveDir.z * speed * dt);
                if (!IsPositionBlocked(nextX)) _twigRoot.position = new Vector3(Mathf.Clamp(nextX.x, -8.3f, 8.3f), 0f, _twigRoot.position.z);
                if (!IsPositionBlocked(nextZ)) _twigRoot.position = new Vector3(_twigRoot.position.x, 0f, Mathf.Clamp(nextZ.z, -6.1f, 3.6f));

                if (moveDir.sqrMagnitude > 0.001f)
                    _twigRoot.rotation = Quaternion.Slerp(_twigRoot.rotation, Quaternion.LookRotation(moveDir.normalized), dt * 14f);

                _walkPhase += dt * 14f * Mathf.Clamp01(joyIn.magnitude);
                isMoving = true;
            }
            else if (!modalOpen && _moveTarget.HasValue)
            {
                Vector3 diff = _moveTarget.Value - _twigRoot.position;
                diff.y = 0f;
                float dist = diff.magnitude;
                if (dist < 0.2f)
                {
                    _moveTarget = null;
                    Action act = _pendingArrivalAction;
                    _pendingArrivalAction = null;
                    act?.Invoke();
                }
                else
                {
                    Vector3 dir = diff / dist;
                    Vector3 candidate = _twigRoot.position + dir * (speed * dt);
                    if (!IsPositionBlocked(candidate))
                        _twigRoot.position = candidate;
                    else
                    {
                        _moveTarget = null;
                        Action act = _pendingArrivalAction;
                        _pendingArrivalAction = null;
                        if (dist < 2.2f) act?.Invoke();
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

            // เด้งดึ๋ง Squash & Stretch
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

            // แอนิเมชันชูสองแขนประคองไอเท็มไว้เหนือหัวแบบน่ารักๆ เมื่อเลือกของใน Hotbar!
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

            // สปริงเด้ง + ลอยหมุนเบาๆ ของไอเท็มที่ถือโชว์เหนือหัว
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

        private bool IsPositionBlocked(Vector3 pos)
        {
            Vector2 pondNorm = new Vector2((pos.x - _pondCenter.x) / (PondRx * 0.94f), (pos.z - _pondCenter.z) / (PondRz * 0.94f));
            if (pondNorm.magnitude < 1f) return true;
            if (pos.x > 2.45f && pos.x < 6.6f && pos.z > 1.85f && pos.z < 4.5f) return true;
            if (pos.z > 3.65f) return true;

            // แม่น้ำ (x: 9.8..12.2) เดินข้ามได้เฉพาะบนสะพานไม้ (z: -1.1..1.1)
            if (pos.x > 9.8f && pos.x < 12.2f && (pos.z < -1.1f || pos.z > 1.1f) && pos.z > -7.2f)
                return true;

            // ทะเล (z < -10.0) เดินลงไปได้เฉพาะบนท่าเรือไม้ (x: 10.1..11.9)
            if (pos.z < -10.0f && (pos.x < 10.1f || pos.x > 11.9f))
                return true;

            return false;
        }

        private void UpdateActionButtonLabel()
        {
            Text label = _ui != null ? _ui.actionBtnText : actionBtnText;
            if (label == null || _twigRoot == null) return;

            float dPond = Vector3.Distance(_twigRoot.position, _pierPos);
            float dRest = Vector3.Distance(_twigRoot.position, _restaurantDoorPos);

            RuntimePlot nearestPlot = null;
            float bestPlotD = 1.95f;
            foreach (RuntimePlot pl in _plots)
            {
                float d = Vector3.Distance(_twigRoot.position, pl.worldPos);
                if (d < bestPlotD) { bestPlotD = d; nearestPlot = pl; }
            }

            if (dRest < bestPlotD && dRest < dPond && dRest < 2.15f)
                label.text = "เข้าร้านค้า";
            else if (dPond < bestPlotD && dPond < 2.15f)
                label.text = _pondEggReady ? "เก็บไข่เป็ด" : $"ไข่ {CozyItemDB.FormatTime(_eggRespawnTimer)}";
            else if (nearestPlot != null)
            {
                if (string.IsNullOrEmpty(nearestPlot.cropKey)) label.text = "ปลูกผัก";
                else if (nearestPlot.growth >= 1f) label.text = "เก็บเกี่ยว!";
                else if (!nearestPlot.watered) label.text = "รดน้ำ";
                else label.text = CozyItemDB.FormatTime(GetPlotRemainingSeconds(nearestPlot));
            }
            else
                label.text = "ไปแปลงผัก";
        }

        private void RefreshHUD()
        {
            if (_ui != null && _ui.coinText != null)
                _ui.coinText.text = _coins.ToString("N0");

            if (_ui != null && _ui.quickShopText != null)
            {
                int sellCount = CountSellableProduce(out int val);
                _ui.quickShopText.text = sellCount > 0 ? $"ขายผัก (+{val})" : "ร้านค้าเมล็ด";
            }
            _ui?.RefreshAllSlots();
        }

        public void ShowToast(string msg)
        {
            if (_ui != null && _ui.toastText != null) _ui.toastText.text = msg;
            else if (toastText != null) toastText.text = msg;
        }

        // ====================================================================
        // ระบบบันทึกและโหลดข้อมูลออฟไลน์ (คำนวณเวลาผักโต 2-10 นาที & เวลาออกไข่เป็ดย้อนหลัง)
        // ====================================================================
        private void SaveOfflineProgress()
        {
            CozyFarmSaveData data = new CozyFarmSaveData
            {
                coins = _coins,
                selectedHotbarSlot = _selectedHotbarSlot,
                pondEggReady = _pondEggReady,
                eggRemainingSeconds = _eggRespawnTimer,
                appearance = _appearance != null ? _appearance.Clone() : new CozyAppearance(),
                inventorySlots = _inventory.ToList()
            };

            foreach (RuntimePlot pl in _plots)
            {
                data.plots.Add(new SavedPlotData
                {
                    id = pl.id,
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

            if (data.inventorySlots != null && data.inventorySlots.Count > 0)
            {
                _inventory.FromList(data.inventorySlots);
                // อัปเกรดเผื่อไม่มีบัวรดน้ำในกระเป๋าเลย
                if (_inventory.CountOf(CozyItemDB.WateringCan) == 0)
                    _inventory.Add(CozyItemDB.WateringCan, 1);
            }
            else if (data.basket != null && data.basket.Count > 0)
            {
                // โอนผลผลิตจากเซฟเวอร์ชันเก่าเข้าเหรียญอัตโนมัติ
                foreach (SavedBasketItem item in data.basket) _coins += item.sellPrice;
            }

            long nowSec = DateTimeOffset.UtcNow.ToUnixTimeSeconds();
            float elapsedOffline = data.lastSavedUnixSeconds > 0 ? Mathf.Max(0f, nowSec - data.lastSavedUnixSeconds) : 0f;

            _pondEggReady = data.pondEggReady;
            _eggRespawnTimer = data.eggRemainingSeconds > 0f ? data.eggRemainingSeconds : (_pondEggReady ? 0f : CozyItemDB.DuckEggSeconds);
            if (!_pondEggReady)
            {
                _eggRespawnTimer -= elapsedOffline;
                if (_eggRespawnTimer <= 0f)
                {
                    _eggRespawnTimer = 0f;
                    _pondEggReady = true;
                }
            }
            if (_goldenEggObj != null) _goldenEggObj.gameObject.SetActive(_pondEggReady);

            if (data.plots != null && data.plots.Count == _plots.Count)
            {
                for (int i = 0; i < _plots.Count; i++)
                {
                    SavedPlotData sp = data.plots[i];
                    RuntimePlot rp = _plots[i];
                    float g = sp.growth;
                    if (!string.IsNullOrEmpty(sp.cropKey))
                    {
                        CozyItemDef def = CozyItemDB.Crop(sp.cropKey);
                        if (def != null)
                        {
                            float speedMul = sp.watered ? 1.0f : CozyItemDB.UnwateredSpeed;
                            g = Mathf.Min(1f, g + (speedMul / def.growSeconds) * elapsedOffline);
                        }
                        else
                        {
                            sp.cropKey = null;
                            g = 0f;
                        }
                    }
                    SetPlotCrop(rp, sp.cropKey, g, sp.watered);
                }
            }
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
