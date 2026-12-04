using System;
using System.IO;
using System.Linq;
using Unity.XR.CoreUtils;
using UnityEditor;
using UnityEditor.Build;
using UnityEditor.Build.Reporting;
using UnityEditor.SceneManagement;
using UnityEditor.XR.Management;
using UnityEditor.XR.Management.Metadata;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.Rendering;
using UnityEngine.XR.ARFoundation;
using UnityEngine.XR.ARSubsystems;
using UnityEngine.XR.Management;
using TrackedPoseDriver = UnityEngine.InputSystem.XR.TrackedPoseDriver;

namespace ARTargetHunter.EditorTools
{
    /// <summary>
    /// One-click project generator and Android build tool.
    ///
    /// Menu "AR Nishon Ovchisi/1. Set Up Project" creates (or re-creates):
    ///   • materials (LitBase, AR plane grid, plane outline) and the AR plane prefab,
    ///   • scenes 00_Splash, 01_MainMenu, 02_ARArena (AR Session, XR Origin, AR camera, plane + raycast managers),
    ///   • Build Settings scene list, Android Player Settings (IL2CPP, ARM64, API 24+, OpenGLES3, portrait),
    ///   • XR Plug-in Management with the ARCore loader enabled for Android,
    ///   • Always-Included shaders used by runtime-generated materials.
    /// Menu "AR Nishon Ovchisi/2. Build Android APK" builds APK/AR_NISHON_OVCHISI.apk next to the Unity project.
    ///
    /// Command line (CI / no GUI):
    ///   Unity -batchmode -quit -projectPath &lt;UnityProject&gt; -executeMethod ARTargetHunter.EditorTools.ProjectSetup.BuildFromCommandLine [-apkPath &lt;file.apk&gt;]
    /// </summary>
    public static class ProjectSetup
    {
        const string Root = "Assets/ARTargetHunter";
        const string ScenesDir = Root + "/Scenes";
        const string PrefabDir = Root + "/Prefabs";
        const string MatDir = Root + "/Materials";
        const string ResDir = Root + "/Resources/ARTargetHunter";
        const string ArtDir = Root + "/Art";

        public const string SplashScene = ScenesDir + "/" + SceneNames.Splash + ".unity";
        public const string MenuScene = ScenesDir + "/" + SceneNames.MainMenu + ".unity";
        public const string ARScene = ScenesDir + "/" + SceneNames.ARArena + ".unity";

        public const string BundleId = "com.artargethunter.game";

        // ================================================================== menu entries

        [MenuItem("AR Nishon Ovchisi/1. Set Up Project (scenes, prefabs, settings)", priority = 1)]
        public static void SetupMenu()
        {
            if (EditorApplication.isPlayingOrWillChangePlaymode)
            {
                EditorUtility.DisplayDialog("AR Nishon Ovchisi", "Exit Play Mode first.", "OK");
                return;
            }
            if (!EditorSceneManager.SaveCurrentModifiedScenesIfUserWantsTo()) return;
            bool restartNeeded = Setup();
            EditorSceneManager.OpenScene(SplashScene);
            EditorUtility.DisplayDialog("AR Nishon Ovchisi",
                "Project set up successfully.\n\n" +
                "• Scenes: 00_Splash, 01_MainMenu, 02_ARArena\n" +
                "• Android: IL2CPP, ARM64, min API 24, OpenGLES3, ARCore enabled\n\n" +
                "Press Play to test in Preview mode, or use\n'AR Nishon Ovchisi › 2. Build Android APK'." +
                (restartNeeded ? "\n\nIMPORTANT: input handling was changed to 'Both'. Please restart the Unity Editor." : ""),
                "OK");
        }

        [MenuItem("AR Nishon Ovchisi/2. Build Android APK", priority = 2)]
        public static void BuildMenu()
        {
            if (!File.Exists(ARScene)) Setup();
            string path = DefaultApkPath();
            var report = BuildApk(path);
            if (report.summary.result == BuildResult.Succeeded)
            {
                EditorUtility.DisplayDialog("AR Nishon Ovchisi", $"APK built ({report.summary.totalSize / (1024 * 1024)} MB):\n{path}", "OK");
                EditorUtility.RevealInFinder(path);
            }
            else
            {
                EditorUtility.DisplayDialog("AR Nishon Ovchisi",
                    "Build failed – see the Console.\nCheck that 'Android Build Support' (with OpenJDK, SDK & NDK) is installed in Unity Hub.", "OK");
            }
        }

        [MenuItem("AR Nishon Ovchisi/Open Splash Scene", priority = 20)]
        public static void OpenSplash() { if (File.Exists(SplashScene)) EditorSceneManager.OpenScene(SplashScene); }

        /// <summary>Entry point for -executeMethod (batch mode).</summary>
        public static void BuildFromCommandLine()
        {
            try
            {
                Setup();
                string path = DefaultApkPath();
                var args = Environment.GetCommandLineArgs();
                int i = Array.IndexOf(args, "-apkPath");
                if (i >= 0 && i + 1 < args.Length) path = Path.GetFullPath(args[i + 1]);
                var report = BuildApk(path);
                Debug.Log($"[ARTargetHunter] Build result: {report.summary.result}, output: {path}");
                EditorApplication.Exit(report.summary.result == BuildResult.Succeeded ? 0 : 1);
            }
            catch (Exception e)
            {
                Debug.LogException(e);
                EditorApplication.Exit(1);
            }
        }

        static string DefaultApkPath() => Path.GetFullPath(Path.Combine(Application.dataPath, "..", "..", "APK", "AR_NISHON_OVCHISI.apk"));

        // ================================================================== setup

        /// <summary>Generates everything. Returns true if the editor should be restarted (input handling changed).</summary>
        public static bool Setup()
        {
            EnsureFolders();
            CreateMaterials(out var planeMat, out var lineMat);
            var planePrefab = CreatePlanePrefab(planeMat, lineMat);
            CreateSplashScene();
            CreateMenuScene();
            CreateARScene(planePrefab);
            EditorBuildSettings.scenes = new[]
            {
                new EditorBuildSettingsScene(SplashScene, true),
                new EditorBuildSettingsScene(MenuScene, true),
                new EditorBuildSettingsScene(ARScene, true),
            };
            ConfigurePlayer();
            bool restart = ConfigureInputHandling();
            ConfigureXR();
            ConfigureAlwaysIncludedShaders();
            AssetDatabase.SaveAssets();
            AssetDatabase.Refresh();
            Debug.Log("[ARTargetHunter] Project setup complete.");
            return restart;
        }

        static void EnsureFolders()
        {
            foreach (var dir in new[] { ScenesDir, PrefabDir, MatDir, ResDir, ArtDir })
                Directory.CreateDirectory(dir);
            AssetDatabase.Refresh();
        }

        // ------------------------------------------------------------------ materials & prefab

        static void CreateMaterials(out Material planeMat, out Material lineMat)
        {
            // Standard-shader base for all runtime lit materials (loaded via Resources at runtime).
            var lit = new Material(Shader.Find("Standard")) { name = "LitBase", color = Color.white };
            lit.SetFloat("_Glossiness", 0.35f);
            SaveAsset(lit, ResDir + "/LitBase.mat");

            // Dotted grid for detected AR planes.
            const string gridPath = ArtDir + "/PlaneGrid.png";
            if (!File.Exists(gridPath)) File.WriteAllBytes(gridPath, GenerateGridTexture().EncodeToPNG());
            AssetDatabase.ImportAsset(gridPath);
            if (AssetImporter.GetAtPath(gridPath) is TextureImporter ti)
            {
                ti.textureType = TextureImporterType.Default;
                ti.alphaIsTransparency = true;
                ti.wrapMode = TextureWrapMode.Repeat;
                ti.mipmapEnabled = true;
                ti.SaveAndReimport();
            }
            var grid = AssetDatabase.LoadAssetAtPath<Texture2D>(gridPath);
            planeMat = new Material(Shader.Find("Unlit/Transparent")) { name = "ARPlaneGrid", mainTexture = grid };
            planeMat.mainTextureScale = new Vector2(10f, 10f); // 10 cm cells (plane UVs are in metres)
            planeMat = SaveAsset(planeMat, MatDir + "/ARPlaneGrid.mat");

            lineMat = new Material(Shader.Find("Sprites/Default")) { name = "ARPlaneLine", color = new Color(1f, 0.62f, 0.15f, 0.9f) };
            lineMat = SaveAsset(lineMat, MatDir + "/ARPlaneLine.mat");
        }

        static Texture2D GenerateGridTexture()
        {
            const int n = 64;
            var t = new Texture2D(n, n, TextureFormat.RGBA32, false);
            for (int y = 0; y < n; y++)
            for (int x = 0; x < n; x++)
            {
                float d = Vector2.Distance(new Vector2(x + 0.5f, y + 0.5f), new Vector2(n / 2f, n / 2f));
                float dot = Mathf.Clamp01(5f - d);
                float edge = (x == 0 || y == 0) ? 0.18f : 0f;
                t.SetPixel(x, y, new Color(0.1f, 0.85f, 1f, Mathf.Max(0.07f, Mathf.Max(dot * 0.85f, edge))));
            }
            t.Apply();
            return t;
        }

        static T SaveAsset<T>(T asset, string path) where T : UnityEngine.Object
        {
            var existing = AssetDatabase.LoadAssetAtPath<T>(path);
            if (existing != null)
            {
                EditorUtility.CopySerialized(asset, existing);
                EditorUtility.SetDirty(existing);
                return existing;
            }
            AssetDatabase.CreateAsset(asset, path);
            return asset;
        }

        static GameObject CreatePlanePrefab(Material planeMat, Material lineMat)
        {
            var go = new GameObject("ARPlaneVisual");
            go.AddComponent<ARPlane>();
            go.AddComponent<MeshFilter>();
            var mr = go.AddComponent<MeshRenderer>();
            mr.sharedMaterial = planeMat;
            mr.shadowCastingMode = ShadowCastingMode.Off;
            mr.receiveShadows = false;
            var lr = go.AddComponent<LineRenderer>();
            lr.sharedMaterial = lineMat;
            lr.useWorldSpace = false;
            lr.loop = true;
            lr.widthMultiplier = 0.005f;
            lr.numCornerVertices = 2;
            lr.startColor = lr.endColor = new Color(1f, 0.62f, 0.15f, 1f);
            lr.shadowCastingMode = ShadowCastingMode.Off;
            go.AddComponent<ARPlaneMeshVisualizer>();
            string path = PrefabDir + "/ARPlaneVisual.prefab";
            var prefab = PrefabUtility.SaveAsPrefabAsset(go, path);
            UnityEngine.Object.DestroyImmediate(go);
            return prefab;
        }

        // ------------------------------------------------------------------ scenes

        static Camera CreatePlainCamera()
        {
            var camGo = new GameObject("Main Camera") { tag = "MainCamera" };
            var cam = camGo.AddComponent<Camera>();
            cam.clearFlags = CameraClearFlags.SolidColor;
            cam.backgroundColor = new Color(0.04f, 0.06f, 0.13f);
            camGo.AddComponent<AudioListener>();
            return cam;
        }

        static Light CreateSun()
        {
            var go = new GameObject("Directional Light");
            go.transform.rotation = Quaternion.Euler(50f, -30f, 0f);
            var l = go.AddComponent<Light>();
            l.type = LightType.Directional;
            l.intensity = 1.0f;
            l.color = new Color(1f, 0.97f, 0.92f);
            l.shadows = LightShadows.Soft;
            l.shadowStrength = 0.6f;
            return l;
        }

        static void CreateSplashScene()
        {
            var scene = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);
            CreatePlainCamera();
            new GameObject("Splash").AddComponent<SplashController>();
            EditorSceneManager.SaveScene(scene, SplashScene);
        }

        static void CreateMenuScene()
        {
            var scene = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);
            CreatePlainCamera();
            CreateSun();
            new GameObject("MainMenu").AddComponent<MainMenuController>();
            EditorSceneManager.SaveScene(scene, MenuScene);
        }

        static void CreateARScene(GameObject planePrefab)
        {
            var scene = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);

            // AR Session: controls the lifecycle of the AR (ARCore) session.
            var sessionGo = new GameObject("AR Session");
            var session = sessionGo.AddComponent<ARSession>();
            sessionGo.AddComponent<ARInputManager>();

            // XR Origin → Camera Offset → Main Camera (driven by the device pose).
            var originGo = new GameObject("XR Origin");
            var origin = originGo.AddComponent<XROrigin>();
            var offset = new GameObject("Camera Offset");
            offset.transform.SetParent(originGo.transform, false);
            var camGo = new GameObject("Main Camera") { tag = "MainCamera" };
            camGo.transform.SetParent(offset.transform, false);
            var cam = camGo.AddComponent<Camera>();
            cam.clearFlags = CameraClearFlags.SolidColor;
            cam.backgroundColor = Color.black;
            cam.nearClipPlane = 0.05f;
            cam.farClipPlane = 30f;
            camGo.AddComponent<AudioListener>();
            var camManager = camGo.AddComponent<ARCameraManager>();
            var background = camGo.AddComponent<ARCameraBackground>();
            ConfigurePoseDriver(camGo.AddComponent<TrackedPoseDriver>());
            origin.Camera = cam;
            origin.CameraFloorOffsetObject = offset;

            var planeManager = originGo.AddComponent<ARPlaneManager>();
            planeManager.planePrefab = planePrefab;
            planeManager.requestedDetectionMode = PlaneDetectionMode.Horizontal;
            var raycastManager = originGo.AddComponent<ARRaycastManager>();

            var sun = CreateSun();
            sun.gameObject.AddComponent<LightEstimationApplier>().cameraManager = camManager;

            var game = new GameObject("Game");
            var ctx = game.AddComponent<ARContext>();
            ctx.session = session;
            ctx.origin = origin;
            ctx.raycastManager = raycastManager;
            ctx.planeManager = planeManager;
            ctx.cameraManager = camManager;
            ctx.cameraBackground = background;
            ctx.arCamera = cam;
            game.AddComponent<ARSceneBootstrap>();

            EditorSceneManager.MarkSceneDirty(scene);
            EditorSceneManager.SaveScene(scene, ARScene);
        }

        static void ConfigurePoseDriver(TrackedPoseDriver driver)
        {
            driver.trackingType = TrackedPoseDriver.TrackingType.RotationAndPosition;
            driver.updateType = TrackedPoseDriver.UpdateType.UpdateAndBeforeRender;
            var pos = new InputAction("Position", InputActionType.Value, expectedControlType: "Vector3");
            pos.AddBinding("<XRHMD>/centerEyePosition");
            pos.AddBinding("<HandheldARInputDevice>/devicePosition");
            var rot = new InputAction("Rotation", InputActionType.Value, expectedControlType: "Quaternion");
            rot.AddBinding("<XRHMD>/centerEyeRotation");
            rot.AddBinding("<HandheldARInputDevice>/deviceRotation");
            driver.positionInput = new InputActionProperty(pos);
            driver.rotationInput = new InputActionProperty(rot);
            // Newer Input System versions also have a tracking-state input; tell the driver not to require it.
            var so = new SerializedObject(driver);
            var ignore = so.FindProperty("m_IgnoreTrackingState");
            if (ignore != null) { ignore.boolValue = true; so.ApplyModifiedPropertiesWithoutUndo(); }
            EditorUtility.SetDirty(driver);
        }

        // ------------------------------------------------------------------ player / XR / graphics settings

        static void ConfigurePlayer()
        {
            PlayerSettings.companyName = "AR Nishon Studio";
            PlayerSettings.productName = "AR Nishon Ovchisi";
            PlayerSettings.bundleVersion = "1.0.0";
            PlayerSettings.Android.bundleVersionCode = 1;
            PlayerSettings.SetApplicationIdentifier(NamedBuildTarget.Android, BundleId);
            PlayerSettings.SetScriptingBackend(NamedBuildTarget.Android, ScriptingImplementation.IL2CPP);
            PlayerSettings.Android.targetArchitectures = AndroidArchitecture.ARM64;
            PlayerSettings.Android.minSdkVersion = AndroidSdkVersions.AndroidApiLevel24; // ARCore requirement
            PlayerSettings.Android.targetSdkVersion = AndroidSdkVersions.AndroidApiLevelAuto;
            PlayerSettings.SetUseDefaultGraphicsAPIs(BuildTarget.Android, false);
            PlayerSettings.SetGraphicsAPIs(BuildTarget.Android, new[] { GraphicsDeviceType.OpenGLES3 });
            PlayerSettings.defaultInterfaceOrientation = UIOrientation.Portrait;
            PlayerSettings.allowedAutorotateToPortrait = true;
            PlayerSettings.allowedAutorotateToPortraitUpsideDown = false;
            PlayerSettings.allowedAutorotateToLandscapeLeft = false;
            PlayerSettings.allowedAutorotateToLandscapeRight = false;
            PlayerSettings.colorSpace = ColorSpace.Gamma;
            PlayerSettings.Android.startInFullscreen = true;
            PlayerSettings.Android.renderOutsideSafeArea = true;
            EditorUserBuildSettings.buildAppBundle = false;

            const string iconPath = ArtDir + "/AppIcon.png";
            var icon = AssetDatabase.LoadAssetAtPath<Texture2D>(iconPath);
            if (icon != null)
            {
                try { PlayerSettings.SetIcons(NamedBuildTarget.Unknown, new[] { icon }, IconKind.Any); }
                catch (Exception e) { Debug.LogWarning("Could not set app icon: " + e.Message); }
            }
        }

        /// <summary>
        /// Scripts support both input back-ends. If the project is on the legacy Input Manager only,
        /// switch to "Both" so the AR camera pose driver (Input System) works. Returns true if changed.
        /// </summary>
        static bool ConfigureInputHandling()
        {
            var ps = AssetDatabase.LoadAllAssetsAtPath("ProjectSettings/ProjectSettings.asset").FirstOrDefault();
            if (ps == null) return false;
            var so = new SerializedObject(ps);
            var prop = so.FindProperty("activeInputHandler");
            if (prop == null || prop.intValue != 0) return false; // 1 = new, 2 = both
            prop.intValue = 2;
            so.ApplyModifiedProperties();
            return true;
        }

        static void ConfigureXR()
        {
            EditorBuildSettings.TryGetConfigObject(XRGeneralSettings.k_SettingsKey, out XRGeneralSettingsPerBuildTarget perTarget);
            if (perTarget == null)
            {
                Directory.CreateDirectory("Assets/XR");
                perTarget = ScriptableObject.CreateInstance<XRGeneralSettingsPerBuildTarget>();
                AssetDatabase.CreateAsset(perTarget, "Assets/XR/XRGeneralSettingsPerBuildTarget.asset");
                EditorBuildSettings.AddConfigObject(XRGeneralSettings.k_SettingsKey, perTarget, true);
            }

            var settings = perTarget.SettingsForBuildTarget(BuildTargetGroup.Android);
            if (settings == null)
            {
                settings = ScriptableObject.CreateInstance<XRGeneralSettings>();
                settings.name = "Android Settings";
                perTarget.SetSettingsForBuildTarget(BuildTargetGroup.Android, settings);
                AssetDatabase.AddObjectToAsset(settings, perTarget);
            }
            if (settings.Manager == null)
            {
                var manager = ScriptableObject.CreateInstance<XRManagerSettings>();
                manager.name = "Android Providers";
                settings.Manager = manager;
                AssetDatabase.AddObjectToAsset(manager, perTarget);
            }
            var so = new SerializedObject(settings);
            var init = so.FindProperty("m_InitManagerOnStart");
            if (init != null) { init.boolValue = true; so.ApplyModifiedPropertiesWithoutUndo(); }

            bool assigned = XRPackageMetadataStore.AssignLoader(settings.Manager, "UnityEngine.XR.ARCore.ARCoreLoader", BuildTargetGroup.Android);
            if (!assigned && !settings.Manager.activeLoaders.Any(l => l != null && l.GetType().Name == "ARCoreLoader"))
                Debug.LogWarning("[ARTargetHunter] Could not enable ARCore automatically. Enable it in Project Settings › XR Plug-in Management › Android › ARCore.");

            EditorUtility.SetDirty(settings);
            EditorUtility.SetDirty(settings.Manager);
            EditorUtility.SetDirty(perTarget);
        }

        static void ConfigureAlwaysIncludedShaders()
        {
            var gs = AssetDatabase.LoadAllAssetsAtPath("ProjectSettings/GraphicsSettings.asset").FirstOrDefault();
            if (gs == null) return;
            var so = new SerializedObject(gs);
            var arr = so.FindProperty("m_AlwaysIncludedShaders");
            if (arr == null) return;
            foreach (var name in new[] { "Unlit/Color", "Sprites/Default", "UI/Default", "Unlit/Transparent" })
            {
                var sh = Shader.Find(name);
                if (sh == null) continue;
                bool present = false;
                for (int i = 0; i < arr.arraySize; i++)
                    if (arr.GetArrayElementAtIndex(i).objectReferenceValue == sh) { present = true; break; }
                if (present) continue;
                arr.InsertArrayElementAtIndex(arr.arraySize);
                arr.GetArrayElementAtIndex(arr.arraySize - 1).objectReferenceValue = sh;
            }
            so.ApplyModifiedProperties();
        }

        // ------------------------------------------------------------------ build

        public static BuildReport BuildApk(string path)
        {
            if (EditorUserBuildSettings.activeBuildTarget != BuildTarget.Android)
                EditorUserBuildSettings.SwitchActiveBuildTarget(BuildTargetGroup.Android, BuildTarget.Android);
            EditorUserBuildSettings.buildAppBundle = false;
            Directory.CreateDirectory(Path.GetDirectoryName(path));
            var options = new BuildPlayerOptions
            {
                scenes = new[] { SplashScene, MenuScene, ARScene },
                locationPathName = path,
                target = BuildTarget.Android,
                targetGroup = BuildTargetGroup.Android,
                options = BuildOptions.None
            };
            return BuildPipeline.BuildPlayer(options);
        }
    }

    /// <summary>Offers to run the setup the first time the project is opened.</summary>
    [InitializeOnLoad]
    static class FirstOpenPrompt
    {
        static FirstOpenPrompt()
        {
            if (Application.isBatchMode) return;
            EditorApplication.delayCall += () =>
            {
                if (File.Exists(ProjectSetup.ARScene) || SessionState.GetBool("abs.setupAsked", false)) return;
                if (EditorApplication.isCompiling || EditorApplication.isUpdating || EditorApplication.isPlayingOrWillChangePlaymode) return;
                SessionState.SetBool("abs.setupAsked", true);
                if (EditorUtility.DisplayDialog("AR Nishon Ovchisi",
                        "Generate the game scenes, prefabs and Android/ARCore settings now?\n\n" +
                        "(You can run it later from the menu: AR Nishon Ovchisi › 1. Set Up Project)", "Set up now", "Later"))
                    ProjectSetup.SetupMenu();
            };
        }
    }
}
