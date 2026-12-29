#if UNITY_EDITOR
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem.UI;
using UnityEngine.SceneManagement;
using UnityEngine.UI;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;
using Unity.AI.Navigation;
using Faultline.Core;
using Faultline.Input;
using Faultline.CameraSystem;
using Faultline.Player;
using Faultline.Parkour;
using Faultline.Abilities;
using Faultline.Combat;
using Faultline.AI;
using Faultline.World;
using Faultline.UI;

namespace Faultline.Editor
{
    /// <summary>
    /// One-click Unity Editor builder for the FAULTLINE vertical-slice Atrium scene
    /// (with elevated skybridges, full mobile touch HUD, title/pause/end overlays)
    /// and Android ARM64 IL2CPP player settings.
    /// </summary>
    public static class ProjectSetupEditor
    {
        [MenuItem("FAULTLINE/Configure Android ARM64 Build Settings")]
        public static void ConfigureAndroid()
        {
            PlayerSettings.companyName = "FaultlineStudio";
            PlayerSettings.productName = "FAULTLINE";
            PlayerSettings.SetApplicationIdentifier(BuildTargetGroup.Android, "com.faultlinestudio.faultline");
            PlayerSettings.Android.minSdkVersion = AndroidSdkVersions.AndroidApiLevel26;
            PlayerSettings.Android.targetSdkVersion = AndroidSdkVersions.AndroidApiLevelAuto;
            PlayerSettings.SetScriptingBackend(BuildTargetGroup.Android, ScriptingImplementation.IL2CPP);
            PlayerSettings.Android.targetArchitectures = AndroidArchitecture.ARM64;
            PlayerSettings.Android.applicationEntry = AndroidApplicationEntry.Activity;
            PlayerSettings.defaultInterfaceOrientation = UIOrientation.LandscapeLeft;
            Debug.Log("[FAULTLINE] Configured Android ARM64 IL2CPP settings.");
        }

        [MenuItem("FAULTLINE/Build Playable Atrium Scene")]
        public static void BuildAtriumScene()
        {
            BuildSectorScene(levelIndex: 1, scenePath: "Assets/_Project/Scenes/AtriumSector.unity", nextBuildIndex: 1);
            BuildSectorScene(levelIndex: 2, scenePath: "Assets/_Project/Scenes/ContainmentVault.unity", nextBuildIndex: -1);

            EditorBuildSettings.scenes = new[]
            {
                new EditorBuildSettingsScene("Assets/_Project/Scenes/AtriumSector.unity", true),
                new EditorBuildSettingsScene("Assets/_Project/Scenes/ContainmentVault.unity", true),
            };
            AssetDatabase.SaveAssets();
            Debug.Log("[FAULTLINE] Built Level 1 (AtriumSector) and Level 2 (ContainmentVault) and registered both in EditorBuildSettings.");
        }

        private static void BuildSectorScene(int levelIndex, string scenePath, int nextBuildIndex)
        {
            bool isLevel2 = levelIndex == 2;
            EnsureUrpPipelineAsset();
            System.IO.Directory.CreateDirectory("Assets/_Project/Art/Materials");

            Scene scene = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);

            // Lighting & atmosphere (Level 2 shifts to deeper cobalt/cyan Containment Vault)
            RenderSettings.fog = true;
            RenderSettings.fogMode = FogMode.ExponentialSquared;
            RenderSettings.fogDensity = isLevel2 ? 0.0095f : 0.008f;
            RenderSettings.fogColor = isLevel2 ? new Color(0.06f, 0.09f, 0.16f, 1f) : FaultlinePalette.ConcreteVoid;
            RenderSettings.ambientMode = UnityEngine.Rendering.AmbientMode.Flat;
            RenderSettings.ambientLight = isLevel2 ? new Color(0.36f, 0.44f, 0.58f, 1f) : new Color(0.42f, 0.46f, 0.54f, 1f);

            GameObject sunGo = new GameObject("Directional_KeyLight");
            Light sun = sunGo.AddComponent<Light>();
            sun.type = LightType.Directional;
            sun.color = isLevel2 ? FaultlinePalette.ConduitCyan : FaultlinePalette.ResonanceAmber;
            sun.intensity = 2.1f;
            sun.shadows = LightShadows.Soft;
            sunGo.transform.rotation = Quaternion.Euler(42f, isLevel2 ? 36f : -32f, 0f);

            // Fill light from opposite side so shadowed faces never turn pitch black
            GameObject fillGo = new GameObject("Directional_FillLight");
            Light fill = fillGo.AddComponent<Light>();
            fill.type = LightType.Directional;
            fill.color = isLevel2 ? FaultlinePalette.ResonanceAmber : new Color(0.55f, 0.72f, 0.92f, 1f);
            fill.intensity = 0.85f;
            fill.shadows = LightShadows.None;
            fillGo.transform.rotation = Quaternion.Euler(28f, isLevel2 ? -145f : 145f, 0f);

            // Systems
            GameObject sys = new GameObject("_FAULTLINE_Systems");
            var gm = sys.AddComponent<GameManager>();
            gm.SetLevelIndex(levelIndex);
            sys.AddComponent<AdaptivePerformanceScaler>();
            sys.AddComponent<EnemyWaveSpawner>();
            sys.AddComponent<VfxBurstSystem>();
            sys.AddComponent<RuntimeMaterialFix>();
            sys.AddComponent<AudioSource>();
            sys.AddComponent<ProceduralAudio>();

            // Ground deck + NavMeshSurface for Rift Stalker pathfinding
            GameObject floor = GameObject.CreatePrimitive(PrimitiveType.Cube);
            floor.name = "Atrium_Floor";
            floor.transform.position = new Vector3(0f, -0.5f, 0f);
            floor.transform.localScale = new Vector3(92f, 1f, 92f);
            SetColor(floor, FaultlinePalette.WeatheredAsh);
            NavMeshSurface navSurface = floor.AddComponent<NavMeshSurface>();

            // Brutalist monoliths & vault obstacles
            Vector3[] pillarPositions =
            {
                new Vector3(-16f, 6f, 14f), new Vector3(16f, 8f, 14f),
                new Vector3(-22f, 5f, -12f), new Vector3(22f, 7f, -10f),
                new Vector3(0f, 9f, 28f), new Vector3(-8f, 0.6f, 8f), new Vector3(8f, 0.6f, 8f)
            };
            for (int i = 0; i < pillarPositions.Length; i++)
            {
                GameObject p = GameObject.CreatePrimitive(PrimitiveType.Cube);
                p.name = $"Monolith_{i:00}";
                p.transform.position = pillarPositions[i];
                bool isVault = pillarPositions[i].y < 2f;
                p.transform.localScale = isVault ? new Vector3(4.5f, 1.15f, 1.4f) : new Vector3(4.5f, pillarPositions[i].y * 2f, 4.5f);
                SetColor(p, isVault ? FaultlinePalette.ResonanceAmber : FaultlinePalette.BrutalistSlate);
                if (!isVault)
                {
                    // Exact match to unit cube collider after +90 X rotation (monolith FBX is 2.2 x 4.0 x 2.2)
                    AttachFbxVisual(p, "Assets/_Project/Art/Models/brutalist_monolith.fbx", new Vector3(0f, -0.5f, 0f), new Vector3(0.4545f, 0.4545f, 0.25f), Quaternion.Euler(90f, 0f, 0f));
                }
            }

            // Elevated parkour skybridges (hitbox matches visual deck directly)
            Vector3[] bridgePos =
            {
                new Vector3(-10f, 3.2f, 16f),
                new Vector3(10f, 3.2f, 16f),
                new Vector3(0f, 3.6f, 16f)
            };
            for (int i = 0; i < bridgePos.Length; i++)
            {
                GameObject b = GameObject.CreatePrimitive(PrimitiveType.Cube);
                b.name = $"Skybridge_{i + 1}";
                b.transform.position = bridgePos[i];
                b.transform.localScale = new Vector3(7.5f, 0.4f, 3.2f);
                SetColor(b, FaultlinePalette.WeatheredAsh);
                AttachFbxVisual(b, "Assets/_Project/Art/Models/skybridge_module.fbx", new Vector3(0f, -0.5f, 0f), new Vector3(0.294f, 0.125f, 1.0f), Quaternion.Euler(90f, 90f, 0f));
            }

            // Player (Kestrel-04)
            GameObject player = GameObject.CreatePrimitive(PrimitiveType.Capsule);
            player.name = "Kestrel_04_Player";
            player.tag = "Player";
            player.transform.position = new Vector3(0f, 1.1f, 0f);
            Object.DestroyImmediate(player.GetComponent<CapsuleCollider>());
            CharacterController cc = player.AddComponent<CharacterController>();
            cc.center = new Vector3(0f, 1f, 0f);
            cc.height = 1.9f;
            SetColor(player, FaultlinePalette.ConduitCyan);
            AttachFbxVisual(player, "Assets/_Project/Art/Models/kestrel_runner.fbx", Vector3.zero, Vector3.one, Quaternion.Euler(90f, 0f, 0f));
            player.AddComponent<ProceduralCharacterAnimator>();

            var input = player.AddComponent<FaultlineInputReader>();
            var controller = player.AddComponent<PlayerController>();
            var parkour = player.AddComponent<ParkourSystem>();
            var abilities = player.AddComponent<SupernaturalAbilities>();
            var health = player.AddComponent<HealthComponent>();
            health.ConfigurePlayerSurvivability(150f, 0.55f, 4.0f, 6.0f);
            var combat = player.AddComponent<PlayerCombat>();

            // Camera rig
            GameObject camGo = new GameObject("Main Camera");
            camGo.tag = "MainCamera";
            Camera cam = camGo.AddComponent<Camera>();
            cam.backgroundColor = FaultlinePalette.ConcreteVoid;
            cam.clearFlags = CameraClearFlags.SolidColor;
            camGo.AddComponent<AudioListener>();
            var rig = camGo.AddComponent<FaultlineCameraRig>();

            rig.Configure(player.transform, input, cam);
            controller.Configure(input, rig);
            parkour.Configure(input);
            abilities.Configure(input, rig);
            combat.Configure(input, rig);

            // Fault Anchors (3 objectives with atmospheric point lights)
            Vector3[] anchorPos =
            {
                new Vector3(-18f, 0f, 20f),
                new Vector3(18f, 0f, 20f),
                new Vector3(0f, 0f, -22f)
            };
            for (int i = 0; i < anchorPos.Length; i++)
            {
                GameObject a = GameObject.CreatePrimitive(PrimitiveType.Cube);
                a.name = $"Fault_Anchor_{i + 1}";
                a.transform.position = anchorPos[i] + Vector3.up * 2f;
                a.transform.localScale = new Vector3(1.2f, 4f, 1.2f);
                a.AddComponent<FaultAnchor>();
                a.AddComponent<AnomalyFloat>();
                SetColor(a, FaultlinePalette.FaultCrimson);
                AttachFbxVisual(a, "Assets/_Project/Art/Models/fault_anchor.fbx", new Vector3(0f, -0.5f, 0f), new Vector3(0.85f, 0.25f, 0.85f), Quaternion.Euler(90f, 0f, 0f));

                GameObject lightGo = new GameObject($"Anchor_Light_{i + 1}");
                lightGo.transform.SetParent(a.transform, false);
                Light pt = lightGo.AddComponent<Light>();
                pt.type = LightType.Point;
                pt.color = FaultlinePalette.FaultCrimson;
                pt.range = 14f;
                pt.intensity = 2.6f;
            }

            // Kinetic launch cubes
            for (int i = 0; i < 6; i++)
            {
                GameObject cube = GameObject.CreatePrimitive(PrimitiveType.Cube);
                cube.name = $"Kinetic_Cube_{i + 1}";
                cube.transform.position = new Vector3(-6f + i * 2.4f, 0.7f, 5f);
                cube.AddComponent<Rigidbody>();
                cube.AddComponent<InteractiveProp>();
                SetColor(cube, FaultlinePalette.ConduitCyan);
                AttachFbxVisual(cube, "Assets/_Project/Art/Models/kinetic_cube.fbx", new Vector3(0f, -0.5f, 0f), Vector3.one, Quaternion.Euler(90f, 0f, 0f));
            }

            // Enemies (Level 2 adds extra drones & stalkers for a fair escalation)
            int droneCount = isLevel2 ? 4 : 3;
            for (int i = 0; i < droneCount; i++)
            {
                GameObject drone = GameObject.CreatePrimitive(PrimitiveType.Sphere);
                drone.name = $"Sentinel_Drone_{i + 1}";
                drone.transform.position = new Vector3(-22f + i * (44f / Mathf.Max(1, droneCount - 1)), 4.2f, isLevel2 ? 22f : 24f);
                var dHp = drone.AddComponent<HealthComponent>();
                if (isLevel2) dHp.ResetHealth(120f);
                drone.AddComponent<SentinelDroneAI>();
                drone.AddComponent<EnemyVisualAnimator>();
                SetColor(drone, FaultlinePalette.FaultCrimson);
                AttachFbxVisual(drone, "Assets/_Project/Art/Models/sentinel_drone.fbx", Vector3.zero, Vector3.one, Quaternion.Euler(90f, 0f, 0f));
            }

            int stalkerCount = isLevel2 ? 3 : 2;
            for (int i = 0; i < stalkerCount; i++)
            {
                GameObject stalker = GameObject.CreatePrimitive(PrimitiveType.Capsule);
                stalker.name = $"Rift_Stalker_{i + 1}";
                stalker.transform.position = new Vector3(-16f + i * (32f / Mathf.Max(1, stalkerCount - 1)), 1f, isLevel2 ? -18f : -20f);
                var sHp = stalker.AddComponent<HealthComponent>();
                if (isLevel2) sHp.ResetHealth(130f);
                stalker.AddComponent<RiftStalkerAI>();
                stalker.AddComponent<EnemyVisualAnimator>();
                SetColor(stalker, FaultlinePalette.FaultCrimson);
                AttachFbxVisual(stalker, "Assets/_Project/Art/Models/rift_stalker.fbx", new Vector3(0f, -1f, 0f), Vector3.one, Quaternion.Euler(90f, 0f, 0f));
            }

            // Conduit Transition / Extraction Gate
            GameObject gate = GameObject.CreatePrimitive(PrimitiveType.Cube);
            gate.name = "Sector_Conduit_Gate";
            gate.transform.position = new Vector3(0f, 3.2f, 34f);
            gate.transform.localScale = new Vector3(6.5f, 6.4f, 0.8f);
            var conduit = gate.AddComponent<ConduitGate>();
            conduit.ConfigureTransition(nextBuildIndex);
            SetColor(gate, FaultlinePalette.FaultCrimson);

            // Bake runtime NavMesh across the atrium floor & monoliths
            navSurface.BuildNavMesh();

            // Full mobile + desktop playable HUD & touch controls
            BuildMobileHUD(input, health, abilities);

            System.IO.Directory.CreateDirectory("Assets/_Project/Scenes");
            EditorSceneManager.SaveScene(scene, scenePath);
            Debug.Log($"[FAULTLINE] Built and saved {scenePath} (Level {levelIndex}, nextBuildIndex={nextBuildIndex})");
        }

        private static void BuildMobileHUD(FaultlineInputReader input, HealthComponent playerHealth, SupernaturalAbilities abilities)
        {
            // EventSystem with StandaloneInputModule (works unconditionally with activeInputHandler: Both on Android & Desktop)
            GameObject es = new GameObject("EventSystem");
            es.AddComponent<EventSystem>();
            es.AddComponent<StandaloneInputModule>();

            // Root Canvas
            GameObject canvasGo = new GameObject("FAULTLINE_Canvas");
            Canvas canvas = canvasGo.AddComponent<Canvas>();
            canvas.renderMode = RenderMode.ScreenSpaceOverlay;
            CanvasScaler scaler = canvasGo.AddComponent<CanvasScaler>();
            scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
            scaler.referenceResolution = new Vector2(1920f, 1080f);
            scaler.matchWidthOrHeight = 0.5f;
            canvasGo.AddComponent<GraphicRaycaster>();
            FaultlineHUD hud = canvasGo.AddComponent<FaultlineHUD>();

            Font font = Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");

            // --- Home Page (TitlePanel) ---
            GameObject titlePanel = CreatePanel("TitlePanel", canvasGo.transform, new Color(0.08f, 0.09f, 0.12f, 0.72f));
            CreateLabel("BadgeText", titlePanel.transform, font, "SECTOR 01  ·  ATRIUM BREACH", 20, FaultlinePalette.ConduitCyan, new Vector2(0, 210), new Vector2(700, 40), TextAnchor.MiddleCenter);
            CreateLabel("TitleText", titlePanel.transform, font, "FAULTLINE", 104, FaultlinePalette.ResonanceAmber, new Vector2(0, 125), new Vector2(1000, 140), TextAnchor.MiddleCenter);
            CreateLabel("SubtitleText", titlePanel.transform, font, "ANOMALIES OF THE SEVERED BUREAU", 28, FaultlinePalette.PureOffWhite, new Vector2(0, 32), new Vector2(960, 56), TextAnchor.MiddleCenter);
            Text bestScore = CreateLabel("BestScoreText", titlePanel.transform, font, "BEST 0  ·  TIME --:--  ·  RUNS 0", 24, FaultlinePalette.ConduitCyan, new Vector2(0, -32), new Vector2(760, 44), TextAnchor.MiddleCenter);
            Button playBtn = CreateUIButton("PlayButton", titlePanel.transform, font, "PLAY", FaultlinePalette.ResonanceAmber, FaultlinePalette.ConcreteVoid, new Vector2(-170, -135), new Vector2(300, 88), 34);
            Button settingsBtn = CreateUIButton("SettingsButton", titlePanel.transform, font, "SETTINGS", FaultlinePalette.BrutalistSlate, FaultlinePalette.PureOffWhite, new Vector2(170, -135), new Vector2(300, 88), 30);
            CreateLabel("HintText", titlePanel.transform, font, "LEFT STICK: MOVE  ·  RIGHT DRAG: LOOK  ·  PURGE 3 ANCHORS", 19, new Color(0.75f, 0.8f, 0.86f, 0.9f), new Vector2(0, -255), new Vector2(1100, 40), TextAnchor.MiddleCenter);
            CreateLabel("BuildVersionText", titlePanel.transform, font, "v0.2.0-alpha  ·  2 LEVELS + GATE PROGRESSION", 16, new Color(0.58f, 0.64f, 0.72f, 0.85f), new Vector2(0, -305), new Vector2(760, 32), TextAnchor.MiddleCenter);

            // --- Settings Page (SettingsPanel) ---
            GameObject settingsPanel = CreatePanel("SettingsPanel", canvasGo.transform, new Color(0.08f, 0.09f, 0.12f, 0.92f));
            CreateLabel("SettingsTitle", settingsPanel.transform, font, "SETTINGS", 66, FaultlinePalette.ResonanceAmber, new Vector2(0, 260), new Vector2(700, 96), TextAnchor.MiddleCenter);

            CreateLabel("VolLabel", settingsPanel.transform, font, "AUDIO VOLUME", 26, FaultlinePalette.PureOffWhite, new Vector2(-240, 120), new Vector2(320, 48), TextAnchor.MiddleLeft);
            Slider volumeSlider = CreateSlider("VolumeSlider", settingsPanel.transform, FaultlinePalette.ConduitCyan, new Vector2(80, 120), new Vector2(420, 34), new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f));
            volumeSlider.interactable = true;
            volumeSlider.value = 0.85f;
            Text volumeValueText = CreateLabel("VolValue", settingsPanel.transform, font, "85%", 26, FaultlinePalette.ConduitCyan, new Vector2(360, 120), new Vector2(120, 48), TextAnchor.MiddleLeft);

            CreateLabel("QualLabel", settingsPanel.transform, font, "GRAPHICS & FPS", 26, FaultlinePalette.PureOffWhite, new Vector2(-240, 25), new Vector2(320, 48), TextAnchor.MiddleLeft);
            Button qualityBtn = CreateUIButton("QualityButton", settingsPanel.transform, font, "MEDIUM · 60 FPS", FaultlinePalette.BrutalistSlate, FaultlinePalette.ResonanceAmber, new Vector2(120, 25), new Vector2(360, 68), 24);
            Text qualityLabel = qualityBtn.GetComponentInChildren<Text>();

            CreateLabel("TouchLabel", settingsPanel.transform, font, "MOBILE HUD", 26, FaultlinePalette.PureOffWhite, new Vector2(-240, -70), new Vector2(320, 48), TextAnchor.MiddleLeft);
            Button touchBtn = CreateUIButton("TouchToggleButton", settingsPanel.transform, font, "TOUCH: ON", FaultlinePalette.BrutalistSlate, FaultlinePalette.ConduitCyan, new Vector2(120, -70), new Vector2(360, 68), 24);
            Text touchLabel = touchBtn.GetComponentInChildren<Text>();

            Button resetSaveBtn = CreateUIButton("ResetSaveButton", settingsPanel.transform, font, "RESET BEST SCORE", new Color(0.32f, 0.14f, 0.16f, 1f), FaultlinePalette.PureOffWhite, new Vector2(-170, -210), new Vector2(320, 74), 22);
            Button settingsBackBtn = CreateUIButton("SettingsBackButton", settingsPanel.transform, font, "BACK", FaultlinePalette.ResonanceAmber, FaultlinePalette.ConcreteVoid, new Vector2(190, -210), new Vector2(280, 74), 28);

            // --- Active HUD Panel ---
            GameObject hudPanel = CreatePanel("HUDPanel", canvasGo.transform, new Color(0f, 0f, 0f, 0f));

            // Top-left Health & Energy bars
            Slider healthBar = CreateSlider("HealthBar", hudPanel.transform, FaultlinePalette.FaultCrimson, new Vector2(220, -50), new Vector2(340, 26), new Vector2(0, 1), new Vector2(0, 1));
            Slider energyBar = CreateSlider("EnergyBar", hudPanel.transform, FaultlinePalette.ConduitCyan, new Vector2(220, -88), new Vector2(340, 20), new Vector2(0, 1), new Vector2(0, 1));

            // Top-center Anchors
            Text anchorsText = CreateLabel("AnchorsText", hudPanel.transform, font, "ANCHORS 0/3", 28, FaultlinePalette.ResonanceAmber, new Vector2(0, -52), new Vector2(380, 50), TextAnchor.MiddleCenter);
            AnchorTop(anchorsText.rectTransform, 0.5f);

            // Top-right Score, Timer & Pause
            Text scoreText = CreateLabel("ScoreText", hudPanel.transform, font, "000000", 30, FaultlinePalette.PureOffWhite, new Vector2(-190, -48), new Vector2(220, 44), TextAnchor.MiddleRight);
            AnchorTop(scoreText.rectTransform, 1f);
            Text timerText = CreateLabel("TimerText", hudPanel.transform, font, "00:00", 22, FaultlinePalette.ConduitCyan, new Vector2(-190, -82), new Vector2(220, 36), TextAnchor.MiddleRight);
            AnchorTop(timerText.rectTransform, 1f);
            Button pauseBtn = CreateUIButton("PauseButton", hudPanel.transform, font, "II", FaultlinePalette.BrutalistSlate, FaultlinePalette.PureOffWhite, new Vector2(-56, -58), new Vector2(68, 68), 26);
            AnchorTop(pauseBtn.GetComponent<RectTransform>(), 1f);

            // Toggleable Touch Controls Group
            GameObject touchGroup = CreatePanel("TouchControlsGroup", hudPanel.transform, new Color(0f, 0f, 0f, 0f));

            // Right-half camera drag zone (behind buttons)
            GameObject lookZone = new GameObject("CameraTouchZone");
            lookZone.transform.SetParent(touchGroup.transform, false);
            RectTransform lzRt = lookZone.AddComponent<RectTransform>();
            lzRt.anchorMin = new Vector2(0.45f, 0f);
            lzRt.anchorMax = new Vector2(1f, 0.88f);
            lzRt.offsetMin = Vector2.zero;
            lzRt.offsetMax = Vector2.zero;
            Image lzImg = lookZone.AddComponent<Image>();
            lzImg.color = new Color(0f, 0f, 0f, 0f);
            lookZone.AddComponent<CameraTouchZone>().Bind(input);

            // Bottom-left Virtual Joystick
            GameObject joyBg = new GameObject("VirtualJoystick");
            joyBg.transform.SetParent(touchGroup.transform, false);
            RectTransform jRt = joyBg.AddComponent<RectTransform>();
            jRt.anchorMin = new Vector2(0f, 0f);
            jRt.anchorMax = new Vector2(0f, 0f);
            jRt.anchoredPosition = new Vector2(180f, 180f);
            jRt.sizeDelta = new Vector2(190f, 190f);
            Image jImg = joyBg.AddComponent<Image>();
            jImg.color = new Color(0.16f, 0.19f, 0.23f, 0.55f);

            GameObject joyKnob = new GameObject("Handle");
            joyKnob.transform.SetParent(joyBg.transform, false);
            RectTransform kRt = joyKnob.AddComponent<RectTransform>();
            kRt.sizeDelta = new Vector2(78f, 78f);
            Image kImg = joyKnob.AddComponent<Image>();
            kImg.color = FaultlinePalette.ConduitCyan;

            var vj = joyBg.AddComponent<VirtualJoystick>();
            vj.Bind(input);
            vj.ConfigureVisuals(jRt, kRt, 72f);

            // Bottom-right Action Cluster
            CreateTouchAction("JumpBtn", touchGroup.transform, font, "JUMP", FaultlinePalette.ResonanceAmber, FaultlinePalette.ConcreteVoid, new Vector2(-120, 120), new Vector2(118, 118), input, TouchActionType.Jump);
            CreateTouchAction("MeleeBtn", touchGroup.transform, font, "STRIKE", FaultlinePalette.FaultCrimson, FaultlinePalette.PureOffWhite, new Vector2(-260, 120), new Vector2(112, 112), input, TouchActionType.Melee);
            CreateTouchAction("DashBtn", touchGroup.transform, font, "DASH", FaultlinePalette.ConduitCyan, FaultlinePalette.ConcreteVoid, new Vector2(-120, 260), new Vector2(104, 104), input, TouchActionType.Dash);
            CreateTouchAction("LaunchBtn", touchGroup.transform, font, "LAUNCH", FaultlinePalette.ConduitCyan, FaultlinePalette.ConcreteVoid, new Vector2(-260, 260), new Vector2(108, 108), input, TouchActionType.Kinetic);
            CreateTouchAction("PulseBtn", touchGroup.transform, font, "PULSE", FaultlinePalette.BrutalistSlate, FaultlinePalette.ConduitCyan, new Vector2(-392, 190), new Vector2(102, 102), input, TouchActionType.Pulse);
            CreateTouchAction("SlideBtn", touchGroup.transform, font, "SLIDE", FaultlinePalette.BrutalistSlate, FaultlinePalette.PureOffWhite, new Vector2(-392, 78), new Vector2(98, 72), input, TouchActionType.Slide);
            CreateTouchAction("InteractBtn", touchGroup.transform, font, "PURGE", FaultlinePalette.ResonanceAmber, FaultlinePalette.ConcreteVoid, new Vector2(-260, 392), new Vector2(140, 68), input, TouchActionType.Interact);

            // --- Pause Panel ---
            GameObject pausePanel = CreatePanel("PausePanel", canvasGo.transform, new Color(0.08f, 0.09f, 0.12f, 0.88f));
            CreateLabel("PauseTitle", pausePanel.transform, font, "PAUSED", 64, FaultlinePalette.PureOffWhite, new Vector2(0, 150), new Vector2(600, 100), TextAnchor.MiddleCenter);
            Button resumeBtn = CreateUIButton("ResumeButton", pausePanel.transform, font, "RESUME", FaultlinePalette.ConduitCyan, FaultlinePalette.ConcreteVoid, new Vector2(0, 30), new Vector2(300, 74), 28);
            Button pRestartBtn = CreateUIButton("RestartFromPause", pausePanel.transform, font, "RESTART", FaultlinePalette.BrutalistSlate, FaultlinePalette.PureOffWhite, new Vector2(0, -64), new Vector2(300, 70), 24);
            Button pHomeBtn = CreateUIButton("HomeFromPause", pausePanel.transform, font, "HOME", FaultlinePalette.BrutalistSlate, FaultlinePalette.ResonanceAmber, new Vector2(0, -154), new Vector2(300, 70), 24);

            // --- End Panel ---
            GameObject endPanel = CreatePanel("EndPanel", canvasGo.transform, new Color(0.08f, 0.09f, 0.12f, 0.9f));
            Text endTitle = CreateLabel("EndTitle", endPanel.transform, font, "SECTOR STABILIZED", 64, FaultlinePalette.ResonanceAmber, new Vector2(0, 110), new Vector2(900, 110), TextAnchor.MiddleCenter);
            Button replayBtn = CreateUIButton("ReplayButton", endPanel.transform, font, "PLAY AGAIN", FaultlinePalette.ResonanceAmber, FaultlinePalette.ConcreteVoid, new Vector2(-165, -40), new Vector2(290, 78), 28);
            Button endHomeBtn = CreateUIButton("HomeFromEnd", endPanel.transform, font, "HOME", FaultlinePalette.BrutalistSlate, FaultlinePalette.PureOffWhite, new Vector2(165, -40), new Vector2(290, 78), 28);

            settingsPanel.SetActive(false);
            hudPanel.SetActive(false);
            pausePanel.SetActive(false);
            endPanel.SetActive(false);

            hud.ConfigureCore(playerHealth, abilities, healthBar, energyBar, anchorsText, scoreText, timerText, bestScore, titlePanel, settingsPanel, hudPanel, touchGroup, pausePanel, endPanel, endTitle);
            hud.ConfigureButtons(playBtn, settingsBtn, settingsBackBtn, pauseBtn, resumeBtn, pRestartBtn, pHomeBtn, replayBtn, endHomeBtn);
            hud.ConfigureSettings(volumeSlider, volumeValueText, qualityBtn, qualityLabel, touchBtn, touchLabel, resetSaveBtn);
        }

        private static GameObject CreatePanel(string name, Transform parent, Color bg)
        {
            GameObject go = new GameObject(name);
            go.transform.SetParent(parent, false);
            RectTransform rt = go.AddComponent<RectTransform>();
            rt.anchorMin = Vector2.zero;
            rt.anchorMax = Vector2.one;
            rt.offsetMin = Vector2.zero;
            rt.offsetMax = Vector2.zero;
            if (bg.a > 0f)
            {
                go.AddComponent<Image>().color = bg;
            }
            return go;
        }

        private static Text CreateLabel(string name, Transform parent, Font font, string text, int size, Color color, Vector2 pos, Vector2 dims, TextAnchor align)
        {
            GameObject go = new GameObject(name);
            go.transform.SetParent(parent, false);
            RectTransform rt = go.AddComponent<RectTransform>();
            rt.anchoredPosition = pos;
            rt.sizeDelta = dims;
            Text t = go.AddComponent<Text>();
            t.font = font;
            t.text = text;
            t.fontSize = size;
            t.fontStyle = FontStyle.Bold;
            t.color = color;
            t.alignment = align;
            t.raycastTarget = false;
            return t;
        }

        private static Button CreateUIButton(string name, Transform parent, Font font, string label, Color bg, Color fg, Vector2 pos, Vector2 dims, int fontSize)
        {
            GameObject go = new GameObject(name);
            go.transform.SetParent(parent, false);
            RectTransform rt = go.AddComponent<RectTransform>();
            rt.anchoredPosition = pos;
            rt.sizeDelta = dims;
            go.AddComponent<Image>().color = bg;
            Button btn = go.AddComponent<Button>();
            CreateLabel("Label", go.transform, font, label, fontSize, fg, Vector2.zero, dims, TextAnchor.MiddleCenter);
            return btn;
        }

        private static void CreateTouchAction(string name, Transform parent, Font font, string label, Color bg, Color fg, Vector2 bottomRightOffset, Vector2 dims, FaultlineInputReader input, TouchActionType action)
        {
            GameObject go = new GameObject(name);
            go.transform.SetParent(parent, false);
            RectTransform rt = go.AddComponent<RectTransform>();
            rt.anchorMin = new Vector2(1f, 0f);
            rt.anchorMax = new Vector2(1f, 0f);
            rt.anchoredPosition = bottomRightOffset;
            rt.sizeDelta = dims;
            Image img = go.AddComponent<Image>();
            img.color = new Color(bg.r, bg.g, bg.b, 0.85f);
            CreateLabel("Label", go.transform, font, label, 20, fg, Vector2.zero, dims, TextAnchor.MiddleCenter);
            go.AddComponent<TouchActionButton>().Bind(input, action);
        }

        private static Slider CreateSlider(string name, Transform parent, Color fillColor, Vector2 pos, Vector2 dims, Vector2 anchorMin, Vector2 anchorMax)
        {
            GameObject go = new GameObject(name);
            go.transform.SetParent(parent, false);
            RectTransform rt = go.AddComponent<RectTransform>();
            rt.anchorMin = anchorMin;
            rt.anchorMax = anchorMax;
            rt.anchoredPosition = pos;
            rt.sizeDelta = dims;
            go.AddComponent<Image>().color = new Color(0.12f, 0.14f, 0.18f, 0.82f);

            GameObject fillArea = new GameObject("FillArea");
            fillArea.transform.SetParent(go.transform, false);
            RectTransform faRt = fillArea.AddComponent<RectTransform>();
            faRt.anchorMin = Vector2.zero;
            faRt.anchorMax = Vector2.one;
            faRt.offsetMin = new Vector2(3, 3);
            faRt.offsetMax = new Vector2(-3, -3);

            GameObject fill = new GameObject("Fill");
            fill.transform.SetParent(fillArea.transform, false);
            RectTransform fRt = fill.AddComponent<RectTransform>();
            fRt.anchorMin = Vector2.zero;
            fRt.anchorMax = Vector2.one;
            fRt.offsetMin = Vector2.zero;
            fRt.offsetMax = Vector2.zero;
            fill.AddComponent<Image>().color = fillColor;

            Slider slider = go.AddComponent<Slider>();
            slider.interactable = false;
            slider.fillRect = fRt;
            slider.minValue = 0f;
            slider.maxValue = 1f;
            slider.value = 1f;
            return slider;
        }

        private static void AnchorTop(RectTransform rt, float xAnchor)
        {
            rt.anchorMin = new Vector2(xAnchor, 1f);
            rt.anchorMax = new Vector2(xAnchor, 1f);
        }

        private static void EnsureUrpPipelineAsset()
        {
            const string settingsDir = "Assets/_Project/Settings";
            const string rendererPath = settingsDir + "/FAULTLINE_Renderer.asset";
            const string urpPath = settingsDir + "/FAULTLINE_URP.asset";
            System.IO.Directory.CreateDirectory(settingsDir);

            UniversalRendererData rendererData = AssetDatabase.LoadAssetAtPath<UniversalRendererData>(rendererPath);
            if (rendererData == null)
            {
                rendererData = ScriptableObject.CreateInstance<UniversalRendererData>();
                AssetDatabase.CreateAsset(rendererData, rendererPath);
            }

            UniversalRenderPipelineAsset urpAsset = AssetDatabase.LoadAssetAtPath<UniversalRenderPipelineAsset>(urpPath);
            if (urpAsset == null)
            {
                urpAsset = UniversalRenderPipelineAsset.Create(rendererData);
                urpAsset.name = "FAULTLINE_URP";
                AssetDatabase.CreateAsset(urpAsset, urpPath);
            }

            // Disable HDR & MSAA for maximum Android Vulkan/GLES3 compatibility and 60 FPS
            urpAsset.supportsHDR = false;
            urpAsset.msaaSampleCount = 1;
            urpAsset.renderScale = 1.0f;

            // Ensure URP Simple Lit, Lit, and Unlit shaders are always included in builds
            Shader simpleLit = Shader.Find("Universal Render Pipeline/Simple Lit");
            Shader unlit = Shader.Find("Universal Render Pipeline/Unlit");
            var gsObj = new SerializedObject(GraphicsSettings.GetGraphicsSettings());
            var alwaysProp = gsObj.FindProperty("m_AlwaysIncludedShaders");
            if (alwaysProp != null)
            {
                foreach (Shader s in new[] { simpleLit, unlit })
                {
                    if (s == null) continue;
                    bool exists = false;
                    for (int i = 0; i < alwaysProp.arraySize; i++)
                    {
                        if (alwaysProp.GetArrayElementAtIndex(i).objectReferenceValue == s)
                        {
                            exists = true;
                            break;
                        }
                    }
                    if (!exists)
                    {
                        int idx = alwaysProp.arraySize;
                        alwaysProp.InsertArrayElementAtIndex(idx);
                        alwaysProp.GetArrayElementAtIndex(idx).objectReferenceValue = s;
                    }
                }
                gsObj.ApplyModifiedPropertiesWithoutUndo();
            }

            GraphicsSettings.defaultRenderPipeline = urpAsset;
            int count = QualitySettings.names.Length;
            for (int i = 0; i < count; i++)
            {
                QualitySettings.SetQualityLevel(i, false);
                QualitySettings.renderPipeline = urpAsset;
            }
            if (count > 1) QualitySettings.SetQualityLevel(1, false);

            EditorUtility.SetDirty(urpAsset);
            EditorUtility.SetDirty(rendererData);
            AssetDatabase.SaveAssets();
            Debug.Log("[FAULTLINE] Assigned UniversalRenderPipelineAsset to GraphicsSettings & all QualitySettings levels.");
        }

        private static Material GetOrCreateSavedMaterial(string matName, Color color)
        {
            const string matDir = "Assets/_Project/Art/Materials";
            System.IO.Directory.CreateDirectory(matDir);
            string safeName = matName.Replace(" ", "_").Replace("/", "_");
            string path = $"{matDir}/{safeName}.mat";
            Material mat = AssetDatabase.LoadAssetAtPath<Material>(path);
            Shader shader = Shader.Find("Universal Render Pipeline/Simple Lit")
                            ?? Shader.Find("Universal Render Pipeline/Unlit")
                            ?? Shader.Find("Standard");
            if (mat == null)
            {
                mat = new Material(shader) { name = safeName };
                if (mat.HasProperty("_BaseColor")) mat.SetColor("_BaseColor", color);
                mat.color = color;
                AssetDatabase.CreateAsset(mat, path);
            }
            else
            {
                if (mat.shader != shader) mat.shader = shader;
                if (mat.HasProperty("_BaseColor")) mat.SetColor("_BaseColor", color);
                mat.color = color;
                EditorUtility.SetDirty(mat);
            }
            return mat;
        }

        private static Color BoostIfDarkLinear(string name, Color c)
        {
            // Blender glTF/FBX exports linear RGB values that look nearly pitch black in URP
            Color boosted = new Color(
                Mathf.Pow(Mathf.Clamp01(c.r), 0.45f),
                Mathf.Pow(Mathf.Clamp01(c.g), 0.45f),
                Mathf.Pow(Mathf.Clamp01(c.b), 0.45f),
                1f);
            string lower = name.ToLowerInvariant();
            if (lower.Contains("crimson") || lower.Contains("core")) return FaultlinePalette.FaultCrimson;
            if (lower.Contains("cyan")) return FaultlinePalette.ConduitCyan;
            if (lower.Contains("amber") || lower.Contains("guide")) return FaultlinePalette.ResonanceAmber;
            if (lower.Contains("deck") || lower.Contains("ash") || lower.Contains("trim")) return FaultlinePalette.WeatheredAsh;
            return boosted.maxColorComponent < 0.18f ? FaultlinePalette.BrutalistSlate : boosted;
        }

        private static void SetColor(GameObject go, Color color)
        {
            var renderer = go.GetComponent<MeshRenderer>();
            if (renderer == null) return;
            string hex = ColorUtility.ToHtmlStringRGB(color);
            renderer.sharedMaterial = GetOrCreateSavedMaterial($"Mat_{hex}", color);
        }

        private static void AttachFbxVisual(GameObject root, string assetPath, Vector3 localPos, Vector3 localScale, Quaternion? localRot = null)
        {
            GameObject prefab = AssetDatabase.LoadAssetAtPath<GameObject>(assetPath);
            if (prefab == null)
            {
                Debug.LogWarning($"[FAULTLINE] FBX not found at {assetPath}, keeping primitive visual.");
                return;
            }

            var placeholderRenderer = root.GetComponent<MeshRenderer>();
            if (placeholderRenderer != null)
            {
                placeholderRenderer.enabled = false;
            }

            GameObject visual = (GameObject)PrefabUtility.InstantiatePrefab(prefab);
            visual.name = "Visual_Model";
            visual.transform.SetParent(root.transform, false);
            visual.transform.localPosition = localPos;
            visual.transform.localRotation = localRot ?? Quaternion.identity;
            visual.transform.localScale = localScale;

            // Assign persistent saved URP Simple Lit materials with readable brutalist colors
            foreach (var r in visual.GetComponentsInChildren<MeshRenderer>())
            {
                var mats = r.sharedMaterials;
                for (int i = 0; i < mats.Length; i++)
                {
                    if (mats[i] != null)
                    {
                        Color rawCol = mats[i].HasProperty("_BaseColor") ? mats[i].GetColor("_BaseColor") : mats[i].color;
                        Color readable = BoostIfDarkLinear(mats[i].name, rawCol);
                        mats[i] = GetOrCreateSavedMaterial($"FBX_{mats[i].name}", readable);
                    }
                }
                r.sharedMaterials = mats;
            }
        }
    }
}
#endif
