using UnityEngine;

namespace ARTargetHunter
{
    /// <summary>Rotates continuously around an axis (coins, rotors, crystal).</summary>
    public class Spinner : MonoBehaviour
    {
        public Vector3 axis = Vector3.up;
        public float degreesPerSecond = 90f;
        public Space space = Space.Self;
        public Spinner Set(Vector3 a, float speed, Space s = Space.Self) { axis = a; degreesPerSecond = speed; space = s; return this; }
        void Update() => transform.Rotate(axis, degreesPerSecond * Time.deltaTime, space);
    }

    /// <summary>Floats up and down around its start position.</summary>
    public class Bobber : MonoBehaviour
    {
        public float amplitude = 0.02f, speed = 2f;
        Vector3 start; float phase;
        public Bobber Set(float amp, float spd) { amplitude = amp; speed = spd; return this; }
        void Start() { start = transform.localPosition; phase = Random.value * 10f; }
        void Update() => transform.localPosition = start + Vector3.up * (Mathf.Sin((Time.time + phase) * speed) * amplitude);
    }

    /// <summary>Random scale flicker (bomb fuse spark).</summary>
    public class Flicker : MonoBehaviour
    {
        Vector3 baseScale;
        void Start() => baseScale = transform.localScale;
        void Update() => transform.localScale = baseScale * (0.7f + Mathf.PerlinNoise(Time.time * 12f, 0.3f) * 0.6f);
    }

    /// <summary>Flag cloth waving.</summary>
    public class FlagWave : MonoBehaviour
    {
        void Update() => transform.localRotation = Quaternion.Euler(0, Mathf.Sin(Time.time * 3f) * 18f, Mathf.Sin(Time.time * 5f) * 3f);
    }

    /// <summary>Scales an object in from zero with a small overshoot when it appears.</summary>
    public class PopIn : MonoBehaviour
    {
        public float duration = 0.35f, delay;
        Vector3 target; float t;
        void Awake() { target = transform.localScale; transform.localScale = Vector3.zero; }
        void Update()
        {
            t += Time.deltaTime;
            float k = Mathf.Clamp01((t - delay) / duration);
            float s = k < 0.7f ? Mathf.Lerp(0f, 1.15f, k / 0.7f) : Mathf.Lerp(1.15f, 1f, (k - 0.7f) / 0.3f);
            transform.localScale = target * s;
            if (k >= 1f) { transform.localScale = target; Destroy(this); }
        }
    }

    /// <summary>Slides back and forth along a local axis (moving targets in levels 2 and 3).</summary>
    public class PingPongMover : MonoBehaviour
    {
        public Vector3 axis = Vector3.right;
        public float amplitude = 0.3f, frequency = 0.4f;
        Vector3 origin; float phase;
        public void Init(Vector3 localAxis, float amp, float freq)
        {
            axis = localAxis.normalized; amplitude = amp; frequency = freq;
            origin = transform.localPosition; phase = Random.value * Mathf.PI * 2f;
        }
        void Update() => transform.localPosition = origin + axis * (Mathf.Sin(Time.time * frequency * Mathf.PI * 2f + phase) * amplitude);
    }

    /// <summary>Turns a world-space object towards the camera (floating score text).</summary>
    public class Billboard : MonoBehaviour
    {
        void LateUpdate()
        {
            var cam = Camera.main;
            if (cam != null) transform.rotation = Quaternion.LookRotation(transform.position - cam.transform.position);
        }
    }
}
