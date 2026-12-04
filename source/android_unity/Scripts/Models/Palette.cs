using System.Collections.Generic;
using UnityEngine;

namespace ARTargetHunter
{
    /// <summary>
    /// Shared, cached materials. Lit materials are cloned from "Resources/ARTargetHunter/LitBase"
    /// (a Standard-shader material created by the setup tool, which guarantees the shader is in the build).
    /// Unlit and transparent materials use shaders the setup tool adds to "Always Included Shaders".
    /// </summary>
    public static class Palette
    {
        static Material litBase;
        static readonly Dictionary<string, Material> cache = new Dictionary<string, Material>();
        static Material particle;
        static Texture2D softDot;

        static Material LitBase
        {
            get
            {
                if (litBase != null) return litBase;
                litBase = Resources.Load<Material>("ARTargetHunter/LitBase");
                if (litBase == null)
                {
                    // Fallback: the built-in default material used by primitives.
                    var tmp = GameObject.CreatePrimitive(PrimitiveType.Cube);
                    litBase = new Material(tmp.GetComponent<Renderer>().sharedMaterial);
                    Object.Destroy(tmp);
                }
                return litBase;
            }
        }

        public static Material Lit(Color c, float smoothness = 0.35f, float metallic = 0f)
        {
            string key = $"L{ColorUtility.ToHtmlStringRGBA(c)}{smoothness:0.00}{metallic:0.00}";
            if (cache.TryGetValue(key, out var m) && m != null) return m;
            m = new Material(LitBase) { name = key, color = c };
            if (m.HasProperty("_Glossiness")) m.SetFloat("_Glossiness", smoothness);
            if (m.HasProperty("_Metallic")) m.SetFloat("_Metallic", metallic);
            cache[key] = m;
            return m;
        }

        /// <summary>Unlit solid colour – used for "glowing" parts (neon rims, eyes, core).</summary>
        public static Material Glow(Color c)
        {
            string key = "G" + ColorUtility.ToHtmlStringRGBA(c);
            if (cache.TryGetValue(key, out var m) && m != null) return m;
            var sh = Shader.Find("Unlit/Color");
            m = sh != null ? new Material(sh) { color = c } : new Material(Lit(c, 0.9f));
            m.name = key;
            cache[key] = m;
            return m;
        }

        /// <summary>Unlit transparent, double-sided (reticle, selection ring, flashes).</summary>
        public static Material Transparent(Color c)
        {
            string key = "T" + ColorUtility.ToHtmlStringRGBA(c);
            if (cache.TryGetValue(key, out var m) && m != null) return m;
            var sh = Shader.Find("Sprites/Default") ?? Shader.Find("UI/Default");
            m = new Material(sh) { color = c, name = key };
            cache[key] = m;
            return m;
        }

        /// <summary>Additive-looking soft particle material for hit and explosion bursts.</summary>
        public static Material Particle
        {
            get
            {
                if (particle != null) return particle;
                var sh = Shader.Find("Sprites/Default") ?? Shader.Find("UI/Default");
                particle = new Material(sh) { mainTexture = SoftDot, name = "Particle" };
                return particle;
            }
        }

        public static Texture2D SoftDot
        {
            get
            {
                if (softDot != null) return softDot;
                const int n = 32;
                softDot = new Texture2D(n, n, TextureFormat.RGBA32, false) { wrapMode = TextureWrapMode.Clamp };
                for (int y = 0; y < n; y++)
                for (int x = 0; x < n; x++)
                {
                    float d = Vector2.Distance(new Vector2(x + 0.5f, y + 0.5f), new Vector2(n / 2f, n / 2f)) / (n / 2f);
                    float a = Mathf.Clamp01(1f - d);
                    softDot.SetPixel(x, y, new Color(1, 1, 1, a * a));
                }
                softDot.Apply();
                return softDot;
            }
        }

        // Named colours used by the models.
        public static readonly Color Wood = new Color(0.62f, 0.40f, 0.20f);
        public static readonly Color WoodDark = new Color(0.40f, 0.24f, 0.11f);
        public static readonly Color Stone = new Color(0.55f, 0.57f, 0.62f);
        public static readonly Color StoneDark = new Color(0.36f, 0.38f, 0.43f);
        public static readonly Color Metal = new Color(0.30f, 0.33f, 0.40f);
        public static readonly Color Gold = new Color(1.00f, 0.78f, 0.15f);
        public static readonly Color Red = new Color(0.92f, 0.16f, 0.20f);
        public static readonly Color White = new Color(0.96f, 0.96f, 0.96f);
        public static readonly Color Leaf = new Color(0.16f, 0.62f, 0.30f);
        public static readonly Color Cyan = new Color(0.10f, 0.85f, 1.00f);
        public static readonly Color Magenta = new Color(1.00f, 0.25f, 0.62f);
        public static readonly Color Black = new Color(0.08f, 0.08f, 0.10f);
    }
}
