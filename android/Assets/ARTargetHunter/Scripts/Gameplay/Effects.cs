using System.Collections;
using UnityEngine;

namespace ARTargetHunter
{
    /// <summary>Particle bursts, explosion flashes and floating "+100" texts.</summary>
    public static class Effects
    {
        /// <summary>Spark burst. <paramref name="scale"/> is the arena scale in metres.</summary>
        public static void Burst(Vector3 pos, Color color, float scale, int count = 24, float speed = 1f)
        {
            var go = new GameObject("Burst");
            go.transform.position = pos;
            var ps = go.AddComponent<ParticleSystem>();
            ps.Stop(true, ParticleSystemStopBehavior.StopEmittingAndClear);
            var main = ps.main;
            main.duration = 0.4f;
            main.loop = false;
            main.playOnAwake = false;
            main.startLifetime = new ParticleSystem.MinMaxCurve(0.25f, 0.6f);
            main.startSpeed = new ParticleSystem.MinMaxCurve(0.4f * scale * speed, 1.6f * scale * speed);
            main.startSize = new ParticleSystem.MinMaxCurve(0.02f * scale, 0.06f * scale);
            main.startColor = new ParticleSystem.MinMaxGradient(color, Color.white);
            main.gravityModifier = 0.25f * scale;
            main.simulationSpace = ParticleSystemSimulationSpace.World;
            main.maxParticles = 200;
            var emission = ps.emission;
            emission.rateOverTime = 0;
            emission.SetBursts(new[] { new ParticleSystem.Burst(0f, (short)count) });
            var shape = ps.shape;
            shape.shapeType = ParticleSystemShapeType.Sphere;
            shape.radius = 0.02f * scale;
            var col = ps.colorOverLifetime;
            col.enabled = true;
            var g = new Gradient();
            g.SetKeys(new[] { new GradientColorKey(Color.white, 0), new GradientColorKey(Color.white, 1) },
                      new[] { new GradientAlphaKey(1, 0), new GradientAlphaKey(0, 1) });
            col.color = new ParticleSystem.MinMaxGradient(g);
            var size = ps.sizeOverLifetime;
            size.enabled = true;
            size.size = new ParticleSystem.MinMaxCurve(1f, AnimationCurve.Linear(0, 1, 1, 0.2f));
            var r = go.GetComponent<ParticleSystemRenderer>();
            r.sharedMaterial = Palette.Particle;
            r.renderMode = ParticleSystemRenderMode.Billboard;
            ps.Play();
            Object.Destroy(go, 1.5f);
        }

        /// <summary>Bright expanding sphere plus a large burst.</summary>
        public static void Explosion(Vector3 pos, float scale)
        {
            Burst(pos, new Color(1f, 0.55f, 0.1f), scale, 60, 2.2f);
            Burst(pos, new Color(1f, 0.9f, 0.4f), scale, 30, 1.2f);
            var flash = GameObject.CreatePrimitive(PrimitiveType.Sphere);
            Object.DestroyImmediate(flash.GetComponent<Collider>());
            flash.transform.position = pos;
            flash.GetComponent<Renderer>().sharedMaterial = Palette.Transparent(new Color(1f, 0.7f, 0.2f, 0.6f));
            flash.AddComponent<ExpandFade>().Init(0.5f * scale, 0.35f);
        }

        public static void FloatingText(Vector3 pos, string text, Color color, float scale)
        {
            var go = new GameObject("FloatText");
            go.transform.position = pos;
            var tm = go.AddComponent<TextMesh>();
            tm.font = UITheme.Font;
            tm.text = text;
            tm.fontSize = 64;
            tm.characterSize = 0.012f * scale;
            tm.anchor = TextAnchor.MiddleCenter;
            tm.alignment = TextAlignment.Center;
            tm.fontStyle = FontStyle.Bold;
            tm.color = color;
            go.GetComponent<MeshRenderer>().sharedMaterial = UITheme.Font.material;
            go.AddComponent<Billboard>();
            go.AddComponent<RiseFade>().Init(0.25f * scale, 0.9f);
        }
    }

    public class ExpandFade : MonoBehaviour
    {
        float size, duration, t;
        Renderer rend; Color baseColor;
        public void Init(float s, float d)
        {
            size = s; duration = d; rend = GetComponent<Renderer>();
            rend.material = new Material(rend.sharedMaterial); // own instance for fading
            baseColor = rend.material.color;
        }
        void Update()
        {
            t += Time.deltaTime;
            float k = t / duration;
            transform.localScale = Vector3.one * Mathf.Lerp(size * 0.2f, size, Mathf.Sqrt(k));
            rend.material.color = baseColor.WithAlpha(baseColor.a * (1f - k));
            if (k >= 1f) { Destroy(rend.material); Destroy(gameObject); }
        }
    }

    public class RiseFade : MonoBehaviour
    {
        float rise, duration, t; TextMesh tm; Color c; Vector3 start;
        public void Init(float r, float d) { rise = r; duration = d; tm = GetComponent<TextMesh>(); c = tm.color; start = transform.position; }
        void Update()
        {
            t += Time.deltaTime;
            float k = t / duration;
            transform.position = start + Vector3.up * (rise * k);
            tm.color = c.WithAlpha(1f - k * k);
            if (k >= 1f) Destroy(gameObject);
        }
    }

    /// <summary>Shrinks and removes an object (used when a target is destroyed).</summary>
    public class ShrinkAndDie : MonoBehaviour
    {
        public static void Apply(GameObject go, float duration = 0.25f)
        {
            foreach (var c in go.GetComponentsInChildren<Collider>()) c.enabled = false;
            go.AddComponent<ShrinkAndDie>().StartCoroutine(Run(go, duration));
        }
        static IEnumerator Run(GameObject go, float duration)
        {
            var s = go.transform.localScale;
            for (float t = 0; t < duration; t += Time.deltaTime)
            {
                if (go == null) yield break;
                go.transform.localScale = s * (1f - t / duration);
                go.transform.Rotate(0, 720f * Time.deltaTime, 0);
                yield return null;
            }
            if (go != null) Object.Destroy(go);
        }
    }
}
