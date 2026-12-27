#if UNITY_EDITOR
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;
using Faultline.Core;
using Faultline.Input;
using Faultline.CameraSystem;
using Faultline.Player;
using Faultline.Parkour;
using Faultline.Abilities;
using Faultline.Combat;
using Faultline.AI;
using Faultline.World;

namespace Faultline.Editor
{
    /// <summary>
    /// One-click Unity Editor builder for the FAULTLINE vertical-slice Atrium scene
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
            PlayerSettings.defaultInterfaceOrientation = UIOrientation.LandscapeLeft;
            Debug.Log("[FAULTLINE] Configured Android ARM64 IL2CPP settings.");
        }

        [MenuItem("FAULTLINE/Build Playable Atrium Scene")]
        public static void BuildAtriumScene()
        {
            Scene scene = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);

            // Lighting & brutalist atmosphere
            RenderSettings.fog = true;
            RenderSettings.fogMode = FogMode.ExponentialSquared;
            RenderSettings.fogDensity = 0.014f;
            RenderSettings.fogColor = FaultlinePalette.ConcreteVoid;
            RenderSettings.ambientLight = FaultlinePalette.BrutalistSlate;

            GameObject sunGo = new GameObject("Directional_KeyLight");
            Light sun = sunGo.AddComponent<Light>();
            sun.type = LightType.Directional;
            sun.color = FaultlinePalette.ResonanceAmber;
            sun.intensity = 1.6f;
            sun.shadows = LightShadows.Soft;
            sunGo.transform.rotation = Quaternion.Euler(38f, -32f, 0f);

            // Systems
            GameObject sys = new GameObject("_FAULTLINE_Systems");
            sys.AddComponent<GameManager>();
            sys.AddComponent<AdaptivePerformanceScaler>();
            sys.AddComponent<EnemyWaveSpawner>();
            sys.AddComponent<AudioSource>();
            sys.AddComponent<ProceduralAudio>();

            // Ground deck
            GameObject floor = GameObject.CreatePrimitive(PrimitiveType.Cube);
            floor.name = "Atrium_Floor";
            floor.transform.position = new Vector3(0f, -0.5f, 0f);
            floor.transform.localScale = new Vector3(90f, 1f, 90f);
            SetColor(floor, FaultlinePalette.WeatheredAsh);

            // Brutalist monoliths
            Vector3[] pillarPositions =
            {
                new Vector3(-16f, 6f, 14f), new Vector3(16f, 8f, 14f),
                new Vector3(-22f, 5f, -12f), new Vector3(22f, 7f, -10f),
                new Vector3(0f, 9f, 28f), new Vector3(-8f, 1.1f, 8f), new Vector3(8f, 1.1f, 8f)
            };
            for (int i = 0; i < pillarPositions.Length; i++)
            {
                GameObject p = GameObject.CreatePrimitive(PrimitiveType.Cube);
                p.name = $"Monolith_{i:00}";
                p.transform.position = pillarPositions[i];
                bool isVault = pillarPositions[i].y < 2f;
                p.transform.localScale = isVault ? new Vector3(4f, 1.2f, 1.4f) : new Vector3(4.5f, pillarPositions[i].y * 2f, 4.5f);
                SetColor(p, isVault ? FaultlinePalette.ResonanceAmber : FaultlinePalette.BrutalistSlate);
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

            var input = player.AddComponent<FaultlineInputReader>();
            var controller = player.AddComponent<PlayerController>();
            var parkour = player.AddComponent<ParkourSystem>();
            var abilities = player.AddComponent<SupernaturalAbilities>();
            player.AddComponent<HealthComponent>();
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

            // Fault Anchors (3 objectives)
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
            }

            // Enemies
            for (int i = 0; i < 3; i++)
            {
                GameObject drone = GameObject.CreatePrimitive(PrimitiveType.Sphere);
                drone.name = $"Sentinel_Drone_{i + 1}";
                drone.transform.position = new Vector3(-12f + i * 12f, 4f, 16f);
                drone.AddComponent<HealthComponent>();
                drone.AddComponent<SentinelDroneAI>();
                SetColor(drone, FaultlinePalette.FaultCrimson);
            }

            for (int i = 0; i < 2; i++)
            {
                GameObject stalker = GameObject.CreatePrimitive(PrimitiveType.Capsule);
                stalker.name = $"Rift_Stalker_{i + 1}";
                stalker.transform.position = new Vector3(-8f + i * 16f, 1f, -12f);
                stalker.AddComponent<HealthComponent>();
                stalker.AddComponent<RiftStalkerAI>();
                SetColor(stalker, FaultlinePalette.FaultCrimson);
            }

            // Conduit Extraction Gate
            GameObject gate = GameObject.CreatePrimitive(PrimitiveType.Cube);
            gate.name = "Sector_Conduit_Gate";
            gate.transform.position = new Vector3(0f, 3.2f, 34f);
            gate.transform.localScale = new Vector3(6.5f, 6.4f, 0.8f);
            gate.AddComponent<ConduitGate>();
            SetColor(gate, FaultlinePalette.FaultCrimson);

            System.IO.Directory.CreateDirectory("Assets/_Project/Scenes");
            EditorSceneManager.SaveScene(scene, "Assets/_Project/Scenes/AtriumSector.unity");
            Debug.Log("[FAULTLINE] Built and saved Assets/_Project/Scenes/AtriumSector.unity");
        }

        private static void SetColor(GameObject go, Color color)
        {
            var renderer = go.GetComponent<MeshRenderer>();
            if (renderer == null) return;
            Shader shader = Shader.Find("Universal Render Pipeline/Lit") ?? Shader.Find("Standard");
            Material mat = new Material(shader) { color = color };
            renderer.sharedMaterial = mat;
        }
    }
}
#endif
