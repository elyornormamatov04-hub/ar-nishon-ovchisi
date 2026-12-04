using System.Collections.Generic;
using Unity.XR.CoreUtils;
using UnityEngine;
using UnityEngine.XR.ARFoundation;
using UnityEngine.XR.ARSubsystems;

namespace ARTargetHunter
{
    /// <summary>
    /// Single access point to AR Foundation for the rest of the game:
    ///  • horizontal plane detection status and user guidance text,
    ///  • raycasting from a screen point onto a detected horizontal surface,
    ///  • plane visualisation on/off,
    ///  • graceful fallback ("Preview mode") with a virtual floor when ARCore is unavailable
    ///    (unsupported phone, or Play Mode in the Unity Editor).
    /// References are assigned by the setup tool; anything missing is found automatically.
    /// </summary>
    public class ARContext : MonoBehaviour
    {
        public ARSession session;
        public XROrigin origin;
        public ARRaycastManager raycastManager;
        public ARPlaneManager planeManager;
        public ARCameraManager cameraManager;
        public ARCameraBackground cameraBackground;
        public Camera arCamera;

        public static ARContext Instance { get; private set; }
        public bool IsPreview { get; private set; }
        public Camera Cam => arCamera;

        /// <summary>When true (during scanning/placement) planes are always drawn; otherwise the user setting decides.</summary>
        public bool ForcePlaneVisuals { get; set; } = true;

        static readonly List<ARRaycastHit> hits = new List<ARRaycastHit>();
        Collider previewFloor;
        float startTime, planeRefreshTimer;
        bool lastPlaneVisibility = true;

        void Awake()
        {
            Instance = this;
            if (session == null) session = FindFirstObjectByType<ARSession>();
            if (origin == null) origin = FindFirstObjectByType<XROrigin>();
            if (raycastManager == null) raycastManager = FindFirstObjectByType<ARRaycastManager>();
            if (planeManager == null) planeManager = FindFirstObjectByType<ARPlaneManager>();
            if (cameraManager == null) cameraManager = FindFirstObjectByType<ARCameraManager>();
            if (cameraBackground == null) cameraBackground = FindFirstObjectByType<ARCameraBackground>();
            if (arCamera == null) arCamera = origin != null && origin.Camera != null ? origin.Camera : Camera.main;
        }

        void Start()
        {
            startTime = Time.realtimeSinceStartup;
            if (planeManager != null) planeManager.requestedDetectionMode = PlaneDetectionMode.Horizontal;
            if (cameraManager != null) cameraManager.requestedLightEstimation = LightEstimation.AmbientIntensity | LightEstimation.AmbientColor;
            // No XR provider (Unity Editor Play Mode, or XR not initialised) → Preview mode straight away.
            if (!ARSupport.XRProviderRunning) EnterPreview();
        }

        void Update()
        {
            if (!IsPreview)
            {
                var st = ARSession.state;
                if (st == ARSessionState.Unsupported) // determined by the ARSession's own availability check
                {
                    ARSupport.MarkUnsupported();
                    EnterPreview();
                }
                else if (st == ARSessionState.None && Time.realtimeSinceStartup - startTime > 8f)
                {
                    ARSupport.MarkUnsupported();
                    EnterPreview(); // the AR session never started
                }
            }

            planeRefreshTimer -= Time.unscaledDeltaTime;
            if (planeRefreshTimer <= 0f) { planeRefreshTimer = 0.25f; ApplyPlaneVisibility(); }
        }

        // ------------------------------------------------------------------ status

        public bool HasHorizontalPlane
        {
            get
            {
                if (IsPreview) return true;
                if (planeManager == null) return false;
                foreach (var p in planeManager.trackables)
                    if (p.alignment == PlaneAlignment.HorizontalUp && p.trackingState == TrackingState.Tracking) return true;
                return false;
            }
        }

        public bool IsTracking => IsPreview || ARSession.state == ARSessionState.SessionTracking;

        /// <summary>Human-readable guidance shown while the player scans the room.</summary>
        public string StatusText
        {
            get
            {
                if (IsPreview) return "3D REJIM - virtual pol (AR kamera mavjud emas)";
                switch (ARSession.state)
                {
                    case ARSessionState.CheckingAvailability: return "AR tekshirilmoqda...";
                    case ARSessionState.NeedsInstall:
                    case ARSessionState.Installing: return "Google Play Services for AR o'rnatilmoqda...";
                    case ARSessionState.SessionInitializing:
                        return ARSession.notTrackingReason switch
                        {
                            NotTrackingReason.InsufficientLight => "Juda qorong'i - chiroqni yoqing",
                            NotTrackingReason.ExcessiveMotion => "Telefonni sekinroq harakatlantiring",
                            NotTrackingReason.InsufficientFeatures => "Naqshli sirtga qarating (oq silliq pol emas)",
                            _ => "Kuzatuv boshlanishi uchun telefonni sekin harakatlantiring..."
                        };
                    case ARSessionState.SessionTracking:
                        return HasHorizontalPlane ? "Sirt topildi!" : "Pol yoki stolni skanerlang: telefonni sekin yuring";
                    default: return "Kamera ishga tushmoqda...";
                }
            }
        }

        // ------------------------------------------------------------------ raycasts

        /// <summary>Raycasts a screen point onto a detected horizontal (upward-facing) surface.</summary>
        public bool RaycastSurface(Vector2 screenPos, out Pose pose)
        {
            pose = default;
            if (IsPreview)
            {
                if (previewFloor == null || arCamera == null) return false;
                if (previewFloor.Raycast(arCamera.ScreenPointToRay(screenPos), out var hit, 100f))
                {
                    pose = new Pose(hit.point, Quaternion.identity);
                    return true;
                }
                return false;
            }
            if (raycastManager == null) return false;
            if (raycastManager.Raycast(screenPos, hits, TrackableType.PlaneWithinPolygon))
            {
                foreach (var h in hits)
                {
                    var plane = planeManager != null ? planeManager.GetPlane(h.trackableId) : null;
                    if (plane == null || plane.alignment == PlaneAlignment.HorizontalUp)
                    {
                        pose = h.pose;
                        return true;
                    }
                }
            }
            return false;
        }

        public Vector2 ScreenCenter => new Vector2(Screen.width * 0.5f, Screen.height * 0.5f);

        /// <summary>Yaw rotation that makes an object placed at <paramref name="position"/> face the camera.</summary>
        public Quaternion FacingCamera(Vector3 position)
        {
            if (arCamera == null) return Quaternion.identity;
            var toCam = arCamera.transform.position - position;
            toCam.y = 0;
            if (toCam.sqrMagnitude < 1e-6f) return Quaternion.identity;
            // Model front is local -Z, so look away from the camera.
            return Quaternion.LookRotation(-toCam.normalized, Vector3.up);
        }

        // ------------------------------------------------------------------ plane visuals

        void ApplyPlaneVisibility()
        {
            if (planeManager == null || IsPreview) return;
            bool visible = ForcePlaneVisuals || GameSettings.ShowPlanes;
            bool changed = visible != lastPlaneVisibility;
            lastPlaneVisibility = visible;
            foreach (var p in planeManager.trackables)
            {
                if (!p.TryGetComponent<ARPlaneMeshVisualizer>(out var vis)) continue;
                if (changed || vis.enabled != visible) vis.enabled = visible;
                if (p.TryGetComponent<LineRenderer>(out var line)) line.enabled = visible && p.trackingState == TrackingState.Tracking;
            }
        }

        // ------------------------------------------------------------------ preview mode

        void EnterPreview()
        {
            if (IsPreview) return;
            IsPreview = true;
            Debug.Log("[ARTargetHunter] AR unavailable – entering Preview mode with a virtual floor.");

            if (cameraBackground != null) cameraBackground.enabled = false;
            if (planeManager != null) planeManager.enabled = false;
            if (session != null) session.enabled = false;
            if (arCamera == null) arCamera = Camera.main;
            if (arCamera == null)
            {
                arCamera = new GameObject("PreviewCamera", typeof(Camera), typeof(AudioListener)).GetComponent<Camera>();
                arCamera.tag = "MainCamera";
            }
            // Stop the device pose driver from overriding our camera.
            foreach (var b in arCamera.GetComponents<Behaviour>())
                if (b != null && b.GetType().Name == "TrackedPoseDriver") b.enabled = false;

            arCamera.clearFlags = CameraClearFlags.SolidColor;
            arCamera.backgroundColor = new Color(0.10f, 0.13f, 0.22f);
            arCamera.nearClipPlane = 0.02f;
            arCamera.transform.SetPositionAndRotation(new Vector3(0, 1.0f, -1.7f), Quaternion.Euler(28f, 0, 0));
            arCamera.gameObject.AddComponent<PreviewCamera>();

            var floor = GameObject.CreatePrimitive(PrimitiveType.Plane);
            floor.name = "PreviewFloor";
            floor.transform.localScale = new Vector3(2f, 1f, 2f); // 20 m × 20 m
            var mat = new Material(Palette.Lit(Color.white, 0.1f)) { mainTexture = CheckerTexture() };
            mat.mainTextureScale = new Vector2(40, 40);
            floor.GetComponent<Renderer>().sharedMaterial = mat;
            previewFloor = floor.GetComponent<Collider>();

            RenderSettings.ambientMode = UnityEngine.Rendering.AmbientMode.Flat;
            RenderSettings.ambientLight = new Color(0.45f, 0.48f, 0.55f);
        }

        static Texture2D CheckerTexture()
        {
            var t = new Texture2D(64, 64, TextureFormat.RGBA32, true) { filterMode = FilterMode.Bilinear, wrapMode = TextureWrapMode.Repeat };
            var a = new Color(0.22f, 0.26f, 0.36f);
            var b = new Color(0.27f, 0.31f, 0.42f);
            for (int y = 0; y < 64; y++)
            for (int x = 0; x < 64; x++)
                t.SetPixel(x, y, ((x / 32) + (y / 32)) % 2 == 0 ? a : b);
            t.Apply();
            return t;
        }
    }
}
