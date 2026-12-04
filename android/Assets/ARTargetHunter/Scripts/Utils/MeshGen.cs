using UnityEngine;

namespace ARTargetHunter
{
    /// <summary>Small procedural meshes that Unity has no primitive for (cone, flat ring).</summary>
    public static class MeshGen
    {
        static Mesh cone, ring;

        /// <summary>Unit cone: base radius 0.5 at y=0, tip at y=1.</summary>
        public static Mesh Cone
        {
            get
            {
                if (cone != null) return cone;
                const int seg = 24;
                var v = new Vector3[seg * 2 + 2];
                var t = new int[seg * 6];
                for (int i = 0; i < seg; i++)
                {
                    float a = i * Mathf.PI * 2f / seg;
                    var p = new Vector3(Mathf.Cos(a) * 0.5f, 0, Mathf.Sin(a) * 0.5f);
                    v[i] = p;          // side ring
                    v[seg + i] = p;    // bottom ring
                }
                v[seg * 2] = Vector3.up;      // tip
                v[seg * 2 + 1] = Vector3.zero; // bottom centre
                int k = 0;
                for (int i = 0; i < seg; i++)
                {
                    int n = (i + 1) % seg;
                    t[k++] = i; t[k++] = seg * 2; t[k++] = n;
                    t[k++] = seg + n; t[k++] = seg * 2 + 1; t[k++] = seg + i;
                }
                cone = new Mesh { name = "Cone", vertices = v, triangles = t };
                cone.RecalculateNormals();
                cone.RecalculateBounds();
                return cone;
            }
        }

        /// <summary>Flat ring in the XZ plane, inner radius 0.85, outer radius 1, visible from above and below.</summary>
        public static Mesh Ring
        {
            get
            {
                if (ring != null) return ring;
                ring = BuildRing(0.85f, 1f, 64);
                return ring;
            }
        }

        public static Mesh BuildRing(float inner, float outer, int seg)
        {
            var v = new Vector3[seg * 2];
            var uv = new Vector2[seg * 2];
            var t = new int[seg * 12];
            for (int i = 0; i < seg; i++)
            {
                float a = i * Mathf.PI * 2f / seg;
                var dir = new Vector3(Mathf.Cos(a), 0, Mathf.Sin(a));
                v[i * 2] = dir * inner;
                v[i * 2 + 1] = dir * outer;
                uv[i * 2] = new Vector2((float)i / seg, 0);
                uv[i * 2 + 1] = new Vector2((float)i / seg, 1);
            }
            int k = 0;
            for (int i = 0; i < seg; i++)
            {
                int a0 = i * 2, a1 = i * 2 + 1, b0 = ((i + 1) % seg) * 2, b1 = b0 + 1;
                // top face
                t[k++] = a0; t[k++] = b0; t[k++] = a1;
                t[k++] = a1; t[k++] = b0; t[k++] = b1;
                // bottom face
                t[k++] = a0; t[k++] = a1; t[k++] = b0;
                t[k++] = a1; t[k++] = b1; t[k++] = b0;
            }
            var m = new Mesh { name = "Ring", vertices = v, uv = uv, triangles = t };
            m.RecalculateNormals();
            m.RecalculateBounds();
            return m;
        }
    }
}
