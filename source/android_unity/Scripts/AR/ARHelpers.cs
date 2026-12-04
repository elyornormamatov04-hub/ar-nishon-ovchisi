using UnityEngine;
using UnityEngine.XR.ARFoundation;

namespace ARTargetHunter
{
    /// <summary>
    /// Ring that follows the screen centre on detected surfaces to show where the arena / object will be placed.
    /// Green = valid surface, grey = no surface under the crosshair.
    /// </summary>
    public class PlacementReticle : MonoBehaviour
    {
        Renderer ring, dot;
        public bool HasPose { get; private set; }
        public Pose Pose { get; private set; }
        float radius = 0.3f;

        public static PlacementReticle Create()
        {
            var go = new GameObject("PlacementReticle");
            var r = go.AddComponent<PlacementReticle>();
            var ringGo = new GameObject("Ring", typeof(MeshFilter), typeof(MeshRenderer));
            ringGo.transform.SetParent(go.transform, false);
            ringGo.transform.localPosition = Vector3.up * 0.003f;
            ringGo.GetComponent<MeshFilter>().sharedMesh = MeshGen.BuildRing(0.92f, 1f, 64);
            r.ring = ringGo.GetComponent<MeshRenderer>();
            var dotGo = GameObject.CreatePrimitive(PrimitiveType.Cylinder);
            Object.DestroyImmediate(dotGo.GetComponent<Collider>());
            dotGo.transform.SetParent(go.transform, false);
            dotGo.transform.localScale = new Vector3(0.06f, 0.001f, 0.06f);
            r.dot = dotGo.GetComponent<Renderer>();
            go.SetActive(false);
            return r;
        }

        /// <summary>Radius in metres (e.g. the arena radius, so the player sees the footprint).</summary>
        public void SetRadius(float r) { radius = r; }

        public void Tick(ARContext ar)
        {
            HasPose = ar.RaycastSurface(ar.ScreenCenter, out var p);
            if (HasPose)
            {
                Pose = new Pose(p.position, ar.FacingCamera(p.position));
                transform.SetPositionAndRotation(Pose.position, Pose.rotation);
            }
            transform.localScale = Vector3.one * radius;
            float pulse = 0.85f + Mathf.Sin(Time.unscaledTime * 4f) * 0.15f;
            var c = HasPose ? UITheme.Success.WithAlpha(0.9f * pulse) : new Color(1, 1, 1, 0.25f);
            ring.sharedMaterial = Palette.Transparent(Quantize(c));
            dot.sharedMaterial = Palette.Transparent(Quantize(c.WithAlpha(0.8f)));
            ring.enabled = dot.enabled = HasPose;
        }

        // Limit the number of cached materials created by the pulse animation.
        static Color Quantize(Color c) => new Color(c.r, c.g, c.b, Mathf.Round(c.a * 10f) / 10f);
    }

    /// <summary>
    /// Applies ARCore light estimation to the scene's main light, so virtual objects match
    /// the real room brightness (works under different lighting conditions).
    /// </summary>
    [RequireComponent(typeof(Light))]
    public class LightEstimationApplier : MonoBehaviour
    {
        public ARCameraManager cameraManager;
        Light sun;
        float baseIntensity;

        void Awake()
        {
            sun = GetComponent<Light>();
            baseIntensity = sun.intensity;
            if (cameraManager == null) cameraManager = FindFirstObjectByType<ARCameraManager>();
        }

        void OnEnable() { if (cameraManager != null) cameraManager.frameReceived += OnFrame; }
        void OnDisable() { if (cameraManager != null) cameraManager.frameReceived -= OnFrame; }

        void OnFrame(ARCameraFrameEventArgs args)
        {
            var le = args.lightEstimation;
            if (le.averageBrightness.HasValue)
            {
                float b = le.averageBrightness.Value;
                sun.intensity = Mathf.Lerp(sun.intensity, Mathf.Clamp(b * 2.2f, 0.35f, 1.6f) * baseIntensity, 0.2f);
                RenderSettings.ambientIntensity = Mathf.Clamp(b * 2f, 0.4f, 1.3f);
            }
            if (le.colorCorrection.HasValue)
            {
                var c = le.colorCorrection.Value;
                float m = Mathf.Max(c.r, Mathf.Max(c.g, c.b), 0.001f);
                sun.color = Color.Lerp(sun.color, new Color(c.r / m, c.g / m, c.b / m), 0.2f);
            }
        }
    }

    /// <summary>Camera control in Preview mode (no AR): right-mouse drag orbits the arena.</summary>
    public class PreviewCamera : MonoBehaviour
    {
        float yaw, pitch = 28f, distance = 1.95f;
        void Start() { distance = Mathf.Max(1.2f, GameSettings.ArenaScale * 3.2f); Apply(); }
        void LateUpdate()
        {
            var d = InputAdapter.RightDragDelta;
            if (d.sqrMagnitude > 0f)
            {
                yaw += d.x * 0.25f;
                pitch = Mathf.Clamp(pitch - d.y * 0.25f, 10f, 75f);
            }
            Apply();
        }
        void Apply()
        {
            var rot = Quaternion.Euler(pitch, yaw, 0);
            transform.SetPositionAndRotation(rot * new Vector3(0, 0, -distance) + Vector3.up * 0.1f, rot);
        }
    }
}
