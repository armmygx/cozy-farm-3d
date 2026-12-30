#if UNITY_EDITOR
using System;
using System.IO;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.Rendering;
using UnityEngine.UI;

namespace CozyFarm.Editor
{
    /// <summary>
    /// เมนูเสกฉากเกม 3D Cozy Farm อัปเดตใหม่ครบทุกฟีเจอร์ในคลิกเดียว
    /// เพียงกดเมนูบนแถบด้านบนของ Unity: Cozy Farm -> 🌟 1. สร้างฉากเกม 3D Cozy Farm อัตโนมัติ
    /// </summary>
    public static class CozyFarmSceneBuilder
    {
        [MenuItem("Cozy Farm/🌟 1. สร้างฉากเกม 3D Cozy Farm อัตโนมัติ (1-Click Setup)", false, 1)]
        public static void CreateFullCozyFarmScene()
        {
            var scene = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);

            // 1. แสงบรรยากาศยามเช้าอบอุ่น + เงานุ่ม
            RenderSettings.ambientMode = AmbientMode.Trilight;
            RenderSettings.ambientSkyColor = CozyModelFactory.Hex("#E3F2FD");
            RenderSettings.ambientEquatorColor = CozyModelFactory.Hex("#F3F8E2");
            RenderSettings.ambientGroundColor = CozyModelFactory.Hex("#7FA872");

            GameObject sunGo = new GameObject("CozyMorningSun_DirectionalLight");
            Light sun = sunGo.AddComponent<Light>();
            sun.type = LightType.Directional;
            sun.color = CozyModelFactory.Hex("#FFF7E2");
            sun.intensity = 1.22f;
            sun.shadows = LightShadows.Soft;
            sun.shadowStrength = 0.62f;
            sunGo.transform.eulerAngles = new Vector3(48f, -32f, 0f);

            // 2. กล้อง 3D Perspective (FOV 34)
            GameObject camGo = new GameObject("Main Camera");
            camGo.tag = "MainCamera";
            Camera cam = camGo.AddComponent<Camera>();
            cam.clearFlags = CameraClearFlags.SolidColor;
            cam.backgroundColor = CozyModelFactory.Hex("#9BD18B");
            cam.fieldOfView = 34f;
            cam.nearClipPlane = 0.3f;
            cam.farClipPlane = 80f;
            cam.allowMSAA = true;
            camGo.AddComponent<AudioListener>();

            Vector3 pivot = new Vector3(0f, 0.2f, -0.35f);
            camGo.transform.position = pivot + Quaternion.Euler(46f, 0f, 0f) * new Vector3(0f, 0f, -15.2f);
            camGo.transform.LookAt(pivot);

            // 3. พรีวิวโมเดล 3D ในหน้า Scene View
            GameObject worldRoot = BuildEditorScenePreview();

            // 4. EventSystem รองรับทั้ง Unity 6 (New Input System) และ Legacy
            GameObject esGo = new GameObject("EventSystem");
            esGo.AddComponent<EventSystem>();
            Type newInputModule = Type.GetType("UnityEngine.InputSystem.UI.InputSystemUIInputModule, Unity.InputSystem");
            if (newInputModule != null)
                esGo.AddComponent(newInputModule);
            else
                esGo.AddComponent<StandaloneInputModule>();

            // 5. Canvas 1920x1080 Landscape (CozyUISystem จะสร้าง HUD ฟอนต์ไทย Kanit + Hotbar 5 ช่อง + กระเป๋าสีน้ำตาล + ตั้งค่า + แต่งตัวอัตโนมัติ)
            GameObject canvasGo = new GameObject("CozyLandscapeHUD_Canvas");
            Canvas canvas = canvasGo.AddComponent<Canvas>();
            canvas.renderMode = RenderMode.ScreenSpaceOverlay;
            CanvasScaler scaler = canvasGo.AddComponent<CanvasScaler>();
            scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
            scaler.referenceResolution = new Vector2(1920f, 1080f);
            scaler.matchWidthOrHeight = 0.5f;
            canvasGo.AddComponent<GraphicRaycaster>();
            canvasGo.AddComponent<CozyUISystem>();

            // 6. GameController + SoundSynth
            GameObject managerGo = new GameObject("CozyFarm_GameManager");
            managerGo.AddComponent<AudioSource>();
            managerGo.AddComponent<CozySoundSynth>();
            CozyFarmGame game = managerGo.AddComponent<CozyFarmGame>();
            game.mainCamera = cam;
            game.worldContainer = worldRoot.transform;
            game.hudCanvas = canvas;

            // 7. ตั้งค่าโปรเจกต์แนวนอน (Web + Android + iOS) และบันทึก Scene
            ConfigureMobileLandscapePlayerSettings();

            string sceneDir = "Assets/CozyFarm/Scenes";
            if (!Directory.Exists(sceneDir))
                Directory.CreateDirectory(sceneDir);

            string scenePath = $"{sceneDir}/CozyFarm_Main.unity";
            EditorSceneManager.SaveScene(scene, scenePath);
            EditorBuildSettings.scenes = new[] { new EditorBuildSettingsScene(scenePath, true) };
            AssetDatabase.Refresh();

            EditorUtility.DisplayDialog(
                "อัปเดตฉาก 3D Cozy Farm สำเร็จ!",
                "สร้างฉากพร้อมฟีเจอร์ใหม่ครบถ้วนแล้ว!\n\n" +
                "• ฟอนต์ภาษาไทย Kanit แสดงผลครบทั้งบนเว็บและมือถือ\n" +
                "• ผัก 6 ชนิด (โต 2-10 นาที) + ไข่เป็ด (2.5 นาที)\n" +
                "• จอยสติ๊กสีจางขนาดเล็กขยับตามนิ้ว + ตั้งค่าเสียง/การบังคับ\n" +
                "• แต่งตัวละคร 10 แบบต่อหมวด + กระเป๋ามุมขวา + ช่องไอเท็ม 5 ช่องสไตล์ Minecraft พร้อมท่าชูของเหนือหัว!",
                "เยี่ยมเลย ลองเล่นกัน!"
            );
        }

        [MenuItem("Cozy Farm/📱 2. ตั้งค่าโปรเจกต์สำหรับ Web + Android + iOS (แนวนอน)", false, 2)]
        public static void ConfigureMobileLandscapePlayerSettings()
        {
            PlayerSettings.defaultInterfaceOrientation = UIOrientation.AutoRotation;
            PlayerSettings.allowedAutorotateToLandscapeLeft = true;
            PlayerSettings.allowedAutorotateToLandscapeRight = true;
            PlayerSettings.allowedAutorotateToPortrait = false;
            PlayerSettings.allowedAutorotateToPortraitUpsideDown = false;

            PlayerSettings.defaultWebScreenWidth = 960;
            PlayerSettings.defaultWebScreenHeight = 540;
            PlayerSettings.runInBackground = true;
            PlayerSettings.WebGL.decompressionFallback = true;

            PlayerSettings.companyName = "CozyStudio";
            PlayerSettings.productName = "Twig Cozy Farm 3D";
            Debug.Log("[CozyFarm] ตั้งค่าโปรเจกต์รองรับทั้ง Web (WebGL), Android และ iOS แนวนอนเรียบร้อยแล้ว!");
        }

        [MenuItem("Cozy Farm/🗑️ 3. ล้างข้อมูลเซฟทดสอบ (Reset Offline Save)", false, 3)]
        public static void ResetSaveMenu()
        {
            CozyFarmSaveSystem.DeleteSave();
            PlayerPrefs.DeleteKey("CozyFarm_Settings_v1");
            PlayerPrefs.Save();
            Debug.Log("[CozyFarm] ล้างไฟล์เซฟออฟไลน์และค่าตั้งค่าเรียบร้อยแล้ว!");
        }

        private static GameObject BuildEditorScenePreview()
        {
            GameObject world = new GameObject("CozyFarm_3DWorld");
            CozyModelFactory.CreatePart("MeadowGround", world.transform, PrimitiveType.Cube, new Vector3(5.5f, -0.35f, 0f), new Vector3(54f, 0.7f, 21f), CozyModelFactory.Hex("#A4D892"), Vector3.zero, 0f);
            CozyModelFactory.BuildPlayerHouse3D(world.transform, new Vector3(-12.8f, 0f, 3.6f), 0, 0);
            CozyModelFactory.BuildChickenCoopCompound(world.transform, new Vector3(-14.6f, 0f, -1.5f));
            CozyModelFactory.BuildCowBarnCompound(world.transform, new Vector3(-14.6f, 0f, -5.4f));
            CozyModelFactory.CreatePart("PondPreview", world.transform, PrimitiveType.Cylinder, new Vector3(-1.35f, 0.08f, 0.35f), new Vector3(5.1f, 0.06f, 2.7f), CozyModelFactory.Hex("#8AC7FA"), Vector3.zero, 0.014f);
            CozyModelFactory.CreatePart("GardenBedPreview", world.transform, PrimitiveType.Cube, new Vector3(0.38f, 0.07f, -3.75f), new Vector3(10.1f, 0.14f, 4.15f), CozyModelFactory.Hex("#DFC99B"), Vector3.zero, 0f, true);
            CozyModelFactory.BuildRestaurant(world.transform, new Vector3(4.55f, 0f, 3.15f));
            CozyModelFactory.CreatePart("RiverPreview", world.transform, PrimitiveType.Cube, new Vector3(11.0f, 0.02f, -1.2f), new Vector3(2.4f, 0.07f, 17.5f), CozyModelFactory.Hex("#38BDF8"), Vector3.zero, 0f);
            CozyModelFactory.CreatePart("BridgePreview", world.transform, PrimitiveType.Cube, new Vector3(11.0f, 0.14f, 0f), new Vector3(3.8f, 0.14f, 3.5f), CozyModelFactory.Hex("#BA8C57"), Vector3.zero, 0.013f, true);
            CozyModelFactory.BuildVillageBuilding(world.transform, new Vector3(16.5f, 0f, 4.3f), "school");
            CozyModelFactory.BuildVillageBuilding(world.transform, new Vector3(21.5f, 0f, 4.3f), "hospital");
            CozyModelFactory.BuildVillageBuilding(world.transform, new Vector3(26.5f, 0f, 4.3f), "police");
            CozyModelFactory.BuildVillageBuilding(world.transform, new Vector3(16.5f, 0f, -4.3f), "shop");
            CozyModelFactory.BuildVillageBuilding(world.transform, new Vector3(22.5f, 0f, -4.3f), "agri");
            GameObject twig = CozyModelFactory.BuildTwigCharacter(world.transform, out _, out _, out _, out _, out _);
            twig.transform.position = new Vector3(2.5f, 0f, -0.2f);
            twig.transform.eulerAngles = new Vector3(0f, 180f, 0f);
            return world;
        }
    }
}
#endif
