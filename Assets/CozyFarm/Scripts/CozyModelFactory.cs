using System.Collections.Generic;
using UnityEngine;

namespace CozyFarm
{
    /// <summary>
    /// โรงงานเจนโมเดล 3D Cozy ทรงมนมีมิติสูงด้วยโค้ด 100%
    /// รองรับการแต่งตัวละคร 10 แบบต่อหมวด, ผัก 6 ชนิด, โมเดลไอเท็มชูเหนือหัว และแก้บั๊กเส้นขอบดำบนแปลงดิน
    /// </summary>
    public static class CozyModelFactory
    {
        private static Shader _cachedToonShader;
        private static readonly Dictionary<int, Material> _matCache = new Dictionary<int, Material>();
        private static Mesh _roundedBoxMesh;
        private static Mesh _coneLatheMesh;

        public static Material GetToonMaterial(Color color, float outlineWidth = 0.015f, bool transparent = false)
        {
            int qOut = Mathf.RoundToInt(outlineWidth * 10000f);
            Color32 c32 = color;
            int key = (c32.r << 24) ^ (c32.g << 16) ^ (c32.b << 8) ^ c32.a ^ (qOut * 7919) ^ (transparent ? 104729 : 0);
            if (_matCache.TryGetValue(key, out Material existing) && existing != null)
                return existing;

            if (_cachedToonShader == null)
            {
                _cachedToonShader = Shader.Find("CozyFarm/CozyToonLit");
                if (_cachedToonShader == null || !_cachedToonShader.isSupported)
                    _cachedToonShader = Shader.Find("Universal Render Pipeline/Lit");
                if (_cachedToonShader == null || !_cachedToonShader.isSupported)
                    _cachedToonShader = Shader.Find("Standard");
            }

            Material mat;
            if (transparent)
            {
                Shader waterShader = Shader.Find("Universal Render Pipeline/Lit");
                if (waterShader == null) waterShader = Shader.Find("Standard");
                mat = new Material(waterShader);
                mat.color = color;
                if (mat.HasProperty("_BaseColor")) mat.SetColor("_BaseColor", color);
                if (mat.HasProperty("_Smoothness")) mat.SetFloat("_Smoothness", 0.85f);
                if (mat.HasProperty("_Glossiness")) mat.SetFloat("_Glossiness", 0.85f);
                if (mat.HasProperty("_Surface"))
                {
                    mat.SetFloat("_Surface", 1f);
                    mat.SetInt("_SrcBlend", (int)UnityEngine.Rendering.BlendMode.SrcAlpha);
                    mat.SetInt("_DstBlend", (int)UnityEngine.Rendering.BlendMode.OneMinusSrcAlpha);
                    mat.SetInt("_ZWrite", 0);
                    mat.renderQueue = 3000;
                    mat.EnableKeyword("_SURFACE_TYPE_TRANSPARENT");
                }
            }
            else
            {
                mat = new Material(_cachedToonShader);
                mat.color = color;
                if (mat.HasProperty("_BaseColor")) mat.SetColor("_BaseColor", color);
                if (mat.HasProperty("_OutlineWidth")) mat.SetFloat("_OutlineWidth", outlineWidth);
                if (mat.HasProperty("_Smoothness")) mat.SetFloat("_Smoothness", 0.22f);
                if (mat.HasProperty("_Glossiness")) mat.SetFloat("_Glossiness", 0.22f);
            }

            _matCache[key] = mat;
            return mat;
        }

        public static Color Hex(string hex, float alpha = 1f)
        {
            if (ColorUtility.TryParseHtmlString(hex, out Color c))
            {
                c.a = alpha;
                return c;
            }
            return Color.white;
        }

        /// <summary>
        /// กล่องขอบมน 6 ด้าน (6-Face Subdivided Bevel Cube) ไม่มีจุดขั้วทับกัน จึงไม่เกิดรอยดาวสีดำบนแปลงดินแบนๆ
        /// </summary>
        public static Mesh GetRoundedBoxMesh()
        {
            if (_roundedBoxMesh != null) return _roundedBoxMesh;

            const int div = 6;
            const float radius = 0.12f;
            const float inner = 0.5f - radius;

            List<Vector3> verts = new List<Vector3>();
            List<Vector3> norms = new List<Vector3>();
            List<int> tris = new List<int>();

            Vector3[] faceNormals =
            {
                Vector3.up, Vector3.down,
                Vector3.forward, Vector3.back,
                Vector3.right, Vector3.left
            };
            Vector3[] faceRight =
            {
                Vector3.right, Vector3.right,
                Vector3.left, Vector3.right,
                Vector3.forward, Vector3.back
            };
            Vector3[] faceUp =
            {
                Vector3.forward, Vector3.back,
                Vector3.up, Vector3.up,
                Vector3.up, Vector3.up
            };

            for (int f = 0; f < 6; f++)
            {
                int baseIdx = verts.Count;
                Vector3 fn = faceNormals[f];
                Vector3 fr = faceRight[f];
                Vector3 fu = faceUp[f];

                for (int y = 0; y <= div; y++)
                {
                    float ty = (float)y / div - 0.5f;
                    for (int x = 0; x <= div; x++)
                    {
                        float tx = (float)x / div - 0.5f;
                        Vector3 cubePt = fn * 0.5f + fr * tx + fu * ty;
                        Vector3 core = new Vector3(
                            Mathf.Clamp(cubePt.x, -inner, inner),
                            Mathf.Clamp(cubePt.y, -inner, inner),
                            Mathf.Clamp(cubePt.z, -inner, inner)
                        );
                        Vector3 diff = cubePt - core;
                        Vector3 nrm = diff.sqrMagnitude > 1e-6f ? diff.normalized : fn;
                        verts.Add(core + nrm * radius);
                        norms.Add(nrm);
                    }
                }

                int stride = div + 1;
                for (int y = 0; y < div; y++)
                {
                    for (int x = 0; x < div; x++)
                    {
                        int i0 = baseIdx + y * stride + x;
                        int i1 = i0 + 1;
                        int i2 = i0 + stride;
                        int i3 = i2 + 1;
                        tris.Add(i0); tris.Add(i2); tris.Add(i1);
                        tris.Add(i1); tris.Add(i2); tris.Add(i3);
                    }
                }
            }

            _roundedBoxMesh = new Mesh { name = "CozyRoundedBoxClean" };
            _roundedBoxMesh.SetVertices(verts);
            _roundedBoxMesh.SetNormals(norms);
            _roundedBoxMesh.SetTriangles(tris, 0);
            _roundedBoxMesh.RecalculateBounds();
            return _roundedBoxMesh;
        }

        public static Mesh GetTaperedLatheMesh()
        {
            if (_coneLatheMesh != null) return _coneLatheMesh;

            int radial = 16;
            int stacks = 10;
            List<Vector3> verts = new List<Vector3>();
            List<int> tris = new List<int>();

            for (int s = 0; s <= stacks; s++)
            {
                float t = (float)s / stacks;
                float profileR = Mathf.Sin(Mathf.Pow(t, 0.65f) * Mathf.PI * 0.88f) * 0.5f;
                float y = t - 0.5f;

                for (int r = 0; r <= radial; r++)
                {
                    float ang = ((float)r / radial) * Mathf.PI * 2f;
                    verts.Add(new Vector3(Mathf.Cos(ang) * profileR, y, Mathf.Sin(ang) * profileR));
                }
            }

            int stride = radial + 1;
            for (int s = 0; s < stacks; s++)
            {
                for (int r = 0; r < radial; r++)
                {
                    int i0 = s * stride + r;
                    int i1 = i0 + 1;
                    int i2 = i0 + stride;
                    int i3 = i2 + 1;
                    tris.Add(i0); tris.Add(i2); tris.Add(i1);
                    tris.Add(i1); tris.Add(i2); tris.Add(i3);
                }
            }

            _coneLatheMesh = new Mesh { name = "CozyPlumpCone" };
            _coneLatheMesh.SetVertices(verts);
            _coneLatheMesh.SetTriangles(tris, 0);
            _coneLatheMesh.RecalculateNormals();
            _coneLatheMesh.RecalculateBounds();
            return _coneLatheMesh;
        }

        public static GameObject CreatePart(string name, Transform parent, PrimitiveType type, Vector3 localPos, Vector3 localScale, Color color, Vector3 localEuler = default, float outline = 0.015f, bool roundedBox = false)
        {
            GameObject go;
            if (roundedBox)
            {
                go = new GameObject(name);
                MeshFilter mf = go.AddComponent<MeshFilter>();
                mf.sharedMesh = GetRoundedBoxMesh();
                MeshRenderer mr = go.AddComponent<MeshRenderer>();
                mr.sharedMaterial = GetToonMaterial(color, outline);
            }
            else
            {
                go = GameObject.CreatePrimitive(type);
                go.name = name;
                Collider col = go.GetComponent<Collider>();
                if (col != null) UnityEngine.Object.DestroyImmediate(col);
                go.GetComponent<MeshRenderer>().sharedMaterial = GetToonMaterial(color, outline);
            }

            go.transform.SetParent(parent, false);
            go.transform.localPosition = localPos;
            go.transform.localEulerAngles = localEuler;
            go.transform.localScale = localScale;
            return go;
        }

        // ====================================================================
        // 1. ตัวละครเอก TWIG แบบปรับแต่งรูปลักษณ์ได้ครบทุกส่วน (เพศ/หน้าตา/ผิว/ตา/ผม/หมวก/เสื้อ/กางเกง/รองเท้า)
        // ====================================================================
        public static GameObject BuildTwigCharacter(Transform parent, out Transform visualRoot, out Transform leftArm, out Transform rightArm, out Transform leftFoot, out Transform rightFoot)
        {
            return BuildTwigCharacter(parent, new CozyAppearance(), out visualRoot, out leftArm, out rightArm, out leftFoot, out rightFoot, out _);
        }

        public static GameObject BuildTwigCharacter(
            Transform parent,
            CozyAppearance app,
            out Transform visualRoot,
            out Transform leftArm,
            out Transform rightArm,
            out Transform leftFoot,
            out Transform rightFoot,
            out Transform heldItemSocket)
        {
            if (app == null) app = new CozyAppearance();
            GameObject root = new GameObject("Twig_Player");
            root.transform.SetParent(parent, false);

            GameObject vis = new GameObject("VisualModel");
            vis.transform.SetParent(root.transform, false);
            visualRoot = vis.transform;

            int skinIdx = Mathf.Clamp(app.skin, 0, CozyAppearanceOptions.SkinHex.Length - 1);
            int eyeIdx = Mathf.Clamp(app.eye, 0, CozyAppearanceOptions.EyeHex.Length - 1);
            int hairIdx = Mathf.Clamp(app.hair, 0, CozyAppearanceOptions.HairHex.Length - 1);
            int faceIdx = Mathf.Clamp(app.face, 0, 9);
            int hatIdx = Mathf.Clamp(app.hat, 0, CozyAppearanceOptions.HatNames.Length - 1);
            int topIdx = Mathf.Clamp(app.top, 0, CozyAppearanceOptions.TopNames.Length - 1);
            int botIdx = Mathf.Clamp(app.bottom, 0, 9);
            int shoeIdx = Mathf.Clamp(app.shoes, 0, 9);
            bool isFemale = app.gender == 1;

            Color skinCol = Hex(CozyAppearanceOptions.SkinHex[skinIdx]);
            Color skinShade = Color.Lerp(skinCol, Hex("#B56E45"), 0.22f);
            Color eyeCol = Hex(CozyAppearanceOptions.EyeHex[eyeIdx]);
            Color hairCol = Hex(CozyAppearanceOptions.HairHex[hairIdx]);
            Color topMain = Hex(CozyAppearanceOptions.TopMain[topIdx]);
            Color topAcc = Hex(CozyAppearanceOptions.TopAccent[topIdx]);
            Color botCol = Hex(CozyAppearanceOptions.BottomHex[botIdx]);
            Color shoeCol = Hex(CozyAppearanceOptions.ShoeHex[shoeIdx]);

            // --- รองเท้า (3 ทรง 10 สี) ---
            int shoeStyle = CozyAppearanceOptions.ShoeStyle[shoeIdx];
            leftFoot = BuildShoe("LeftBoot", visualRoot, new Vector3(-0.15f, 0.14f, 0.02f), shoeStyle, shoeCol, skinCol);
            rightFoot = BuildShoe("RightBoot", visualRoot, new Vector3(0.15f, 0.14f, 0.02f), shoeStyle, shoeCol, skinCol);

            // --- ชุดท่อนล่าง (0 ขาสั้น / 1 ขายาว / 2 กระโปรง) ---
            int botStyle = CozyAppearanceOptions.BottomStyle[botIdx];
            if (botStyle == 0)
            {
                CreatePart("LegSkinL", visualRoot, PrimitiveType.Cylinder, new Vector3(-0.14f, 0.22f, 0f), new Vector3(0.13f, 0.08f, 0.13f), skinCol, Vector3.zero, 0.011f);
                CreatePart("LegSkinR", visualRoot, PrimitiveType.Cylinder, new Vector3(0.14f, 0.22f, 0f), new Vector3(0.13f, 0.08f, 0.13f), skinCol, Vector3.zero, 0.011f);
                CreatePart("Shorts", visualRoot, PrimitiveType.Sphere, new Vector3(0f, 0.33f, 0f), new Vector3(0.43f, 0.24f, 0.37f), botCol, Vector3.zero, 0.014f);
            }
            else if (botStyle == 1)
            {
                CreatePart("PantLegL", visualRoot, PrimitiveType.Cylinder, new Vector3(-0.14f, 0.23f, 0f), new Vector3(0.16f, 0.11f, 0.16f), botCol, Vector3.zero, 0.013f);
                CreatePart("PantLegR", visualRoot, PrimitiveType.Cylinder, new Vector3(0.14f, 0.23f, 0f), new Vector3(0.16f, 0.11f, 0.16f), botCol, Vector3.zero, 0.013f);
                CreatePart("PantsHip", visualRoot, PrimitiveType.Sphere, new Vector3(0f, 0.34f, 0f), new Vector3(0.43f, 0.24f, 0.37f), botCol, Vector3.zero, 0.014f);
            }
            else
            {
                CreatePart("LegSkinL", visualRoot, PrimitiveType.Cylinder, new Vector3(-0.13f, 0.22f, 0f), new Vector3(0.12f, 0.08f, 0.12f), skinCol, Vector3.zero, 0.011f);
                CreatePart("LegSkinR", visualRoot, PrimitiveType.Cylinder, new Vector3(0.13f, 0.22f, 0f), new Vector3(0.12f, 0.08f, 0.12f), skinCol, Vector3.zero, 0.011f);
                CreatePart("SkirtCone", visualRoot, PrimitiveType.Cylinder, new Vector3(0f, 0.33f, 0f), new Vector3(0.48f, 0.11f, 0.44f), botCol, Vector3.zero, 0.015f);
                CreatePart("SkirtHem", visualRoot, PrimitiveType.Cylinder, new Vector3(0f, 0.26f, 0f), new Vector3(0.54f, 0.04f, 0.49f), Color.Lerp(botCol, Color.white, 0.22f), Vector3.zero, 0.012f);
            }

            // --- ชุดท่อนบน (พื้นฐาน 10 แบบ + แฟชั่นคราฟพิเศษ 4 แบบ) ---
            int topStyle = CozyAppearanceOptions.TopStyle[topIdx];
            Color sleeveCol = topMain;
            if (topStyle == 0)
            {
                CreatePart("ShirtInner", visualRoot, PrimitiveType.Sphere, new Vector3(0f, 0.52f, 0.03f), new Vector3(0.44f, 0.42f, 0.38f), topAcc, Vector3.zero, 0.013f);
                CreatePart("VestBody", visualRoot, PrimitiveType.Sphere, new Vector3(0f, 0.52f, -0.01f), new Vector3(0.50f, 0.42f, 0.42f), topMain, Vector3.zero, 0.016f, true);
                if (topIdx == 12) // กิโมโนซากุระ: สายคาดเอวโอบิสีแดง
                    CreatePart("KimonoObi", visualRoot, PrimitiveType.Cylinder, new Vector3(0f, 0.44f, 0f), new Vector3(0.49f, 0.055f, 0.43f), topAcc, Vector3.zero, 0.012f);
                sleeveCol = Color.Lerp(topMain, Color.white, 0.15f);
            }
            else if (topStyle == 2)
            {
                CreatePart("HoodieBody", visualRoot, PrimitiveType.Sphere, new Vector3(0f, 0.52f, 0f), new Vector3(0.51f, 0.44f, 0.43f), topMain, Vector3.zero, 0.016f);
                CreatePart("FrontPocket", visualRoot, PrimitiveType.Cube, new Vector3(0f, 0.43f, 0.19f), new Vector3(0.24f, 0.11f, 0.06f), topAcc, Vector3.zero, 0.01f, true);
                CreatePart("BackHood", visualRoot, PrimitiveType.Sphere, new Vector3(0f, 0.72f, -0.15f), new Vector3(0.34f, 0.15f, 0.18f), topAcc, Vector3.zero, 0.012f);
            }
            else if (topStyle == 3)
            {
                CreatePart("StripeBase", visualRoot, PrimitiveType.Sphere, new Vector3(0f, 0.52f, 0f), new Vector3(0.48f, 0.42f, 0.41f), topIdx == 13 ? topMain : topAcc, Vector3.zero, 0.015f);
                CreatePart("Stripe1", visualRoot, PrimitiveType.Cylinder, new Vector3(0f, 0.56f, 0f), new Vector3(0.47f, 0.035f, 0.40f), topIdx == 13 ? topAcc : topMain, Vector3.zero, 0.01f);
                CreatePart("Stripe2", visualRoot, PrimitiveType.Cylinder, new Vector3(0f, 0.45f, 0f), new Vector3(0.46f, 0.035f, 0.39f), topIdx == 13 ? topAcc : topMain, Vector3.zero, 0.01f);
                if (topIdx == 13) // ชุดผึ้งน้อยมีปีกใสข้างหลัง!
                {
                    CreatePart("BeeWingL", visualRoot, PrimitiveType.Sphere, new Vector3(-0.14f, 0.60f, -0.22f), new Vector3(0.18f, 0.24f, 0.05f), Hex("#E0F2FE"), new Vector3(0f, 20f, 22f), 0.008f);
                    CreatePart("BeeWingR", visualRoot, PrimitiveType.Sphere, new Vector3(0.14f, 0.60f, -0.22f), new Vector3(0.18f, 0.24f, 0.05f), Hex("#E0F2FE"), new Vector3(0f, -20f, -22f), 0.008f);
                }
                else
                    CreatePart("SailorCollar", visualRoot, PrimitiveType.Cube, new Vector3(0f, 0.67f, -0.03f), new Vector3(0.34f, 0.06f, 0.30f), topMain, Vector3.zero, 0.011f, true);
            }
            else if (topStyle == 4)
            {
                CreatePart("InnerTee", visualRoot, PrimitiveType.Sphere, new Vector3(0f, 0.53f, 0f), new Vector3(0.47f, 0.42f, 0.40f), topAcc, Vector3.zero, 0.014f);
                CreatePart("OverallsBib", visualRoot, PrimitiveType.Cube, new Vector3(0f, 0.49f, 0.02f), new Vector3(0.36f, 0.28f, 0.40f), topMain, Vector3.zero, 0.015f, true);
                CreatePart("ButtonL", visualRoot, PrimitiveType.Sphere, new Vector3(-0.11f, 0.60f, 0.22f), Vector3.one * 0.05f, Hex("#FACC15"), Vector3.zero, 0f);
                CreatePart("ButtonR", visualRoot, PrimitiveType.Sphere, new Vector3(0.11f, 0.60f, 0.22f), Vector3.one * 0.05f, Hex("#FACC15"), Vector3.zero, 0f);
                sleeveCol = topAcc;
            }
            else if (topStyle == 7)
            {
                CreatePart("BaseShirt", visualRoot, PrimitiveType.Sphere, new Vector3(0f, 0.52f, 0f), new Vector3(0.48f, 0.42f, 0.40f), topAcc, Vector3.zero, 0.015f);
                CreatePart("ApronFront", visualRoot, PrimitiveType.Cube, new Vector3(0f, 0.47f, 0.14f), new Vector3(0.30f, 0.32f, 0.14f), topMain, Vector3.zero, 0.013f, true);
                if (topIdx == 10) // เมดคาเฟ่มีโบว์อกสีชมพู
                    CreatePart("MaidBow", visualRoot, PrimitiveType.Cube, new Vector3(0f, 0.63f, 0.21f), new Vector3(0.15f, 0.08f, 0.06f), Hex("#EC4899"), Vector3.zero, 0.008f, true);
                sleeveCol = topAcc;
            }
            else if (topStyle == 8)
            {
                CreatePart("TankTop", visualRoot, PrimitiveType.Sphere, new Vector3(0f, 0.52f, 0f), new Vector3(0.46f, 0.41f, 0.39f), topMain, Vector3.zero, 0.015f);
                CreatePart("TankTrim", visualRoot, PrimitiveType.Cylinder, new Vector3(0f, 0.66f, 0f), new Vector3(0.34f, 0.03f, 0.31f), topAcc, Vector3.zero, 0.01f);
                sleeveCol = skinCol;
            }
            else
            {
                CreatePart("ShirtMain", visualRoot, PrimitiveType.Sphere, new Vector3(0f, 0.52f, 0f), new Vector3(0.49f, 0.43f, 0.41f), topMain, Vector3.zero, 0.016f);
                CreatePart("CollarRing", visualRoot, PrimitiveType.Cylinder, new Vector3(0f, 0.68f, 0.01f), new Vector3(0.30f, 0.035f, 0.28f), topAcc, Vector3.zero, 0.01f);
                if (topStyle == 6)
                {
                    CreatePart("ZipLine", visualRoot, PrimitiveType.Cube, new Vector3(0f, 0.51f, 0.21f), new Vector3(0.04f, 0.30f, 0.03f), topAcc, Vector3.zero, 0f);
                    if (topIdx == 11) // โค้ทกัปตันทะเลอินธนูทอง
                    {
                        CreatePart("EpauletL", visualRoot, PrimitiveType.Cube, new Vector3(-0.22f, 0.67f, 0f), new Vector3(0.12f, 0.05f, 0.16f), Hex("#FACC15"), Vector3.zero, 0.008f, true);
                        CreatePart("EpauletR", visualRoot, PrimitiveType.Cube, new Vector3(0.22f, 0.67f, 0f), new Vector3(0.12f, 0.05f, 0.16f), Hex("#FACC15"), Vector3.zero, 0.008f, true);
                    }
                }
            }

            // --- แขนซ้าย-ขวา ---
            GameObject lArmPivot = new GameObject("LeftArmPivot");
            lArmPivot.transform.SetParent(visualRoot, false);
            lArmPivot.transform.localPosition = new Vector3(-0.28f, 0.62f, 0f);
            CreatePart("SleeveL", lArmPivot.transform, PrimitiveType.Capsule, new Vector3(-0.04f, -0.10f, 0f), new Vector3(0.15f, 0.14f, 0.15f), sleeveCol, new Vector3(0, 0, -18f), 0.013f);
            CreatePart("HandL", lArmPivot.transform, PrimitiveType.Sphere, new Vector3(-0.08f, -0.22f, 0f), new Vector3(0.15f, 0.15f, 0.15f), skinCol, Vector3.zero, 0.013f);
            leftArm = lArmPivot.transform;

            GameObject rArmPivot = new GameObject("RightArmPivot");
            rArmPivot.transform.SetParent(visualRoot, false);
            rArmPivot.transform.localPosition = new Vector3(0.28f, 0.62f, 0f);
            CreatePart("SleeveR", rArmPivot.transform, PrimitiveType.Capsule, new Vector3(0.04f, -0.10f, 0f), new Vector3(0.15f, 0.14f, 0.15f), sleeveCol, new Vector3(0, 0, 18f), 0.013f);
            CreatePart("HandR", rArmPivot.transform, PrimitiveType.Sphere, new Vector3(0.08f, -0.22f, 0f), new Vector3(0.15f, 0.15f, 0.15f), skinCol, Vector3.zero, 0.013f);
            rightArm = rArmPivot.transform;

            // --- หัว Chibi + หู + จมูกเล็กน่ารักสไตล์คน ---
            CreatePart("ChibiHead", visualRoot, PrimitiveType.Sphere, new Vector3(0f, 1.00f, 0f), new Vector3(0.67f, 0.62f, 0.63f), skinCol, Vector3.zero, 0.017f);
            CreatePart("EarL", visualRoot, PrimitiveType.Sphere, new Vector3(-0.33f, 0.97f, 0f), new Vector3(0.11f, 0.14f, 0.09f), skinShade, Vector3.zero, 0.011f);
            CreatePart("EarR", visualRoot, PrimitiveType.Sphere, new Vector3(0.33f, 0.97f, 0f), new Vector3(0.11f, 0.14f, 0.09f), skinShade, Vector3.zero, 0.011f);
            CreatePart("Nose", visualRoot, PrimitiveType.Sphere, new Vector3(0f, 0.95f, 0.315f), new Vector3(0.036f, 0.030f, 0.034f), skinShade, Vector3.zero, 0.004f);

            // --- หน้าตา 10 แบบ + สีตา 10 สี + คิ้ว + ตาขาว + ขนตา ---
            BuildFaceExpression(visualRoot, faceIdx, eyeCol, hairCol, isFemale);

            // --- ทรงผมตามเพศ + สีผม 10 สี ---
            CreatePart("HairBack", visualRoot, PrimitiveType.Sphere, new Vector3(0f, 1.03f, -0.08f), new Vector3(0.69f, 0.58f, 0.58f), hairCol, Vector3.zero, 0.015f);
            CreatePart("HairBangs", visualRoot, PrimitiveType.Sphere, new Vector3(0f, 1.16f, 0.22f), new Vector3(0.46f, 0.16f, 0.22f), hairCol, new Vector3(14f, 0f, 0f), 0.013f);
            if (isFemale)
            {
                CreatePart("SideLockL", visualRoot, PrimitiveType.Capsule, new Vector3(-0.32f, 0.91f, 0.14f), new Vector3(0.14f, 0.19f, 0.15f), hairCol, new Vector3(6f, 0f, 8f), 0.013f);
                CreatePart("SideLockR", visualRoot, PrimitiveType.Capsule, new Vector3(0.32f, 0.91f, 0.14f), new Vector3(0.14f, 0.19f, 0.15f), hairCol, new Vector3(6f, 0f, -8f), 0.013f);
                CreatePart("Ponytail", visualRoot, PrimitiveType.Sphere, new Vector3(0f, 0.92f, -0.36f), new Vector3(0.28f, 0.34f, 0.24f), hairCol, new Vector3(-18f, 0f, 0f), 0.014f);
            }
            else
            {
                CreatePart("HairTuftL", visualRoot, PrimitiveType.Sphere, new Vector3(-0.30f, 1.03f, 0.12f), new Vector3(0.18f, 0.22f, 0.20f), hairCol, new Vector3(0, 0, 18f), 0.013f);
                CreatePart("HairTuftR", visualRoot, PrimitiveType.Sphere, new Vector3(0.30f, 1.03f, 0.12f), new Vector3(0.18f, 0.22f, 0.20f), hairCol, new Vector3(0, 0, -18f), 0.013f);
            }

            // --- หมวก / เครื่องประดับหัว (10 แบบ + 4 แบบคราฟพิเศษ) ---
            BuildHeadwear(visualRoot, hatIdx, hairCol, isFemale);

            // --- จุดชูไอเท็มเหนือหัว (Held Item Socket) ---
            GameObject holdGo = new GameObject("HeldItemSocket");
            holdGo.transform.SetParent(visualRoot, false);
            holdGo.transform.localPosition = new Vector3(0f, 1.68f, 0.08f);
            heldItemSocket = holdGo.transform;

            return root;
        }

        private static Transform BuildShoe(string name, Transform parent, Vector3 pos, int style, Color shoeCol, Color skinCol)
        {
            GameObject pivot = new GameObject(name);
            pivot.transform.SetParent(parent, false);
            pivot.transform.localPosition = pos;

            if (style == 1) // รองเท้าผ้าใบมีหัวสีขาว
            {
                CreatePart("SneakerBody", pivot.transform, PrimitiveType.Capsule, Vector3.zero, new Vector3(0.18f, 0.13f, 0.24f), shoeCol, Vector3.zero, 0.013f);
                CreatePart("ToeCap", pivot.transform, PrimitiveType.Sphere, new Vector3(0f, -0.02f, 0.09f), new Vector3(0.17f, 0.10f, 0.12f), Hex("#F8FAFC"), Vector3.zero, 0.01f);
            }
            else if (style == 2) // รองเท้าแตะไม้
            {
                CreatePart("FootSkin", pivot.transform, PrimitiveType.Capsule, new Vector3(0f, 0.01f, 0f), new Vector3(0.16f, 0.10f, 0.21f), skinCol, Vector3.zero, 0.011f);
                CreatePart("SandalSole", pivot.transform, PrimitiveType.Cube, new Vector3(0f, -0.05f, 0f), new Vector3(0.18f, 0.05f, 0.24f), shoeCol, Vector3.zero, 0.011f, true);
                CreatePart("Strap", pivot.transform, PrimitiveType.Cube, new Vector3(0f, 0.04f, 0.03f), new Vector3(0.18f, 0.04f, 0.07f), shoeCol, Vector3.zero, 0.009f, true);
            }
            else // รองเท้าบูทชาวไร่
            {
                CreatePart("BootBody", pivot.transform, PrimitiveType.Capsule, Vector3.zero, new Vector3(0.18f, 0.14f, 0.24f), shoeCol, Vector3.zero, 0.014f);
            }
            return pivot.transform;
        }

        private static void BuildFaceExpression(Transform vis, int face, Color eyeCol, Color hairCol, bool isFemale)
        {
            Color dark = Hex("#241710");
            Color browCol = Color.Lerp(hairCol, dark, 0.35f);
            float blushScale = (face == 7 || face == 8) ? 1.35f : 1.0f;
            CreatePart("CheekL", vis, PrimitiveType.Sphere, new Vector3(-0.21f, 0.91f, 0.265f), new Vector3(0.10f * blushScale, 0.055f * blushScale, 0.045f), Hex("#F68E8E"), Vector3.zero, 0f);
            CreatePart("CheekR", vis, PrimitiveType.Sphere, new Vector3(0.21f, 0.91f, 0.265f), new Vector3(0.10f * blushScale, 0.055f * blushScale, 0.045f), Hex("#F68E8E"), Vector3.zero, 0f);

            // คิ้วคู่จิ๋วแสดงอารมณ์แบบคน
            float browTilt = (face == 3 || face == 8) ? -10f : (face == 5 || face == 7 ? 10f : 4f);
            CreatePart("BrowL", vis, PrimitiveType.Cube, new Vector3(-0.135f, 1.085f, 0.295f), new Vector3(0.088f, 0.020f, 0.03f), browCol, new Vector3(0f, 0f, browTilt), 0f, true);
            CreatePart("BrowR", vis, PrimitiveType.Cube, new Vector3(0.135f, 1.085f, 0.295f), new Vector3(0.088f, 0.020f, 0.03f), browCol, new Vector3(0f, 0f, -browTilt), 0f, true);

            bool closedL = (face == 2 || face == 7);
            bool closedR = (face == 2 || face == 4 || face == 7);
            float eyeSize = (face == 1 || face == 5 || face == 8) ? 1.18f : 1.0f;

            if (closedL)
                CreatePart("ClosedEyeL", vis, PrimitiveType.Cube, new Vector3(-0.135f, 0.99f, 0.30f), new Vector3(0.105f, 0.028f, 0.04f), dark, new Vector3(0f, 0f, -12f), 0f, true);
            else
                BuildOpenEye(vis, "L", -0.135f, eyeCol, eyeSize, face == 3, isFemale);

            if (closedR)
                CreatePart("ClosedEyeR", vis, PrimitiveType.Cube, new Vector3(0.135f, 0.99f, 0.30f), new Vector3(0.105f, 0.028f, 0.04f), dark, new Vector3(0f, 0f, 12f), 0f, true);
            else
                BuildOpenEye(vis, "R", 0.135f, eyeCol, eyeSize, face == 3, isFemale);

            // แว่นกันแดดจิ๋วสุดเท่สำหรับหน้าแบบที่ 10 (face == 9)
            if (face == 9)
            {
                CreatePart("GlassL", vis, PrimitiveType.Cube, new Vector3(-0.135f, 0.99f, 0.33f), new Vector3(0.15f, 0.10f, 0.04f), Hex("#1F2937"), Vector3.zero, 0.008f, true);
                CreatePart("GlassR", vis, PrimitiveType.Cube, new Vector3(0.135f, 0.99f, 0.33f), new Vector3(0.15f, 0.10f, 0.04f), Hex("#1F2937"), Vector3.zero, 0.008f, true);
                CreatePart("GlassBridge", vis, PrimitiveType.Cube, new Vector3(0f, 1.00f, 0.33f), new Vector3(0.12f, 0.025f, 0.03f), Hex("#FACC15"), Vector3.zero, 0f);
            }

            // ปากตามอารมณ์
            if (face == 5 || face == 7) // อ้าปากดีใจ
                CreatePart("MouthOpen", vis, PrimitiveType.Sphere, new Vector3(0f, 0.875f, 0.295f), new Vector3(0.085f, 0.065f, 0.045f), Hex("#E05A5A"), Vector3.zero, 0f);
            else if (face == 1 || face == 3) // ปากตัว o เล็กๆ
                CreatePart("MouthO", vis, PrimitiveType.Sphere, new Vector3(0f, 0.875f, 0.295f), new Vector3(0.045f, 0.045f, 0.035f), dark, Vector3.zero, 0f);
            else if (face == 6) // ปากแมว :3
            {
                CreatePart("CatMouthL", vis, PrimitiveType.Sphere, new Vector3(-0.03f, 0.875f, 0.295f), new Vector3(0.055f, 0.028f, 0.035f), dark, new Vector3(0, 0, 15f), 0f);
                CreatePart("CatMouthR", vis, PrimitiveType.Sphere, new Vector3(0.03f, 0.875f, 0.295f), new Vector3(0.055f, 0.028f, 0.035f), dark, new Vector3(0, 0, -15f), 0f);
            }
            else // รอยยิ้มอบอุ่น
                CreatePart("Smile", vis, PrimitiveType.Cube, new Vector3(0f, 0.875f, 0.295f), new Vector3(0.085f, 0.022f, 0.035f), dark, new Vector3(0f, 0f, face == 9 ? 8f : 0f), 0f, true);
        }

        private static void BuildOpenEye(Transform vis, string side, float x, Color irisCol, float sc, bool sleepy, bool lashes)
        {
            Color dark = Hex("#1F140E");
            // ตาขาว (Sclera) + ขอบตาบนให้ดูเป็นดวงตาคนน่ารัก
            CreatePart("EyeWhite" + side, vis, PrimitiveType.Sphere, new Vector3(x, 0.99f, 0.278f), new Vector3(0.115f * sc, 0.125f * sc, 0.05f), Color.white, Vector3.zero, 0f);
            CreatePart("UpperLid" + side, vis, PrimitiveType.Cube, new Vector3(x, 1.045f, 0.298f), new Vector3(0.118f * sc, 0.022f, 0.04f), dark, Vector3.zero, 0f, true);
            // ม่านตา (Iris) + รูม่านตา (Pupil)
            CreatePart("EyeIris" + side, vis, PrimitiveType.Sphere, new Vector3(x, 0.988f, 0.295f), new Vector3(0.080f * sc, 0.105f * sc, 0.05f), irisCol, Vector3.zero, 0f);
            CreatePart("EyePupil" + side, vis, PrimitiveType.Sphere, new Vector3(x, 0.986f, 0.308f), new Vector3(0.044f * sc, 0.058f * sc, 0.035f), dark, Vector3.zero, 0f);
            // แววตาวิ้งๆ 2 จุด
            CreatePart("EyeShine1" + side, vis, PrimitiveType.Sphere, new Vector3(x - 0.018f, 1.015f, 0.322f), Vector3.one * (0.028f * sc), Color.white, Vector3.zero, 0f);
            CreatePart("EyeShine2" + side, vis, PrimitiveType.Sphere, new Vector3(x + 0.020f, 0.968f, 0.320f), Vector3.one * (0.016f * sc), Color.white, Vector3.zero, 0f);

            if (sleepy)
                CreatePart("SleepLid" + side, vis, PrimitiveType.Cube, new Vector3(x, 1.028f, 0.312f), new Vector3(0.115f, 0.042f, 0.05f), Hex("#D9A982"), Vector3.zero, 0f, true);
            if (lashes)
            {
                float dir = x < 0 ? -1f : 1f;
                CreatePart("Lash" + side, vis, PrimitiveType.Cube, new Vector3(x + dir * 0.055f, 1.038f, 0.302f), new Vector3(0.045f, 0.018f, 0.03f), dark, new Vector3(0f, 0f, -dir * 25f), 0f);
            }
        }

        private static void BuildHeadwear(Transform vis, int hat, Color hairCol, bool isFemale)
        {
            if (hat == 0) // ไม่ใส่หมวก โชว์ผมเต็มหัว + โบว์สำหรับผู้หญิง
            {
                CreatePart("HairCrown", vis, PrimitiveType.Sphere, new Vector3(0f, 1.13f, -0.02f), new Vector3(0.70f, 0.44f, 0.68f), hairCol, Vector3.zero, 0.015f);
                CreatePart("Ahoge", vis, PrimitiveType.Sphere, new Vector3(0.04f, 1.37f, 0.02f), new Vector3(0.08f, 0.16f, 0.08f), hairCol, new Vector3(0, 0, -24f), 0.01f);
                if (isFemale)
                    CreatePart("HairBow", vis, PrimitiveType.Cube, new Vector3(0.24f, 1.24f, 0.12f), new Vector3(0.16f, 0.10f, 0.08f), Hex("#F472B6"), new Vector3(0, -25f, -15f), 0.01f, true);
                return;
            }
            if (hat == 1) // หมวกแก๊ปขาวใบโคลเวอร์ประจำตัว Twig
            {
                CreatePart("CapDome", vis, PrimitiveType.Sphere, new Vector3(0f, 1.17f, -0.01f), new Vector3(0.72f, 0.44f, 0.70f), Color.white, new Vector3(-6f, 0f, 0f), 0.016f);
                CreatePart("CapBrim", vis, PrimitiveType.Sphere, new Vector3(0f, 1.12f, 0.28f), new Vector3(0.54f, 0.10f, 0.40f), Hex("#F3F4F6"), new Vector3(10f, 0f, 0f), 0.014f);
                CreatePart("CapBtn", vis, PrimitiveType.Sphere, new Vector3(0f, 1.39f, -0.02f), new Vector3(0.10f, 0.06f, 0.10f), Hex("#5BB347"), Vector3.zero, 0.008f);
                Vector3 bc = new Vector3(0f, 1.24f, 0.33f);
                CreatePart("CloverT", vis, PrimitiveType.Sphere, bc + new Vector3(0f, 0.04f, 0f), new Vector3(0.07f, 0.07f, 0.04f), Hex("#58B947"), Vector3.zero, 0.006f);
                CreatePart("CloverL", vis, PrimitiveType.Sphere, bc + new Vector3(-0.04f, 0f, 0f), new Vector3(0.07f, 0.07f, 0.04f), Hex("#58B947"), Vector3.zero, 0.006f);
                CreatePart("CloverR", vis, PrimitiveType.Sphere, bc + new Vector3(0.04f, 0f, 0f), new Vector3(0.07f, 0.07f, 0.04f), Hex("#58B947"), Vector3.zero, 0.006f);
            }
            else if (hat == 2) // หมวกฟางชาวไร่
            {
                CreatePart("StrawBrim", vis, PrimitiveType.Cylinder, new Vector3(0f, 1.17f, 0f), new Vector3(1.06f, 0.03f, 1.02f), Hex("#E9C46A"), Vector3.zero, 0.015f);
                CreatePart("StrawTop", vis, PrimitiveType.Cylinder, new Vector3(0f, 1.28f, 0f), new Vector3(0.62f, 0.11f, 0.60f), Hex("#E9C46A"), Vector3.zero, 0.015f);
                CreatePart("StrawBand", vis, PrimitiveType.Cylinder, new Vector3(0f, 1.21f, 0f), new Vector3(0.64f, 0.035f, 0.62f), Hex("#E5534B"), Vector3.zero, 0.01f);
            }
            else if (hat == 3) // หมวกไหมพรมบีนนี่
            {
                CreatePart("Beanie", vis, PrimitiveType.Sphere, new Vector3(0f, 1.19f, -0.02f), new Vector3(0.72f, 0.46f, 0.70f), Hex("#E5534B"), Vector3.zero, 0.015f);
                CreatePart("PomPom", vis, PrimitiveType.Sphere, new Vector3(0f, 1.44f, -0.03f), Vector3.one * 0.18f, Hex("#FFF7EA"), Vector3.zero, 0.012f);
            }
            else if (hat == 4) // มงกุฎดอกไม้
            {
                CreatePart("HairCrown", vis, PrimitiveType.Sphere, new Vector3(0f, 1.13f, -0.02f), new Vector3(0.70f, 0.44f, 0.68f), hairCol, Vector3.zero, 0.015f);
                string[] cols = { "#F472B6", "#FACC15", "#FB7185", "#A78BFA", "#60A5FA", "#F472B6" };
                for (int i = 0; i < 6; i++)
                {
                    float a = i * 60f * Mathf.Deg2Rad;
                    CreatePart("Flw" + i, vis, PrimitiveType.Sphere, new Vector3(Mathf.Sin(a) * 0.31f, 1.22f, Mathf.Cos(a) * 0.31f), Vector3.one * 0.14f, Hex(cols[i]), Vector3.zero, 0.01f);
                }
            }
            else if (hat == 5) // หูกระต่าย
            {
                CreatePart("HairCrown", vis, PrimitiveType.Sphere, new Vector3(0f, 1.13f, -0.02f), new Vector3(0.70f, 0.44f, 0.68f), hairCol, Vector3.zero, 0.015f);
                CreatePart("BunnyL", vis, PrimitiveType.Capsule, new Vector3(-0.16f, 1.46f, 0.02f), new Vector3(0.14f, 0.22f, 0.09f), Color.white, new Vector3(0, 0, 8f), 0.013f);
                CreatePart("BunnyR", vis, PrimitiveType.Capsule, new Vector3(0.16f, 1.46f, 0.02f), new Vector3(0.14f, 0.22f, 0.09f), Color.white, new Vector3(0, 0, -8f), 0.013f);
                CreatePart("PinkL", vis, PrimitiveType.Capsule, new Vector3(-0.16f, 1.45f, 0.06f), new Vector3(0.08f, 0.15f, 0.04f), Hex("#F9A8D4"), new Vector3(0, 0, 8f), 0f);
                CreatePart("PinkR", vis, PrimitiveType.Capsule, new Vector3(0.16f, 1.45f, 0.06f), new Vector3(0.08f, 0.15f, 0.04f), Hex("#F9A8D4"), new Vector3(0, 0, -8f), 0f);
            }
            else if (hat == 6) // หมวกกบอ๊บๆ
            {
                CreatePart("FrogDome", vis, PrimitiveType.Sphere, new Vector3(0f, 1.17f, 0f), new Vector3(0.73f, 0.44f, 0.71f), Hex("#6CC24A"), Vector3.zero, 0.015f);
                CreatePart("FrogEyeL", vis, PrimitiveType.Sphere, new Vector3(-0.18f, 1.38f, 0.14f), Vector3.one * 0.16f, Hex("#6CC24A"), Vector3.zero, 0.012f);
                CreatePart("FrogEyeR", vis, PrimitiveType.Sphere, new Vector3(0.18f, 1.38f, 0.14f), Vector3.one * 0.16f, Hex("#6CC24A"), Vector3.zero, 0.012f);
                CreatePart("FrogPupilL", vis, PrimitiveType.Sphere, new Vector3(-0.18f, 1.39f, 0.21f), Vector3.one * 0.07f, Hex("#1F2937"), Vector3.zero, 0f);
                CreatePart("FrogPupilR", vis, PrimitiveType.Sphere, new Vector3(0.18f, 1.39f, 0.21f), Vector3.one * 0.07f, Hex("#1F2937"), Vector3.zero, 0f);
            }
            else if (hat == 7) // หมวกเชฟ
            {
                CreatePart("ChefBand", vis, PrimitiveType.Cylinder, new Vector3(0f, 1.24f, 0f), new Vector3(0.64f, 0.08f, 0.62f), Color.white, Vector3.zero, 0.014f);
                CreatePart("ChefPuff", vis, PrimitiveType.Sphere, new Vector3(0f, 1.40f, 0f), new Vector3(0.72f, 0.34f, 0.70f), Color.white, Vector3.zero, 0.015f);
            }
            else if (hat == 8) // หูแมวเหมียว
            {
                CreatePart("HairCrown", vis, PrimitiveType.Sphere, new Vector3(0f, 1.13f, -0.02f), new Vector3(0.70f, 0.44f, 0.68f), hairCol, Vector3.zero, 0.015f);
                CreatePart("CatEarL", vis, PrimitiveType.Cube, new Vector3(-0.23f, 1.33f, 0.05f), new Vector3(0.16f, 0.18f, 0.10f), hairCol, new Vector3(0, 0, 22f), 0.012f, true);
                CreatePart("CatEarR", vis, PrimitiveType.Cube, new Vector3(0.23f, 1.33f, 0.05f), new Vector3(0.16f, 0.18f, 0.10f), hairCol, new Vector3(0, 0, -22f), 0.012f, true);
            }
            else if (hat == 9) // หมวกบักเก็ตสีฟ้าพาสเทล
            {
                CreatePart("BucketBrim", vis, PrimitiveType.Cylinder, new Vector3(0f, 1.15f, 0f), new Vector3(0.86f, 0.04f, 0.84f), Hex("#5B8DEF"), Vector3.zero, 0.014f);
                CreatePart("BucketTop", vis, PrimitiveType.Cylinder, new Vector3(0f, 1.26f, 0f), new Vector3(0.66f, 0.11f, 0.64f), Hex("#5B8DEF"), Vector3.zero, 0.014f);
            }
            else if (hat == 10) // มงกุฎราชาฟาร์มทองคำ
            {
                CreatePart("HairCrown", vis, PrimitiveType.Sphere, new Vector3(0f, 1.13f, -0.02f), new Vector3(0.70f, 0.44f, 0.68f), hairCol, Vector3.zero, 0.015f);
                CreatePart("CrownRing", vis, PrimitiveType.Cylinder, new Vector3(0f, 1.31f, 0f), new Vector3(0.46f, 0.07f, 0.46f), Hex("#FACC15"), Vector3.zero, 0.013f);
                for (int i = 0; i < 5; i++)
                {
                    float a = i * 72f * Mathf.Deg2Rad;
                    CreatePart("CrownSpike" + i, vis, PrimitiveType.Sphere, new Vector3(Mathf.Sin(a) * 0.18f, 1.40f, Mathf.Cos(a) * 0.18f), new Vector3(0.09f, 0.13f, 0.09f), Hex("#FDE047"), Vector3.zero, 0.008f);
                }
                CreatePart("CrownRuby", vis, PrimitiveType.Sphere, new Vector3(0f, 1.32f, 0.23f), Vector3.one * 0.08f, Hex("#EF4444"), Vector3.zero, 0f);
            }
            else if (hat == 11) // หมวกแม่มดพฤกษา
            {
                CreatePart("WitchBrim", vis, PrimitiveType.Cylinder, new Vector3(0f, 1.18f, 0f), new Vector3(1.12f, 0.025f, 1.08f), Hex("#6B21A8"), Vector3.zero, 0.015f);
                CreatePart("WitchBand", vis, PrimitiveType.Cylinder, new Vector3(0f, 1.24f, 0f), new Vector3(0.58f, 0.04f, 0.56f), Hex("#FACC15"), Vector3.zero, 0.01f);
                CreatePart("WitchCone", vis, PrimitiveType.Capsule, new Vector3(0f, 1.46f, -0.04f), new Vector3(0.42f, 0.28f, 0.40f), Hex("#7E22CE"), new Vector3(-16f, 0f, 0f), 0.014f);
            }
            else if (hat == 12) // หมวกกัปตันโจรสลัดทะเล
            {
                CreatePart("CapBase", vis, PrimitiveType.Cube, new Vector3(0f, 1.25f, 0f), new Vector3(0.86f, 0.18f, 0.72f), Hex("#1E293B"), Vector3.zero, 0.015f, true);
                CreatePart("GoldEmblem", vis, PrimitiveType.Sphere, new Vector3(0f, 1.27f, 0.37f), new Vector3(0.14f, 0.14f, 0.05f), Hex("#FACC15"), Vector3.zero, 0.008f);
            }
            else // ที่คาดผมหนวดผึ้งน้อยดุ๊กดิ๊ก (hat == 13)
            {
                CreatePart("HairCrown", vis, PrimitiveType.Sphere, new Vector3(0f, 1.13f, -0.02f), new Vector3(0.70f, 0.44f, 0.68f), hairCol, Vector3.zero, 0.015f);
                CreatePart("AntStemL", vis, PrimitiveType.Cylinder, new Vector3(-0.14f, 1.42f, 0.05f), new Vector3(0.03f, 0.14f, 0.03f), Hex("#1F2937"), new Vector3(0f, 0f, 14f), 0f);
                CreatePart("AntStemR", vis, PrimitiveType.Cylinder, new Vector3(0.14f, 1.42f, 0.05f), new Vector3(0.03f, 0.14f, 0.03f), Hex("#1F2937"), new Vector3(0f, 0f, -14f), 0f);
                CreatePart("AntBallL", vis, PrimitiveType.Sphere, new Vector3(-0.18f, 1.56f, 0.05f), Vector3.one * 0.13f, Hex("#FACC15"), Vector3.zero, 0.01f);
                CreatePart("AntBallR", vis, PrimitiveType.Sphere, new Vector3(0.18f, 1.56f, 0.05f), Vector3.one * 0.13f, Hex("#FACC15"), Vector3.zero, 0.01f);
            }
        }

        // ====================================================================
        // 2. โมเดลไอเท็ม 3D สำหรับให้น้อง Twig ชูไว้เหนือหัวเวลากดเลือกช่อง Hotbar
        // ====================================================================
        public static GameObject BuildHeldItem3D(Transform parent, string itemKey)
        {
            if (string.IsNullOrEmpty(itemKey)) return null;
            GameObject root = new GameObject("HeldItem3D_" + itemKey);
            root.transform.SetParent(parent, false);

            if (CozyItemDB.IsWateringCan(itemKey))
            {
                Color bodyC = itemKey == CozyItemDB.WateringCanGold ? Hex("#F59E0B") :
                              itemKey == CozyItemDB.WateringCanSilver ? Hex("#94A3B8") : Hex("#3B82F6");
                Color spoutC = itemKey == CozyItemDB.WateringCanGold ? Hex("#FEF08A") :
                               itemKey == CozyItemDB.WateringCanSilver ? Hex("#E2E8F0") : Hex("#93C5FD");
                CreatePart("CanBody", root.transform, PrimitiveType.Cylinder, Vector3.zero, new Vector3(0.32f, 0.16f, 0.32f), bodyC, Vector3.zero, 0.012f);
                CreatePart("CanSpout", root.transform, PrimitiveType.Cylinder, new Vector3(0.22f, 0.06f, 0f), new Vector3(0.07f, 0.16f, 0.07f), spoutC, new Vector3(0f, 0f, -52f), 0.01f);
                CreatePart("CanRose", root.transform, PrimitiveType.Sphere, new Vector3(0.34f, 0.16f, 0f), Vector3.one * 0.12f, Hex("#FACC15"), Vector3.zero, 0.01f);
                CreatePart("CanHandle", root.transform, PrimitiveType.Cube, new Vector3(-0.18f, 0.05f, 0f), new Vector3(0.12f, 0.22f, 0.06f), spoutC, Vector3.zero, 0.01f, true);
            }
            else if (itemKey.StartsWith("seed_"))
            {
                string crop = itemKey.Substring(5);
                Color badgeCol = CropThemeColor(crop);
                CreatePart("Packet", root.transform, PrimitiveType.Cube, Vector3.zero, new Vector3(0.34f, 0.42f, 0.09f), Hex("#E6C497"), new Vector3(-10f, 0f, 0f), 0.013f, true);
                CreatePart("TopSeal", root.transform, PrimitiveType.Cube, new Vector3(0f, 0.18f, -0.03f), new Vector3(0.34f, 0.07f, 0.10f), Hex("#C79B67"), new Vector3(-10f, 0f, 0f), 0.01f, true);
                CreatePart("BadgeF", root.transform, PrimitiveType.Sphere, new Vector3(0f, -0.02f, 0.05f), new Vector3(0.20f, 0.20f, 0.05f), badgeCol, Vector3.zero, 0.008f);
                CreatePart("BadgeB", root.transform, PrimitiveType.Sphere, new Vector3(0f, -0.02f, -0.05f), new Vector3(0.20f, 0.20f, 0.05f), badgeCol, Vector3.zero, 0.008f);
            }
            else if (CozyItemDB.IsHoe(itemKey))
            {
                Color bladeC = itemKey == CozyItemDB.HoeGold ? Hex("#FACC15") :
                               itemKey == CozyItemDB.HoeSilver ? Hex("#E2E8F0") : Hex("#94A3B8");
                CreatePart("HoeShaft", root.transform, PrimitiveType.Cylinder, Vector3.zero, new Vector3(0.06f, 0.28f, 0.06f), Hex("#B47B46"), new Vector3(0f, 0f, -25f), 0.01f);
                CreatePart("HoeBlade", root.transform, PrimitiveType.Cube, new Vector3(0.14f, 0.22f, 0f), new Vector3(0.24f, 0.07f, 0.15f), bladeC, new Vector3(0f, 0f, 15f), 0.01f, true);
            }
            else if (CozyItemDB.IsFishingRod(itemKey))
            {
                Color poleC = itemKey == CozyItemDB.FishingRodGold ? Hex("#FACC15") :
                              itemKey == CozyItemDB.FishingRodSilver ? Hex("#38BDF8") : Hex("#D97706");
                CreatePart("RodPole", root.transform, PrimitiveType.Cylinder, Vector3.zero, new Vector3(0.045f, 0.34f, 0.045f), poleC, new Vector3(0f, 0f, -28f), 0.01f);
                CreatePart("Bobber", root.transform, PrimitiveType.Sphere, new Vector3(0.20f, 0.10f, 0f), Vector3.one * 0.12f, Hex("#EF4444"), Vector3.zero, 0.01f);
            }
            else if (itemKey == CozyItemDB.DuckEgg || itemKey == CozyItemDB.ChickenEgg)
            {
                Color col = itemKey == CozyItemDB.DuckEgg ? Hex("#FDE047") : Hex("#FFFBEB");
                CreatePart("Egg", root.transform, PrimitiveType.Sphere, Vector3.zero, new Vector3(0.30f, 0.38f, 0.30f), col, Vector3.zero, 0.013f);
            }
            else if (itemKey == CozyItemDB.Milk)
            {
                CreatePart("MilkBottle", root.transform, PrimitiveType.Cylinder, Vector3.zero, new Vector3(0.24f, 0.20f, 0.24f), Color.white, Vector3.zero, 0.012f);
                CreatePart("MilkCap", root.transform, PrimitiveType.Cylinder, new Vector3(0f, 0.22f, 0f), new Vector3(0.14f, 0.05f, 0.14f), Hex("#60A5FA"), Vector3.zero, 0.01f);
            }
            else if (itemKey == CozyItemDB.MatWood)
            {
                CreatePart("Log1", root.transform, PrimitiveType.Cylinder, new Vector3(0f, -0.05f, 0f), new Vector3(0.18f, 0.22f, 0.18f), Hex("#A16207"), new Vector3(0f, 0f, 90f), 0.011f);
                CreatePart("Log2", root.transform, PrimitiveType.Cylinder, new Vector3(0f, 0.09f, 0f), new Vector3(0.16f, 0.20f, 0.16f), Hex("#CA8A04"), new Vector3(0f, 0f, 90f), 0.011f);
            }
            else if (itemKey == CozyItemDB.MatStone || itemKey == CozyItemDB.MatIron)
            {
                CreatePart("Ore", root.transform, PrimitiveType.Sphere, Vector3.zero, new Vector3(0.34f, 0.28f, 0.30f), itemKey == CozyItemDB.MatIron ? Hex("#CBD5E1") : Hex("#78716C"), Vector3.zero, 0.012f);
            }
            else if (itemKey == CozyItemDB.MatCloth)
            {
                CreatePart("ClothRoll", root.transform, PrimitiveType.Cylinder, Vector3.zero, new Vector3(0.22f, 0.20f, 0.22f), Hex("#FBCFE8"), new Vector3(0f, 0f, 90f), 0.011f);
            }
            else if (itemKey == CozyItemDB.MatPearl)
            {
                CreatePart("Pearl", root.transform, PrimitiveType.Sphere, Vector3.zero, Vector3.one * 0.30f, Hex("#E0F2FE"), Vector3.zero, 0.011f);
            }
            else if (itemKey == CozyItemDB.AnimalFeed)
            {
                CreatePart("FeedBag", root.transform, PrimitiveType.Cube, Vector3.zero, new Vector3(0.32f, 0.38f, 0.18f), Hex("#F59E0B"), Vector3.zero, 0.012f, true);
            }
            else if (itemKey.StartsWith("dec_"))
            {
                GameObject mini = BuildPlacedDecor3D(root.transform, itemKey);
                mini.transform.localPosition = new Vector3(0f, -0.22f, 0f);
                mini.transform.localScale = Vector3.one * 0.36f;
            }
            else if (CozyItemDB.IsFish(itemKey))
            {
                Color fCol = itemKey == "clownfish" ? Hex("#F97316") : (itemKey == "squid" ? Hex("#F472B6") : Hex("#38BDF8"));
                CreatePart("FishBody", root.transform, PrimitiveType.Sphere, Vector3.zero, new Vector3(0.22f, 0.24f, 0.46f), fCol, Vector3.zero, 0.012f);
                CreatePart("FishTail", root.transform, PrimitiveType.Cube, new Vector3(0f, 0f, -0.26f), new Vector3(0.06f, 0.22f, 0.16f), fCol, new Vector3(25f, 0f, 0f), 0.01f, true);
            }
            else
            {
                GameObject cropVis = BuildCropVisual(root.transform, itemKey);
                cropVis.transform.localPosition = new Vector3(0f, -0.18f, 0f);
                cropVis.transform.localScale = Vector3.one * 0.85f;
            }
            return root;
        }

        private static Color CropThemeColor(string crop)
        {
            switch (crop)
            {
                case "herb": return Hex("#58B947");
                case "carrot": return Hex("#F97316");
                case "corn": return Hex("#FACC15");
                case "tomato": return Hex("#EF4444");
                case "pumpkin": return Hex("#EA580C");
                default: return Hex("#E11D48");
            }
        }

        // ====================================================================
        // 3. ร้านอาหาร 3D "TEXT RESTAURANT"
        // ====================================================================
        public static GameObject BuildRestaurant(Transform parent, Vector3 position)
        {
            GameObject root = new GameObject("TextRestaurant_3D");
            root.transform.SetParent(parent, false);
            root.transform.localPosition = position;

            CreatePart("StoneFoundation", root.transform, PrimitiveType.Cube, new Vector3(0f, 0.14f, 0f), new Vector3(4.1f, 0.28f, 2.7f), Hex("#8A8D8F"), Vector3.zero, 0.016f, true);
            CreatePart("MainWalls", root.transform, PrimitiveType.Cube, new Vector3(0f, 1.22f, 0f), new Vector3(3.8f, 1.95f, 2.4f), Hex("#F3E8CE"), Vector3.zero, 0.018f, true);
            CreatePart("WoodWainscot", root.transform, PrimitiveType.Cube, new Vector3(0f, 0.56f, 0f), new Vector3(3.88f, 0.65f, 2.48f), Hex("#845E40"), Vector3.zero, 0.016f, true);

            float[] pillarsX = { -1.86f, -0.15f, 1.86f };
            foreach (float px in pillarsX)
                CreatePart("TimberPillar", root.transform, PrimitiveType.Cube, new Vector3(px, 1.24f, 1.21f), new Vector3(0.14f, 1.96f, 0.12f), Hex("#5E3F28"), Vector3.zero, 0.012f, true);

            Transform roofRoot = new GameObject("GabledRoof").transform;
            roofRoot.SetParent(root.transform, false);
            roofRoot.localPosition = new Vector3(0f, 2.15f, 0f);

            CreatePart("GableWallFill", roofRoot, PrimitiveType.Cube, new Vector3(0f, 0.35f, 0f), new Vector3(3.72f, 0.72f, 1.35f), Hex("#E8DCBF"), Vector3.zero, 0.014f, true);
            CreatePart("RoofSlopeFront", roofRoot, PrimitiveType.Cube, new Vector3(0f, 0.42f, 0.74f), new Vector3(4.25f, 0.18f, 1.78f), Hex("#C96B3B"), new Vector3(29f, 0f, 0f), 0.016f, true);
            CreatePart("RoofSlopeBack", roofRoot, PrimitiveType.Cube, new Vector3(0f, 0.42f, -0.74f), new Vector3(4.25f, 0.18f, 1.78f), Hex("#B35B2F"), new Vector3(-29f, 0f, 0f), 0.016f, true);
            CreatePart("RoofRidgeBeam", roofRoot, PrimitiveType.Cylinder, new Vector3(0f, 0.86f, 0f), new Vector3(0.24f, 2.15f, 0.24f), Hex("#8C4323"), new Vector3(0f, 0f, 90f), 0.014f);

            for (int i = -4; i <= 4; i++)
                CreatePart($"RoofTileRib_{i}", roofRoot, PrimitiveType.Capsule, new Vector3(i * 0.44f, 0.48f, 0.72f), new Vector3(0.11f, 0.86f, 0.11f), Hex("#D97945"), new Vector3(119f, 0f, 0f), 0.008f);

            CreatePart("BrickChimney", root.transform, PrimitiveType.Cube, new Vector3(-1.35f, 2.95f, -0.45f), new Vector3(0.55f, 1.25f, 0.55f), Hex("#C25937"), Vector3.zero, 0.016f, true);
            CreatePart("ChimneyRim", root.transform, PrimitiveType.Cube, new Vector3(-1.35f, 3.58f, -0.45f), new Vector3(0.68f, 0.16f, 0.68f), Hex("#9E4427"), Vector3.zero, 0.014f, true);

            CreatePart("DoorStepStone", root.transform, PrimitiveType.Cylinder, new Vector3(-0.95f, 0.10f, 1.55f), new Vector3(0.95f, 0.10f, 0.65f), Hex("#A6AEB2"), Vector3.zero, 0.012f);
            CreatePart("DoorFrame", root.transform, PrimitiveType.Cube, new Vector3(-0.95f, 0.92f, 1.22f), new Vector3(0.92f, 1.38f, 0.16f), Hex("#543622"), Vector3.zero, 0.014f, true);
            CreatePart("WoodDoor", root.transform, PrimitiveType.Cube, new Vector3(-0.95f, 0.88f, 1.26f), new Vector3(0.74f, 1.24f, 0.14f), Hex("#7A4F31"), Vector3.zero, 0.012f, true);
            CreatePart("DoorKnob", root.transform, PrimitiveType.Sphere, new Vector3(-0.72f, 0.85f, 1.35f), new Vector3(0.09f, 0.09f, 0.09f), Hex("#FBBF24"), Vector3.zero, 0.008f);
            CreatePart("GreenAwning", root.transform, PrimitiveType.Cube, new Vector3(-0.95f, 1.66f, 1.46f), new Vector3(1.12f, 0.16f, 0.56f), Hex("#8EB554"), new Vector3(18f, 0f, 0f), 0.014f, true);

            CreatePart("WindowFrame", root.transform, PrimitiveType.Cube, new Vector3(0.78f, 1.15f, 1.22f), new Vector3(1.36f, 0.86f, 0.16f), Hex("#543622"), Vector3.zero, 0.014f, true);
            CreatePart("WindowGlow", root.transform, PrimitiveType.Cube, new Vector3(0.78f, 1.15f, 1.26f), new Vector3(1.18f, 0.68f, 0.12f), Hex("#FFF2A6"), Vector3.zero, 0.008f, true);
            CreatePart("FlowerBox", root.transform, PrimitiveType.Cube, new Vector3(0.78f, 0.66f, 1.36f), new Vector3(1.28f, 0.22f, 0.28f), Hex("#9A653D"), Vector3.zero, 0.012f, true);
            CreatePart("Flower1", root.transform, PrimitiveType.Sphere, new Vector3(0.45f, 0.82f, 1.36f), new Vector3(0.24f, 0.20f, 0.22f), Hex("#F472B6"), Vector3.zero, 0.01f);
            CreatePart("Flower2", root.transform, PrimitiveType.Sphere, new Vector3(0.78f, 0.84f, 1.36f), new Vector3(0.26f, 0.22f, 0.22f), Hex("#FBBF24"), Vector3.zero, 0.01f);
            CreatePart("Flower3", root.transform, PrimitiveType.Sphere, new Vector3(1.10f, 0.82f, 1.36f), new Vector3(0.24f, 0.20f, 0.22f), Hex("#FB7185"), Vector3.zero, 0.01f);

            CreatePart("SignBoard", root.transform, PrimitiveType.Cube, new Vector3(0.55f, 2.48f, 1.38f), new Vector3(2.25f, 0.62f, 0.18f), Hex("#DF8B3B"), Vector3.zero, 0.016f, true);
            CreatePart("ChefHatPuff", root.transform, PrimitiveType.Sphere, new Vector3(1.38f, 2.95f, 1.40f), new Vector3(0.54f, 0.42f, 0.34f), Color.white, Vector3.zero, 0.014f);

            CreatePart("MailPost", root.transform, PrimitiveType.Cylinder, new Vector3(2.55f, 0.48f, 0.85f), new Vector3(0.18f, 0.48f, 0.18f), Hex("#B7B0A4"), Vector3.zero, 0.012f);
            CreatePart("MailBoxBody", root.transform, PrimitiveType.Cube, new Vector3(2.55f, 1.05f, 0.85f), new Vector3(0.46f, 0.38f, 0.58f), Hex("#C9473D"), Vector3.zero, 0.015f, true);

            BoxCollider col = root.AddComponent<BoxCollider>();
            col.center = new Vector3(0f, 1.2f, 0f);
            col.size = new Vector3(4.0f, 2.4f, 2.6f);

            return root;
        }

        // ====================================================================
        // 4. เป็ดน้อย 3D, ปลา 3D และต้นไม้ผล 3D
        // ====================================================================
        public static GameObject BuildDuckling(Transform parent, Vector3 localPos)
        {
            GameObject root = new GameObject("Duckling_3D");
            root.transform.SetParent(parent, false);
            root.transform.localPosition = localPos;

            CreatePart("Body", root.transform, PrimitiveType.Sphere, new Vector3(0f, 0.14f, 0f), new Vector3(0.44f, 0.34f, 0.52f), Hex("#FFD84D"), Vector3.zero, 0.014f);
            CreatePart("Tail", root.transform, PrimitiveType.Sphere, new Vector3(0f, 0.22f, -0.24f), new Vector3(0.18f, 0.18f, 0.22f), Hex("#FFE47A"), new Vector3(28f, 0f, 0f), 0.012f);
            CreatePart("WingL", root.transform, PrimitiveType.Sphere, new Vector3(-0.21f, 0.18f, -0.02f), new Vector3(0.12f, 0.18f, 0.28f), Hex("#F4BE22"), new Vector3(0f, 0f, 14f), 0.012f);
            CreatePart("WingR", root.transform, PrimitiveType.Sphere, new Vector3(0.21f, 0.18f, -0.02f), new Vector3(0.12f, 0.18f, 0.28f), Hex("#F4BE22"), new Vector3(0f, 0f, -14f), 0.012f);
            CreatePart("Head", root.transform, PrimitiveType.Sphere, new Vector3(0f, 0.38f, 0.16f), new Vector3(0.32f, 0.31f, 0.32f), Hex("#FFE261"), Vector3.zero, 0.014f);
            CreatePart("Bill", root.transform, PrimitiveType.Sphere, new Vector3(0f, 0.34f, 0.34f), new Vector3(0.18f, 0.09f, 0.18f), Hex("#FF8826"), Vector3.zero, 0.011f);
            CreatePart("EyeL", root.transform, PrimitiveType.Sphere, new Vector3(-0.12f, 0.41f, 0.25f), new Vector3(0.055f, 0.055f, 0.055f), Hex("#281C14"), Vector3.zero, 0f);
            CreatePart("EyeR", root.transform, PrimitiveType.Sphere, new Vector3(0.12f, 0.41f, 0.25f), new Vector3(0.055f, 0.055f, 0.055f), Hex("#281C14"), Vector3.zero, 0f);

            return root;
        }

        public static GameObject BuildFish3D(Transform parent, Vector3 localPos)
        {
            GameObject root = new GameObject("CozyFish_3D");
            root.transform.SetParent(parent, false);
            root.transform.localPosition = localPos;

            CreatePart("FishBody", root.transform, PrimitiveType.Sphere, Vector3.zero, new Vector3(0.18f, 0.20f, 0.42f), Hex("#24486E"), Vector3.zero, 0.008f);
            CreatePart("TailFin", root.transform, PrimitiveType.Cube, new Vector3(0f, 0.02f, -0.24f), new Vector3(0.05f, 0.22f, 0.18f), Hex("#1D3B5B"), new Vector3(25f, 0f, 0f), 0.006f, true);

            return root;
        }

        public static GameObject BuildCozyTree(Transform parent, Vector3 pos, string kind, float scale = 1f)
        {
            GameObject root = new GameObject($"Tree_{kind}");
            root.transform.SetParent(parent, false);
            root.transform.localPosition = pos;
            root.transform.localScale = Vector3.one * scale;

            CreatePart("TrunkBase", root.transform, PrimitiveType.Cylinder, new Vector3(0f, 0.25f, 0f), new Vector3(0.54f, 0.25f, 0.54f), Hex("#754B2E"), Vector3.zero, 0.016f);
            CreatePart("Trunk", root.transform, PrimitiveType.Cylinder, new Vector3(0f, 0.72f, 0f), new Vector3(0.42f, 0.65f, 0.42f), Hex("#7D5233"), Vector3.zero, 0.016f);

            if (kind == "pine")
            {
                GameObject c1 = new GameObject("Tier1");
                c1.transform.SetParent(root.transform, false);
                c1.transform.localPosition = new Vector3(0f, 1.25f, 0f);
                c1.transform.localScale = new Vector3(1.55f, 0.95f, 1.55f);
                c1.transform.localEulerAngles = new Vector3(180f, 0f, 0f);
                c1.AddComponent<MeshFilter>().sharedMesh = GetTaperedLatheMesh();
                c1.AddComponent<MeshRenderer>().sharedMaterial = GetToonMaterial(Hex("#3F823D"), 0.016f);

                GameObject c2 = UnityEngine.Object.Instantiate(c1, root.transform);
                c2.transform.localPosition = new Vector3(0f, 1.82f, 0f);
                c2.transform.localScale = new Vector3(1.22f, 0.88f, 1.22f);
                c2.GetComponent<MeshRenderer>().sharedMaterial = GetToonMaterial(Hex("#4E984A"), 0.016f);

                GameObject c3 = UnityEngine.Object.Instantiate(c1, root.transform);
                c3.transform.localPosition = new Vector3(0f, 2.32f, 0f);
                c3.transform.localScale = new Vector3(0.85f, 0.78f, 0.85f);
                c3.GetComponent<MeshRenderer>().sharedMaterial = GetToonMaterial(Hex("#61AD5C"), 0.016f);
            }
            else
            {
                CreatePart("CrownCenter", root.transform, PrimitiveType.Sphere, new Vector3(0f, 1.72f, 0f), new Vector3(1.58f, 1.32f, 1.52f), Hex("#4D9648"), Vector3.zero, 0.018f);
                CreatePart("CrownL", root.transform, PrimitiveType.Sphere, new Vector3(-0.56f, 1.38f, 0.14f), new Vector3(1.08f, 0.95f, 1.05f), Hex("#41823D"), Vector3.zero, 0.016f);
                CreatePart("CrownR", root.transform, PrimitiveType.Sphere, new Vector3(0.56f, 1.40f, 0.10f), new Vector3(1.08f, 0.95f, 1.05f), Hex("#41823D"), Vector3.zero, 0.016f);
                CreatePart("CrownFront", root.transform, PrimitiveType.Sphere, new Vector3(0.05f, 1.44f, 0.48f), new Vector3(1.05f, 0.90f, 0.95f), Hex("#5BA855"), Vector3.zero, 0.016f);
                CreatePart("CrownTop", root.transform, PrimitiveType.Sphere, new Vector3(0f, 2.18f, -0.05f), new Vector3(1.05f, 0.82f, 1.02f), Hex("#68B862"), Vector3.zero, 0.016f);

                if (kind == "pear")
                {
                    Vector3[] fPos = { new Vector3(-0.38f, 1.32f, 0.84f), new Vector3(0.36f, 1.45f, 0.80f), new Vector3(0.02f, 1.78f, 0.72f) };
                    foreach (Vector3 fp in fPos)
                        CreatePart("Pear3D", root.transform, PrimitiveType.Sphere, fp, new Vector3(0.25f, 0.33f, 0.25f), Hex("#F0C85B"), Vector3.zero, 0.012f);
                }
                else if (kind == "apple")
                {
                    Vector3[] fPos = { new Vector3(-0.40f, 1.36f, 0.82f), new Vector3(0.34f, 1.52f, 0.78f), new Vector3(-0.05f, 1.82f, 0.70f) };
                    foreach (Vector3 fp in fPos)
                        CreatePart("Apple3D", root.transform, PrimitiveType.Sphere, fp, new Vector3(0.27f, 0.26f, 0.27f), Hex("#E03E3E"), Vector3.zero, 0.012f);
                }
            }

            CapsuleCollider col = root.AddComponent<CapsuleCollider>();
            col.center = new Vector3(0f, 1.0f, 0f);
            col.radius = 0.42f;
            col.height = 2.0f;

            return root;
        }

        // ====================================================================
        // 5. โมเดลพืชผัก 3D ครบ 6 ชนิด (ผักกาดหอม / แครอท / ข้าวโพด / มะเขือเทศ / ฟักทอง / สตรอว์เบอร์รี)
        // ====================================================================
        public static GameObject BuildCropVisual(Transform parent, string cropKey)
        {
            GameObject root = new GameObject($"CropVisual_{cropKey}");
            root.transform.SetParent(parent, false);

            if (cropKey == "herb")
            {
                for (int i = 0; i < 6; i++)
                {
                    float ang = i * 60f;
                    Quaternion rot = Quaternion.Euler(32f, ang, 0f);
                    Vector3 dir = Quaternion.Euler(0f, ang, 0f) * new Vector3(0f, 0.16f, 0.17f);
                    CreatePart($"Leaf_{i}", root.transform, PrimitiveType.Sphere, dir, new Vector3(0.24f, 0.12f, 0.34f), Hex("#53A843"), rot.eulerAngles, 0.013f);
                }
                CreatePart("HeartCore", root.transform, PrimitiveType.Sphere, new Vector3(0f, 0.24f, 0f), new Vector3(0.32f, 0.28f, 0.32f), Hex("#7BE068"), Vector3.zero, 0.014f);
            }
            else if (cropKey == "carrot")
            {
                GameObject cone = new GameObject("CarrotRoot");
                cone.transform.SetParent(root.transform, false);
                cone.transform.localPosition = new Vector3(0f, 0.18f, 0f);
                cone.transform.localScale = new Vector3(0.46f, 0.50f, 0.46f);
                cone.AddComponent<MeshFilter>().sharedMesh = GetTaperedLatheMesh();
                cone.AddComponent<MeshRenderer>().sharedMaterial = GetToonMaterial(Hex("#F78125"), 0.015f);

                for (int i = 0; i < 4; i++)
                {
                    float ang = i * 90f + 25f;
                    Vector3 p = Quaternion.Euler(0f, ang, 0f) * new Vector3(0f, 0.44f, 0.07f);
                    CreatePart($"Stalk_{i}", root.transform, PrimitiveType.Sphere, p, new Vector3(0.13f, 0.25f, 0.10f), Hex("#5EC248"), new Vector3(24f, ang, 0f), 0.011f);
                }
            }
            else if (cropKey == "corn")
            {
                CreatePart("Stalk", root.transform, PrimitiveType.Cylinder, new Vector3(0f, 0.36f, 0f), new Vector3(0.14f, 0.36f, 0.14f), Hex("#4EA83E"), Vector3.zero, 0.012f);
                CreatePart("LeafL", root.transform, PrimitiveType.Sphere, new Vector3(-0.20f, 0.28f, 0f), new Vector3(0.14f, 0.36f, 0.18f), Hex("#5EC248"), new Vector3(0f, 0f, 34f), 0.011f);
                CreatePart("LeafR", root.transform, PrimitiveType.Sphere, new Vector3(0.20f, 0.32f, 0f), new Vector3(0.14f, 0.36f, 0.18f), Hex("#5EC248"), new Vector3(0f, 0f, -34f), 0.011f);
                CreatePart("Cob1", root.transform, PrimitiveType.Capsule, new Vector3(0.10f, 0.42f, 0.08f), new Vector3(0.16f, 0.18f, 0.16f), Hex("#FACC15"), new Vector3(12f, 0f, -18f), 0.012f);
                CreatePart("Cob2", root.transform, PrimitiveType.Capsule, new Vector3(-0.09f, 0.50f, -0.06f), new Vector3(0.15f, 0.16f, 0.15f), Hex("#FDE047"), new Vector3(-10f, 0f, 16f), 0.012f);
            }
            else if (cropKey == "tomato")
            {
                CreatePart("Stake", root.transform, PrimitiveType.Cylinder, new Vector3(0f, 0.32f, -0.05f), new Vector3(0.06f, 0.32f, 0.06f), Hex("#8C5D38"), Vector3.zero, 0.01f);
                CreatePart("VineBush", root.transform, PrimitiveType.Sphere, new Vector3(0f, 0.25f, 0f), new Vector3(0.54f, 0.44f, 0.52f), Hex("#479939"), Vector3.zero, 0.015f);
                Vector3[] tPos = { new Vector3(-0.16f, 0.28f, 0.18f), new Vector3(0.17f, 0.32f, 0.15f), new Vector3(0.02f, 0.44f, -0.10f) };
                foreach (Vector3 tp in tPos)
                {
                    CreatePart("TomatoFruit", root.transform, PrimitiveType.Sphere, tp, new Vector3(0.24f, 0.22f, 0.24f), Hex("#ED433B"), Vector3.zero, 0.013f);
                    CreatePart("Calyx", root.transform, PrimitiveType.Sphere, tp + new Vector3(0f, 0.11f, 0f), new Vector3(0.10f, 0.04f, 0.10f), Hex("#68CC52"), Vector3.zero, 0.008f);
                }
            }
            else if (cropKey == "pumpkin")
            {
                CreatePart("VineLeaf1", root.transform, PrimitiveType.Sphere, new Vector3(-0.22f, 0.10f, -0.14f), new Vector3(0.32f, 0.08f, 0.24f), Hex("#479939"), Vector3.zero, 0.01f);
                CreatePart("VineLeaf2", root.transform, PrimitiveType.Sphere, new Vector3(0.22f, 0.10f, 0.14f), new Vector3(0.32f, 0.08f, 0.24f), Hex("#479939"), Vector3.zero, 0.01f);
                CreatePart("PumpLobe1", root.transform, PrimitiveType.Sphere, new Vector3(0f, 0.25f, 0f), new Vector3(0.56f, 0.40f, 0.44f), Hex("#F97316"), Vector3.zero, 0.015f);
                CreatePart("PumpLobe2", root.transform, PrimitiveType.Sphere, new Vector3(0f, 0.25f, 0f), new Vector3(0.44f, 0.40f, 0.56f), Hex("#EA580C"), Vector3.zero, 0.015f);
                CreatePart("Stem", root.transform, PrimitiveType.Cylinder, new Vector3(0.02f, 0.46f, 0f), new Vector3(0.09f, 0.08f, 0.09f), Hex("#6D4C3D"), new Vector3(0f, 0f, -15f), 0.01f);
            }
            else // strawberry
            {
                CreatePart("BerryBush", root.transform, PrimitiveType.Sphere, new Vector3(0f, 0.22f, 0f), new Vector3(0.54f, 0.36f, 0.52f), Hex("#3F9138"), Vector3.zero, 0.014f);
                Vector3[] sPos = { new Vector3(-0.17f, 0.24f, 0.18f), new Vector3(0.17f, 0.26f, 0.16f), new Vector3(0.0f, 0.36f, -0.14f) };
                foreach (Vector3 sp in sPos)
                {
                    CreatePart("Berry", root.transform, PrimitiveType.Sphere, sp, new Vector3(0.20f, 0.24f, 0.20f), Hex("#E11D48"), Vector3.zero, 0.012f);
                    CreatePart("BerryLeaf", root.transform, PrimitiveType.Sphere, sp + new Vector3(0f, 0.11f, 0f), new Vector3(0.12f, 0.04f, 0.12f), Hex("#65C850"), Vector3.zero, 0.007f);
                }
            }

            return root;
        }

        // ====================================================================
        // 6. สัตว์เลี้ยงในฟาร์ม: แม่ไก่ 3D & แม่วัว 3D
        // ====================================================================
        public static GameObject BuildChicken3D(Transform parent, Vector3 localPos)
        {
            GameObject root = new GameObject("Chicken_3D");
            root.transform.SetParent(parent, false);
            root.transform.localPosition = localPos;

            CreatePart("Body", root.transform, PrimitiveType.Sphere, new Vector3(0f, 0.24f, 0f), new Vector3(0.40f, 0.36f, 0.46f), Hex("#FFFDF5"), Vector3.zero, 0.014f);
            CreatePart("Tail", root.transform, PrimitiveType.Sphere, new Vector3(0f, 0.34f, -0.22f), new Vector3(0.16f, 0.22f, 0.18f), Hex("#FDE68A"), new Vector3(25f, 0f, 0f), 0.012f);
            CreatePart("WingL", root.transform, PrimitiveType.Sphere, new Vector3(-0.20f, 0.25f, 0f), new Vector3(0.10f, 0.18f, 0.26f), Hex("#F5EBD6"), new Vector3(0f, 0f, 12f), 0.011f);
            CreatePart("WingR", root.transform, PrimitiveType.Sphere, new Vector3(0.20f, 0.25f, 0f), new Vector3(0.10f, 0.18f, 0.26f), Hex("#F5EBD6"), new Vector3(0f, 0f, -12f), 0.011f);
            CreatePart("Head", root.transform, PrimitiveType.Sphere, new Vector3(0f, 0.46f, 0.14f), new Vector3(0.26f, 0.25f, 0.26f), Hex("#FFFDF5"), Vector3.zero, 0.013f);
            CreatePart("Comb", root.transform, PrimitiveType.Sphere, new Vector3(0f, 0.60f, 0.14f), new Vector3(0.08f, 0.11f, 0.16f), Hex("#EF4444"), Vector3.zero, 0.01f);
            CreatePart("Beak", root.transform, PrimitiveType.Sphere, new Vector3(0f, 0.43f, 0.28f), new Vector3(0.10f, 0.07f, 0.10f), Hex("#F59E0B"), Vector3.zero, 0.009f);
            CreatePart("EyeL", root.transform, PrimitiveType.Sphere, new Vector3(-0.10f, 0.48f, 0.22f), Vector3.one * 0.045f, Hex("#1F140E"), Vector3.zero, 0f);
            CreatePart("EyeR", root.transform, PrimitiveType.Sphere, new Vector3(0.10f, 0.48f, 0.22f), Vector3.one * 0.045f, Hex("#1F140E"), Vector3.zero, 0f);
            CreatePart("FootL", root.transform, PrimitiveType.Cylinder, new Vector3(-0.09f, 0.06f, 0f), new Vector3(0.05f, 0.06f, 0.05f), Hex("#F59E0B"), Vector3.zero, 0.008f);
            CreatePart("FootR", root.transform, PrimitiveType.Cylinder, new Vector3(0.09f, 0.06f, 0f), new Vector3(0.05f, 0.06f, 0.05f), Hex("#F59E0B"), Vector3.zero, 0.008f);

            return root;
        }

        public static GameObject BuildCow3D(Transform parent, Vector3 localPos)
        {
            GameObject root = new GameObject("Cow_3D");
            root.transform.SetParent(parent, false);
            root.transform.localPosition = localPos;

            CreatePart("Body", root.transform, PrimitiveType.Sphere, new Vector3(0f, 0.56f, 0f), new Vector3(0.86f, 0.72f, 1.18f), Hex("#FFFFFF"), Vector3.zero, 0.017f);
            CreatePart("Spot1", root.transform, PrimitiveType.Sphere, new Vector3(-0.34f, 0.64f, 0.12f), new Vector3(0.28f, 0.34f, 0.40f), Hex("#2D2A2E"), Vector3.zero, 0f);
            CreatePart("Spot2", root.transform, PrimitiveType.Sphere, new Vector3(0.32f, 0.58f, -0.22f), new Vector3(0.26f, 0.30f, 0.36f), Hex("#2D2A2E"), Vector3.zero, 0f);
            CreatePart("Udder", root.transform, PrimitiveType.Sphere, new Vector3(0f, 0.25f, -0.18f), new Vector3(0.30f, 0.20f, 0.28f), Hex("#F9A8D4"), Vector3.zero, 0.01f);

            // ขา 4 ข้าง
            Vector3[] legs = { new Vector3(-0.24f, 0.18f, 0.34f), new Vector3(0.24f, 0.18f, 0.34f), new Vector3(-0.24f, 0.18f, -0.34f), new Vector3(0.24f, 0.18f, -0.34f) };
            foreach (Vector3 lp in legs)
                CreatePart("Leg", root.transform, PrimitiveType.Cylinder, lp, new Vector3(0.16f, 0.18f, 0.16f), Hex("#F3F4F6"), Vector3.zero, 0.012f);

            // หัว + จมูกชมพู + เขา
            CreatePart("Head", root.transform, PrimitiveType.Sphere, new Vector3(0f, 0.78f, 0.58f), new Vector3(0.52f, 0.48f, 0.52f), Hex("#FFFFFF"), Vector3.zero, 0.016f);
            CreatePart("Snout", root.transform, PrimitiveType.Sphere, new Vector3(0f, 0.68f, 0.80f), new Vector3(0.38f, 0.24f, 0.24f), Hex("#FBCFE8"), Vector3.zero, 0.013f);
            CreatePart("EarL", root.transform, PrimitiveType.Sphere, new Vector3(-0.29f, 0.86f, 0.54f), new Vector3(0.18f, 0.10f, 0.12f), Hex("#2D2A2E"), new Vector3(0f, 0f, 20f), 0.011f);
            CreatePart("EarR", root.transform, PrimitiveType.Sphere, new Vector3(0.29f, 0.86f, 0.54f), new Vector3(0.18f, 0.10f, 0.12f), Hex("#2D2A2E"), new Vector3(0f, 0f, -20f), 0.011f);
            CreatePart("HornL", root.transform, PrimitiveType.Capsule, new Vector3(-0.16f, 1.04f, 0.54f), new Vector3(0.08f, 0.10f, 0.08f), Hex("#FDE68A"), new Vector3(0f, 0f, 18f), 0.01f);
            CreatePart("HornR", root.transform, PrimitiveType.Capsule, new Vector3(0.16f, 1.04f, 0.54f), new Vector3(0.08f, 0.10f, 0.08f), Hex("#FDE68A"), new Vector3(0f, 0f, -18f), 0.01f);
            CreatePart("EyeL", root.transform, PrimitiveType.Sphere, new Vector3(-0.15f, 0.84f, 0.78f), Vector3.one * 0.075f, Hex("#1F140E"), Vector3.zero, 0f);
            CreatePart("EyeR", root.transform, PrimitiveType.Sphere, new Vector3(0.15f, 0.84f, 0.78f), Vector3.one * 0.075f, Hex("#1F140E"), Vector3.zero, 0f);

            return root;
        }

        // ====================================================================
        // 7. อาคารหมู่บ้าน 5 แห่ง (โรงเรียน / โรงพยาบาล / สถานีตำรวจ / ร้านค้า / ร้านเกษตร)
        // ====================================================================
        public static GameObject BuildVillageBuilding(Transform parent, Vector3 pos, string kind)
        {
            GameObject root = new GameObject($"VillageBuilding_{kind}");
            root.transform.SetParent(parent, false);
            root.transform.localPosition = pos;

            Color wallCol = kind == "school" ? Hex("#FEF08A") :
                            kind == "hospital" ? Hex("#F8FAFC") :
                            kind == "police" ? Hex("#CBD5E1") :
                            kind == "shop" ? Hex("#FCE7F3") : Hex("#EFE3C8");

            Color roofCol = kind == "school" ? Hex("#3B82F6") :
                            kind == "hospital" ? Hex("#10B981") :
                            kind == "police" ? Hex("#1E3A8A") :
                            kind == "shop" ? Hex("#EC4899") : Hex("#65A30D");

            CreatePart("Base", root.transform, PrimitiveType.Cube, new Vector3(0f, 0.12f, 0f), new Vector3(3.6f, 0.24f, 2.5f), Hex("#94A3B8"), Vector3.zero, 0.015f, true);
            CreatePart("Walls", root.transform, PrimitiveType.Cube, new Vector3(0f, 1.15f, 0f), new Vector3(3.3f, 1.85f, 2.2f), wallCol, Vector3.zero, 0.017f, true);
            CreatePart("Roof", root.transform, PrimitiveType.Cube, new Vector3(0f, 2.22f, 0f), new Vector3(3.65f, 0.34f, 2.55f), roofCol, Vector3.zero, 0.017f, true);
            CreatePart("Door", root.transform, PrimitiveType.Cube, new Vector3(0f, 0.78f, 1.12f), new Vector3(0.76f, 1.18f, 0.12f), Hex("#784B2A"), Vector3.zero, 0.013f, true);
            CreatePart("WinL", root.transform, PrimitiveType.Cube, new Vector3(-1.02f, 1.25f, 1.12f), new Vector3(0.65f, 0.58f, 0.10f), Hex("#BAE6FD"), Vector3.zero, 0.011f, true);
            CreatePart("WinR", root.transform, PrimitiveType.Cube, new Vector3(1.02f, 1.25f, 1.12f), new Vector3(0.65f, 0.58f, 0.10f), Hex("#BAE6FD"), Vector3.zero, 0.011f, true);

            if (kind == "hospital")
            {
                CreatePart("CrossV", root.transform, PrimitiveType.Cube, new Vector3(0f, 2.68f, 1.05f), new Vector3(0.22f, 0.62f, 0.14f), Hex("#EF4444"), Vector3.zero, 0.01f, true);
                CreatePart("CrossH", root.transform, PrimitiveType.Cube, new Vector3(0f, 2.68f, 1.05f), new Vector3(0.62f, 0.22f, 0.14f), Hex("#EF4444"), Vector3.zero, 0.01f, true);
            }
            else if (kind == "police")
            {
                CreatePart("Siren", root.transform, PrimitiveType.Sphere, new Vector3(0f, 2.52f, 0.6f), new Vector3(0.28f, 0.22f, 0.28f), Hex("#EF4444"), Vector3.zero, 0.012f);
                CreatePart("Badge", root.transform, PrimitiveType.Sphere, new Vector3(0f, 1.72f, 1.15f), new Vector3(0.32f, 0.32f, 0.10f), Hex("#FACC15"), Vector3.zero, 0.01f);
            }
            else if (kind == "school")
            {
                CreatePart("BellTower", root.transform, PrimitiveType.Cube, new Vector3(0f, 2.65f, 0f), new Vector3(0.85f, 0.65f, 0.85f), Hex("#FDE047"), Vector3.zero, 0.014f, true);
                CreatePart("Clock", root.transform, PrimitiveType.Cylinder, new Vector3(0f, 2.65f, 0.44f), new Vector3(0.45f, 0.05f, 0.45f), Color.white, new Vector3(90f, 0f, 0f), 0.01f);
            }
            else if (kind == "shop")
            {
                CreatePart("Awning", root.transform, PrimitiveType.Cube, new Vector3(0f, 1.56f, 1.32f), new Vector3(2.8f, 0.16f, 0.56f), Hex("#F472B6"), new Vector3(18f, 0f, 0f), 0.013f, true);
            }
            else // agri
            {
                CreatePart("SignWood", root.transform, PrimitiveType.Cube, new Vector3(0f, 1.72f, 1.16f), new Vector3(1.5f, 0.36f, 0.12f), Hex("#D97706"), Vector3.zero, 0.012f, true);
                CreatePart("HayBale", root.transform, PrimitiveType.Cylinder, new Vector3(1.45f, 0.38f, 1.25f), new Vector3(0.55f, 0.35f, 0.55f), Hex("#FACC15"), Vector3.zero, 0.013f);
            }

            return root;
        }

        public static GameObject BuildNPCCharacter(Transform parent, Vector3 pos, string role)
        {
            CozyAppearance app = new CozyAppearance();
            if (role == "teacher") { app.gender = 1; app.top = 5; app.bottom = 2; app.hat = 0; app.hair = 1; app.face = 0; }
            else if (role == "doctor") { app.gender = 1; app.top = 7; app.bottom = 7; app.hat = 0; app.hair = 0; app.face = 1; }
            else if (role == "police") { app.gender = 0; app.top = 3; app.bottom = 4; app.hat = 9; app.hair = 1; app.face = 9; }
            else if (role == "shop") { app.gender = 1; app.top = 5; app.bottom = 2; app.hat = 4; app.hair = 6; app.face = 7; }
            else if (role == "agri") { app.gender = 0; app.top = 4; app.bottom = 1; app.hat = 2; app.hair = 3; app.face = 0; }
            else if (role == "chef") { app.gender = 0; app.top = 7; app.bottom = 7; app.hat = 7; app.hair = 0; app.face = 0; }
            else { app.gender = 0; app.top = 6; app.bottom = 0; app.hat = 2; app.hair = 5; app.face = 0; } // fisherman

            GameObject npc = BuildTwigCharacter(parent, app, out _, out _, out _, out _, out _, out _);
            npc.name = "NPC_" + role;
            npc.transform.localPosition = pos;
            npc.transform.localEulerAngles = new Vector3(0f, 180f, 0f);
            return npc;
        }

        // ====================================================================
        // 8. บ้านของเราแบบเปิดมุมมองแต่งห้องข้างในได้ (Dollhouse Cozy Farmhouse) + โต๊ะคราฟของ
        // ====================================================================
        public static GameObject BuildPlayerHouse3D(Transform parent, Vector3 pos, int wallTheme, int roofTheme)
        {
            GameObject root = new GameObject("PlayerCozyHouse_3D");
            root.transform.SetParent(parent, false);
            root.transform.localPosition = pos;

            Color wallCol = Hex(CozyAppearanceOptions.HouseWallHex[Mathf.Clamp(wallTheme, 0, CozyAppearanceOptions.HouseWallHex.Length - 1)]);
            Color roofCol = Hex(CozyAppearanceOptions.HouseRoofHex[Mathf.Clamp(roofTheme, 0, CozyAppearanceOptions.HouseRoofHex.Length - 1)]);

            // พื้นไม้ในบ้าน + ชานไม้หน้าบ้าน (เดินเข้าไปวางเฟอร์นิเจอร์ในห้องได้จริง!)
            CreatePart("StoneStepBase", root.transform, PrimitiveType.Cube, new Vector3(0f, 0.04f, 0f), new Vector3(6.2f, 0.08f, 4.6f), Hex("#94A3B8"), Vector3.zero, 0f, true);
            CreatePart("InteriorWoodFloor", root.transform, PrimitiveType.Cube, new Vector3(0f, 0.09f, 0.1f), new Vector3(5.8f, 0.06f, 4.0f), Hex("#D4A373"), Vector3.zero, 0f, true);
            CreatePart("WelcomeRug", root.transform, PrimitiveType.Cylinder, new Vector3(0f, 0.13f, -1.3f), new Vector3(1.5f, 0.02f, 0.9f), Hex("#F472B6"), Vector3.zero, 0f);

            // ผนังด้านหลัง + ผนังข้างแบบ Cutaway Dollhouse ให้มองเห็นเฟอร์นิเจอร์ในบ้านชัดๆ
            CreatePart("BackWall", root.transform, PrimitiveType.Cube, new Vector3(0f, 1.18f, 2.02f), new Vector3(5.8f, 2.15f, 0.24f), wallCol, Vector3.zero, 0.016f, true);
            CreatePart("LeftWall", root.transform, PrimitiveType.Cube, new Vector3(-2.82f, 1.02f, 0.35f), new Vector3(0.24f, 1.85f, 3.5f), wallCol, Vector3.zero, 0.015f, true);
            CreatePart("RightWall", root.transform, PrimitiveType.Cube, new Vector3(2.82f, 1.02f, 0.35f), new Vector3(0.24f, 1.85f, 3.5f), wallCol, Vector3.zero, 0.015f, true);

            // หน้าต่างบานคู่ส่องแสงอบอุ่น + หลังคาครึ่งหลัง + ปล่องไฟ
            CreatePart("WinL", root.transform, PrimitiveType.Cube, new Vector3(-1.45f, 1.32f, 1.88f), new Vector3(1.05f, 0.78f, 0.08f), Hex("#FEF08A"), Vector3.zero, 0.011f, true);
            CreatePart("WinR", root.transform, PrimitiveType.Cube, new Vector3(1.45f, 1.32f, 1.88f), new Vector3(1.05f, 0.78f, 0.08f), Hex("#FEF08A"), Vector3.zero, 0.011f, true);
            CreatePart("RoofCanopy", root.transform, PrimitiveType.Cube, new Vector3(0f, 2.38f, 1.65f), new Vector3(6.3f, 0.28f, 1.55f), roofCol, new Vector3(16f, 0f, 0f), 0.017f, true);
            CreatePart("Chimney", root.transform, PrimitiveType.Cube, new Vector3(2.05f, 2.85f, 1.95f), new Vector3(0.55f, 1.15f, 0.55f), Hex("#B45309"), Vector3.zero, 0.014f, true);

            // โต๊ะคราฟของไม้ (Crafting Workbench) ข้างชานบ้านด้านขวา จิ้มเปิดเมนูคราฟได้!
            CreatePart("CraftBench", root.transform, PrimitiveType.Cube, new Vector3(3.65f, 0.38f, -1.1f), new Vector3(1.05f, 0.72f, 0.76f), Hex("#9A653D"), Vector3.zero, 0.014f, true);
            CreatePart("CraftAnvil", root.transform, PrimitiveType.Cube, new Vector3(3.65f, 0.82f, -1.1f), new Vector3(0.45f, 0.22f, 0.32f), Hex("#64748B"), Vector3.zero, 0.011f, true);

            // ป้ายแต่งบ้านด้านหน้าซ้าย
            CreatePart("HomeSignPost", root.transform, PrimitiveType.Cylinder, new Vector3(-3.35f, 0.42f, -1.6f), new Vector3(0.14f, 0.42f, 0.14f), Hex("#784B2A"), Vector3.zero, 0.01f);
            CreatePart("HomeSignBoard", root.transform, PrimitiveType.Cube, new Vector3(-3.35f, 0.88f, -1.6f), new Vector3(0.85f, 0.48f, 0.14f), roofCol, Vector3.zero, 0.013f, true);

            return root;
        }

        // ====================================================================
        // 9. ฟาร์มปศุสัตว์เต็มรูปแบบ: เล้าไก่ 3D & โรงนาวัว 3D พร้อมรั้วและรางอาหาร
        // ====================================================================
        public static GameObject BuildChickenCoopCompound(Transform parent, Vector3 center)
        {
            GameObject root = new GameObject("ChickenCoopFarm_3D");
            root.transform.SetParent(parent, false);
            root.transform.localPosition = center;

            // ลานดินปนหญ้าของเล้าไก่
            CreatePart("CoopGround", root.transform, PrimitiveType.Cube, new Vector3(0f, 0.02f, 0f), new Vector3(6.6f, 0.05f, 3.2f), Hex("#DFC99B"), Vector3.zero, 0f, true);

            // ตัวบ้านเล้าไก่ยกพื้นฝั่งซ้าย
            CreatePart("CoopStilts", root.transform, PrimitiveType.Cube, new Vector3(-2.1f, 0.22f, 0.3f), new Vector3(2.0f, 0.44f, 1.8f), Hex("#784B2A"), Vector3.zero, 0.013f, true);
            CreatePart("CoopWalls", root.transform, PrimitiveType.Cube, new Vector3(-2.1f, 0.96f, 0.3f), new Vector3(2.1f, 1.15f, 1.9f), Hex("#FEF3C7"), Vector3.zero, 0.015f, true);
            CreatePart("CoopRoof", root.transform, PrimitiveType.Cube, new Vector3(-2.1f, 1.66f, 0.3f), new Vector3(2.45f, 0.26f, 2.2f), Hex("#EF4444"), Vector3.zero, 0.016f, true);
            CreatePart("CoopRamp", root.transform, PrimitiveType.Cube, new Vector3(-0.85f, 0.30f, 0.1f), new Vector3(0.95f, 0.08f, 0.55f), Hex("#B47B46"), new Vector3(0f, 0f, -22f), 0.011f, true);

            // รางเมล็ดข้าว & รังฟางไข่ไก่
            CreatePart("FeedTrough", root.transform, PrimitiveType.Cube, new Vector3(1.4f, 0.18f, 0.85f), new Vector3(1.6f, 0.24f, 0.48f), Hex("#B47B46"), Vector3.zero, 0.012f, true);
            CreatePart("GrainFill", root.transform, PrimitiveType.Cube, new Vector3(1.4f, 0.28f, 0.85f), new Vector3(1.42f, 0.08f, 0.34f), Hex("#FACC15"), Vector3.zero, 0f, true);

            // รั้วไม้ล้อมรอบคอกไก่ (เว้นทางเข้าด้านขวา)
            BuildPastureFenceRect(root.transform, 6.6f, 3.2f, Hex("#9B6A3D"));
            return root;
        }

        public static GameObject BuildCowBarnCompound(Transform parent, Vector3 center)
        {
            GameObject root = new GameObject("CowBarnRanch_3D");
            root.transform.SetParent(parent, false);
            root.transform.localPosition = center;

            CreatePart("BarnPasture", root.transform, PrimitiveType.Cube, new Vector3(0f, 0.02f, 0f), new Vector3(7.2f, 0.05f, 3.8f), Hex("#B5DA8B"), Vector3.zero, 0f, true);

            // โรงนาสีแดงคลาสสิก + ไซโลเก็บหญ้า
            CreatePart("BarnWalls", root.transform, PrimitiveType.Cube, new Vector3(-2.15f, 1.12f, 0.45f), new Vector3(2.5f, 2.05f, 2.3f), Hex("#DC2626"), Vector3.zero, 0.017f, true);
            CreatePart("BarnRoof", root.transform, PrimitiveType.Cube, new Vector3(-2.15f, 2.28f, 0.45f), new Vector3(2.85f, 0.36f, 2.6f), Hex("#7F1D1D"), Vector3.zero, 0.016f, true);
            CreatePart("BarnDoorWhite", root.transform, PrimitiveType.Cube, new Vector3(-0.88f, 0.78f, 0.45f), new Vector3(0.10f, 1.25f, 1.05f), Color.white, Vector3.zero, 0.011f, true);
            CreatePart("BarnSilo", root.transform, PrimitiveType.Cylinder, new Vector3(-3.35f, 1.35f, 1.25f), new Vector3(0.95f, 1.35f, 0.95f), Hex("#E2E8F0"), Vector3.zero, 0.015f);
            CreatePart("SiloDome", root.transform, PrimitiveType.Sphere, new Vector3(-3.35f, 2.70f, 1.25f), new Vector3(0.98f, 0.65f, 0.98f), Hex("#EF4444"), Vector3.zero, 0.014f);

            // กองฟาง & รางน้ำวัว
            CreatePart("Hay1", root.transform, PrimitiveType.Cylinder, new Vector3(1.85f, 0.32f, 1.15f), new Vector3(0.68f, 0.32f, 0.68f), Hex("#FACC15"), Vector3.zero, 0.012f);
            CreatePart("WaterTrough", root.transform, PrimitiveType.Cube, new Vector3(0.65f, 0.22f, 1.22f), new Vector3(1.35f, 0.32f, 0.58f), Hex("#64748B"), Vector3.zero, 0.012f, true);
            CreatePart("TroughWater", root.transform, PrimitiveType.Cube, new Vector3(0.65f, 0.36f, 1.22f), new Vector3(1.18f, 0.08f, 0.44f), Hex("#38BDF8"), Vector3.zero, 0f, true);

            BuildPastureFenceRect(root.transform, 7.2f, 3.8f, Hex("#8C5D38"));
            return root;
        }

        private static void BuildPastureFenceRect(Transform parent, float w, float d, Color col)
        {
            float hx = w * 0.5f, hz = d * 0.5f;
            CreatePart("FenceBack", parent, PrimitiveType.Cube, new Vector3(0f, 0.32f, hz), new Vector3(w, 0.14f, 0.12f), col, Vector3.zero, 0.01f, true);
            CreatePart("FenceFront", parent, PrimitiveType.Cube, new Vector3(-0.9f, 0.32f, -hz), new Vector3(w - 1.8f, 0.14f, 0.12f), col, Vector3.zero, 0.01f, true);
            CreatePart("FenceLeft", parent, PrimitiveType.Cube, new Vector3(-hx, 0.32f, 0f), new Vector3(0.12f, 0.14f, d), col, Vector3.zero, 0.01f, true);
            CreatePart("FenceRight", parent, PrimitiveType.Cube, new Vector3(hx, 0.32f, 0.65f), new Vector3(0.12f, 0.14f, d - 1.3f), col, Vector3.zero, 0.01f, true);

            Vector3[] posts =
            {
                new Vector3(-hx, 0.28f, -hz), new Vector3(0f, 0.28f, -hz), new Vector3(hx - 1.8f, 0.28f, -hz),
                new Vector3(-hx, 0.28f, hz), new Vector3(0f, 0.28f, hz), new Vector3(hx, 0.28f, hz),
                new Vector3(hx, 0.28f, 0f)
            };
            foreach (Vector3 p in posts)
                CreatePart("Post", parent, PrimitiveType.Cube, p, new Vector3(0.18f, 0.56f, 0.18f), col, Vector3.zero, 0.011f, true);
        }

        // ====================================================================
        // 10. เฟอร์นิเจอร์แต่งบ้าน & สิ่งปลูกสร้าง 3D ทั้ง 10 ชนิด + กองไม้/โขดแร่เก็บวัสดุคราฟ
        // ====================================================================
        public static GameObject BuildPlacedDecor3D(Transform parent, string itemKey)
        {
            GameObject root = new GameObject("PlacedDecor_" + itemKey);
            root.transform.SetParent(parent, false);

            if (itemKey == "dec_lamp")
            {
                CreatePart("Base", root.transform, PrimitiveType.Cylinder, new Vector3(0f, 0.08f, 0f), new Vector3(0.38f, 0.08f, 0.38f), Hex("#334155"), Vector3.zero, 0.011f);
                CreatePart("Pole", root.transform, PrimitiveType.Cylinder, new Vector3(0f, 0.68f, 0f), new Vector3(0.11f, 0.62f, 0.11f), Hex("#475569"), Vector3.zero, 0.011f);
                CreatePart("Bulb", root.transform, PrimitiveType.Sphere, new Vector3(0f, 1.35f, 0f), Vector3.one * 0.38f, Hex("#FEF08A"), Vector3.zero, 0.012f);
                CreatePart("Cap", root.transform, PrimitiveType.Cylinder, new Vector3(0f, 1.56f, 0f), new Vector3(0.46f, 0.06f, 0.46f), Hex("#334155"), Vector3.zero, 0.011f);
            }
            else if (itemKey == "dec_flowerpot")
            {
                CreatePart("Pot", root.transform, PrimitiveType.Cylinder, new Vector3(0f, 0.22f, 0f), new Vector3(0.46f, 0.22f, 0.46f), Hex("#C2410C"), Vector3.zero, 0.012f);
                CreatePart("Bush", root.transform, PrimitiveType.Sphere, new Vector3(0f, 0.58f, 0f), new Vector3(0.62f, 0.48f, 0.62f), Hex("#4ADE80"), Vector3.zero, 0.013f);
                CreatePart("Flw1", root.transform, PrimitiveType.Sphere, new Vector3(-0.14f, 0.78f, 0.12f), Vector3.one * 0.20f, Hex("#F472B6"), Vector3.zero, 0.009f);
                CreatePart("Flw2", root.transform, PrimitiveType.Sphere, new Vector3(0.16f, 0.75f, -0.08f), Vector3.one * 0.20f, Hex("#FACC15"), Vector3.zero, 0.009f);
            }
            else if (itemKey == "dec_bench")
            {
                CreatePart("Seat", root.transform, PrimitiveType.Cube, new Vector3(0f, 0.36f, 0f), new Vector3(1.25f, 0.12f, 0.52f), Hex("#B47B46"), Vector3.zero, 0.013f, true);
                CreatePart("Back", root.transform, PrimitiveType.Cube, new Vector3(0f, 0.68f, 0.20f), new Vector3(1.25f, 0.36f, 0.10f), Hex("#9A653D"), Vector3.zero, 0.013f, true);
                CreatePart("LegL", root.transform, PrimitiveType.Cube, new Vector3(-0.48f, 0.18f, 0f), new Vector3(0.14f, 0.36f, 0.48f), Hex("#5C3A20"), Vector3.zero, 0.011f, true);
                CreatePart("LegR", root.transform, PrimitiveType.Cube, new Vector3(0.48f, 0.18f, 0f), new Vector3(0.14f, 0.36f, 0.48f), Hex("#5C3A20"), Vector3.zero, 0.011f, true);
            }
            else if (itemKey == "dec_table")
            {
                CreatePart("Pedestal", root.transform, PrimitiveType.Cylinder, new Vector3(0f, 0.32f, 0f), new Vector3(0.24f, 0.32f, 0.24f), Hex("#D4A373"), Vector3.zero, 0.011f);
                CreatePart("Top", root.transform, PrimitiveType.Cylinder, new Vector3(0f, 0.66f, 0f), new Vector3(1.05f, 0.06f, 1.05f), Hex("#FFF3DC"), Vector3.zero, 0.013f);
                CreatePart("Teapot", root.transform, PrimitiveType.Sphere, new Vector3(0f, 0.80f, 0f), Vector3.one * 0.24f, Hex("#F472B6"), Vector3.zero, 0.01f);
            }
            else if (itemKey == "dec_bed")
            {
                CreatePart("Frame", root.transform, PrimitiveType.Cube, new Vector3(0f, 0.22f, 0f), new Vector3(1.25f, 0.32f, 1.65f), Hex("#B47B46"), Vector3.zero, 0.014f, true);
                CreatePart("Headboard", root.transform, PrimitiveType.Cube, new Vector3(0f, 0.58f, 0.76f), new Vector3(1.25f, 0.55f, 0.14f), Hex("#8C5D38"), Vector3.zero, 0.013f, true);
                CreatePart("Blanket", root.transform, PrimitiveType.Cube, new Vector3(0f, 0.40f, -0.12f), new Vector3(1.16f, 0.16f, 1.18f), Hex("#F9A8D4"), Vector3.zero, 0.012f, true);
                CreatePart("Pillow", root.transform, PrimitiveType.Cube, new Vector3(0f, 0.45f, 0.52f), new Vector3(0.86f, 0.14f, 0.36f), Color.white, Vector3.zero, 0.01f, true);
            }
            else if (itemKey == "dec_bookshelf")
            {
                CreatePart("Cabinet", root.transform, PrimitiveType.Cube, new Vector3(0f, 0.78f, 0f), new Vector3(1.15f, 1.52f, 0.44f), Hex("#9A653D"), Vector3.zero, 0.014f, true);
                CreatePart("Books1", root.transform, PrimitiveType.Cube, new Vector3(-0.12f, 1.12f, -0.06f), new Vector3(0.75f, 0.28f, 0.36f), Hex("#60A5FA"), Vector3.zero, 0.009f, true);
                CreatePart("Books2", root.transform, PrimitiveType.Cube, new Vector3(0.10f, 0.65f, -0.06f), new Vector3(0.78f, 0.28f, 0.36f), Hex("#F87171"), Vector3.zero, 0.009f, true);
            }
            else if (itemKey == "dec_arch")
            {
                CreatePart("PillarL", root.transform, PrimitiveType.Cylinder, new Vector3(-0.68f, 0.85f, 0f), new Vector3(0.16f, 0.85f, 0.16f), Hex("#FFF3DC"), Vector3.zero, 0.012f);
                CreatePart("PillarR", root.transform, PrimitiveType.Cylinder, new Vector3(0.68f, 0.85f, 0f), new Vector3(0.16f, 0.85f, 0.16f), Hex("#FFF3DC"), Vector3.zero, 0.012f);
                CreatePart("VineTop", root.transform, PrimitiveType.Cube, new Vector3(0f, 1.78f, 0f), new Vector3(1.65f, 0.36f, 0.42f), Hex("#4ADE80"), Vector3.zero, 0.014f, true);
                CreatePart("Rose1", root.transform, PrimitiveType.Sphere, new Vector3(-0.45f, 1.85f, 0.18f), Vector3.one * 0.24f, Hex("#F43F5E"), Vector3.zero, 0.01f);
                CreatePart("Rose2", root.transform, PrimitiveType.Sphere, new Vector3(0f, 1.92f, 0.18f), Vector3.one * 0.26f, Hex("#FB7185"), Vector3.zero, 0.01f);
                CreatePart("Rose3", root.transform, PrimitiveType.Sphere, new Vector3(0.45f, 1.85f, 0.18f), Vector3.one * 0.24f, Hex("#F43F5E"), Vector3.zero, 0.01f);
            }
            else if (itemKey == "dec_fountain")
            {
                CreatePart("PoolRim", root.transform, PrimitiveType.Cylinder, new Vector3(0f, 0.18f, 0f), new Vector3(1.75f, 0.18f, 1.75f), Hex("#E2E8F0"), Vector3.zero, 0.014f);
                CreatePart("PoolWater", root.transform, PrimitiveType.Cylinder, new Vector3(0f, 0.34f, 0f), new Vector3(1.48f, 0.04f, 1.48f), Hex("#38BDF8"), Vector3.zero, 0f);
                CreatePart("CenterCol", root.transform, PrimitiveType.Cylinder, new Vector3(0f, 0.68f, 0f), new Vector3(0.32f, 0.52f, 0.32f), Hex("#F8FAFC"), Vector3.zero, 0.012f);
                CreatePart("TopBowl", root.transform, PrimitiveType.Cylinder, new Vector3(0f, 1.05f, 0f), new Vector3(0.88f, 0.10f, 0.88f), Hex("#E2E8F0"), Vector3.zero, 0.012f);
                CreatePart("WaterSpout", root.transform, PrimitiveType.Sphere, new Vector3(0f, 1.28f, 0f), new Vector3(0.28f, 0.36f, 0.28f), Hex("#7DD3FC"), Vector3.zero, 0.008f);
            }
            else if (itemKey == "dec_windmill")
            {
                CreatePart("TowerBase", root.transform, PrimitiveType.Cylinder, new Vector3(0f, 0.95f, 0f), new Vector3(1.25f, 0.95f, 1.25f), Hex("#E6C497"), Vector3.zero, 0.015f);
                CreatePart("TowerRoof", root.transform, PrimitiveType.Sphere, new Vector3(0f, 2.02f, 0f), new Vector3(1.35f, 0.78f, 1.35f), Hex("#C2410C"), Vector3.zero, 0.015f);
                GameObject blades = new GameObject("WindmillBlades");
                blades.transform.SetParent(root.transform, false);
                blades.transform.localPosition = new Vector3(0f, 1.75f, -0.68f);
                CreatePart("Hub", blades.transform, PrimitiveType.Sphere, Vector3.zero, Vector3.one * 0.24f, Hex("#78350F"), Vector3.zero, 0.01f);
                CreatePart("BladeV", blades.transform, PrimitiveType.Cube, Vector3.zero, new Vector3(0.22f, 2.15f, 0.06f), Hex("#FFFBEB"), Vector3.zero, 0.011f, true);
                CreatePart("BladeH", blades.transform, PrimitiveType.Cube, Vector3.zero, new Vector3(2.15f, 0.22f, 0.06f), Hex("#FFFBEB"), Vector3.zero, 0.011f, true);
            }
            else // dec_duckstatue
            {
                CreatePart("Pedestal", root.transform, PrimitiveType.Cube, new Vector3(0f, 0.28f, 0f), new Vector3(0.95f, 0.56f, 0.95f), Hex("#F8FAFC"), Vector3.zero, 0.014f, true);
                CreatePart("GoldBody", root.transform, PrimitiveType.Sphere, new Vector3(0f, 0.78f, 0f), new Vector3(0.66f, 0.52f, 0.76f), Hex("#FACC15"), Vector3.zero, 0.014f);
                CreatePart("GoldHead", root.transform, PrimitiveType.Sphere, new Vector3(0f, 1.16f, 0.20f), Vector3.one * 0.46f, Hex("#FDE047"), Vector3.zero, 0.014f);
                CreatePart("GoldBill", root.transform, PrimitiveType.Sphere, new Vector3(0f, 1.12f, 0.46f), new Vector3(0.24f, 0.12f, 0.24f), Hex("#F59E0B"), Vector3.zero, 0.011f);
            }

            return root;
        }

        public static GameObject BuildResourceNode3D(Transform parent, Vector3 pos, bool isOre)
        {
            GameObject root = new GameObject(isOre ? "OreRockNode" : "TimberWoodNode");
            root.transform.SetParent(parent, false);
            root.transform.localPosition = pos;

            if (isOre)
            {
                CreatePart("RockMain", root.transform, PrimitiveType.Sphere, new Vector3(0f, 0.26f, 0f), new Vector3(0.95f, 0.65f, 0.85f), Hex("#64748B"), Vector3.zero, 0.015f);
                CreatePart("IronVein1", root.transform, PrimitiveType.Cube, new Vector3(-0.18f, 0.42f, 0.24f), new Vector3(0.22f, 0.22f, 0.18f), Hex("#E2E8F0"), new Vector3(20f, 15f, 0f), 0.01f, true);
                CreatePart("IronVein2", root.transform, PrimitiveType.Cube, new Vector3(0.22f, 0.36f, -0.18f), new Vector3(0.20f, 0.24f, 0.18f), Hex("#FEF08A"), new Vector3(-15f, 30f, 0f), 0.01f, true);
            }
            else
            {
                CreatePart("Stump", root.transform, PrimitiveType.Cylinder, new Vector3(-0.22f, 0.22f, 0f), new Vector3(0.56f, 0.22f, 0.56f), Hex("#854D0E"), Vector3.zero, 0.014f);
                CreatePart("LogRoll", root.transform, PrimitiveType.Cylinder, new Vector3(0.25f, 0.16f, 0.08f), new Vector3(0.30f, 0.42f, 0.30f), Hex("#A16207"), new Vector3(0f, 25f, 90f), 0.013f);
            }
            return root;
        }
    }
}
