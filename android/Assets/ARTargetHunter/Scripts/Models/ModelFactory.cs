using UnityEngine;

namespace ARTargetHunter
{
    public enum ModelId
    {
        Target, Drone, Crate, Bomb, Coin, Heart, EnergyCore, StoneWall, WatchTower,
        Barrel, PineTree, Rock, Cannon, LampPost, Flag, BarrierArm, ArenaPlatform,
        Creature, ArmoredCreature, Plank
    }

    /// <summary>
    /// Builds every 3D model of the game procedurally from primitives and small generated meshes.
    /// Low-poly by design (each model is a few hundred triangles) so the game stays well above 30 FPS.
    ///
    /// Structure of every model:
    ///   Root (logical object: moved/rotated/scaled by gameplay, owns the collider)
    ///     └─ Visual (cosmetic: animations such as bobbing or spinning act here)
    ///          └─ parts…
    /// Sizes are in arena units (arena radius = 1). Origin is at the base, +Y up, front faces -Z.
    /// </summary>
    public static class ModelFactory
    {
        public static GameObject Build(ModelId id)
        {
            var root = new GameObject(id.ToString());
            var visual = new GameObject("Visual").transform;
            visual.SetParent(root.transform, false);
            switch (id)
            {
                case ModelId.Target: Target(visual); break;
                case ModelId.Drone: Drone(visual); break;
                case ModelId.Crate: Crate(visual); break;
                case ModelId.Bomb: Bomb(visual); break;
                case ModelId.Coin: Coin(visual); break;
                case ModelId.Heart: Heart(visual); break;
                case ModelId.EnergyCore: EnergyCore(visual); break;
                case ModelId.StoneWall: StoneWall(visual); break;
                case ModelId.WatchTower: WatchTower(visual); break;
                case ModelId.Barrel: Barrel(visual); break;
                case ModelId.PineTree: PineTree(visual); break;
                case ModelId.Rock: Rock(visual); break;
                case ModelId.Cannon: Cannon(visual); break;
                case ModelId.LampPost: LampPost(visual); break;
                case ModelId.Flag: Flag(visual); break;
                case ModelId.BarrierArm: BarrierArm(visual); break;
                case ModelId.ArenaPlatform: ArenaPlatform(visual); break;
                case ModelId.Creature: Creature(visual, false); break;
                case ModelId.ArmoredCreature: Creature(visual, true); break;
                case ModelId.Plank: Plank(visual); break;
            }
            if (id != ModelId.ArenaPlatform) FitBoxCollider(root);
            return root;
        }

        // ------------------------------------------------------------------ helpers

        static Transform Part(Transform parent, PrimitiveType type, Vector3 pos, Vector3 scale, Material mat, Vector3 euler = default)
        {
            var go = GameObject.CreatePrimitive(type);
            Object.DestroyImmediate(go.GetComponent<Collider>());
            go.transform.SetParent(parent, false);
            go.transform.localPosition = pos;
            go.transform.localRotation = Quaternion.Euler(euler);
            go.transform.localScale = scale;
            var r = go.GetComponent<MeshRenderer>();
            r.sharedMaterial = mat;
            r.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.On;
            return go.transform;
        }

        static Transform MeshPart(Transform parent, Mesh mesh, Vector3 pos, Vector3 scale, Material mat, Vector3 euler = default, string name = "Mesh")
        {
            var go = new GameObject(name, typeof(MeshFilter), typeof(MeshRenderer));
            go.transform.SetParent(parent, false);
            go.transform.localPosition = pos;
            go.transform.localRotation = Quaternion.Euler(euler);
            go.transform.localScale = scale;
            go.GetComponent<MeshFilter>().sharedMesh = mesh;
            go.GetComponent<MeshRenderer>().sharedMaterial = mat;
            return go.transform;
        }

        /// <summary>Disc facing ±Z (cylinder rotated 90° about X). Diameter d, thickness t.</summary>
        static Transform Disc(Transform parent, Vector3 pos, float d, float t, Material mat)
            => Part(parent, PrimitiveType.Cylinder, pos, new Vector3(d, t * 0.5f, d), mat, new Vector3(90, 0, 0));

        /// <summary>Adds a BoxCollider to the root that encloses all renderers (root must be at the origin, unrotated).</summary>
        public static BoxCollider FitBoxCollider(GameObject root)
        {
            var renderers = root.GetComponentsInChildren<Renderer>();
            if (renderers.Length == 0) return null;
            var b = renderers[0].bounds;
            foreach (var r in renderers) b.Encapsulate(r.bounds);
            var box = root.AddComponent<BoxCollider>();
            box.center = root.transform.InverseTransformPoint(b.center);
            box.size = b.size;
            return box;
        }

        // ------------------------------------------------------------------ models

        static void Target(Transform v)
        {
            Part(v, PrimitiveType.Cylinder, new Vector3(0, 0.01f, 0), new Vector3(0.11f, 0.01f, 0.11f), Palette.Lit(Palette.Metal, 0.5f, 0.4f));
            Part(v, PrimitiveType.Cylinder, new Vector3(0, 0.12f, 0), new Vector3(0.022f, 0.11f, 0.022f), Palette.Lit(Palette.Metal, 0.5f, 0.4f));
            var board = new GameObject("Board").transform;
            board.SetParent(v, false);
            board.localPosition = new Vector3(0, 0.25f, 0);
            float[] d = { 0.22f, 0.176f, 0.132f, 0.088f, 0.044f };
            Color[] c = { Palette.White, Palette.Red, Palette.White, Palette.Red, Palette.Gold };
            for (int i = 0; i < d.Length; i++) Disc(board, Vector3.zero, d[i], 0.02f + i * 0.004f, Palette.Lit(c[i], 0.3f));
            MeshPart(board, MeshGen.Ring, Vector3.zero, Vector3.one * 0.118f, Palette.Glow(Palette.Cyan), new Vector3(90, 0, 0), "NeonRim");
        }

        static void Drone(Transform v)
        {
            var hull = new GameObject("Hull").transform;
            hull.SetParent(v, false);
            hull.localPosition = new Vector3(0, 0.06f, 0);
            var metal = Palette.Lit(Palette.Metal, 0.7f, 0.6f);
            Part(hull, PrimitiveType.Sphere, Vector3.zero, new Vector3(0.12f, 0.055f, 0.12f), metal);
            Part(hull, PrimitiveType.Sphere, new Vector3(0, 0.02f, 0), new Vector3(0.07f, 0.05f, 0.07f), Palette.Lit(Palette.Magenta, 0.8f, 0.2f));
            Part(hull, PrimitiveType.Sphere, new Vector3(0, 0, -0.055f), Vector3.one * 0.032f, Palette.Glow(Palette.Red));
            for (int i = 0; i < 4; i++)
            {
                float a = 45f + i * 90f;
                var dir = Quaternion.Euler(0, a, 0) * Vector3.forward;
                Part(hull, PrimitiveType.Cube, dir * 0.07f, new Vector3(0.012f, 0.012f, 0.08f), metal, new Vector3(0, a, 0));
                var rotor = Part(hull, PrimitiveType.Cylinder, dir * 0.11f + Vector3.up * 0.015f, new Vector3(0.07f, 0.002f, 0.07f),
                    Palette.Transparent(new Color(0.85f, 0.95f, 1f, 0.55f)));
                rotor.name = "Rotor";
                rotor.gameObject.AddComponent<Spinner>().Set(Vector3.up, 1440f + i * 90f);
            }
        }

        static void Crate(Transform v)
        {
            const float s = 0.14f, e = 0.018f;
            Part(v, PrimitiveType.Cube, new Vector3(0, s / 2, 0), Vector3.one * (s - 0.004f), Palette.Lit(Palette.Wood, 0.15f));
            var dark = Palette.Lit(Palette.WoodDark, 0.15f);
            float h = s / 2 - e / 2 + 0.001f;
            for (int i = 0; i < 4; i++)
            {
                float x = (i % 2 == 0 ? -1 : 1) * h, z = (i < 2 ? -1 : 1) * h;
                Part(v, PrimitiveType.Cube, new Vector3(x, s / 2, z), new Vector3(e, s + 0.002f, e), dark);           // vertical edges
                Part(v, PrimitiveType.Cube, new Vector3(0, i < 2 ? e / 2 : s - e / 2, i % 2 == 0 ? -h : h), new Vector3(s + 0.002f, e, e), dark);
                Part(v, PrimitiveType.Cube, new Vector3(i % 2 == 0 ? -h : h, i < 2 ? e / 2 : s - e / 2, 0), new Vector3(e, e, s + 0.002f), dark);
            }
            // diagonal brace on the front
            Part(v, PrimitiveType.Cube, new Vector3(0, s / 2, -s / 2 - 0.002f), new Vector3(e, s * 1.25f, 0.006f), dark, new Vector3(0, 0, 45));
        }

        static void Bomb(Transform v)
        {
            Part(v, PrimitiveType.Sphere, new Vector3(0, 0.065f, 0), Vector3.one * 0.13f, Palette.Lit(Palette.Black, 0.85f, 0.3f));
            MeshPart(v, MeshGen.Ring, new Vector3(0, 0.065f, 0), Vector3.one * 0.067f, Palette.Glow(Palette.Red), new Vector3(90, 0, 0), "DangerBand");
            Part(v, PrimitiveType.Cylinder, new Vector3(0, 0.135f, 0), new Vector3(0.04f, 0.012f, 0.04f), Palette.Lit(Palette.Metal, 0.6f, 0.7f));
            Part(v, PrimitiveType.Cylinder, new Vector3(0.008f, 0.165f, 0), new Vector3(0.008f, 0.025f, 0.008f), Palette.Lit(Palette.WoodDark), new Vector3(0, 0, -20));
            var spark = Part(v, PrimitiveType.Sphere, new Vector3(0.018f, 0.19f, 0), Vector3.one * 0.022f, Palette.Glow(new Color(1f, 0.6f, 0.1f)));
            spark.name = "Spark";
            spark.gameObject.AddComponent<Flicker>();
        }

        static void Coin(Transform v)
        {
            var spin = new GameObject("Spin").transform;
            spin.SetParent(v, false);
            spin.localPosition = new Vector3(0, 0.08f, 0);
            Disc(spin, Vector3.zero, 0.1f, 0.014f, Palette.Lit(Palette.Gold, 0.85f, 0.9f));
            Disc(spin, Vector3.zero, 0.07f, 0.018f, Palette.Lit(new Color(1f, 0.88f, 0.4f), 0.9f, 0.9f));
            spin.gameObject.AddComponent<Spinner>().Set(Vector3.up, 180f);
        }

        static void Heart(Transform v)
        {
            var mat = Palette.Lit(new Color(1f, 0.2f, 0.35f), 0.8f, 0.1f);
            var h = new GameObject("Heart").transform;
            h.SetParent(v, false);
            h.localPosition = new Vector3(0, 0.08f, 0);
            Part(h, PrimitiveType.Sphere, new Vector3(-0.022f, 0.012f, 0), Vector3.one * 0.05f, mat);
            Part(h, PrimitiveType.Sphere, new Vector3(0.022f, 0.012f, 0), Vector3.one * 0.05f, mat);
            Part(h, PrimitiveType.Cube, new Vector3(0, -0.014f, 0), new Vector3(0.05f, 0.05f, 0.04f), mat, new Vector3(0, 0, 45));
            h.gameObject.AddComponent<Spinner>().Set(Vector3.up, 90f);
        }

        static void EnergyCore(Transform v)
        {
            Part(v, PrimitiveType.Cylinder, new Vector3(0, 0.02f, 0), new Vector3(0.2f, 0.02f, 0.2f), Palette.Lit(Palette.StoneDark, 0.3f));
            Part(v, PrimitiveType.Cylinder, new Vector3(0, 0.05f, 0), new Vector3(0.14f, 0.012f, 0.14f), Palette.Lit(Palette.Metal, 0.7f, 0.6f));
            var crystal = new GameObject("Crystal").transform;
            crystal.SetParent(v, false);
            crystal.localPosition = new Vector3(0, 0.16f, 0);
            var glow = Palette.Glow(Palette.Cyan);
            MeshPart(crystal, MeshGen.Cone, Vector3.zero, new Vector3(0.1f, 0.1f, 0.1f), glow, default, "Top");
            MeshPart(crystal, MeshGen.Cone, Vector3.zero, new Vector3(0.1f, 0.1f, 0.1f), glow, new Vector3(180, 0, 0), "Bottom");
            crystal.gameObject.AddComponent<Spinner>().Set(Vector3.up, 60f);
            crystal.gameObject.AddComponent<Bobber>().Set(0.012f, 2f);
            var ring = MeshPart(v, MeshGen.Ring, new Vector3(0, 0.16f, 0), Vector3.one * 0.1f, Palette.Glow(Palette.Magenta), new Vector3(70, 0, 0), "Orbit");
            ring.gameObject.AddComponent<Spinner>().Set(Vector3.up, -90f, Space.World);
        }

        static void StoneWall(Transform v)
        {
            const float bw = 0.14f, bh = 0.075f, d = 0.08f;
            for (int row = 0; row < 2; row++)
            for (int i = 0; i < 3; i++)
            {
                float x = (i - 1) * (bw + 0.004f) + (row == 1 ? bw * 0.25f : 0f);
                var col = ((row + i) % 2 == 0) ? Palette.Stone : Palette.StoneDark;
                Part(v, PrimitiveType.Cube, new Vector3(x, bh / 2 + row * (bh + 0.004f), 0), new Vector3(bw, bh, d), Palette.Lit(col, 0.1f));
            }
        }

        static void WatchTower(Transform v)
        {
            var wood = Palette.Lit(Palette.Wood, 0.2f);
            var dark = Palette.Lit(Palette.WoodDark, 0.2f);
            for (int i = 0; i < 4; i++)
            {
                float x = (i % 2 == 0 ? -1 : 1) * 0.07f, z = (i < 2 ? -1 : 1) * 0.07f;
                Part(v, PrimitiveType.Cube, new Vector3(x, 0.2f, z), new Vector3(0.022f, 0.4f, 0.022f), dark);
            }
            Part(v, PrimitiveType.Cube, new Vector3(0, 0.12f, -0.07f), new Vector3(0.16f, 0.015f, 0.015f), dark, new Vector3(0, 0, 25));
            Part(v, PrimitiveType.Cube, new Vector3(0, 0.4f, 0), new Vector3(0.2f, 0.02f, 0.2f), wood);
            Part(v, PrimitiveType.Cube, new Vector3(0, 0.44f, -0.095f), new Vector3(0.2f, 0.06f, 0.012f), wood);
            Part(v, PrimitiveType.Cube, new Vector3(0, 0.44f, 0.095f), new Vector3(0.2f, 0.06f, 0.012f), wood);
            MeshPart(v, MeshGen.Cone, new Vector3(0, 0.5f, 0), new Vector3(0.3f, 0.14f, 0.3f), Palette.Lit(Palette.Red, 0.3f), default, "Roof");
            Part(v, PrimitiveType.Sphere, new Vector3(0, 0.65f, 0), Vector3.one * 0.025f, Palette.Glow(Palette.Gold));
        }

        static void Barrel(Transform v)
        {
            Part(v, PrimitiveType.Cylinder, new Vector3(0, 0.08f, 0), new Vector3(0.11f, 0.08f, 0.11f), Palette.Lit(Palette.Wood, 0.25f));
            Part(v, PrimitiveType.Cylinder, new Vector3(0, 0.08f, 0), new Vector3(0.12f, 0.06f, 0.12f), Palette.Lit(Palette.Wood, 0.25f));
            var band = Palette.Lit(Palette.Metal, 0.6f, 0.8f);
            Part(v, PrimitiveType.Cylinder, new Vector3(0, 0.035f, 0), new Vector3(0.122f, 0.006f, 0.122f), band);
            Part(v, PrimitiveType.Cylinder, new Vector3(0, 0.125f, 0), new Vector3(0.122f, 0.006f, 0.122f), band);
        }

        static void PineTree(Transform v)
        {
            Part(v, PrimitiveType.Cylinder, new Vector3(0, 0.07f, 0), new Vector3(0.04f, 0.07f, 0.04f), Palette.Lit(Palette.WoodDark));
            var leaf = Palette.Lit(Palette.Leaf, 0.2f);
            MeshPart(v, MeshGen.Cone, new Vector3(0, 0.12f, 0), new Vector3(0.3f, 0.22f, 0.3f), leaf);
            MeshPart(v, MeshGen.Cone, new Vector3(0, 0.24f, 0), new Vector3(0.24f, 0.2f, 0.24f), Palette.Lit(Palette.Leaf * 1.15f, 0.2f));
            MeshPart(v, MeshGen.Cone, new Vector3(0, 0.35f, 0), new Vector3(0.16f, 0.18f, 0.16f), leaf);
        }

        static void Rock(Transform v)
        {
            Part(v, PrimitiveType.Sphere, new Vector3(0, 0.05f, 0), new Vector3(0.18f, 0.11f, 0.14f), Palette.Lit(Palette.Stone, 0.1f), new Vector3(0, 20, 8));
            Part(v, PrimitiveType.Sphere, new Vector3(0.08f, 0.035f, 0.04f), new Vector3(0.1f, 0.07f, 0.09f), Palette.Lit(Palette.StoneDark, 0.1f), new Vector3(10, 50, 0));
            Part(v, PrimitiveType.Sphere, new Vector3(-0.07f, 0.03f, -0.03f), new Vector3(0.08f, 0.06f, 0.07f), Palette.Lit(Palette.StoneDark, 0.1f));
        }

        static void Cannon(Transform v)
        {
            var wood = Palette.Lit(Palette.Wood, 0.2f);
            Part(v, PrimitiveType.Cube, new Vector3(0, 0.045f, 0), new Vector3(0.1f, 0.05f, 0.16f), wood);
            var metal = Palette.Lit(Palette.Black, 0.8f, 0.7f);
            Part(v, PrimitiveType.Cylinder, new Vector3(0, 0.09f, -0.04f), new Vector3(0.05f, 0.1f, 0.05f), metal, new Vector3(70, 0, 0));
            Part(v, PrimitiveType.Sphere, new Vector3(0, 0.085f, 0.05f), Vector3.one * 0.06f, metal);
            var wheel = Palette.Lit(Palette.WoodDark, 0.2f);
            foreach (float x in new[] { -0.06f, 0.06f })
            foreach (float z in new[] { -0.05f, 0.05f })
                Part(v, PrimitiveType.Cylinder, new Vector3(x, 0.035f, z), new Vector3(0.07f, 0.008f, 0.07f), wheel, new Vector3(0, 0, 90));
        }

        static void LampPost(Transform v)
        {
            var metal = Palette.Lit(Palette.Black, 0.6f, 0.6f);
            Part(v, PrimitiveType.Cylinder, new Vector3(0, 0.01f, 0), new Vector3(0.08f, 0.01f, 0.08f), metal);
            Part(v, PrimitiveType.Cylinder, new Vector3(0, 0.2f, 0), new Vector3(0.018f, 0.2f, 0.018f), metal);
            Part(v, PrimitiveType.Cylinder, new Vector3(0, 0.4f, 0), new Vector3(0.06f, 0.008f, 0.06f), metal);
            var bulb = Part(v, PrimitiveType.Sphere, new Vector3(0, 0.44f, 0), Vector3.one * 0.07f, Palette.Glow(new Color(1f, 0.93f, 0.6f)));
            bulb.name = "Bulb";
            MeshPart(v, MeshGen.Cone, new Vector3(0, 0.475f, 0), new Vector3(0.1f, 0.04f, 0.1f), metal);
        }

        static void Flag(Transform v)
        {
            Part(v, PrimitiveType.Cylinder, new Vector3(0, 0.01f, 0), new Vector3(0.07f, 0.01f, 0.07f), Palette.Lit(Palette.StoneDark));
            Part(v, PrimitiveType.Cylinder, new Vector3(0, 0.22f, 0), new Vector3(0.012f, 0.22f, 0.012f), Palette.Lit(Palette.Metal, 0.7f, 0.7f));
            var cloth = new GameObject("Cloth").transform;
            cloth.SetParent(v, false);
            cloth.localPosition = new Vector3(0.006f, 0.38f, 0);
            Part(cloth, PrimitiveType.Cube, new Vector3(0.07f, 0, 0), new Vector3(0.14f, 0.09f, 0.006f), Palette.Lit(Palette.Magenta, 0.3f));
            Part(cloth, PrimitiveType.Cube, new Vector3(0.07f, 0, 0), new Vector3(0.05f, 0.05f, 0.008f), Palette.Glow(Palette.Cyan), new Vector3(0, 0, 45));
            cloth.gameObject.AddComponent<FlagWave>();
            Part(v, PrimitiveType.Sphere, new Vector3(0, 0.445f, 0), Vector3.one * 0.022f, Palette.Lit(Palette.Gold, 0.8f, 0.8f));
        }

        static void BarrierArm(Transform v)
        {
            // Long arm along +X from x=0.22 to x=0.95, used as the rotating barrier in level 3.
            Part(v, PrimitiveType.Cube, new Vector3(0.585f, 0.11f, 0), new Vector3(0.73f, 0.2f, 0.035f), Palette.Lit(Palette.Metal, 0.6f, 0.5f));
            Part(v, PrimitiveType.Cube, new Vector3(0.585f, 0.2f, 0), new Vector3(0.73f, 0.02f, 0.04f), Palette.Glow(Palette.Magenta));
            Part(v, PrimitiveType.Cube, new Vector3(0.585f, 0.03f, 0), new Vector3(0.73f, 0.015f, 0.04f), Palette.Glow(Palette.Magenta));
        }

        static void ArenaPlatform(Transform v)
        {
            // Base disc (radius 1, height 0.04) with a real collider so physics objects can rest on it.
            var baseDisc = GameObject.CreatePrimitive(PrimitiveType.Cylinder);
            baseDisc.name = "Floor";
            Object.DestroyImmediate(baseDisc.GetComponent<Collider>());
            baseDisc.transform.SetParent(v, false);
            baseDisc.transform.localPosition = new Vector3(0, 0.02f, 0);
            baseDisc.transform.localScale = new Vector3(2f, 0.02f, 2f);
            baseDisc.GetComponent<MeshRenderer>().sharedMaterial = Palette.Lit(new Color(0.2f, 0.13f, 0.3f), 0.55f, 0.2f);
            var mc = baseDisc.AddComponent<MeshCollider>();
            mc.sharedMesh = baseDisc.GetComponent<MeshFilter>().sharedMesh;

            var lines = Palette.Glow(new Color(1f, 0.62f, 0.11f));
            MeshPart(v, MeshGen.Ring, new Vector3(0, 0.042f, 0), Vector3.one, lines, default, "OuterRim");
            MeshPart(v, MeshGen.BuildRing(0.97f, 1f, 48), new Vector3(0, 0.043f, 0), new Vector3(0.62f, 1, 0.62f), Palette.Glow(new Color(0.18f, 0.85f, 0.75f)), default, "MidRing");
            MeshPart(v, MeshGen.BuildRing(0.92f, 1f, 32), new Vector3(0, 0.043f, 0), new Vector3(0.28f, 1, 0.28f), lines, default, "InnerRing");
            // "Player side" marker on the front edge (local -Z).
            Part(v, PrimitiveType.Cube, new Vector3(0, 0.043f, -0.9f), new Vector3(0.18f, 0.004f, 0.05f), Palette.Glow(Palette.Gold));
            // Dark skirt for depth.
            Part(v, PrimitiveType.Cylinder, new Vector3(0, 0.005f, 0), new Vector3(2.04f, 0.005f, 2.04f), Palette.Lit(new Color(0.05f, 0.06f, 0.1f), 0.2f));
        }

        // ------------------------------------------------------------------ characters

        /// <summary>
        /// Green creature ("jonzot"): body, belly, big eyes, horns and limbs on pivots named
        /// LegL, LegR, ArmL, ArmR so <see cref="CharacterWalker"/> can animate walking and waving.
        /// The armored variant wears a metal helmet named "Helmet" that the first hit knocks off.
        /// Height is about 0.27 arena units; front (face) is local -Z.
        /// </summary>
        static void Creature(Transform v, bool armored)
        {
            var skin = Palette.Lit(new Color(0.33f, 0.78f, 0.30f), 0.45f);
            var skinDark = Palette.Lit(new Color(0.20f, 0.55f, 0.20f), 0.35f);
            var belly = Palette.Lit(new Color(0.72f, 0.95f, 0.55f), 0.4f);
            var white = Palette.Lit(Palette.White, 0.8f);
            var black = Palette.Lit(Palette.Black, 0.9f);
            var horn = Palette.Lit(new Color(1f, 0.6f, 0.15f), 0.5f);

            Limb(v, "LegL", new Vector3(-0.032f, 0.065f, 0), new Vector3(0.034f, 0.035f, 0.034f), skinDark);
            Limb(v, "LegR", new Vector3(0.032f, 0.065f, 0), new Vector3(0.034f, 0.035f, 0.034f), skinDark);
            Part(v, PrimitiveType.Sphere, new Vector3(-0.032f, 0.008f, -0.012f), new Vector3(0.04f, 0.018f, 0.055f), skinDark); // feet
            Part(v, PrimitiveType.Sphere, new Vector3(0.032f, 0.008f, -0.012f), new Vector3(0.04f, 0.018f, 0.055f), skinDark);
            Part(v, PrimitiveType.Sphere, new Vector3(0, 0.125f, 0), new Vector3(0.125f, 0.135f, 0.105f), skin);                // torso
            Part(v, PrimitiveType.Sphere, new Vector3(0, 0.118f, -0.04f), new Vector3(0.085f, 0.095f, 0.035f), belly);          // belly
            Limb(v, "ArmL", new Vector3(-0.068f, 0.158f, 0), new Vector3(0.026f, 0.038f, 0.026f), skin);
            Limb(v, "ArmR", new Vector3(0.068f, 0.158f, 0), new Vector3(0.026f, 0.038f, 0.026f), skin);
            Part(v, PrimitiveType.Sphere, new Vector3(0, 0.215f, 0), Vector3.one * 0.115f, skin);                              // head
            foreach (float x in new[] { -0.026f, 0.026f })
            {
                Part(v, PrimitiveType.Sphere, new Vector3(x, 0.228f, -0.045f), Vector3.one * 0.038f, white);
                Part(v, PrimitiveType.Sphere, new Vector3(x, 0.228f, -0.062f), Vector3.one * 0.017f, black);
            }
            Part(v, PrimitiveType.Cube, new Vector3(0, 0.192f, -0.054f), new Vector3(0.034f, 0.007f, 0.006f), black);           // mouth
            if (armored)
            {
                var helmet = new GameObject("Helmet").transform;
                helmet.SetParent(v, false);
                var steel = Palette.Lit(new Color(0.62f, 0.66f, 0.74f), 0.85f, 0.8f);
                Part(helmet, PrimitiveType.Sphere, new Vector3(0, 0.245f, 0.004f), new Vector3(0.13f, 0.085f, 0.13f), steel);
                Part(helmet, PrimitiveType.Cube, new Vector3(0, 0.247f, -0.058f), new Vector3(0.012f, 0.05f, 0.012f), steel); // nose guard
                MeshPart(helmet, MeshGen.Cone, new Vector3(0, 0.282f, 0), new Vector3(0.03f, 0.04f, 0.03f), Palette.Lit(Palette.Red, 0.5f), default, "Spike");
            }
            else
            {
                MeshPart(v, MeshGen.Cone, new Vector3(-0.042f, 0.258f, 0), new Vector3(0.028f, 0.045f, 0.028f), horn, new Vector3(0, 0, 22), "HornL");
                MeshPart(v, MeshGen.Cone, new Vector3(0.042f, 0.258f, 0), new Vector3(0.028f, 0.045f, 0.028f), horn, new Vector3(0, 0, -22), "HornR");
            }
        }

        /// <summary>Limb hanging from a pivot so rotating the pivot swings the limb.</summary>
        static void Limb(Transform parent, string name, Vector3 pivot, Vector3 size, Material mat)
        {
            var p = new GameObject(name).transform;
            p.SetParent(parent, false);
            p.localPosition = pivot;
            Part(p, PrimitiveType.Capsule, new Vector3(0, -size.y, 0), size, mat);
        }

        /// <summary>Wooden plank used as the floor of a castle (Angry Birds style).</summary>
        static void Plank(Transform v)
        {
            Part(v, PrimitiveType.Cube, new Vector3(0, 0.015f, 0), new Vector3(0.36f, 0.03f, 0.09f), Palette.Lit(new Color(0.75f, 0.55f, 0.32f), 0.2f));
            Part(v, PrimitiveType.Cube, new Vector3(0, 0.015f, -0.046f), new Vector3(0.362f, 0.01f, 0.004f), Palette.Lit(Palette.WoodDark, 0.2f));
        }
    }
}
